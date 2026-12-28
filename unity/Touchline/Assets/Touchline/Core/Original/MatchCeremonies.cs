using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Chorégraphies de présentation, sans aucun effet sur le match : sortie du tunnel, célébration de but, fin de match.
    // Repère du terrain : x le long du terrain (buts à ±52,5 m), z en largeur (touches à ±34 m), caméra TV et tunnel côté +z.
    // Chaque pose est une fonction pure du temps de la scène (s) : rejouable image par image (films) et dans n'importe quel ordre.
    public enum CeremonyGesture { None, Celebrate, Join, Dejected, Handshake, Applause }
    public struct CeremonyPose
    {
        public Point position;   // m, au sol
        public float angle;      // rad, regard (atan2(x, z) : 0 = vers +z, la tribune de la caméra)
        public bool moving;      // marche ou course (sinon debout)
        public bool hidden;      // encore au fond du tunnel
        public CeremonyGesture gesture;
        public float gestureTime;// s depuis le début du geste
    }

    static class CeremonyPath
    {
        public static float Facing(Point d)=>(float)Math.Atan2(d.x,d.z);
        public static float Smooth(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // Point situé à l'abscisse curviligne s sur la ligne brisée (s borné aux extrémités) et direction du segment.
        public static (Point at,Point dir) Along(IList<Point> path,float s)
        {
            for(int i=0;i<path.Count-1;i++){
                var d=path[i+1]-path[i];float l=d.Length;if(l<1e-4f)continue;
                if(s<=l||i==path.Count-2)return (path[i]+d*(Math.Max(0,Math.Min(l,s))/l),d/l);
                s-=l;
            }
            return (path[path.Count-1],new Point(0,1));
        }
        public static float Length(IList<Point> path){float l=0;for(int i=0;i<path.Count-1;i++)l+=(path[i+1]-path[i]).Length;return l;}
    }

    // Sortie du tunnel : deux files côte à côte dans le tunnel du stade (x=0, côté caméra), marche jusqu'au rond central,
    // alignement face à la tribune principale, recevants du côté de leur moitié. Pas d'arbitre (non modélisé).
    public static class TunnelWalkout
    {
        public const float TunnelMouthZ=38.45f;      // m : bouche du tunnel (StadiumBowl : SIDE_FRONT - SIDE_DEPTH/2)
        public const float TunnelBackZ=42.6f;        // m : fond visible du tunnel ; au-delà, joueur masqué
        public const float FileOffset=.42f;          // m : demi-écart entre les deux files
        public const float FileSpacing=1.3f;         // m : écart entre deux joueurs d'une file
        public const float WalkSpeed=1.55f;          // m/s : marche
        public const float SplitZ=29f;               // m : les files s'ouvrent en éventail vers leur place
        public const float RowZ=10.2f;               // m : ligne d'alignement, juste devant le rond central (rayon 9,15 m)
        public const float RowStart=1.2f,RowSpacing=1.05f; // m : premier joueur près de l'axe, écart entre deux joueurs
        public const int Players=11;

        // homeSign : côté (−1/+1) de la moitié des recevants ; k : rang dans la file (0 = en tête).
        public static float FileX(int side,int homeSign)=>(side==0?homeSign:-homeSign)*FileOffset;
        public static Point Spot(int side,int k,int homeSign)=>new Point((side==0?homeSign:-homeSign)*(RowStart+k*RowSpacing),RowZ);
        static Point[] Path(int side,int k,int homeSign){float x=FileX(side,homeSign);return new[]{new Point(x,TunnelMouthZ),new Point(x,SplitZ),Spot(side,k,homeSign)};}
        // Instant (s) où le joueur k atteint sa place.
        public static float Arrival(int side,int k,int homeSign)=>(k*FileSpacing+CeremonyPath.Length(Path(side,k,homeSign)))/WalkSpeed;
        public static float LastArrival(int homeSign){float t=0;for(int side=0;side<2;side++)for(int k=0;k<Players;k++)t=Math.Max(t,Arrival(side,k,homeSign));return t;}
        public static CeremonyPose Pose(int side,int k,int homeSign,float t)
        {
            float s=WalkSpeed*t-k*FileSpacing;var path=Path(side,k,homeSign);float length=CeremonyPath.Length(path);
            if(s<0){float z=TunnelMouthZ-s;return new CeremonyPose{position=new Point(path[0].x,z),angle=(float)Math.PI,moving=true,hidden=z>TunnelBackZ};}
            if(s>=length)return new CeremonyPose{position=path[path.Length-1],angle=0};
            var (at,dir)=CeremonyPath.Along(path,s);return new CeremonyPose{position=at,angle=CeremonyPath.Facing(dir),moving=true};
        }
    }

    // Célébration de but : le buteur court vers le poteau de corner côté tribune principale, les coéquipiers les plus proches
    // le rejoignent et l'entourent, les autres s'approchent un peu ; l'équipe qui encaisse reste abattue.
    public sealed class GoalCelebration
    {
        public const float CornerInset=2.4f;          // m : arrêt devant le poteau de corner (côté terrain)
        public const float RunStart=.2f;              // s : le buteur repart
        public const float RunTime=4f,MinRunSpeed=5f,MaxRunSpeed=8.5f; // s visées, m/s
        public const float CelebrateLength=2.75f;     // s : geste du buteur une fois arrivé
        public const int Joiners=4;                   // coéquipiers qui l'entourent
        public const float JoinDelay=.45f,JoinStagger=.3f,JoinSpeed=6.5f,Ring=1.05f; // s, s, m/s, m : cercle autour du buteur
        static readonly float[] RingAngles={-70,-25,25,70}; // degrés autour de la direction du terrain
        public const float ApproachDistance=9f,ApproachSpeed=3.4f; // m, m/s : les autres coéquipiers s'approchent
        public const float HoldAfter=1.6f,MaxAfterRun=5.6f;      // s : fin de la scène après l'arrivée du dernier, plafond

        readonly Point[] start;readonly float[] startAngle;readonly int[] sides;readonly int scorer;
        readonly Point[] destination;readonly float[] delay,speed;readonly bool[] joiner;
        public Point Corner{get;}
        public float RunEnd{get;}    // s : le buteur atteint le corner
        public float Length{get;}    // s : durée de la scène
        public float GoalSign{get;}

        // Joueur qui fête un but (index dans actors, -1 si personne). Hors contre son camp, c'est le joueur désigné par le but.
        // Sur contre son camp, il est dans l'autre camp (e.side = camp qui marque) : le fautif ne fête pas, c'est le joueur
        // de goal.side le plus proche du ballon, hors gardien et expulsé. Aucun candidat : pas de cérémonie.
        public static int CelebrantFor(Actor[] actors,MatchEvent goal)
        {
            if(actors==null||goal==null||string.IsNullOrEmpty(goal.player))return -1;
            int culprit=Array.FindIndex(actors,a=>a.id==goal.player);if(culprit<0)return -1;
            if(actors[culprit].side==goal.side)return actors[culprit].sentOff?-1:culprit;
            int best=-1;float bestDistance=float.MaxValue;
            for(int i=0;i<actors.Length;i++){
                if(actors[i].side!=goal.side||actors[i].slot==0||actors[i].sentOff)continue;
                float distance=Point.Distance(actors[i].position,goal.position);
                if(distance<bestDistance){bestDistance=distance;best=i;}
            }
            return best;
        }

        // goalSign : côté (−1/+1) du but marqué ; keepers : gardiens (ne bougent pas).
        public GoalCelebration(Point[] positions,float[] angles,int[] side,bool[] keepers,int scorerIndex,float goalSign)
        {
            int n=positions.Length;start=(Point[])positions.Clone();startAngle=(float[])angles.Clone();sides=(int[])side.Clone();scorer=scorerIndex;GoalSign=goalSign>=0?1:-1;
            Corner=new Point(GoalSign*(52.5f-CornerInset),34f-CornerInset);
            destination=new Point[n];delay=new float[n];speed=new float[n];joiner=new bool[n];
            float run=Point.Distance(start[scorer],Corner);float v=Math.Max(MinRunSpeed,Math.Min(MaxRunSpeed,run/RunTime));
            destination[scorer]=Corner;delay[scorer]=RunStart;speed[scorer]=v;RunEnd=RunStart+run/v;
            var mates=new List<int>();for(int i=0;i<n;i++)if(i!=scorer&&sides[i]==sides[scorer]&&!keepers[i])mates.Add(i);
            mates.Sort((a,b)=>Point.Distance(start[a],start[scorer]).CompareTo(Point.Distance(start[b],start[scorer])));
            // Directions du cercle : vers le terrain (centre), jamais dans les panneaux.
            var inward=new Point(-GoalSign,-1).Normalized;float end=RunEnd+CelebrateLength;
            for(int r=0;r<mates.Count;r++){
                int i=mates[r];
                if(r<Joiners){
                    double a=RingAngles[r]*Math.PI/180;var dir=new Point((float)(inward.x*Math.Cos(a)-inward.z*Math.Sin(a)),(float)(inward.x*Math.Sin(a)+inward.z*Math.Cos(a)));
                    destination[i]=Corner+dir*Ring;delay[i]=JoinDelay+JoinStagger*r;speed[i]=JoinSpeed;joiner[i]=true;
                    end=Math.Max(end,delay[i]+Point.Distance(start[i],destination[i])/JoinSpeed+HoldAfter);
                }else{
                    var to=Corner-start[i];float d=to.Length;destination[i]=d>1e-3f?start[i]+to*(Math.Max(0,Math.Min(ApproachDistance,d-6))/d):start[i];
                    delay[i]=JoinDelay;speed[i]=ApproachSpeed;
                }
            }
            for(int i=0;i<n;i++)if(sides[i]!=sides[scorer]||keepers[i]){destination[i]=start[i];speed[i]=1;}
            Length=Math.Min(end,RunEnd+MaxAfterRun);
        }
        public bool Joins(int i)=>joiner[i];
        public const float MinSpacing=.75f;   // m : écart affiché entre deux joueurs (sous la corde du cercle, 0,8 m)
        public const float CameraClear=4f;    // m : aucun joueur plus près de la caméra de célébration (il remplissait l'image)
        const int SpacingPasses=4;
        // Caméra à l'épaule (au sol) : recule de (13 ; 8) m du corner pendant la course à (8,5 ; 5,5) m sur le regroupement.
        public Point CameraGround(float t)
        {
            float huddle=CeremonyPath.Smooth((t-RunEnd)/1.2f);
            return Corner+new Point(-GoalSign*(13f-4.5f*huddle),-(8f-2.5f*huddle));
        }
        // Positions affichées à l'instant t : poses, écartées les unes des autres (le buteur ne bouge pas) et du champ proche
        // de la caméra. Fonction pure du temps, comme Pose.
        public Point[] Positions(float t)
        {
            var p=new Point[start.Length];for(int i=0;i<p.Length;i++)p[i]=Pose(i,t).position;
            var camera=CameraGround(t);
            for(int pass=0;pass<SpacingPasses;pass++){
                for(int i=0;i<p.Length;i++){
                    if(i==scorer)continue;
                    var off=p[i]-camera;float d=off.Length;
                    if(d<CameraClear)p[i]=camera+(d>1e-3f?off/d:new Point(GoalSign,0))*CameraClear;
                }
                for(int i=0;i<p.Length;i++)for(int j=i+1;j<p.Length;j++){
                    var delta=p[i]-p[j];float d=delta.Length;if(d>=MinSpacing)continue;
                    var normal=d>1e-3f?delta/d:new Point((i+j)%2==0?1:-1,0);float push=MinSpacing-d;
                    if(i==scorer)p[j]-=normal*push;else if(j==scorer)p[i]+=normal*push;else{p[i]+=normal*(push*.5f);p[j]-=normal*(push*.5f);}
                }
            }
            return p;
        }
        public CeremonyPose Pose(int i,float t)
        {
            var from=start[i];var to=destination[i];var d=to-from;float l=d.Length;
            float s=Math.Max(0,(t-delay[i])*speed[i]);bool moving=s<l&&t>=delay[i]&&l>.05f;
            var at=l>1e-4f?from+d*(Math.Min(l,s)/l):from;
            var pose=new CeremonyPose{position=at,moving=moving};
            if(sides[i]!=sides[scorer]){pose.angle=startAngle[i];pose.gesture=CeremonyGesture.Dejected;pose.gestureTime=t;return pose;}
            if(i==scorer){
                // Arrivé : face à la tribune, tourné vers le poteau de corner.
                pose.angle=moving?CeremonyPath.Facing(d):CeremonyPath.Facing(new Point(GoalSign*.6f,1));
                pose.gesture=CeremonyGesture.Celebrate;pose.gestureTime=moving?t:t-RunEnd;return pose;
            }
            if(moving)pose.angle=CeremonyPath.Facing(d);
            else{var look=Corner-at;pose.angle=look.Length>.05f?CeremonyPath.Facing(look):startAngle[i];}
            if(joiner[i]){pose.gesture=CeremonyGesture.Join;pose.gestureTime=t;}
            return pose;
        }
    }

    // Fin de match : coup de sifflet, chaque joueur va serrer la main d'un adversaire (paires les plus proches), puis salue
    // la tribune principale en applaudissant.
    public sealed class FinalWhistle
    {
        public const float StopTime=1.5f;            // s : on s'arrête, on souffle
        public const float WalkSpeed=1.5f;           // m/s
        public const float HandGap=.42f;             // m : demi-distance entre deux joueurs qui se serrent la main
        public const float ShakeLength=2.2f;         // s
        public const float TurnToCrowd=.6f;          // s entre la poignée de main et les applaudissements
        readonly Point[] start,destination;readonly float[] startAngle,arrival;readonly int[] partner;readonly bool[] onPitch;
        public int Featured{get;}                    // paire filmée (indice d'un des deux joueurs, -1 si aucune)
        public float LastHandshakeEnd{get;}          // s : toutes les poignées de main sont finies

        public FinalWhistle(Point[] positions,float[] angles,int[] sides,bool[] present)
        {
            int n=positions.Length;start=(Point[])positions.Clone();startAngle=(float[])angles.Clone();onPitch=(bool[])present.Clone();
            destination=(Point[])positions.Clone();arrival=new float[n];partner=new int[n];for(int i=0;i<n;i++)partner[i]=-1;
            // Paires : plus courte distance d'abord (glouton), un adversaire chacun.
            var pairs=new List<(float d,int a,int b)>();
            for(int a=0;a<n;a++)for(int b=0;b<n;b++)if(onPitch[a]&&onPitch[b]&&sides[a]==0&&sides[b]==1)pairs.Add((Point.Distance(start[a],start[b]),a,b));
            pairs.Sort((x,y)=>x.d.CompareTo(y.d));
            float best=float.MaxValue;int featured=-1;float last=StopTime;
            foreach(var (d,a,b) in pairs){
                if(partner[a]>=0||partner[b]>=0)continue;partner[a]=b;partner[b]=a;
                var mid=(start[a]+start[b])*.5f;var axis=d>1e-3f?(start[b]-start[a])/d:new Point(1,0);
                destination[a]=mid-axis*HandGap;destination[b]=mid+axis*HandGap;
                float t=StopTime+Math.Max(Point.Distance(start[a],destination[a]),Point.Distance(start[b],destination[b]))/WalkSpeed;arrival[a]=arrival[b]=t;
                last=Math.Max(last,t+ShakeLength);
                // Paire filmée : près du rond central et côté caméra.
                float score=Math.Abs(mid.x)+Math.Max(0,26-mid.z)*.5f;if(score<best){best=score;featured=a;}
            }
            Featured=featured;LastHandshakeEnd=last;
        }
        public int Partner(int i)=>partner[i];
        public float Arrival(int i)=>arrival[i];
        public Point HandshakePoint(int i)=>partner[i]<0?start[i]:(destination[i]+destination[partner[i]])*.5f;
        public CeremonyPose Pose(int i,float t)
        {
            if(partner[i]<0||t<StopTime){
                bool lone=partner[i]<0&&t>=StopTime;
                return new CeremonyPose{position=start[i],angle=lone?0:startAngle[i],gesture=lone?CeremonyGesture.Applause:CeremonyGesture.None,gestureTime=t-StopTime};
            }
            var d=destination[i]-start[i];float l=d.Length;float s=(t-StopTime)*WalkSpeed;
            if(s<l)return new CeremonyPose{position=start[i]+d*(s/l),angle=CeremonyPath.Facing(d),moving=true};
            if(t<arrival[i]+ShakeLength)return new CeremonyPose{position=destination[i],angle=CeremonyPath.Facing(destination[partner[i]]-destination[i]),gesture=t>=arrival[i]?CeremonyGesture.Handshake:CeremonyGesture.None,gestureTime=t-arrival[i]};
            float turn=CeremonyPath.Smooth((t-arrival[i]-ShakeLength)/TurnToCrowd);
            float a=CeremonyPath.Facing(destination[partner[i]]-destination[i]);
            return new CeremonyPose{position=destination[i],angle=a*(1-turn),gesture=turn>=1?CeremonyGesture.Applause:CeremonyGesture.None,gestureTime=t-arrival[i]-ShakeLength-TurnToCrowd};
        }
    }
}
