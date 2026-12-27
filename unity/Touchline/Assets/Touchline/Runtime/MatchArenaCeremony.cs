using System;
using System.Linq;
using Touchline.Core;
using UnityEngine;

namespace Touchline
{
    // Cérémonies filmées dans le stade (Core/Original/MatchCeremonies) : sortie du tunnel avant le générique, célébration de
    // but après le replay, fin de match (sifflet, poignées de main, salut au public). Présentation seulement : le match est
    // figé pendant la scène (comme pendant le replay), les joueurs reprennent ensuite leur place simulée sur un plan de coupe.
    // Réglage « Immersion d'avant-match » (match-immersion) ; passable d'un tap.
    public sealed partial class MatchArena
    {
        public static bool CeremoniesAllowed=true;             // films de match : désactivé (mesures d'animation inchangées)
        enum Ceremony{None,Walkout,Goal,Final}
        Ceremony ceremony;float ceremonyTime,ceremonyLength,ceremonyFov,ceremonyRendered=-1;bool ceremonyManual,whistled;Action ceremonyDone;
        Func<(Vector3,Vector3)> ceremonySavedShot;Actor[] ceremonyActors;int[] walkoutRank;int walkoutHome=1;
        GoalCelebration celebration;FinalWhistle finalWhistle;int celebratedGoals=-1;bool finalSeen;AudioSource whistleSource;static AudioClip whistleClip;
        public bool CeremonyActive=>ceremony!=Ceremony.None;
        public bool InMatchCeremony=>ceremony==Ceremony.Goal||ceremony==Ceremony.Final||GoalClipActive;
        public float CeremonyLength=>ceremonyLength;
        public string CeremonyName=>ceremony==Ceremony.Goal?"célébration":ceremony==Ceremony.Final?"fin du match":ceremony==Ceremony.Walkout?"entrée des joueurs":null;
        bool CeremoniesOn=>CeremoniesAllowed&&Application.isPlaying&&PlayerPrefs.GetInt("match-immersion",1)==1;

        // Plans (s, m, degrés).
        const float WalkoutExitShot=7f,WalkoutLineupShot=4.5f,WalkoutLineupLead=1.2f; // sortie du tunnel puis alignement (coupe)
        const float GoalReplayDelay=.7f;                        // s de match après le but (= début du replay automatique)
        const float GoalSlowMotion=.75f,GoalSlowFrom=.4f;       // ralenti léger une fois le buteur arrivé (vitesse, s après l'arrivée)
        const float FinalWideShot=3f,FinalShakeShot=4f,FinalCrowdShot=4f,FinalShakeLead=.6f;
        const float WhistleAt=.2f;
        const float HandHeight=1.02f,ShakeAmplitude=.035f,ShakeRate=2.6f; // m, m, Hz : poignée de main
        const float ClapHeight=1.32f,ClapForward=.3f,ClapOpen=.1f,ClapRate=2.3f; // m, m, m, Hz : applaudissements
        const float ArmBlend=.3f;                               // s : bras amenés vers le geste

