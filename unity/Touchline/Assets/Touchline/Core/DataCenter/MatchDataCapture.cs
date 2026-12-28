using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Activité d'un joueur dans un match (ou cumul d'une saison) : chaleur par position, passes, passes progressives, réceptions.
    // Grille Cols x Rows dans le repère de l'équipe : colonne 0 = son propre but, dernière colonne = but adverse ; ligne 0 = côté z négatif de son repère (voir CellOf).
    [Serializable] public class PlayerHeat
    {
        public string id;public int side;
        public int[] cells=new int[MatchDataCapture.Cells];
        public float sx,sz;public int n;                // somme des positions (repère de l'équipe) et nombre de relevés : position moyenne
        public int passes,progressive,received;         // passes réussies, passes progressives, ballons reçus d'un coéquipier
        public int dribbles;                            // adversaires éliminés balle au pied
        public float AverageX=>n>0?sx/n:0;public float AverageZ=>n>0?sz/n:0;
    }
    [Serializable] public class PassLink { public string from,to;public int count; }
    [Serializable] public class SetPieceMark { public string kind;public int side;public float time; }

    // Observateur passif du match, appelé après chaque pas du moteur (MatchSimulation.Advance). Il ne lit que MatchState :
    // aucune écriture sur le moteur, aucun appel à Roll(), donc des matchs strictement identiques avec ou sans lui.
    // Il relève ce que les évènements ne contiennent pas : positions des joueurs (cartes de chaleur), passes réussies (réseau, tiers,
    // zones de pressing) et l'origine des tirs (corner, coup franc, touche).
    [Serializable] public class MatchDataCapture
    {
        public const int Cols=8,Rows=6,Cells=Cols*Rows;
        public const int SampleEveryTicks=10;           // un relevé de positions par seconde de jeu (pas de .1 s)
        public const float PitchLength=105f,PitchWidth=68f;
        public const float PassWindowSeconds=8f;        // une passe réussie : le ballon change de joueur du même camp en moins de 8 s
        public const float ProgressiveGain=10f;         // m gagnés vers le but adverse pour qu'une passe soit progressive
        public const float FinalThirdFromGoal=17.5f;    // m : le dernier tiers commence à 17,5 m de la ligne médiane vers le but adverse
        public const float PressZoneX=10.5f;            // m : les 60 % du terrain côté propre but (de -52,5 à +10,5 dans le repère de l'équipe)
        public const int MaxMarks=400;
        public const float DribbleEngageRange=1.6f;     // m : adversaire devant le porteur, assez proche pour qu'il ait à l'éliminer
        public const float DribbleBeatenMargin=1.2f;    // m : l'adversaire est éliminé quand le porteur l'a dépassé d'autant
        public const float DribbleLoseRange=5f;         // m : au-delà, le duel est abandonné
        public const int MomentumMinutes=90;            // une case par minute de match (0 à 89 ; la 90e compte avec la 89e)
        // Duel de dribble en cours : sauvegardé avec le match, sinon un match rechargé oublie les adversaires déjà affrontés et compte d'autres dribbles que le match continu.
        public string carrier;public List<string> faced=new List<string>();

        public int tick;
        public List<PlayerHeat> heat=new List<PlayerHeat>();
        public List<PassLink> links=new List<PassLink>();
        public List<SetPieceMark> marks=new List<SetPieceMark>();
        public int[] passesDone=new int[2],progressivePasses=new int[2],finalThirdPasses=new int[2],ownZonePasses=new int[2];
        // Pression territoriale : pas de .1 s, par camp puis par minute, pendant lesquels le camp qui a touché le ballon en dernier l'a dans le dernier tiers adverse (ballon en jeu).
        public int[] pressure=new int[2*MomentumMinutes];
        public string lastOwner,lastPhase;public int lastSide=-1;public float lastOwnerClock=-100;public Point ownedAt;

        public static int Direction(MatchState s,int side)=>(side==0?1:-1)*(s.period==2?-1:1);

        // Case de la grille pour une position du terrain, vue de l'équipe : colonne 0 devant son but, ligne 0 à sa gauche.
        public static int CellOf(float xTeam,float zTeam)
        {
            int col=(int)((xTeam+PitchLength/2f)/PitchLength*Cols),row=(int)((zTeam+PitchWidth/2f)/PitchWidth*Rows);
            col=col<0?0:col>=Cols?Cols-1:col;row=row<0?0:row>=Rows?Rows-1:row;
            return row*Cols+col;
        }

        PlayerHeat HeatOf(string id,int side)
        {
            for(int i=0;i<heat.Count;i++)if(heat[i].id==id)return heat[i];
            var h=new PlayerHeat{id=id,side=side};heat.Add(h);return h;
        }
        static Actor ActorOf(MatchState s,string id){foreach(var a in s.actors)if(a!=null&&a.id==id)return a;return null;}
        static string Owner(MatchState s)=>string.IsNullOrEmpty(s.ball.owner)?null:s.ball.owner;

        public void Sample(MatchState s)
        {
            if(s?.actors==null||s.ball==null)return;
            tick++;
            // Origine des tirs : un coup de pied arrêté commence quand la phase change.
            string phase=s.phase;
            if(phase!=lastPhase){
                lastPhase=phase;
                if((phase=="corner"||phase=="free-kick"||phase=="throw-in"||phase=="penalty")&&marks.Count<MaxMarks&&s.restartSide>=0&&s.restartSide<2)
                    marks.Add(new SetPieceMark{kind=phase,side=s.restartSide,time=s.clock});
            }
            // Passes réussies : le ballon passe d'un joueur à un coéquipier.
            var owner=Owner(s);
            if(owner!=null){
                if(owner!=lastOwner){
                    var cur=ActorOf(s,owner);
                    if(cur!=null){
                        if(lastOwner!=null&&lastSide==cur.side&&s.clock-lastOwnerClock<=PassWindowSeconds)RegisterPass(s,lastOwner,cur);
                        lastOwner=owner;lastSide=cur.side;
                    }
                }
                lastOwnerClock=s.clock;ownedAt=s.ball.position;
            }
            TrackDribbles(s,owner);
            if(lastSide>=0&&lastSide<2&&s.restart<=0&&!s.halfTime&&!s.finished&&s.ball.position.x*Direction(s,lastSide)>=FinalThirdFromGoal){
                if(pressure==null||pressure.Length!=2*MomentumMinutes)pressure=new int[2*MomentumMinutes];   // match repris d'une ancienne sauvegarde
                pressure[lastSide*MomentumMinutes+Math.Min(MomentumMinutes-1,s.MinuteAt(s.clock))]++;
            }
            // Positions : un relevé par seconde, ballon en jeu seulement.
            if(tick%SampleEveryTicks==0&&s.restart<=0&&!s.halfTime&&!s.finished){
                foreach(var a in s.actors){
                    if(a==null||a.sentOff||string.IsNullOrEmpty(a.id))continue;
                    int dir=Direction(s,a.side);float x=a.position.x*dir,z=a.position.z*dir;
                    var h=HeatOf(a.id,a.side);h.cells[CellOf(x,z)]++;h.sx+=x;h.sz+=z;h.n++;
                }
            }
        }

        // Dribble réussi : un adversaire faisait face au porteur, qui l'a dépassé sans perdre le ballon.
        void TrackDribbles(MatchState s,string owner)
        {
            faced??=new List<string>();
            if(owner!=carrier){carrier=owner;faced.Clear();}
            var me=owner==null||s.restart>0?null:ActorOf(s,owner);
            if(me==null){faced.Clear();return;}
            int dir=Direction(s,me.side);
            foreach(var o in s.actors){
                if(o==null||o.side==me.side||o.sentOff||o.slot==0||string.IsNullOrEmpty(o.id))continue;
                float ahead=(o.position.x-me.position.x)*dir,dx=o.position.x-me.position.x,dz=o.position.z-me.position.z,d2=dx*dx+dz*dz;
                int at=faced.IndexOf(o.id);
                if(at<0){if(ahead>0&&d2<=DribbleEngageRange*DribbleEngageRange)faced.Add(o.id);}
                else if(d2>DribbleLoseRange*DribbleLoseRange)faced.RemoveAt(at);
                else if(ahead<-DribbleBeatenMargin){faced.RemoveAt(at);HeatOf(me.id,me.side).dribbles++;}
            }
        }

        void RegisterPass(MatchState s,string from,Actor to)
        {
            int side=to.side,dir=Direction(s,side);float x0=ownedAt.x*dir,x1=to.position.x*dir;
            passesDone[side]++;
            if(x0>=FinalThirdFromGoal)finalThirdPasses[side]++;
            if(x0<=PressZoneX)ownZonePasses[side]++;
            bool progressive=x1-x0>=ProgressiveGain;if(progressive)progressivePasses[side]++;
            var passer=HeatOf(from,side);passer.passes++;if(progressive)passer.progressive++;
            HeatOf(to.id,side).received++;
            for(int i=0;i<links.Count;i++)if(links[i].from==from&&links[i].to==to.id){links[i].count++;return;}
            links.Add(new PassLink{from=from,to=to.id,count=1});
        }
    }
}
