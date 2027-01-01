using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class PlayerView
    {
        public Vector3 ChestContactPosition=>bones["spine01"].TransformPoint(new Vector3(0,.095f,.13f))+transform.forward*.11f;
        public Vector3 ThighContactPosition(bool left)=>Limb(left?"L":"R").lowerLeg.position+transform.up*.08f+transform.forward*.11f;

        // Procedural cushioning layered onto the existing human rig. The
        // contact and recovery follow saved simulation time, never wall time.
        void ReceptionRotation(string name,float x,float y,float z,float weight)
        {
            if(bones.TryGetValue(name,out var bone))bone.localRotation=Quaternion.Slerp(bone.localRotation,Quaternion.Euler(x,y,z),weight);
        }
        static Vector3[] receptionBootVertices;
        void MecanimFootReceptionContact(Actor actor,float remaining,float dt,bool reset,Vector3 renderedBall,FootReceptionAnticipationSample incoming=default)
        {
            if(actor.slot==0||actor.action!="control"||actor.actionKind!="control-foot"){FootReceptionReadiness(actor,dt,reset,incoming);return;}
            const float Duration=.30f,Lead=.10f,Arrival=.02f,ReleaseStart=.19f,MaximumCorrection=.85f; // seconds and metres; match the existing foot-cushioning envelope.
            // Le geste est connu un pas avant l'arrivée affichée du ballon (interpolation) : le pied part pendant ce pas et attend le ballon au point de contact,
            // au lieu de le rejoindre d'un coup après son arrivée (jusqu'à 0,65 m en une image).
            float progress=Duration-remaining;if(progress<=0)renderedBall=new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
            var local=transform.InverseTransformPoint(renderedBall);
            // Ballon encore hors de portee au debut du geste (controle en course : le joueur le rejoint pendant le geste) : la jambe s'allonge peu a peu
            // entre MaximumCorrection+SoftRange et MaximumCorrection. Avant, rien jusqu'a 0,85 m puis le pied sautait au ballon en une image
            // (0,87 m, soit 26 m/s, film an4-base-controle image 33).
            const float SoftRange=.40f; // m
            float range=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(MaximumCorrection,MaximumCorrection+SoftRange,new Vector2(local.x,local.z).magnitude));
            if(local.y>=.65f||range<=0){footReceptionReach=0;return;}
            // Pied choisi à la première image où le ballon est à portée (et non à la première image du geste, où il ne l'est pas toujours).
            if(reset||footReceptionSequence!=actor.actionSequence){
                footReceptionSequence=actor.actionSequence;receptionPlantHeld=false;
                // Le pied déjà parti pendant le vol du ballon (FootReceptionReadiness) continue : même pied, même poids, pas de retour à zéro.
                bool prepared=!reset&&FootReadinessEnabled&&footReadinessLive;
                footReadinessCarry=prepared?footReceptionReach:0;
                if(!prepared){
                    footReceptionReach=0;
                    float lateral=transform.InverseTransformPoint(renderedBall).x;
                    receivingLeft=Mathf.Abs(lateral)<.06f?leftFooted:lateral>0;
                }
            }
            footReadinessLive=false;
            float elapsed=Mathf.Clamp(Duration-remaining,0,Duration);
            float approach=Mathf.Clamp01((progress+Lead)/(Lead+Arrival)),release=Mathf.Clamp01((elapsed-ReleaseStart)/(Duration-ReleaseStart));
            float weight=Mathf.SmoothStep(0,1,approach)*(1-Mathf.SmoothStep(0,1,(elapsed-ReleaseStart)/(Duration-ReleaseStart)));
            // Part du trajet déjà faite pendant le vol du ballon : elle reste acquise jusqu'au relâchement.
            if(footReadinessCarry>0)weight=Mathf.Max(weight,footReadinessCarry*(1-Mathf.SmoothStep(0,1,(elapsed-ReleaseStart)/(Duration-ReleaseStart))));
            // La montee du poids est bornee (duree de l'approche) : un geste rejoint en cours de route ne deplace pas le pied d'un coup.
            weight*=range;if(!reset)weight=Mathf.Min(weight,footReceptionReach+Mathf.Max(0,dt)/(Lead+Arrival));footReceptionReach=weight;
            if(weight<=0)return;
            var foot=Limb(receivingLeft?"L":"R").foot;
            foot.rotation=Quaternion.Slerp(foot.rotation,Quaternion.LookRotation(transform.forward,Vector3.up),weight);
            var rotation=foot.rotation;
            var correction=Vector3.ClampMagnitude(renderedBall-BootContactPosition(receivingLeft),MaximumCorrection);
            // Le pied se lève pour rejoindre le ballon au lieu de traîner sur la pelouse ; nul tant qu'il le touche.
            // La levee suit le poids reellement applique (et non l'horloge du geste) : le pied fait un pas vers le ballon meme quand il part en retard.
            float lift=((release<=0?Mathf.Sin(Mathf.Clamp01(weight)*Mathf.PI):0)+Mathf.Sin(release*Mathf.PI))*Mathf.Min(.12f,correction.magnitude*.3f);
            SolveLeg(receivingLeft?"L":"R",foot.position+correction*weight+Vector3.up*lift);
            foot.rotation=rotation;
            // En course, l'autre jambe garde sa foulée et son verrou au sol.
            if(mecanimActionKey==ReceiveClip)HoldReceptionSupport(receivingLeft?1:0,Mathf.SmoothStep(0,1,approach),weight);
            KeepBootsAbovePitch(transform.forward,true);
        }
        // Avant le contact : le moteur ne commence « control » qu'à l'arrivée du ballon, le geste partait donc après. Pendant le vol d'une passe basse
        // vers ce joueur, le pied côté ballon va peu à peu vers le point d'arrivée (jusqu'à ReadinessWeight), puis le geste de contrôle prend la suite.
        const float ReadinessWeight=.6f;   // part du trajet du pied faite avant le contact
        const float ReadinessRise=.30f;    // s pour atteindre cette part (montée bornée)
        const float ReadinessRelease=.18f; // s pour reposer le pied si le ballon n'arrive pas (interception, passe déviée)
        public static bool FootReadinessEnabled=true; // audit témoin : mêmes images sans la préparation (le pied ne part qu'au contact)
        public bool FootReadinessCandidate=>footReadinessLive; // une passe basse arrive sur ce joueur (audit, avec ou sans la préparation)
        bool footReadinessLive;float footReadinessCarry;Vector3 footReadinessPoint,footReadinessOrigin;string footReadinessSource;Point footReadinessStart;
        void FootReceptionReadiness(Actor actor,float dt,bool reset,FootReceptionAnticipationSample incoming)
        {
            bool moving=actor.action=="run"||actor.action=="idle";
            if(reset||actor.slot==0||!moving){footReceptionReach=0;footReadinessLive=false;return;}
            float step=Mathf.Max(0,dt);
            if(incoming.active){
                // Point d'arrivée du ballon par rapport au joueur : le pied se place où le ballon sera quand le joueur y sera, pas où il est sur le terrain.
                var point=transform.position+new Vector3(incoming.offset.x,incoming.height,incoming.offset.z);
                if(!footReadinessLive||footReadinessSource!=incoming.source||footReadinessStart.x!=incoming.flightStart.x||footReadinessStart.z!=incoming.flightStart.z){
                    // Nouveau ballon : pied choisi une fois, du côté où il arrive.
                    footReadinessSource=incoming.source;footReadinessStart=incoming.flightStart;if(!footReadinessLive)footReceptionReach=0;
                    float lateral=transform.InverseTransformPoint(point).x;receivingLeft=Mathf.Abs(lateral)<.06f?leftFooted:lateral>0;
                }
                footReadinessLive=true;footReadinessPoint=point;footReadinessOrigin=transform.position;
                float wanted=FootReadinessEnabled?ReadinessWeight*Mathf.SmoothStep(0,1,1-incoming.eta/FootReceptionAnticipationSample.Horizon):0;
                footReceptionReach=Mathf.Min(wanted,footReceptionReach+step*ReadinessWeight/ReadinessRise);
            }else{
                if(!footReadinessLive){footReceptionReach=0;return;}
                footReceptionReach=Mathf.Max(0,footReceptionReach-step*ReadinessWeight/ReadinessRelease);
                if(footReceptionReach<=0){footReadinessLive=false;return;}
            }
            float weight=footReceptionReach;if(weight<=0)return;
            footReadinessPoint=transform.position+(footReadinessPoint-footReadinessOrigin); // le point suit le joueur (aussi pendant le relâchement)
            footReadinessOrigin=transform.position;
            var foot=Limb(receivingLeft?"L":"R").foot;
            foot.rotation=Quaternion.Slerp(foot.rotation,Quaternion.LookRotation(transform.forward,Vector3.up),weight);
            var rotation=foot.rotation;
            var correction=Vector3.ClampMagnitude(footReadinessPoint-BootContactPosition(receivingLeft),FootReceptionAnticipationSample.Reach);
            float lift=Mathf.Sin(Mathf.Clamp01(weight)*Mathf.PI)*Mathf.Min(.12f,correction.magnitude*.3f); // le pied se lève pour avancer, comme dans le geste
            SolveLeg(receivingLeft?"L":"R",foot.position+correction*weight+Vector3.up*lift);
            foot.rotation=rotation;
            KeepBootsAbovePitch(transform.forward,true);
        }
        float footReceptionReach; // poids du pied vers le ballon applique a l'image precedente
        int footReceptionSequence=-1;Vector3 receptionPlant;bool receptionPlantHeld,receptionPlantGrounded;
        const float ReceptionPlantReach=.45f; // m : écart maximal entre l'appui tenu et la capture
        // Pied d'appui d'un contrôle arrêté : il reste où il est affiché s'il touche déjà le sol, sinon il se pose à sa verticale. Le verrou des pieds
        // reprend ce point à la fin du geste ; sans cela il se calait sur la pose capturée et l'appui sautait de 0,5 m en une image.
        void HoldReceptionSupport(int index,float landing,float flat)
        {
            string side=Sides[index];var foot=Limb(side).foot;float scale=transform.localScale.y;
            if(!receptionPlantHeld){
                receptionPlantHeld=true;receptionPlantGrounded=previousFeet[index].y<FootContactHeight*scale&&initialized;
                receptionPlant=receptionPlantGrounded?previousFeet[index]:foot.position;
            }
            var drift=Vector3.ProjectOnPlane(foot.position-receptionPlant,Vector3.up);
            if(receptionPlantGrounded&&drift.magnitude>ReceptionPlantReach*scale)receptionPlant+=drift-drift.normalized*(ReceptionPlantReach*scale);
            float hold=receptionPlantGrounded?1:landing;
            var rotation=Quaternion.Slerp(foot.rotation,Quaternion.LookRotation(transform.forward,Vector3.up),flat);
            var center=rotation*new Vector3(0,.02f,.075f);
            float extent=Mathf.Abs((rotation*Vector3.right).y)*.057f+Mathf.Abs((rotation*Vector3.up).y)*.085f+Mathf.Abs((rotation*Vector3.forward).y)*.145f;
            var plant=receptionPlant;plant.y=.01f-(center.y-extent)*scale;
            SolveLeg(side,Vector3.Lerp(foot.position,plant,hold));foot.rotation=rotation;
            if(hold>.999f){receptionPlantGrounded=true;footStep[index]=0;footLocked[index]=true;footLockWeight[index]=1;footLockPoint[index]=receptionPlant;}
        }
        void MecanimBodyReceptionContact(Actor actor,float remaining,bool reset)
        {
            if(!MatchSimulation.IsBodyControl(actor))return;
            if(reset||poseAction!="control"||poseSequence!=actor.actionSequence){
                var contact=new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
                float lateral=transform.InverseTransformPoint(contact).x;
                receivingLeft=Mathf.Abs(lateral)<.06f?leftFooted:lateral>0;
            }
            // The captured clip supplies the motion; the saved physical contact supplies
            // the small cushioning overlay, just as in the procedural fallback.
            BodyReceptionPose(actor,remaining);
            float duration=MatchSimulation.BodyControlDuration(actor.actionKind),elapsed=Mathf.Clamp(duration-remaining,0,duration);
            float contactTime=MatchSimulation.BodyControlContactTime;
            float weight=Mathf.SmoothStep(0,1,elapsed/contactTime)*(1-Mathf.SmoothStep(0,1,(elapsed-contactTime)/(duration-contactTime)));
            // Cushion into the support leg when the chest adaptation has exhausted
            // its reach. Measure the actual boot rather than its ankle pivot.
            if(receptionBootVertices==null)receptionBootVertices=FootballBootMesh.Shared.vertices;
            float lowest=float.PositiveInfinity;
            for(int i=0;i<2;i++){
                if(actor.actionKind==MatchSimulation.ThighControl&&((i==0)==receivingLeft))continue;
                var foot=Limb(Sides[i]).foot;
                foreach(var vertex in receptionBootVertices)lowest=Mathf.Min(lowest,foot.TransformPoint(vertex).y);
            }
            const float SoleClearance=.01f,MaximumSettle=.10f; // metres, bounded pelvis correction during cushioning
            body.position-=Vector3.up*Mathf.Clamp(lowest-SoleClearance,0,MaximumSettle)*weight;
            KeepBootsAbovePitch(transform.forward,true);
            BlendCapturedReceptionEntry(actor,elapsed);
        }
        void BodyReceptionPose(Actor actor,float remaining)
        {
            if(!MatchSimulation.IsBodyControl(actor))return;
            float duration=MatchSimulation.BodyControlDuration(actor.actionKind),elapsed=Mathf.Clamp(duration-remaining,0,duration);
            if(elapsed<=0)return; // Preserve the exact outgoing joints before physical cushioning begins.
            float contact=MatchSimulation.BodyControlContactTime;
            float approach=Mathf.SmoothStep(0,1,elapsed/contact),release=Mathf.SmoothStep(0,1,(elapsed-contact)/(duration-contact));
            float weight=approach*(1-release),absorb=Mathf.Sin(release*Mathf.PI);
            var point=new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
            ApplyReceptionOverlay(actor.actionKind,point,receivingLeft,weight,absorb,release);
        }
        void ApplyReceptionOverlay(string kind,Vector3 point,bool receiveLeft,float weight,float absorb,float release)
        {
            // At the first contact frame the outgoing run/turn has already
            // been blended above. A zero-weight overlay must not overwrite
            // bent elbows with identity and create a one-frame arm snap.
            float upperBodyWeight=Mathf.Clamp01(weight+absorb);
            ReceptionRotation("spine02",-10*weight+9*absorb,0,0,upperBodyWeight);ReceptionRotation("head",14*release,0,0,upperBodyWeight);
            ReceptionRotation("upperarm01.L",-18*weight,0,-36*weight,upperBodyWeight);ReceptionRotation("upperarm01.R",-18*weight,0,36*weight,upperBodyWeight);
            ReceptionRotation("lowerarm01.L",22*weight,0,0,upperBodyWeight);ReceptionRotation("lowerarm01.R",22*weight,0,0,upperBodyWeight);
            if(kind==MatchSimulation.ChestControl){
                var offset=point-ChestContactPosition;
                var horizontal=Vector3.ClampMagnitude(new Vector3(offset.x,0,offset.z),.32f);
                body.position+=(horizontal+Vector3.up*Mathf.Clamp(offset.y,-.28f,.18f))*weight;
                body.position-=transform.forward*(.055f*absorb);
                for(int i=0;i<2;i++){
                    var side=Sides[i];var foot=Limb(side).foot;
                    var rest=transform.TransformPoint(new Vector3(i==0?.20f:-.20f,.08f,0));
                    SolveLeg(side,Vector3.Lerp(foot.position,rest,weight));
                    foot.rotation=Quaternion.Slerp(foot.rotation,transform.rotation,weight);
                }
            }else{
                string side=receiveLeft?"L":"R";var leg=Limb(side);
                var originalFoot=leg.foot.position;
                var desiredKnee=point-transform.up*.08f-transform.forward*.11f;
                // Cushion by flexing the support knee and taking the pelvis
                // back. Raising it to fit the lifted knee makes the opposite
                // leg too short to reach the pitch, visibly lifting its sole.
                body.position-=transform.up*(.055f*weight);
                var hip=leg.upperLeg.position;float upper=Vector3.Distance(hip,leg.lowerLeg.position);
                var toward=desiredKnee-hip;float vertical=Vector3.Dot(toward,transform.up);
                var horizontal=Vector3.ProjectOnPlane(toward,transform.up);
                float reach=Mathf.Sqrt(Mathf.Max(.0001f,upper*upper-vertical*vertical));
                if(horizontal.sqrMagnitude>.0001f)body.position+=horizontal.normalized*Mathf.Clamp(horizontal.magnitude-reach,-.30f,.10f)*weight;
                hip=leg.upperLeg.position;
                var knee=hip+(desiredKnee-hip).normalized*upper;
                leg.upperLeg.rotation=Quaternion.Slerp(leg.upperLeg.rotation,Quaternion.FromToRotation(leg.lowerLeg.position-hip,knee-hip)*leg.upperLeg.rotation,weight);
                var foot=Vector3.Lerp(originalFoot,leg.lowerLeg.position-transform.up*(Vector3.Distance(leg.lowerLeg.position,leg.foot.position)*.90f)+transform.forward*.10f,weight);
                leg.lowerLeg.rotation=Quaternion.FromToRotation(leg.foot.position-leg.lowerLeg.position,foot-leg.lowerLeg.position)*leg.lowerLeg.rotation;
                leg.foot.rotation=Quaternion.Slerp(leg.foot.rotation,transform.rotation*Quaternion.Euler(-12*weight,0,0),weight);
                var support=receiveLeft?"R":"L";
                var supportFoot=Limb(support).foot;var supportRest=transform.TransformPoint(new Vector3(receiveLeft?-.20f:.20f,.08f,0));
                SolveLeg(support,Vector3.Lerp(supportFoot.position,supportRest,weight));
                supportFoot.rotation=Quaternion.Slerp(supportFoot.rotation,transform.rotation,weight);
            }
        }
    }
}