        // Sortie du tunnel (avant le générique TV). homeSign : moitié des recevants.
        public bool StartWalkout(int homeSign,Action done)
        {
            if(!Ready||Simulation==null||players==null||BowlVariant==null)return false; // tunnel : stade Blender seulement
            walkoutHome=homeSign>=0?1:-1;var m=Simulation.State;walkoutRank=new int[22];
            for(int side=0;side<2;side++){var order=Enumerable.Range(0,22).Where(i=>m.actors[i].side==side).OrderBy(i=>m.actors[i].slot).ToList();for(int k=0;k<order.Count;k++)walkoutRank[order[k]]=k;}
            BeginCeremony(Ceremony.Walkout,WalkoutExitShot+WalkoutLineupShot,done);return true;
        }
        void StartGoalCelebration(MatchEvent goal)
        {
            var m=Simulation.State;int scorer=Array.FindIndex(m.actors,a=>a.id==goal.player);if(scorer<0||m.actors[scorer].sentOff)return;
            celebration=new GoalCelebration(m.actors.Select(a=>a.position).ToArray(),m.actors.Select(a=>a.angle).ToArray(),m.actors.Select(a=>a.side).ToArray(),m.actors.Select(a=>a.slot==0||a.sentOff).ToArray(),scorer,Simulation.Direction(goal.side));
            BeginCeremony(Ceremony.Goal,celebration.Length,null);
        }
        void StartFinalWhistle()
        {
            var m=Simulation.State;
            finalWhistle=new FinalWhistle(m.actors.Select(a=>a.position).ToArray(),m.actors.Select(a=>a.angle).ToArray(),m.actors.Select(a=>a.side).ToArray(),m.actors.Select(a=>!a.sentOff).ToArray());
            BeginCeremony(Ceremony.Final,FinalWideShot+FinalShakeShot+FinalCrowdShot,null);
        }
        void BeginCeremony(Ceremony kind,float length,Action done)
        {
            if(CeremonyActive)EndCeremony(false);
            ceremony=kind;ceremonyLength=length;ceremonyTime=0;ceremonyManual=false;ceremonyRendered=-1;ceremonyDone=done;whistled=false;
            ceremonySavedShot=CinematicShot;ceremonyFov=MatchCamera.fieldOfView;CinematicShot=CeremonyShot;
            ceremonyActors=new Actor[22];var m=Simulation.State;
            for(int i=0;i<22;i++)ceremonyActors[i]=new Actor{id=m.actors[i].id,side=m.actors[i].side,slot=m.actors[i].slot,intent="ceremony",fitness=m.actors[i].fitness};
        }
        // Films CI : célébration (« but », attaque placée dans la surface adverse) ou fin de match (« fin ») depuis l'état courant.
        public bool FilmCeremony(string kind)
        {
            if(!Ready||Simulation==null)return false;var m=Simulation.State;
            if(kind=="fin"){StartFinalWhistle();ceremonyManual=true;return true;}
            float g=Simulation.Direction(0);var positions=m.actors.Select(a=>a.position).ToArray();
            var home=Enumerable.Range(0,22).Where(i=>m.actors[i].side==0&&m.actors[i].slot>0).OrderByDescending(i=>m.actors[i].slot).ToList();
            var away=Enumerable.Range(0,22).Where(i=>m.actors[i].side==1).OrderBy(i=>m.actors[i].slot).ToList();
            if(home.Count<4||away.Count<1)return false;
            Point[] attack={new Point(41,4),new Point(34,-6),new Point(31,11),new Point(37,15)}; // m, vers le but attaqué
            for(int k=0;k<attack.Length;k++)positions[home[k]]=new Point(g*attack[k].x,attack[k].z);
            positions[away[0]]=new Point(g*51.2f,1.5f);
            for(int k=1;k<away.Count;k++)positions[away[k]]=new Point(g*(46-(k%3)*4.5f),-14+k*2.6f);
            celebration=new GoalCelebration(positions,m.actors.Select(a=>a.angle).ToArray(),m.actors.Select(a=>a.side).ToArray(),m.actors.Select(a=>a.slot==0||a.sentOff).ToArray(),home[0],g);
            BeginCeremony(Ceremony.Goal,celebration.Length,null);ceremonyManual=true;return true;
        }
        public void SkipCeremony(){if(GoalClipActive){EndGoalClip(true);return;}if(CeremonyActive)EndCeremony(true);} // un tap passe la cinématique, le suivant la célébration
        void EndCeremony(bool proceed)
        {
            ceremony=Ceremony.None;CinematicShot=ceremonySavedShot;ceremonySavedShot=null;MatchCamera.fieldOfView=ceremonyFov;
            poseCache.Reset();foreach(var player in players)if(player!=null)player.ResetPresentation();
            cameraReset=true;cameraHasFocus=false;var done=ceremonyDone;ceremonyDone=null;
            if(proceed)done?.Invoke();
        }
        // Films et QA : instant exact de la scène (s), sans horloge.
        public void CeremonySeek(float t){ceremonyManual=true;ceremonyTime=Mathf.Clamp(t,0,ceremonyLength);}
        public void CeremonyRelease(){ceremonyManual=false;}

        // Appelé par RenderFrame : vrai si la cérémonie a pris l'image (le match ne progresse pas).
        bool CeremonyFrame(float frameDelta)
        {
            if(AdvanceGoalClip())return true; // cinématique pré-calculée (MatchArenaCinematic)
            if(!CeremonyActive){
                var m=Simulation.State;int goals=0;MatchEvent last=null;foreach(var e in m.events)if(e.kind=="goal"){goals++;last=e;}
                if(celebratedGoals<0){celebratedGoals=goals;finalSeen=m.finished;} // match repris : rien de rejoué
                if(m.finished&&!finalSeen){finalSeen=true;if(CeremoniesOn&&!QuietPresentation)StartFinalWhistle();}
                else if(goals>celebratedGoals&&last!=null&&m.clock-last.time>=GoalReplayDelay&&pendingGoalClock<0){
                    celebratedGoals=goals;if(!QuietPresentation&&m.phase=="goal"){if(StartGoalClip(last))return true;if(CeremoniesOn)StartGoalCelebration(last);}}
                if(!CeremonyActive)return false;
            }
            float dt=Mathf.Clamp(frameDelta,0,.1f);
            if(!ceremonyManual){
                float rate=ceremony==Ceremony.Goal&&ceremonyTime>celebration.RunEnd+GoalSlowFrom?GoalSlowMotion:1;
                ceremonyTime+=dt*rate;if(ceremonyTime>=ceremonyLength){EndCeremony(true);return true;}
            }
            float step=ceremonyRendered<0?dt:Mathf.Abs(ceremonyTime-ceremonyRendered);ceremonyRendered=ceremonyTime;
            RenderCeremony(ceremonyTime,Mathf.Max(step,1e-3f));
            if(ceremony==Ceremony.Final&&!whistled&&Scene(ceremonyTime)>=WhistleAt){whistled=true;if(!ceremonyManual)PlayWhistle();}
            ApplyCinematicShot();UpdateContactShadows();
            return true;
        }

