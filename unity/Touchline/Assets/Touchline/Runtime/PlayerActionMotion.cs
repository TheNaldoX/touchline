using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    // Presentation context is reconstructed from the saved simulation. It never
    // advances its own clock, so pause, replay speed and save/resume agree.
    public struct PlayerMotionContext
    {
        public bool carrying,defending; public int reaction,requestSide; public float reactionTime,requestWeight;
        public bool hasSimulationClock;public float simulationClock;
        public float contactWeight;public Point contactDirection;
        public KeeperClaimAnticipationSample keeperClaim;
        public BodyReceptionAnticipationSample bodyReception;
        public bool restartLook;public Point restartPoint; // regard pendant un arrêt de jeu (MatchSimulation.RestartLookPoint)
        public KeeperReadinessSample keeperReadiness;
        public bool Same(PlayerMotionContext other)=>restartLook==other.restartLook&&restartPoint.x==other.restartPoint.x&&restartPoint.z==other.restartPoint.z&&hasSimulationClock==other.hasSimulationClock&&simulationClock==other.simulationClock&&carrying==other.carrying&&defending==other.defending&&reaction==other.reaction&&reactionTime==other.reactionTime&&requestSide==other.requestSide&&requestWeight==other.requestWeight&&contactWeight==other.contactWeight&&contactDirection.x==other.contactDirection.x&&contactDirection.z==other.contactDirection.z&&keeperClaim.Same(other.keeperClaim)&&bodyReception.Same(other.bodyReception)&&keeperReadiness.Same(other.keeperReadiness);
        public static PlayerMotionContext From(MatchState match,Actor actor,float alpha,float stature=1.8f)
        {
            var result=new PlayerMotionContext{hasSimulationClock=true,simulationClock=match.clock,carrying=match.ball.owner==actor.id&&!match.ball.held,defending=match.restart<=0&&MatchSimulation.PossessionSide(match)!=actor.side};
            result.keeperClaim=KeeperClaimAnticipation.Evaluate(match,actor,alpha);
            result.keeperReadiness=KeeperReadiness.Evaluate(match,actor,alpha,result.keeperClaim.active);
            result.bodyReception=BodyReceptionAnticipationSample.From(match,actor,alpha,stature);
            if(match.restart<=0&&!actor.sentOff&&(actor.action=="run"||actor.action=="idle")&&match.actors!=null)foreach(var other in match.actors){
                if(other==actor||other.sentOff||other.side==actor.side||other.action=="dive")continue;
                var delta=actor.position-other.position;float distance=delta.Length;if(distance<.01f||distance>1.05f)continue;
                var normal=delta/distance;float closing=Point.Dot(other.velocity-actor.velocity,normal);float weight=Mathf.Clamp01((1.05f-distance)/.5f)*Mathf.Clamp01((closing+1)/3);
                if(weight>result.contactWeight){result.contactWeight=weight;result.contactDirection=normal;}
            }
            if((actor.action=="run"||actor.action=="idle")&&match.restart<=0&&!string.IsNullOrEmpty(match.ball.owner)&&match.ball.owner!=actor.id&&match.ball.side==actor.side&&(actor.intent=="near-post"||actor.intent=="far-post"||actor.intent=="box-arrival")&&Point.Distance(actor.position,match.ball.position)<28){
                bool clear=true;if(match.actors!=null)foreach(var opponent in match.actors)if(opponent.side!=actor.side&&!opponent.sentOff&&Point.Distance(opponent.position,actor.position)<1.5f){clear=false;break;}
                if(clear){float phase=Mathf.Repeat(match.clock-(1-alpha)*MatchSimulation.Step+actor.slot*.37f,4);
                    result.requestWeight=Mathf.SmoothStep(0,1,phase/.18f)*(1-Mathf.SmoothStep(0,1,(phase-.65f)/.38f));
                    var delta=match.ball.position-actor.position;result.requestSide=delta.x*Mathf.Cos(actor.angle)-delta.z*Mathf.Sin(actor.angle)>=0?1:-1;
                }
            }
            if(match.phase!="goal"||match.restart<=0)return result;
            for(int i=match.events.Count-1;i>=0;i--){var e=match.events[i];if(e.kind!="goal")continue;
                float elapsed=Mathf.Max(0,match.clock-e.time-(1-alpha)*MatchSimulation.Step);
                if(elapsed>=3)return result;
                result.reaction=e.side!=actor.side?-1:e.player==actor.id?2:1;
                // Full-duration goals include 45 seconds of preparation.
                // React when the goal happens, not during the last three
                // seconds of that restart countdown.
                result.reactionTime=elapsed;break;
            }
            return result;
        }
    }
    public sealed partial class PlayerView
    {
        bool contactLeft;float breathPhase,accelerationLean,turnLean;
        readonly LocomotionTurnLean turnLeanPresentation=new LocomotionTurnLean();
        readonly LocomotionAcceleration accelerationPresentation=new LocomotionAcceleration();
        readonly KeeperReadinessPresentation keeperReadinessPresentation=new KeeperReadinessPresentation();
        readonly Vector3[] handAxes=new Vector3[2];
        static bool ShortPass(Actor actor)=>actor.actionKind=="pass"||actor.actionKind=="through"||actor.actionKind=="cutback";
        public Vector3 InsideFootContactPosition(bool left)
        {
            float sign=left?1:-1;var foot=Limb((left?"L":"R")).foot;
            return foot.TransformPoint(new Vector3(-sign*.08f,0,.12f))+foot.TransformDirection(new Vector3(-sign,0,0))*.11f;
        }
        void PlantBothFeet(float width=.17f)
        {
            for(int i=0;i<2;i++){SolveLeg(Sides[i],transform.TransformPoint(new Vector3(i==0?width:-width,.08f,0)));Limb(Sides[i]).foot.rotation=transform.rotation;}
        }
        readonly float[] signalWeights=new float[2];
        readonly Vector3[] signalTargets=new Vector3[2];
        readonly bool[] signalClap=new bool[2];
        Vector3 uprightContactPush;
        bool mecanimHasReadinessContext;
        const float KeeperLoadDrop=.06f,KeeperLoadShift=.07f,KeeperLoadStance=.05f,KeeperLoadHands=.08f; // m : abaissement, transfert de poids, écart de chaque pied, ouverture de chaque main
        const float KeeperLoadLean=6,KeeperLoadSideMetres=1.5f,KeeperLoadRoll=7,KeeperLoadReach=.10f; // ° de roulis vers la frappe ; m de la main côté frappe vers l'extérieur
        void MecanimLocomotionContext(Actor actor,float dt,bool reset,PlayerMotionContext context)
        {
            float speed=actor.velocity.Length;
            accelerationLean=accelerationPresentation.Sample(speed,dt,context.hasSimulationClock,context.simulationClock,reset);
            float readiness=keeperReadinessPresentation.Sample(context.keeperReadiness,dt,context.hasSimulationClock,context.simulationClock,reset);
            if(reset)mecanimHasReadinessContext=false;
            mecanimHasReadinessContext|=context.keeperReadiness.active;
            if(actor.action=="kick"&&actor.slot!=0&&context.reaction==0){
                // Le buste accompagne la livraison selon sa distance (passe courte : vers l'avant ; longue balle : cabré).
                float kickElapsed=Mathf.Clamp(.64f-actor.actionTime,0,.64f);
                bones["spine02"].localRotation*=Quaternion.Euler(KickDistanceLean.Degrees(Point.Distance(actor.position,actor.actionTarget),kickElapsed),0,0);
            }
            if(actor.slot==0&&(actor.action=="keeper-throw"||actor.action=="keeper-roll")&&context.reaction==0){
                // Relance : armé en arrière avant le lâcher, suivi vers l'avant ensuite, amplitude selon la distance visée.
                float progress=1-actor.actionTime/MatchSimulation.KeeperDistributionDuration;
                bones["spine02"].localRotation*=Quaternion.Euler(KeeperDistributionLean.Degrees(Point.Distance(actor.position,actor.actionTarget),progress,MatchSimulation.KeeperDistributionContact/MatchSimulation.KeeperDistributionDuration),0,0);
            }
            if(actor.slot!=0&&context.reaction==0){
                // Contrôle du pied : le buste se penche sur le ballon ; duel debout : l'épaule part vers l'adversaire.
                if(actor.action=="control"&&actor.actionKind=="control-foot")
                    bones["spine02"].localRotation*=Quaternion.Euler(ContactLean.FootControl(1-actor.actionTime/.30f),0,0);
                else if(actor.action=="tackle"&&actor.actionKind==MatchSimulation.StandingDuel)
                    bones["spine02"].localRotation*=Quaternion.Euler(ContactLean.StandingDuel(1-actor.actionTime/(MatchSimulation.TacklePreparation+.3f)),0,0);
            }
            if(actor.slot==0&&actor.action=="dive"&&context.reaction==0){
                // Plongeon : le tronc s'incurve vers le ballon (portée), puis se plie légèrement à la réception (amorti).
                float diveSide=Mathf.Sign(transform.InverseTransformPoint(new Vector3(actor.actionTarget.x,0,actor.actionTarget.z)).x);
                var dive=KeeperDiveStretch.Degrees((MatchSimulation.KeeperDiveDuration-actor.actionTime)/MatchSimulation.KeeperDiveGroundTime);
                bones["spine02"].localRotation*=Quaternion.Euler(dive.y,0,-diveSide*dive.x);
            }
            if(!reset&&dt>.0001f&&(actor.action=="run"&&speed>=LocomotionSwingClearance.MinSpeed||actor.action=="idle"&&speed<LocomotionSwingClearance.MinSpeed)) // à l'arrêt (action idle), le pied qui balaie le sol dans les clips d'attente est dégagé aussi ; le filtre reste la vitesse du pied (MinSpeed)
            {
                // Dégagement du pied qui balance : vitesse du pied dans le monde mesurée depuis l'image précédente (pose finale).
                for(int i=0;i<2;i++){
                    var limb=Limb(Sides[i]);var foot=limb.foot.position;var step=foot-previousFeet[i];step.y=0;
                    float lift=LocomotionSwingClearance.Lift(step.magnitude/dt,foot.y/Mathf.Max(.01f,transform.localScale.y));
                    if(lift<=.001f)continue;var rotation=limb.foot.rotation;
                    SolveCapturedSupport(Sides[i],foot+Vector3.up*(lift*transform.localScale.y),limb.lowerLeg.position-limb.upperLeg.position);limb.foot.rotation=rotation;
                }
            }
            if(actor.action!="idle"&&actor.action!="run"||context.reaction!=0||context.keeperClaim.active){KeeperReadyArmsRelease(actor,dt,reset);return;}
            // Preserve the captured lower body: acceleration tips the torso,
            // not the physical root or the planted feet.
            turnLean=turnLeanPresentation.Sample(actor.angle,speed,dt,context.hasSimulationClock,context.simulationClock,reset);
            float varietyWeight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.5f,3.5f,speed)); // la silhouette individuelle n'apparaît qu'en course établie : aucun saut au démarrage ni après une chute
            // Gîte vers l'intérieur du virage (roulis du buste, bassin et appuis inchangés).
            bones["spine02"].localRotation*=Quaternion.Euler(accelerationLean*.65f+PlayerVariety.PostureDegrees(motionIdentity)*varietyWeight,0,-turnLean+PlayerVariety.SideDegrees(motionIdentity)*varietyWeight);
            if(actor.slot!=0||!mecanimHasReadinessContext||speed>=2.5f){KeeperReadyArmsRelease(actor,dt,reset);return;}
            readiness*=1-Mathf.InverseLerp(1,2.5f,speed);
            var left=Limb("L");var right=Limb("R");
            var lf=left.foot.position;var rf=right.foot.position;var lr=left.foot.rotation;var rr=right.foot.rotation;
            // Appui de pré-plongeon (split step) : plus bas, pieds écartés, poids transféré vers le côté de la frappe, bras plus ouverts.
            float load=Mathf.Clamp01(context.keeperReadiness.load)*(1-Mathf.InverseLerp(1,2.5f,speed));
            float side=0;
            if(load>0)side=Mathf.Clamp(transform.InverseTransformPoint(new Vector3(context.keeperReadiness.aim.x,0,context.keeperReadiness.aim.z)).x/KeeperLoadSideMetres,-1,1);
            // Pas chassés : le buste penche et les pieds s'écartent dans le sens du déplacement latéral.
            float lateralSpeed=transform.InverseTransformDirection(new Vector3(actor.velocity.x,0,actor.velocity.z)).x;
            bones["spine02"].localRotation*=Quaternion.Euler(0,0,-KeeperShuffle.RollDegrees(lateralSpeed)*readiness);
            lf+=transform.right*(KeeperShuffle.Widen(lateralSpeed)*readiness);rf-=transform.right*(KeeperShuffle.Widen(lateralSpeed)*readiness);
            body.localPosition+=Vector3.down*(.085f*readiness+KeeperLoadDrop*load)+Vector3.right*(side*KeeperLoadShift*load); // metres: same contextual crouch as the procedural presentation.
            bones["spine02"].localRotation*=Quaternion.Euler(10*readiness+KeeperLoadLean*load,0,-side*KeeperLoadRoll*load); // le buste penche du côté de la frappe
            lf+=transform.right*(KeeperLoadStance*load);rf-=transform.right*(KeeperLoadStance*load);
            SolveCapturedSupport("L",lf,left.lowerLeg.position-left.upperLeg.position);left.foot.rotation=lr;
            SolveCapturedSupport("R",rf,right.lowerLeg.position-right.upperLeg.position);right.foot.rotation=rr;
            float handsOut=KeeperLoadHands*load;
            keeperArmsLeft=new Vector3(.37f+handsOut+Mathf.Max(0,side)*KeeperLoadReach*load,.95f+Mathf.Max(0,side)*.08f*load,.27f);keeperArmsRight=new Vector3(-.37f-handsOut-Mathf.Max(0,-side)*KeeperLoadReach*load,.95f+Mathf.Max(0,-side)*.08f*load,.27f);
            // Retour a la garde (fin d'un degagement) : le poids des bras monte au plus en KeeperArmsRelease, comme il descend.
            {float armsTarget=Mathf.Max(readiness,load);keeperArmsHeld=FluidLayers&&!reset?Mathf.MoveTowards(keeperArmsHeld,armsTarget,Mathf.Max(0,dt)/KeeperArmsRelease):armsTarget;}
            SolveArmWeighted("L",transform.TransformPoint(keeperArmsLeft),keeperArmsHeld);
            SolveArmWeighted("R",transform.TransformPoint(keeperArmsRight),keeperArmsHeld);
        }
        // Bras d'attente du gardien : quand un geste commence (degagement, relance) ou que la garde cesse, ils quittaient leur place en une image
        // (2500 degres/s au depart d'un six metres). Ils sont rendus a la pose du geste en KeeperArmsRelease ; les gestes de mains qui suivent dans la chaine gardent la priorite.
        const float KeeperArmsRelease=.20f; // s
        float keeperArmsHeld;Vector3 keeperArmsLeft,keeperArmsRight;
        void KeeperReadyArmsRelease(Actor actor,float dt,bool reset)
        {
            if(reset||!FluidLayers||actor.slot!=0||keeperArmsHeld<=0){keeperArmsHeld=0;return;}
            keeperArmsHeld=Mathf.Max(0,keeperArmsHeld-Mathf.Max(0,dt)/KeeperArmsRelease);if(keeperArmsHeld<=0)return;
            SolveArmWeighted("L",transform.TransformPoint(keeperArmsLeft),keeperArmsHeld);SolveArmWeighted("R",transform.TransformPoint(keeperArmsRight),keeperArmsHeld);
        }
        void MecanimUprightContact(Actor actor,float dt,bool reset,PlayerMotionContext context)
        {
            bool upright=actor.action=="idle"||actor.action=="run";
            if(reset||!upright)uprightContactPush=Vector3.zero;
            if(!upright)return;
            const float ContactBlendRate=8; // normalized pressure/second: ease into and out of a shoulder contact
            var target=new Vector3(context.contactDirection.x,0,context.contactDirection.z)*Mathf.Clamp01(context.contactWeight);
            uprightContactPush=Vector3.MoveTowards(uprightContactPush,target,Mathf.Max(0,dt)*ContactBlendRate);
            float weight=Mathf.Clamp01(uprightContactPush.magnitude);if(weight<=0)return;
            var push=transform.InverseTransformDirection(uprightContactPush);
            // Same balance response as ContextBody, layered over the captured
            // torso only: lower-body supports and the physical root stay intact.
            bones["spine02"].localRotation*=Quaternion.Euler(push.z*7,0,-push.x*8);
            for(int i=0;i<2;i++){
                Limb(Sides[i]).upperArm.localRotation*=Quaternion.Euler(-8*weight,0,(i==0?-1:1)*12*weight);
                Limb(Sides[i]).lowerArm.localRotation*=Quaternion.Euler(12*weight,0,0);
            }
        }
        void MecanimSignals(Actor actor,float dt,bool reset,PlayerMotionContext context)
        {
            bool free=actor.action=="idle"||actor.action=="run";
            for(int i=0;i<2;i++){
                if(reset||!free)signalWeights[i]=0;
                if(!free)continue;
                float desired=0;int sign=i==0?1:-1;
                if(context.reaction==1){
                    signalClap[i]=true;
                    float t=context.reactionTime;
                    desired=Mathf.SmoothStep(0,1,t/.22f)*(1-Mathf.SmoothStep(0,1,(t-2.45f)/.55f));
                    float gap=Mathf.Lerp(.22f,.035f,(.5f+.5f*Mathf.Cos(t*15))*desired);
                    signalTargets[i]=new Vector3(sign*gap,1.3f,.38f);
                }else if(context.reaction==0&&context.requestSide==sign&&context.requestWeight>0){
                    signalClap[i]=false;
                    desired=context.requestWeight;signalTargets[i]=new Vector3(sign*.32f,1.67f,.14f);
                }
                const float SignalBlendRate=5; // weight/second: enter and release the upper-body gesture progressively.
                signalWeights[i]=Mathf.MoveTowards(signalWeights[i],desired,SignalBlendRate*Mathf.Max(0,dt));
                float weight=signalWeights[i];if(weight<=0)continue;
                var wrist=Limb(Sides[i]).wrist;
                SolveArmInPlane(Sides[i],Vector3.Lerp(wrist.position,transform.TransformPoint(signalTargets[i]),weight),weight,-transform.up);
                var upright=Quaternion.FromToRotation(wrist.TransformDirection(handAxes[i]),transform.up+transform.forward*.2f)*wrist.rotation;
                if(signalClap[i])upright=Quaternion.LookRotation(transform.up,-sign*transform.right)*Quaternion.Inverse(Quaternion.LookRotation(handAxes[i],handPalmAxes[i]));
                wrist.rotation=Quaternion.Slerp(wrist.rotation,upright,weight);
            }
        }
        void ContextBody(Actor actor,float dt,bool reset,Vector3 ball,PlayerMotionContext context)
        {
            float speed=actor.velocity.Length;
            float keeperReadiness=keeperReadinessPresentation.Sample(context.keeperReadiness,dt,context.hasSimulationClock,context.simulationClock,reset);
            // Actor velocity changes on fixed simulation ticks. Dividing that
            // change by one rendered frame created saturated pulses at 10 Hz,
            // whose average strength depended on the display refresh rate.
            accelerationLean=accelerationPresentation.Sample(speed,dt,context.hasSimulationClock,context.simulationClock,reset);
            bool locomotion=actor.action=="idle"||actor.action=="run"||MatchSimulation.PreparingFootDelivery(actor);
            if(!locomotion)return;
            // Distance drives moving cadence; this small idle clock advances
            // only when Render is evaluated, and is frozen by the pause cache.
            if(!reset)breathPhase+=Mathf.Min(dt,.1f)*(1.6f+(100-actor.fitness)*.018f);
            float fatigue=Mathf.Clamp01((85-actor.fitness)/60);
            body.localRotation*=Quaternion.Euler(accelerationLean*.65f,0,0);
            if(speed<.8f){body.localPosition+=Vector3.up*(Mathf.Sin(breathPhase)*.006f);Rotate("spine02",fatigue*9,0,0);}
            if(context.carrying){Rotate("spine02",7,0,0);Rotate("head",10,0,0);}
            else if((actor.slot==0||DefensiveReadinessIntent(actor.intent))&&speed<2.5f){
                float readiness=(1-Mathf.InverseLerp(1,2.5f,speed))*(actor.slot==0?keeperReadiness:1);body.localPosition+=Vector3.down*(.085f*readiness);Rotate("spine02",10*readiness,0,0);
                SolveArm("L",Vector3.Lerp(Limb("L").wrist.position,transform.TransformPoint(new Vector3(.37f,.95f,.27f)),readiness));
                SolveArm("R",Vector3.Lerp(Limb("R").wrist.position,transform.TransformPoint(new Vector3(-.37f,.95f,.27f)),readiness));
                if(speed<.25f)PlantBothFeet(.22f);
            }
            if(context.contactWeight>0){
                // Anticipation and upper-body balance at an upright contact.
                // Reconstructed from the match; feet and ball contacts keep
                // their authoritative positions and captured locomotion.
                var push=transform.InverseTransformDirection(new Vector3(context.contactDirection.x,0,context.contactDirection.z));float w=context.contactWeight;
                bones["spine02"].localRotation*=Quaternion.Euler(push.z*7*w,0,-push.x*8*w);
                for(int i=0;i<2;i++){Limb(Sides[i]).upperArm.localRotation*=Quaternion.Euler(-8*w,0,(i==0?-1:1)*12*w);Limb(Sides[i]).lowerArm.localRotation*=Quaternion.Euler(12*w,0,0);}
            }
            if(context.requestWeight>0){
                int index=context.requestSide>0?0:1;var side=Sides[index];var wrist=Limb(side).wrist;
                var target=transform.TransformPoint(new Vector3(context.requestSide*.32f,1.67f,.14f));
                SolveArm(side,Vector3.Lerp(wrist.position,target,context.requestWeight));
                var upright=Quaternion.FromToRotation(wrist.TransformDirection(handAxes[index]),body.up)*wrist.rotation;
                wrist.rotation=Quaternion.Slerp(wrist.rotation,upright,context.requestWeight);
            }
            if(context.reaction!=0){
                float t=context.reactionTime,w=Mathf.SmoothStep(0,1,t/.22f)*(1-Mathf.SmoothStep(0,1,(t-2.45f)/.55f));
                if(context.reaction==2){
                    float open=Mathf.Lerp(.38f,.68f,w);SolveArm("L",transform.TransformPoint(new Vector3(open,1.32f+.3f*w,.12f)));SolveArm("R",transform.TransformPoint(new Vector3(-open,1.32f+.3f*w,.12f)));Rotate("head",-12*w,0,0);
                }else if(context.reaction==1){
                    float gap=Mathf.Lerp(.22f,.035f,(.5f+.5f*Mathf.Cos(t*15))*w);
                    for(int i=0;i<2;i++){
                        SolveArm(Sides[i],transform.TransformPoint(new Vector3(i==0?gap:-gap,1.3f,.38f)),-transform.up);
                        var wrist=Limb(Sides[i]).wrist;var fingers=transform.up+transform.forward*.2f;
                        wrist.rotation=Quaternion.FromToRotation(wrist.TransformDirection(handAxes[i]),fingers)*wrist.rotation;
                    }
                }else{Rotate("spine02",14*w,0,0);Rotate("head",22*w,0,0);Rotate("upperarm01.L",0,0,-8);Rotate("upperarm01.R",0,0,8);}
            }
        }
        void DuelAndInjuryPose(Actor actor,float remaining,bool entered)
        {
            var point=new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
            if(entered){float x=transform.InverseTransformPoint(point).x;contactLeft=Mathf.Abs(x)<.06f?leftFooted:x>0;}
            float sign=contactLeft?1:-1;
            if(actor.action=="kick"&&(actor.actionKind=="cross"||actor.actionKind=="switch"||actor.actionKind=="clearance")){
                float elapsed=Mathf.Clamp(.64f-remaining,0,.64f),w=Mathf.Sin(elapsed/.64f*Mathf.PI);
                float footSign=leftFooted?1:-1;
                Rotate("spine02",actor.actionKind=="clearance"?8*w:-4*w,footSign*16*w,footSign*5*w);
                Rotate(Limb((leftFooted?"R":"L")).upperArm,-28*w,0,footSign*48*w);
            }
            if(actor.action=="tackle"||actor.action=="block"){
                float reach=DuelReach(actor,remaining);
                body.localPosition+=Vector3.down*(.10f*reach);Rotate("spine02",12*reach,sign*10*reach,0);
                Rotate("upperarm01.L",-15,0,-35*reach);Rotate("upperarm01.R",-15,0,35*reach);PlantBothFeet(.21f);
                // Low blocks use a boot; higher impacts turn the torso. Arms
                // stay out of the ball path rather than becoming a hand save.
                if(actor.action=="tackle"||actor.actionHeight<.65f){
                    var local=transform.InverseTransformPoint(point);local.x=Mathf.Clamp(local.x,-.48f,.48f);local.z=Mathf.Clamp(local.z,-.18f,.68f);local.y=Mathf.Clamp(local.y,.11f,.52f);
                    var foot=Limb((contactLeft?"L":"R")).foot;SolveLeg(contactLeft?"L":"R",Vector3.Lerp(foot.position,BootTarget(transform.TransformPoint(local)),reach));foot.rotation=transform.rotation;
                }else{Rotate("spine02",8*reach,sign*32*reach,sign*8*reach);}
            }
            if(actor.action=="miscontrol"){
                float t=Mathf.Clamp01((.4f-remaining)/.4f),w=Mathf.Sin(t*Mathf.PI);
                body.localRotation*=Quaternion.Euler(10*w,0,-sign*7*w);Rotate("upperarm01.L",-25*w,0,-45*w);Rotate("upperarm01.R",-25*w,0,45*w);
            }
            if(actor.action=="hurt"){
                float t=Mathf.Clamp01((2-remaining)/2),w=Mathf.SmoothStep(0,1,t/.16f)*(1-Mathf.SmoothStep(0,1,(t-.78f)/.22f));
                body.localPosition+=Vector3.down*(.12f*w);Rotate("spine02",32*w,0,0);Rotate("head",18*w,0,0);
                SolveArm(contactLeft?"L":"R",transform.TransformPoint(new Vector3(sign*.17f,Mathf.Lerp(1,.61f,w),.20f)));
                SolveArm(contactLeft?"R":"L",transform.TransformPoint(new Vector3(-sign*.35f,1.25f+.25f*w,.18f)));
                if(actor.velocity.Length<.3f)PlantBothFeet();
            }
        }
        // Pied d'appui arrière du clip : sur la pointe, la cheville reste à 0,22 m. Au lâcher, la semelle se pose à plat (cap en lacet conservé).
        Quaternion FlatThrowFoot(Quaternion rotation,float weight){var flat=Vector3.ProjectOnPlane(rotation*Vector3.forward,Vector3.up);return Quaternion.Slerp(rotation,flat.sqrMagnitude>.01f?Quaternion.LookRotation(flat,Vector3.up):transform.rotation,weight);}
        void MecanimThrowContact(Actor actor,float remaining,Vector3 ball)
        {
            if(actor.action!="throw"||actor.slot==0||actor.actionHeight<=0)return;
            const float approachSeconds=.25f,recoverySeconds=.25f,gripHalfWidth=.135f; // seconds and metres; wrist centres sit one ball radius plus palm thickness from the ball centre (.095 buried the fingers 5 cm into the ball)
            float elapsed=1.1f-remaining,contact=actor.actionContactTime>0?actor.actionContactTime:.5f;
            float weight=1-Mathf.SmoothStep(0,1,Mathf.Abs(elapsed-contact)/(elapsed<=contact?approachSeconds:recoverySeconds));
            if(weight<=0)return;
            var leftFoot=Limb("L").foot.position;var rightFoot=Limb("R").foot.position;float lowering=0;
            for(int i=0;i<2;i++){
                var leg=Limb(i==0?"L":"R");var rotation=FlatThrowFoot(leg.foot.rotation,weight);
                var center=rotation*new Vector3(0,.02f,.075f);
                float extent=Mathf.Abs((rotation*Vector3.right).y)*.057f+Mathf.Abs((rotation*Vector3.up).y)*.085f+Mathf.Abs((rotation*Vector3.forward).y)*.145f;
                var target=i==0?leftFoot:rightFoot;target.y=.01f-(center.y-extent)*transform.localScale.y;
                float reach=Vector3.Distance(leg.upperLeg.position,leg.lowerLeg.position)+Vector3.Distance(leg.lowerLeg.position,leg.foot.position)-.005f; // same IK reach margin, metres
                var delta=leg.upperLeg.position-target;
                lowering=Mathf.Max(lowering,delta.y-Mathf.Sqrt(Mathf.Max(0,reach*reach-delta.x*delta.x-delta.z*delta.z)));
            }
            body.position-=Vector3.up*(Mathf.Clamp(lowering,0,MotionStature*.28f)*weight); // cap knee flexion by stature (.18 laissait le pied arrière traîné à 0,22 m du sol)
            for(int i=0;i<2;i++){
                string side=i==0?"L":"R";var leg=Limb(side);var foot=leg.foot;var rotation=FlatThrowFoot(foot.rotation,weight);
                // Use the whole rotated boot, as in the pitch penetration guard (metres).
                var center=rotation*new Vector3(0,.02f,.075f);
                float extent=Mathf.Abs((rotation*Vector3.right).y)*.057f+Mathf.Abs((rotation*Vector3.up).y)*.085f+Mathf.Abs((rotation*Vector3.forward).y)*.145f;
                var target=i==0?leftFoot:rightFoot;
                // Le pied arrière traîné du clip dépasse la portée de la jambe quand le bassin est haut : il se soulevait (0,22 m). On le ramène à portée.
                var hipPosition=leg.upperLeg.position;float legReach=(Vector3.Distance(leg.upperLeg.position,leg.lowerLeg.position)+Vector3.Distance(leg.lowerLeg.position,leg.foot.position)-.02f);
                float drop=Mathf.Max(0,hipPosition.y-(.01f-(center.y-extent)*transform.localScale.y));
                var flat=Vector3.ProjectOnPlane(target-hipPosition,Vector3.up);float maximumFlat=Mathf.Sqrt(Mathf.Max(0,legReach*legReach-drop*drop));
                if(flat.magnitude>maximumFlat){var pulled=hipPosition+flat.normalized*maximumFlat;target.x=Mathf.Lerp(target.x,pulled.x,weight);target.z=Mathf.Lerp(target.z,pulled.z,weight);}
                float sole=target.y+(center.y-extent)*transform.localScale.y;
                target.y+=(.01f-sole)*weight;
                SolveLeg(side,target,leg.lowerLeg.position-leg.upperLeg.position);foot.rotation=rotation;
            }
            var aim=elapsed<=contact?ball:new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
            if(mecanimActionKey==CapturedThrow){
                // The source performer crouches. At release, extend within this player's
                // leg lengths instead of lifting their feet to reach the simulated release.
                var l=Limb("L");var r=Limb("R");var left=l.foot.position;var right=r.foot.position;
                float ReachLength(LimbRig leg)=>Vector3.Distance(leg.upperLeg.position,leg.lowerLeg.position)+Vector3.Distance(leg.lowerLeg.position,leg.foot.position);
                var hip=(l.upperLeg.position+r.upperLeg.position)*.5f;
                var mid=(left+right)*.5f;float rise=float.MaxValue; // hauteur du bassin atteignable par les DEUX jambes (pieds écartés : la verticale seule soulevait le pied arrière)
                for(int i=0;i<2;i++){var foot=i==0?left:right;var leg=i==0?l:r;float reachLimit=ReachLength(leg)*.97f;var flat=Vector3.ProjectOnPlane(foot-mid,Vector3.up);rise=Mathf.Min(rise,Mathf.Sqrt(Mathf.Max(0,reachLimit*reachLimit-flat.sqrMagnitude)));}
                var target=mid+Vector3.up*rise;
                body.position+=Vector3.ClampMagnitude(target-hip,.45f)*weight; // metres; retain a slightly bent support knee.
                for(int i=0;i<2;i++){var side=Sides[i];var leg=Limb(side);var rotation=leg.foot.rotation;SolveCapturedSupport(side,i==0?left:right,leg.lowerLeg.position-leg.upperLeg.position);leg.foot.rotation=rotation;}
                Aim("spine05","neck01",new Vector3(0,1,.2f),weight);
            }
            bool personalThrow=mecanimActionKey==CapturedThrow;
            if(personalThrow)gripOffset=Vector3.up*.11f*weight; // metres from the wrist pair to the ball centre; fingers, not wrists, touch its surface.
            void Reach(){for(int i=0;i<2;i++){
                string side=i==0?"L":"R";
                var hand=Limb(side).wrist;var rotation=hand.rotation;
                bool left=personalThrow&&HumanSidesSwapped?side=="R":side=="L";
                float halfWidth=personalThrow?.135f:gripHalfWidth; // metres: 11cm ball radius plus palm thickness; do not bury the hands in the ball.
                var target=aim+transform.right*(left?-halfWidth:halfWidth)-(personalThrow?gripOffset+transform.forward*.06f:Vector3.zero);
                SolveArmWeighted(side,target,weight,-body.up);hand.rotation=rotation;
                if(personalThrow){OrientKeeperHand(i,aim);hand.rotation=Quaternion.Slerp(rotation,hand.rotation,weight);}
            }}
            Reach();
        }
        void ThrowPose(Actor actor,float remaining,Vector3 ball)
        {
            float elapsed=Mathf.Clamp(1.1f-remaining,0,1.1f),contact=actor.actionContactTime>0?actor.actionContactTime:.5f;
            float wind=Mathf.SmoothStep(0,1,elapsed/contact),follow=Mathf.SmoothStep(0,1,(elapsed-contact)/.6f);
            Rotate("spine02",Mathf.Lerp(-8,16,elapsed<contact?wind*.3f:follow),0,0);
            // Before release both hands follow the simulated ball, including
            // its lift from the touchline; after release they follow through.
            var release=new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
            var aim=elapsed<=contact?ball:Vector3.Lerp(release,transform.TransformPoint(new Vector3(0,1.05f,.48f)),follow);
            float pickup=elapsed<=contact?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,1.1f,ball.y/transform.localScale.y)):0;
            body.localPosition+=Vector3.down*(.43f*pickup);Rotate("spine02",Mathf.Lerp(elapsed<contact?-8+wind*7:16*follow,52,pickup),0,0);
            SolveArm("L",aim+transform.right*.135f);SolveArm("R",aim-transform.right*.135f);PlantBothFeet(.19f); // .135 m : rayon du ballon + épaisseur de paume
        }
        void FinalBallContacts(Actor actor,float remaining,float alpha,Vector3 ball,PlayerMotionContext context)
        {
            if(actor.action=="kick"&&ShortPass(actor)){
                float elapsed=Mathf.Clamp(.64f-remaining,0,.64f),w=1-Mathf.SmoothStep(0,1,Mathf.Abs(elapsed-.18f)/.11f);
                float sign=leftFooted?1:-1;string side=leftFooted?"L":"R";var foot=Limb(side).foot;var rotation=transform.rotation*Quaternion.Euler(0,sign*65*w,0);
                var point=new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
                var target=point-rotation*new Vector3(-sign*(.08f*transform.localScale.y+.11f),0,.12f*transform.localScale.y);target.y=Mathf.Max(.08f,target.y);
                SolveLeg(side,Vector3.Lerp(foot.position,target,w));foot.rotation=rotation;
            }
            DribbleBallContact(actor,remaining,alpha,ball,context);
        }
        // Touche de balle du porteur : le pied alterné rejoint le ballon proche (procédural comme Mecanim).
        void DribbleBallContact(Actor actor,float remaining,float alpha,Vector3 ball,PlayerMotionContext context)
        {
            if(!context.carrying||(actor.action!="run"&&actor.action!="idle")||actor.velocity.Length<.4f||ball.y>.4f)return;
            var local=transform.InverseTransformPoint(ball);if(new Vector2(local.x,local.z).magnitude>.9f)return;
            // The same distance phase drives the core's close/far ball touch.
            float phase=Mathf.Max(0,actor.stride-actor.velocity.Length*MatchSimulation.Step*(1-alpha))*2.4f;float near=.5f-.5f*Mathf.Sin(phase);float touch=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.70f,1,near));
            // Alternate between touches, while neither foot is placed at the
            // ball. The previous boundary switched feet at maximum contact.
            bool left=((Mathf.FloorToInt((phase-Mathf.PI*.5f)/(Mathf.PI*2))&1)==0)==leftFooted;
            touch*=BodyCarryHandoffWeight;
            if(touch<=.0001f)return;
            var carryFoot=Limb((left?"L":"R")).foot;var carryRotation=carryFoot.rotation;
            SolveLegInPlane(left?"L":"R",Vector3.Lerp(carryFoot.position,BootTarget(ball),touch),0); // touche breve (deux ou trois images en sprint) : rendre le plan puis le reprendre ferait tourner la cuisse
            carryFoot.rotation=Quaternion.Slerp(carryRotation,transform.rotation,touch);
        }
    }
}