        // Temps de la chorégraphie pour un instant de la scène (coupes franches entre les plans).
        float Scene(float t)
        {
            switch(ceremony){
                case Ceremony.Walkout:return t<WalkoutExitShot?t:TunnelWalkout.LastArrival(walkoutHome)-WalkoutLineupLead+(t-WalkoutExitShot);
                case Ceremony.Final:
                    if(t<FinalWideShot)return t;
                    if(t<FinalWideShot+FinalShakeShot)return (finalWhistle.Featured>=0?finalWhistle.Arrival(finalWhistle.Featured):FinalWhistle.StopTime)-FinalShakeLead+(t-FinalWideShot);
                    return finalWhistle.LastHandshakeEnd+FinalWhistle.TurnToCrowd+(t-FinalWideShot-FinalShakeShot);
                default:return t;
            }
        }
        CeremonyPose PoseOf(int i,float tau)
        {
            switch(ceremony){
                case Ceremony.Walkout:return TunnelWalkout.Pose(ceremonyActors[i].side,walkoutRank[i],walkoutHome,tau);
                case Ceremony.Goal:return celebration.Pose(i,tau);
                default:return finalWhistle.Pose(i,tau);
            }
        }
        void RenderCeremony(float t,float dt)
        {
            var m=Simulation.State;float tau=Scene(t),step=MatchSimulation.Step;
            int tick=Mathf.Max(1,Mathf.CeilToInt(tau/step-1e-4f));float alpha=Mathf.Clamp01((tau-(tick-1)*step)/step);
            var look=MatchCamera.transform.position;
            // Célébration : positions écartées (pas de joueurs traversés ni collés à la caméra).
            Point[] spacedNow=null,spacedBefore=null,spacedCurrent=null;
            if(ceremony==Ceremony.Goal){spacedNow=celebration.Positions(tick*step);spacedBefore=celebration.Positions((tick-1)*step);spacedCurrent=celebration.Positions(tau);}
            for(int i=0;i<22;i++){
                var view=players[i];if(view==null)continue;
                var now=PoseOf(i,tick*step);var before=PoseOf(i,(tick-1)*step);var current=PoseOf(i,tau);
                bool visible=!m.actors[i].sentOff&&!current.hidden;if(view.gameObject.activeSelf!=visible)view.gameObject.SetActive(visible);if(!visible)continue;
                if(spacedNow!=null){now.position=spacedNow[i];before.position=spacedBefore[i];current.position=spacedCurrent[i];}
                var a=ceremonyActors[i];a.previous=before.position;a.position=now.position;a.velocity=(now.position-before.position)/step;a.angle=now.angle;
                a.action=now.moving||before.moving?"run":"idle";
                var context=new PlayerMotionContext();
                if(current.gesture==CeremonyGesture.Celebrate){
                    // Course : bras écartés ; arrivé : geste de joie (Fist Pump, séquence 2), relancé à l'arrivée.
                    bool arrived=!current.moving;a.actionSequence=arrived?CelebrationSequence(i):0; // le geste d'arrivée varie selon le buteur et le but
                    float g=arrived?.25f+current.gestureTime:Mathf.Clamp(current.gestureTime,.3f,2.9f);
                    if(g<2.99f){context.reaction=2;context.reactionTime=g;}
                }else if(current.gesture==CeremonyGesture.Join&&current.gestureTime>=0&&current.gestureTime<2.99f){
                    // Coéquipiers qui rejoignent : ils fêtent le but à leur tour (bras écartés en course, geste de joie à l'arrêt), au lieu de rester neutres.
                    a.actionSequence=current.moving?0:CelebrationSequence(i+7);context.reaction=2;context.reactionTime=current.gestureTime;
                }else if(current.gesture==CeremonyGesture.Dejected&&current.gestureTime<2.99f){context.reaction=-1;context.reactionTime=current.gestureTime;}
                var target=ceremony==Ceremony.Goal?new Vector3(celebration.Corner.x,1.6f,celebration.Corner.z):ceremony==Ceremony.Final&&finalWhistle.Partner(i)>=0&&current.gesture!=CeremonyGesture.Applause?PlayerHead(finalWhistle.Partner(i)):look;
                view.Render(a,alpha,dt,target,context);
                if(current.gesture==CeremonyGesture.Handshake)Handshake(view,finalWhistle.HandshakePoint(i),current.gestureTime);
                else if(current.gesture==CeremonyGesture.Applause)Applaud(view,current.gestureTime);
            }
        }
        Vector3 PlayerHead(int i)=>players[i]!=null?players[i].transform.position+Vector3.up*1.65f:Vector3.up*1.65f;

        // Gestes procéduraux des bras (aucun clip de poignée de main ni d'applaudissements) : IK à deux os après la pose du clip.
        static float Ramp(float t)=>Mathf.SmoothStep(0,1,t/ArmBlend);
        void Handshake(PlayerView view,Point point,float t)
        {
            float w=Ramp(t)*Ramp(FinalWhistle.ShakeLength-t);var hand=new Vector3(point.x,HandHeight+ShakeAmplitude*Mathf.Sin(t*ShakeRate*2*Mathf.PI)*Mathf.Clamp01(t-.3f),point.z);
            ArmIk(view,"R",hand,Vector3.down+view.transform.right,w);
        }
        void Applaud(PlayerView view,float t)
        {
            float w=Ramp(t),open=ClapOpen*(.5f+.5f*Mathf.Cos(t*ClapRate*2*Mathf.PI));var body=view.transform;
            var centre=body.position+Vector3.up*ClapHeight*body.localScale.y+body.forward*ClapForward;
            ArmIk(view,"R",centre+body.right*(.025f+open*.5f),Vector3.down+body.right,w);ArmIk(view,"L",centre-body.right*(.025f+open*.5f),Vector3.down-body.right,w);
        }
        static void ArmIk(PlayerView view,string side,Vector3 hand,Vector3 pole,float weight)
        {
            var up=view.Bone("upperarm01."+side);var low=view.Bone("lowerarm01."+side);var wrist=view.Bone("wrist."+side);
            if(up==null||low==null||wrist==null||weight<=0)return;
            var s=up.position;float a=Vector3.Distance(s,low.position),b=Vector3.Distance(low.position,wrist.position);
            var dir=hand-s;float d=Mathf.Clamp(dir.magnitude,Mathf.Abs(a-b)+.01f,(a+b)*.995f);dir=dir.sqrMagnitude>1e-6f?dir.normalized:Vector3.down;hand=s+dir*d;
            var bend=Vector3.ProjectOnPlane(pole,dir);if(bend.sqrMagnitude<1e-6f)bend=Vector3.ProjectOnPlane(Vector3.down,dir);bend.Normalize();
            float cos=Mathf.Clamp((a*a+d*d-b*b)/(2*a*d),-1,1);var elbow=s+dir*a*cos+bend*a*Mathf.Sqrt(1-cos*cos);
            Aim(up,low.position,elbow,weight);Aim(low,wrist.position,hand,weight);
        }
        static void Aim(Transform bone,Vector3 child,Vector3 target,float weight)
        {
            var from=child-bone.position;var to=target-bone.position;if(from.sqrMagnitude<1e-6f||to.sqrMagnitude<1e-6f)return;
            bone.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,to),weight)*bone.rotation;
        }

        // Caméra : plans bord terrain de chaque scène (position, point visé) ; champ de vision réglé ici.
        (Vector3,Vector3) CeremonyShot()
        {
            float t=ceremonyTime,tau=Scene(t),aspect=Mathf.Max(.3f,MatchCamera.aspect);
            switch(ceremony){
                case Ceremony.Walkout:
                    if(t<WalkoutExitShot){ // au ras de la pelouse, face à la bouche du tunnel, lente bascule vers les joueurs qui avancent
                        MatchCamera.fieldOfView=38;float k=Mathf.SmoothStep(0,1,t/WalkoutExitShot);
                        return (new Vector3(5.8f,1.55f,26.5f),new Vector3(.3f,Mathf.Lerp(1.5f,1.2f,k),Mathf.Lerp(37.5f,30.5f,k)));
                    }else{ // alignement face à la tribune principale : les deux équipes en entier (paysage), lente poussée
                        MatchCamera.fieldOfView=30;float tan=Mathf.Tan(15*Mathf.Deg2Rad),k=Mathf.SmoothStep(0,1,(t-WalkoutExitShot)/WalkoutLineupShot);
                        float width=TunnelWalkout.RowStart+TunnelWalkout.Players*TunnelWalkout.RowSpacing+1.5f;float d=Mathf.Clamp(width/(tan*aspect),14,30)*(1-.08f*k);
                        return (new Vector3(0,2.1f,TunnelWalkout.RowZ+d),new Vector3(0,1.15f,TunnelWalkout.RowZ));
                    }
                case Ceremony.Goal:{ // caméra à l'épaule sur la pelouse, tournée vers le poteau de corner et la tribune
                    MatchCamera.fieldOfView=34;var corner=new Vector3(celebration.Corner.x,0,celebration.Corner.z);float g=celebration.GoalSign;
                    var p=PoseOf(CelebrationScorer(),Mathf.Max(0,tau-.15f)).position;
                    float huddle=Mathf.SmoothStep(0,1,(tau-celebration.RunEnd)/1.2f);var look=Vector3.Lerp(new Vector3(p.x,1.15f,p.z),corner+Vector3.up*1.1f,huddle);
                    var ground=celebration.CameraGround(tau);var position=new Vector3(ground.x,1.6f,ground.z);
                    return (position,look);}
                default:{
                    if(t<FinalWideShot){MatchCamera.fieldOfView=50;return (new Vector3(0,3.2f,35.6f),new Vector3(0,.5f,2));}
                    var mid=finalWhistle.Featured>=0?finalWhistle.HandshakePoint(finalWhistle.Featured):new Point(0,0);var m=new Vector3(mid.x,0,mid.z);
                    if(t<FinalWideShot+FinalShakeShot){ // plan à deux de profil sur la poignée de main
                        MatchCamera.fieldOfView=32;int a=finalWhistle.Featured,b=a>=0?finalWhistle.Partner(a):-1;
                        var axis=a>=0&&b>=0&&players[a]!=null&&players[b]!=null?players[b].transform.position-players[a].transform.position:Vector3.right;axis.y=0;
                        var side=Vector3.Cross(Vector3.up,axis.sqrMagnitude>1e-4f?axis.normalized:Vector3.right);if(side.z<0)side=-side;
                        return (m+side*3.3f+Vector3.up*1.45f,m+Vector3.up*1.15f);
                    }
                    MatchCamera.fieldOfView=38;return (m+new Vector3(1.8f,1.55f,7f),m+Vector3.up*1.2f); // face aux joueurs qui saluent la tribune
                }
            }
        }
        int CelebrationSequence(int salt)=>Mathf.Abs(salt*3+celebratedGoals)%PlayerView.CelebrationVariants; // choix déterministe du geste de joie
        int CelebrationScorer(){for(int i=0;i<22;i++)if(celebration.Pose(i,0).gesture==CeremonyGesture.Celebrate)return i;return 0;}

        // Coup de sifflet final (synthèse : deux coups brefs et un long, trille à ~2,9 kHz).
        void PlayWhistle()
        {
            if(whistleClip==null)whistleClip=WhistleClip();
            if(whistleSource==null){whistleSource=gameObject.AddComponent<AudioSource>();whistleSource.playOnAwake=false;whistleSource.spatialBlend=0;whistleSource.volume=.55f;}
            whistleSource.PlayOneShot(whistleClip);
        }
        static AudioClip WhistleClip()
        {
            const int Rate=22050;const float Pitch=2900,Trill=26,TrillDepth=140,Edge=.015f; // Hz, Hz, Hz, s
            float[][] blasts={new[]{0f,.2f},new[]{.34f,.54f},new[]{.72f,1.75f}};var data=new float[Mathf.CeilToInt(1.85f*Rate)];double phase=0;
            for(int i=0;i<data.Length;i++){
                float t=i/(float)Rate,env=0;foreach(var b in blasts)if(t>=b[0]&&t<=b[1])env=Mathf.Min(Mathf.Clamp01((t-b[0])/Edge),Mathf.Clamp01((b[1]-t)/Edge));
                phase+=2*Math.PI*(Pitch+TrillDepth*Mathf.Sin(2*Mathf.PI*Trill*t))/Rate;data[i]=env*(.32f*(float)Math.Sin(phase)+.06f*(float)Math.Sin(2*phase));
            }
            var clip=AudioClip.Create("Coup de sifflet final",data.Length,1,Rate,false);clip.SetData(data,0);return clip;
        }
    }
}
