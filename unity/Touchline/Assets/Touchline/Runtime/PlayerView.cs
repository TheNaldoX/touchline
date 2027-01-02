using System;
using System.Collections.Generic;
using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    [Serializable] public class HumanPart { public int material; public float[] position,normal,uv,skinWeight; public int[] skinIndex,index; }
    [Serializable] public class HumanBone { public string name; public int parent; public float[] head,tail; }
    [Serializable] public class HumanSource { public float height; public HumanPart[] parts; public HumanBone[] bones; }
    // Editor captures construct views outside play mode too; their OnDestroy
    // must release animation graphs, owned materials and shirt-atlas reservations.
    [ExecuteAlways]
    public sealed partial class PlayerView : MonoBehaviour
    {
        public string PlayerId { get; private set; }
        public float MotionStature {get;private set;}=1.8f;
        public Vector3 LabelHeadPosition=>bones.TryGetValue("head",out var head)?head.position:transform.position+Vector3.up*1.8f;
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        Transform body;Transform[] skeleton;Material shirt;Material[] ownedMaterials;
        readonly Vector3[] planted=new Vector3[2],swingFrom=new Vector3[2],previousFeet=new Vector3[2];
        readonly bool[] stance=new bool[2];
        // Pas d'ajustement à l'arrêt : un pied trop loin de sa position de repos
        // (pivot, replacement) est déplacé par un petit pas, l'autre reste posé.
        readonly float[] adjustStep=new float[2];readonly Vector3[] adjustFrom=new Vector3[2];
        const float AdjustStepTrigger=.14f,AdjustStepDuration=.24f,AdjustStepLift=.07f; // m, s, m
        readonly Quaternion[] previousFootRotations=new Quaternion[2];
        readonly LocomotionFacing locomotionFacing=new LocomotionFacing();
        // Trajectoire lissée entre les pas de simulation (vitesse continue) ; poseVelocity
        // pilote l'allure du corps (cadence, mélange marche/course) sans paliers à 10 Hz.
        readonly MotionCurve rootCurve=new MotionCurve();Point poseVelocity;
        readonly LocomotionFacing actionTurn=new LocomotionFacing();bool actionTurnLive;
        const float SoftActionTurnRate=300f,TackleTurnRate=120f,ActionTurnAcceleration=900f; // °/s, °/s² : tacle, contrôle, duel, gardien
        // Lissage critique de la position affichée (secondes de retard au plus) : supprime les à-coups
        // d'accélération entre pas de simulation. Retard bien sous 0,15 s ; réduit près des contacts balle.
        Vector3 rootSmoothVelocity;float rootSmoothTime=SmoothFree;
        const float SmoothFree=.06f,SmoothCarrier=.03f,SmoothContact=.008f,SmoothStrike=.008f,SmoothRamp=.25f; // s ; SmoothRamp en s de lissage par seconde
        // Fenêtre de contact : la racine reste lissée exactement comme avant (#229, aucun saut) ; seul le bassin (le Rig) et la jambe d'appui
        // se décalent du retard de lissage, avec une part critique-amortie, pour que le pied de contact, épinglé par l'IK existante sur le point
        // autoritaire, n'ait pas à rattraper ce retard (jusqu'à ~0,2 m à 5 m/s).
        float contactRelease,contactReleaseVelocity;Vector3 rootLag,lastBallPosition;
        const float ContactReleaseRise=.05f,ContactReleaseFall=.1f,PressIntentRadius=2.5f; // s de lissage critique ; m : distance au ballon d'un pressing qui s'annonce
        Point lastAuthoritative;float lastAlpha=-1;readonly PausedPoseCache pauseInputs=new PausedPoseCache();const float HoldPositionTolerance=1e-5f; // m : position simulée affichée considérée inchangée
        // Geste à son instant d'entrée : réception du corps, glissade ou duel aérien dont l'horloge physique n'a pas encore avancé.
        public static bool ZeroProgressEntry(Actor actor,float remaining)=>
            MatchSimulation.IsBodyControl(actor)&&remaining>=MatchSimulation.BodyControlDuration(actor.actionKind)-ZeroProgressEpsilon||
            actor.action=="slide"&&remaining>=MatchSimulation.SlidingDuelDuration-ZeroProgressEpsilon||
            actor.action=="header"&&remaining>=MatchSimulation.AerialContestDuration-ZeroProgressEpsilon;
        const float ZeroProgressEpsilon=.00001f; // s
        bool InContactWindow(Actor actor,Vector3 ball)
        {
            // Réception du corps à progression physique nulle : la pose sortante (appuis) est conservée, le décalage commence avec le geste.
            if(actor.action=="control"&&MatchSimulation.IsBodyControl(actor)&&actor.actionTime>=MatchSimulation.BodyControlDuration(actor.actionKind)-.0001f)return false;
            switch(actor.action){case "tackle":case "slide":case "kick":case "control":case "header":case "block":return true;}
            if(MatchSimulation.PreparingFootDelivery(actor))return true;
            var toBall=new Vector2(ball.x-transform.position.x,ball.z-transform.position.z);
            // Un défenseur qui presse ou temporise près du ballon va tacler : le contact peut être immédiat (coup de pression à t=0).
            return (actor.intent=="press"||actor.intent=="delay")&&toBall.magnitude<PressIntentRadius&&ball!=default;
        }
        void SmoothRoot(Actor actor,PlayerMotionContext context,float dt,bool reset,Vector3 ball)
        {
            lastBallPosition=ball;
            if(reset||dt<=0||dt>.25f){rootSmoothVelocity=Vector3.zero;rootSmoothTime=SmoothFree;contactRelease=contactReleaseVelocity=0;rootLag=Vector3.zero;return;}
            bool free=actor.action=="run"||actor.action=="idle";
            float wanted=free?(context.carrying?SmoothCarrier:SmoothFree):(actor.action=="tackle"||actor.action=="control"||MatchSimulation.PreparingFootDelivery(actor))?SmoothContact:SmoothStrike;
            rootSmoothTime=Mathf.MoveTowards(rootSmoothTime,wanted,SmoothRamp*dt);
            var authoritative=transform.position;
            transform.position=Vector3.SmoothDamp(lastPosition,authoritative,ref rootSmoothVelocity,rootSmoothTime,float.PositiveInfinity,dt);
            rootLag=authoritative-transform.position;rootLag.y=0;
            contactRelease=Mathf.Clamp01(Mathf.SmoothDamp(contactRelease,InContactWindow(actor,ball)?1:0,ref contactReleaseVelocity,InContactWindow(actor,ball)?ContactReleaseRise:ContactReleaseFall,float.PositiveInfinity,dt));
        }
        // Décale le bassin du retard de lissage (jamais la racine) ; les appuis et l'IK de contact (ensuite) replantent les pieds.
        void ContactLagShift()
        {
            if(contactRelease<=.0005f||rootLag.sqrMagnitude<1e-6f)return;
            body.position+=rootLag*contactRelease;
        }
        public static int FarStride=1; // 2 : joueurs au niveau de detail le plus bas animes une image sur deux (gouverneur de qualite)
        const float ActionTurnRate=600f; // °/s : plafond de rotation du corps pendant un geste (contrôle, frappe, duel)
        float gait,lean;bool initialized,leftFooted;Vector3 lastPosition;Quaternion lastRotation;
        static HumanSource source;
        static Mesh geometry;
        static readonly string[] Sides={"L","R"};
        Quaternion[] previousPose;
        Quaternion[] transitionPose;Vector3 transitionBodyPosition;Quaternion transitionBodyRotation;
        int poseSequence;string poseAction;float transitionRemaining,transitionDuration;bool receivingLeft;
        public static Vector3 Vector(float[] a)=>new Vector3(a[0],a[1],a[2]);
        public void Build(PlayerData player,int side,int slot,Color team)=>Build(player,side,slot,MatchKit.Plain(team));
        public void Build(PlayerData player,int side,int slot,MatchKit matchKit)
        {
            kit=matchKit??MatchKit.Plain(Color.white);var team=kit.shirt;
            PlayerId=player.id;leftFooted=player.preferredFoot=="Left"||player.preferredFoot=="Gauche";if(source==null)source=JsonUtility.FromJson<HumanSource>(Resources.Load<TextAsset>("Models/footballer").text);
            body=new GameObject("Rig").transform;body.SetParent(transform,false);skeleton=new Transform[source.bones.Length];
            for(int i=0;i<skeleton.Length;i++){var b=source.bones[i];var bone=new GameObject(b.name).transform;bone.SetParent(body,false);bone.localPosition=Vector(b.head);skeleton[i]=bone;bones[b.name]=bone;if(b.name=="wrist.L"||b.name=="wrist.R")handAxes[b.name=="wrist.L"?0:1]=Vector(b.tail)-Vector(b.head);}
            for(int i=0;i<skeleton.Length;i++){var parent=source.bones[i].parent;if(parent>=0)skeleton[i].SetParent(skeleton[parent],true);}
            uint identity=AppearanceIdentity(player.id);motionIdentity=(int)(identity%10000)+1;previousPose=new Quaternion[skeleton.Length];transitionPose=new Quaternion[skeleton.Length];
            shirt=ClothMaterial(slot==0?new Color(.85f,.65f,.12f):team);var mats=new[]{SkinMaterial(Color.white),shirt,ClothMaterial(team*.58f),ClothMaterial(team*.8f),Material(new Color(.075f,.055f,.04f)),Material(new Color(.045f,.055f,.065f)),Material(Color.white),Material(Color.white),PrintMaterial()};
            ownedMaterials=mats;
            var anatomy=new GameObject("Skinned anatomy");anatomy.transform.SetParent(body,false);var renderer=anatomy.AddComponent<SkinnedMeshRenderer>();bodyRenderer=renderer;renderer.bones=skeleton;renderer.rootBone=body;
            geometry=SharedMesh(0);LodLevel=0;renderer.sharedMesh=geometry;
            var sections=new Material[source.parts.Length+1];for(int i=0;i<source.parts.Length;i++)sections[i]=mats[Mathf.Clamp(source.parts[i].material,0,mats.Length-1)];sections[source.parts.Length]=mats[PrintSlot];renderer.sharedMaterials=sections;
            renderer.localBounds=new Bounds(new Vector3(0,.9f,0),new Vector3(4.6f,3.8f,3.6f));renderer.updateWhenOffscreen=false;renderer.quality=SkinQuality.Bone4; // le niveau de qualite Android par defaut (Medium) limite a 2 os par sommet : hanches et epaules se deforment mal
            ApplyAppearance(mats,player);
            foreach(var sideName in Sides)if(bones.TryGetValue("foot."+sideName,out var foot)){var boot=new GameObject("Football boot");boot.transform.SetParent(foot,false);boot.AddComponent<MeshFilter>().sharedMesh=FootballBootMesh.Shared;var simple=boot.AddComponent<MeshRenderer>();simple.sharedMaterial=mats[5];AddBootDetail(boot.transform,simple,mats[5]);}
            var pick=gameObject.AddComponent<CapsuleCollider>();pick.height=1.85f;pick.radius=.36f;pick.center=new Vector3(0,.92f,0);
            PrepareLimbs();PrepareHands();ApplyPhysique(player);SetPrintIdentity(player);SetKeeperAppearance(slot==0);
        }
        void ApplyPhysique(PlayerData data){MotionStature=data.heightCm>=145&&data.heightCm<=215?data.heightCm*.01f:1.8f;float scale=data.heightCm>=145&&data.heightCm<=215?(data.heightCm*.01f)/source.height:1;transform.localScale=Vector3.one*scale;}
        public void ChangeIdentity(PlayerData data){PlayerId=data.id;leftFooted=data.preferredFoot=="Left"||data.preferredFoot=="Gauche";ApplyPhysique(data);uint identity=AppearanceIdentity(data.id);motionIdentity=(int)(identity%10000)+1;ApplyAppearance(ownedMaterials,data);SetPrintIdentity(data);initialized=false;}
        public Vector3 FootPosition(bool left)=>Limb((left?"L":"R")).foot.position;
        public void ResetPresentation(){initialized=false;}
        public Vector3 BootContactPosition(bool left){var foot=Limb(left?"L":"R").foot;return foot.TransformPoint(new Vector3(0,0,.22f))+foot.forward*.11f;}
        Vector3 BootTarget(Vector3 ball){var target=ball-transform.forward*(.22f*transform.localScale.y+.11f);target.y=Mathf.Max(.08f,ball.y);return target;}
        public Transform Bone(string name)=>bones.TryGetValue(name,out var bone)?bone:null; // os MakeHuman (cérémonies : bras par IK)
        public Vector3 HeldBallPosition=>(bones["wrist.L"].position+bones["wrist.R"].position)*.5f+gripOffset+transform.forward*.06f;
        static bool DefensiveReadinessIntent(string intent)=>intent=="press"||intent=="mark"||intent=="mark-carrier"||intent=="cover";
        public void Render(Actor actor,float alpha,float dt,Vector3 ballPosition=default,PlayerMotionContext context=default)
        {
            if(keeperAppearance!=(actor.slot==0))SetKeeperAppearance(actor.slot==0);
            UpdateLod();
            ShirtPrint.Flush();
            // Interpolate action progress on the same fixed-step timeline as
            // positions. Otherwise procedural contacts update only at 10 Hz.
            float actionTime=actor.actionTime+Mathf.Clamp01(1-alpha)*MatchSimulation.Step;
            gripOffset=Vector3.zero;
            if(initialized)for(int i=0;i<2;i++){previousFeet[i]=Limb(Sides[i]).foot.position;previousFootRotations[i]=Limb(Sides[i]).foot.rotation;}
            rootCurve.Observe(actor.previous,actor.position,MatchSimulation.Step);
            var p=rootCurve.Position(actor.previous,actor.position,MatchSimulation.Step,alpha);
            // Image sans aucune progression physique (geste à progression nulle, position simulée inchangée) : rien n'est dû au temps
            // d'affichage seul. La pose entière, la racine lissée et les états (appuis, fondus) restent ceux de l'image précédente.
            // Image en pause (dt nul, mêmes entrées que l'image précédente) : même règle, la pose ne bouge pas.
            bool inputsChanged=pauseInputs.NeedsUpdate(0,actor,ballPosition,context);
            bool sameRoot=Mathf.Abs(p.x-lastAuthoritative.x)<=HoldPositionTolerance&&Mathf.Abs(p.z-lastAuthoritative.z)<=HoldPositionTolerance;
            bool sameInstant=sameRoot&&alpha==lastAlpha; // même instant simulé : ni la position ni l'interpolation n'ont avancé
            bool physicalHold=initialized&&sameInstant&&(ZeroProgressEntry(actor,actionTime)||dt<=0&&!inputsChanged);
            lastAuthoritative=p;lastAlpha=alpha;
            if(physicalHold){
                // En pause, la racine rejoint la position simulée comme avant (SmoothRoot sans durée), la pose reste celle de l'image précédente.
                if(dt<=0){transform.position=new Vector3(p.x,0,p.z);rootSmoothVelocity=Vector3.zero;rootSmoothTime=SmoothFree;contactRelease=contactReleaseVelocity=0;rootLag=Vector3.zero;lastPosition=transform.position;}
                return;
            }
            transform.position=new Vector3(p.x,0,p.z);
            poseVelocity=rootCurve.Velocity(actor.previous,actor.position,MatchSimulation.Step,alpha);float poseSpeed=poseVelocity.Length;
            float travel=Vector3.Distance(transform.position,lastPosition);bool reset=!initialized||travel>2.5f;
            SmoothRoot(actor,context,dt,reset,ballPosition);travel=Vector3.Distance(transform.position,lastPosition);
            bool wall=actor.intent=="wall"&&actor.velocity.Length<.5f;float facing=wall?Mathf.Atan2(ballPosition.x-p.x,ballPosition.z-p.z):actor.angle;
            if(context.restartLook&&!wall){var aim=new Vector2(context.restartPoint.x-p.x,context.restartPoint.z-p.z);if(aim.sqrMagnitude>.06f)facing=Mathf.Atan2(aim.x,aim.y);}
            bool defend=actor.slot>0&&context.defending&&!context.carrying&&(actor.action=="run"||actor.action=="idle")&&(actor.intent=="shape"||DefensiveReadinessIntent(actor.intent)||actor.intent=="recover"||actor.intent=="delay");
            var ballOffset=new Vector2(ballPosition.x-p.x,ballPosition.z-p.z);
            if(defend&&ballOffset.sqrMagnitude>.01f){
                // A defender tracks the ball while shuffling or retreating.
                // At sprint speed the torso progressively follows the run.
                float watch=(1-Mathf.SmoothStep(0,1,(actor.velocity.Length-3.2f)/2.6f))*(1-Mathf.SmoothStep(0,1,(ballOffset.magnitude-14)/6));
                facing=Mathf.LerpAngle(actor.angle*Mathf.Rad2Deg,Mathf.Atan2(ballOffset.x,ballOffset.y)*Mathf.Rad2Deg,watch)*Mathf.Deg2Rad;
            }
            mecanimFacingTarget=facing*Mathf.Rad2Deg;
            if(actor.action=="run"||actor.action=="idle"||MatchSimulation.PreparingFootDelivery(actor)||(actor.action=="keeper-hold"&&actor.actionKind==MatchSimulation.KeeperDistributionTurn)||ContinueHeaderFacing(actor,actionTime,dt,reset,facing))
                {transform.rotation=Quaternion.Euler(0,locomotionFacing.Sample(facing*Mathf.Rad2Deg,actor.velocity.Length,dt,reset),0);actionTurnLive=false;}
            else {
                // Contact actions retain their existing orientation timing.
                // Same convergence, but never faster than a real quick turn: no
                // half-turn snapped in two frames when an action starts.
                var actionFacing=Quaternion.Euler(0,facing*Mathf.Rad2Deg,0);
                // Rate-capped and eased in and out (angular acceleration), so a tackle or
                // control never starts or ends a turn in one frame. Kicks keep the fast cap:
                // the boot must face the ball at its fixed contact time.
                float cap=actor.action=="kick"?ActionTurnRate:actor.action=="tackle"?TackleTurnRate:SoftActionTurnRate;
                if(!reset&&!actionTurnLive)actionTurn.Sample(transform.eulerAngles.y,0,0,true); // départ depuis l'orientation affichée : pas de saut
                transform.rotation=Quaternion.Euler(0,actionTurn.Sample(facing*Mathf.Rad2Deg,0,dt,reset,cap,ActionTurnAcceleration),0);
                actionTurnLive=true;
                locomotionFacing.Sample(transform.eulerAngles.y,actor.velocity.Length,0,true);
            }
            float run=Mathf.Clamp01(poseSpeed/7);
            var travelDirection=poseSpeed>.2f?new Vector3(poseVelocity.x,0,poseVelocity.z).normalized:transform.forward;
            // Animation par mouvements capturés (Mecanim) : remplace la pose procédurale.
            if(UseMecanim&&MecanimRender(actor,actionTime,dt,reset,poseSpeed,context)){MecanimLocomotionContext(actor,dt,reset,context);MecanimUprightContact(actor,dt,reset,context);MecanimBodyReceptionContact(actor,actionTime,reset);MecanimFootReceptionContact(actor,actionTime,dt,reset,ballPosition);DribbleBallContact(actor,actionTime,alpha,ballPosition,context);HandPose(actor,actionTime,dt,reset,context);MecanimFallHandClearance(actor);MecanimSignals(actor,dt,reset,context);MecanimClaimReadiness(actor,context.keeperClaim,actionTime,dt,reset,ballPosition);MecanimKeeperPlacement(actor,actionTime,ballPosition,dt,reset);MecanimKeeperDistributionContact(actor,actionTime,ballPosition,dt,reset);MecanimThrowContact(actor,actionTime,ballPosition);MecanimKeeperDiveContact(actor,actionTime);MecanimKeeperGaze(actor,actionTime,dt,reset);MecanimLifeLayer(actor,dt,reset,ballPosition,context);MecanimHeaderContact(actor,actionTime);MecanimSlideContact(actor,actionTime,ballPosition);PinSupportFoot(actor,dt,reset);poseAction=actor.action;poseSequence=actor.actionSequence;lastPosition=transform.position;lastRotation=transform.rotation;initialized=true;return;}
            var localTravel=transform.InverseTransformDirection(travelDirection);
            var previousBodyPosition=body.localPosition;var previousBodyRotation=body.localRotation;
            if(actor.action=="control"&&(reset||poseAction!="control"||poseSequence!=actor.actionSequence)){var contact=MatchSimulation.IsBodyControl(actor)?new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z):ballPosition;float lateral=transform.InverseTransformPoint(contact).x;receivingLeft=Mathf.Abs(lateral)<.06f?leftFooted:lateral>0;}
            bool actionChanged=poseAction!=actor.action||poseSequence!=actor.actionSequence;
            PrepareGroundEntry(actor,reset,actionChanged);
            UpdateBodyReceptionPreparation(actor,dt,reset,context.bodyReception);
            poseSequence=actor.actionSequence;
            if(!reset&&actionChanged){transitionDuration=poseAction=="dive"||poseAction=="tackle"?.20f:.10f;transitionRemaining=transitionDuration;transitionBodyPosition=previousBodyPosition;transitionBodyRotation=previousBodyRotation;for(int i=0;i<skeleton.Length;i++)transitionPose[i]=skeleton[i].localRotation;}
            poseAction=actor.action;
            if(reset){transitionRemaining=0;lean=0;gait=0;}
            if(!reset)gait+=travel/((FullBodyMotion.Available?DirectionalBodyMotion.Stride(poseSpeed,localTravel,motionIdentity,actor.injured):Mathf.Lerp(1.2f,3.15f,run))*transform.localScale.y);
            float turn=reset?0:Mathf.DeltaAngle(lastRotation.eulerAngles.y,transform.eulerAngles.y)/Mathf.Max(.01f,dt);
            lean=Mathf.Lerp(lean,Mathf.Clamp(-turn*.035f,-9,9)*run,1-Mathf.Exp(-dt*8));
            for(int i=0;i<skeleton.Length;i++){previousPose[i]=skeleton[i].localRotation;skeleton[i].localRotation=Quaternion.identity;}
            float cycle=gait*Mathf.PI*2;
            var captured=CapturedLocomotion.Sample(gait,poseSpeed);
            body.localPosition=new Vector3(0,-.025f+Mathf.Abs(Mathf.Sin(cycle*2))*.018f*run,0);body.localRotation=Quaternion.Euler(run*5*localTravel.z,Mathf.Sin(cycle)*3*run,lean-run*3*localTravel.x);
            Rotate("spine02",0,-Mathf.Sin(cycle)*5*run,-lean*.35f);
            var look=transform.InverseTransformDirection(ballPosition-transform.position);Rotate("head",Mathf.Clamp(-look.y*4,-12,12),Mathf.Clamp(Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg,-45,45)*.6f,0);
            for(int i=0;i<2;i++){
                var side=Sides[i];float sign=i==0?1:-1,phase=Mathf.Repeat(gait+i*.5f,1),contact=Mathf.Lerp(.65f,.43f,run);
                float arm=CapturedLocomotion.Available?(i==0?captured.leftArm:captured.rightArm):-Mathf.Sin(cycle+i*Mathf.PI)*24;float elbow=CapturedLocomotion.Available?(i==0?captured.leftElbow:captured.rightElbow):35-run*25;
                Rotate(Limb(side).upperArm,arm*run,-sign*8,-sign*25);Rotate(Limb(side).lowerArm,Mathf.Lerp(25,elbow,run),0,0);
                var rest=transform.TransformPoint(new Vector3(sign*.16f,.08f,0));
                if(reset){planted[i]=swingFrom[i]=rest;stance[i]=phase<contact;}
                bool onGround=phase<contact||run<.035f;
                if(onGround&&!stance[i]&&!reset)planted[i]=previousFeet[i];
                if(!onGround&&stance[i])swingFrom[i]=planted[i];
                planted[i].y=.08f;stance[i]=onGround;
                Vector3 target;
                if(onGround){target=planted[i];if(run<.035f){
                    if(reset){adjustStep[i]=0;planted[i]=rest;}
                    else if(adjustStep[i]>0){
                        adjustStep[i]=Mathf.Min(1,adjustStep[i]+dt/AdjustStepDuration);float eased=Mathf.SmoothStep(0,1,adjustStep[i]);
                        planted[i]=Vector3.Lerp(adjustFrom[i],rest,eased);target=planted[i];target.y=.08f+Mathf.Sin(adjustStep[i]*Mathf.PI)*AdjustStepLift;
                        if(adjustStep[i]>=1){adjustStep[i]=0;planted[i]=rest;}
                    }
                    else if(adjustStep[1-i]<=0&&Vector3.Distance(new Vector3(planted[i].x,0,planted[i].z),new Vector3(rest.x,0,rest.z))>AdjustStepTrigger){adjustStep[i]=.0001f;adjustFrom[i]=planted[i];}
                    if(adjustStep[i]<=0)target=planted[i];
                }else adjustStep[i]=0;}
                else{float swing=(phase-contact)/(1-contact);var end=rest+travelDirection*Mathf.Lerp(.18f,.62f,run);target=Vector3.Lerp(swingFrom[i],end,Mathf.SmoothStep(0,1,swing));float lift=CapturedLocomotion.Available?Mathf.Lerp(.09f,Mathf.Max(.1f,i==0?captured.leftLift:captured.rightLift),run):Mathf.Lerp(.09f,.25f,run);target.y=.08f+Mathf.Sin(swing*Mathf.PI)*lift;}
                // Keep a planted foot within the anatomical reach during tight turns.
                var relative=target-rest;if(relative.magnitude>.68f)target=rest+relative.normalized*.68f;
                if(actor.action=="kick"&&(i==0)==leftFooted){float elapsed=Mathf.Max(0,.64f-actionTime);float z=elapsed<.18f?Mathf.Lerp(-.30f,.45f,elapsed/.18f):Mathf.Lerp(.45f,.04f,(elapsed-.18f)/.46f);target=transform.TransformPoint(new Vector3(sign*.16f,.12f+Mathf.Sin(Mathf.Clamp01(elapsed/.64f)*Mathf.PI)*.14f,z));}
                if(actor.action=="miscontrol"&&(i==0)==leftFooted)target=transform.TransformPoint(new Vector3(sign*.20f,.12f,.28f+.22f*Mathf.Sin(Mathf.Clamp01(1-actionTime/.4f)*Mathf.PI)));
                SolveLeg(side,target);Limb(side).foot.rotation=transform.rotation;
            }
            if(FullBodyMotion.Available)CapturedBody(actor,alpha,dt,reset,actionChanged);
            ContextBody(actor,dt,reset,ballPosition,context);
            if(FullBodyMotion.Available)FinishCapturedSupportRelease();
            DuelAndInjuryPose(actor,actionTime,reset||actionChanged);
            if(wall){Rotate("spine02",5,0,0);SolveArm("L",transform.TransformPoint(new Vector3(.07f,.94f,.26f)));SolveArm("R",transform.TransformPoint(new Vector3(-.07f,.99f,.28f)));}
            if(actor.action=="header")HeaderPose(actor,actionTime);
            AnticipateKeeperClaimPose(actor,context.keeperClaim,dt,reset);
            if(MatchSimulation.HasRecordedKeeperClaim(actor))RecordedKeeperClaimPose(actor,actionTime);
            else if(actor.action=="claim"){
                float gather=Mathf.SmoothStep(0,1,(.8f-actionTime)/.45f);body.localPosition+=Vector3.down*(.12f*(1-gather));Rotate("spine02",Mathf.Lerp(28,5,gather),0,0);
                var local=transform.InverseTransformPoint(ballPosition);var start=new Vector3(Mathf.Clamp(local.x,-.35f,.35f),Mathf.Clamp(local.y,.28f,1.65f),.48f);
                var catchPoint=transform.TransformPoint(Vector3.Lerp(start,new Vector3(0,1.10f,.30f),gather));gripOffset=body.up*.075f;
                SolveArm("L",catchPoint+transform.right*.10f-gripOffset);SolveArm("R",catchPoint-transform.right*.10f-gripOffset);
                OrientKeeperHand(0,catchPoint);OrientKeeperHand(1,catchPoint);
                for(int i=0;i<2;i++){SolveLeg(Sides[i],transform.TransformPoint(new Vector3(i==0?.16f:-.16f,.08f,0)));Limb(Sides[i]).foot.rotation=transform.rotation;}
            }
            if(actor.action=="throw")ThrowPose(actor,actionTime,ballPosition);
            if(actor.action=="dive")KeeperDivePose(actor,actionTime);
            KeeperHandlingPose(actor,actionTime,ballPosition);
            KeeperDistributionPose(actor,actionTime,ballPosition);
            if(initialized&&claimPreviewWeight<=.001f&&!MatchSimulation.HandDistribution(actor.action)&&actor.action!="header"&&actor.action!="claim"&&actor.action!="dive"&&actor.action!="throw"&&actor.action!="keeper-hold"&&actor.action!="place-ball"&&actor.action!="keeper-rise")for(int i=0;i<skeleton.Length;i++){var name=source.bones[i].name;if(name=="head"||name.StartsWith("spine")||name.StartsWith("upperarm")||name.StartsWith("lowerarm"))skeleton[i].localRotation=Quaternion.Slerp(previousPose[i],skeleton[i].localRotation,1-Mathf.Exp(-dt*(actor.action=="kick"?24:14)));}
            // Blend the outgoing body pose into the next action without changing
            // simulation positions or the ball. Kick blending ends before the
            // authoritative contact at 0.18 s, preserving the release-point IK.
            if(transitionRemaining>0){
                transitionRemaining=Mathf.Max(0,transitionRemaining-Mathf.Max(0,dt));
                // A reception can be observed at its exact entry even after a
                // long render interval. Blend from physical action progress,
                // so elapsed zero cannot consume the outgoing pose early.
                if(MatchSimulation.IsBodyControl(actor)){
                    float duration=MatchSimulation.BodyControlDuration(actor.actionKind);
                    float elapsedBody=Mathf.Clamp(duration-actionTime,0,duration);
                    transitionRemaining=Mathf.Max(transitionRemaining,Mathf.Max(0,transitionDuration-elapsedBody));
                    if(PreparedReceptionHandoff(actor,elapsedBody))transitionRemaining=transitionDuration;
                }
                if(actor.action=="kick")transitionRemaining=Mathf.Min(transitionRemaining,Mathf.Max(0,.15f-(.64f-actionTime)));
                if(actor.action=="header"){
                    float elapsedHeader=Mathf.Clamp(.64f-actionTime,0,.64f);
                    transitionRemaining=Mathf.Max(transitionRemaining,Mathf.Max(0,transitionDuration-elapsedHeader));
                    transitionRemaining=Mathf.Min(transitionRemaining,Mathf.Max(0,(actor.actionContactTime>0?actor.actionContactTime:.12f)-.02f-elapsedHeader));
                }
                if(MatchSimulation.HasRecordedKeeperClaim(actor))transitionRemaining=Mathf.Min(transitionRemaining,Mathf.Max(0,actor.actionContactTime-.005f-(MatchSimulation.KeeperClaimPresentationDuration-actionTime)));
                if(actor.action=="dive")transitionRemaining=Mathf.Min(transitionRemaining,Mathf.Max(0,(actor.actionContactTime>0?actor.actionContactTime:.2f)-.02f-(MatchSimulation.KeeperDiveDuration-actionTime)));
                if(actor.action=="tackle"&&actor.actionKind==MatchSimulation.StandingDuel)transitionRemaining=Mathf.Min(transitionRemaining,Mathf.Max(0,MatchSimulation.TacklePreparation-.02f-(MatchSimulation.TacklePreparation+MatchSimulation.TackleRecovery-actionTime)));
                if(MatchSimulation.HandDistribution(actor.action))transitionRemaining=Mathf.Min(transitionRemaining,Mathf.Max(0,actor.actionContactTime-.02f-(MatchSimulation.KeeperDistributionDuration-actionTime)));
                float blend=Mathf.SmoothStep(0,1,1-transitionRemaining/transitionDuration);
                body.localPosition=Vector3.Lerp(transitionBodyPosition,body.localPosition,blend);
                body.localRotation=Quaternion.Slerp(transitionBodyRotation,body.localRotation,blend);
                for(int i=0;i<skeleton.Length;i++)skeleton[i].localRotation=Quaternion.Slerp(transitionPose[i],skeleton[i].localRotation,blend);
                if(actor.action!="dive"&&actor.action!="header")foreach(var side in Sides){var foot=Limb(side).foot;if(foot.position.y<.055f){var floor=foot.position;floor.y=.08f;SolveLeg(side,floor);}}
            }
            BodyReceptionPose(actor,actionTime);
            GroundContactPose(actor,actionTime,ballPosition);
            AerialContestPose(actor,actionTime);
            if(actor.action=="control"&&!MatchSimulation.IsBodyControl(actor)){
                var localBall=transform.InverseTransformPoint(ballPosition);
                if(localBall.y<.65f&&new Vector2(localBall.x,localBall.z).magnitude<.85f){
                    float elapsed=Mathf.Clamp(.3f-actionTime,0,.3f);
                    float touch=Mathf.SmoothStep(0,1,elapsed/.08f)*(1-Mathf.SmoothStep(0,1,(elapsed-.19f)/.11f));
                    var side=receivingLeft?"L":"R";var foot=Limb(side).foot;var contact=BootTarget(ballPosition);
                    SolveLeg(side,Vector3.Lerp(foot.position,contact,touch));foot.rotation=transform.rotation;
                }
            }
            PivotFootwork(actor,dt,reset);
            StopStepFootwork(actor,dt,reset,context);
            BodyReceptionPreparation(actor,context);
            FinalBallContacts(actor,actionTime,alpha,ballPosition,context);
            FinalDuelContact(actor,actionTime);
            PinSupportFoot(actor,dt,reset);
            KeepBootsAbovePitch(actor.action=="dive"?body.forward:transform.forward,actor.action=="slide"&&slideHasEntryPose&&MatchSimulation.SlidingDuelDuration-actionTime<.15f);
            HandPose(actor,actionTime,dt,reset,context);
            FinalKeeperDistributionContact(actor,actionTime,ballPosition);
            lastPosition=transform.position;lastRotation=transform.rotation;initialized=true;
        }
        // Appui fixé pendant une préparation de frappe : le pied posé qui bouge le
        // moins reste à sa place sur la pelouse (jambe par IK, limitée par sa portée), puis est relâché en
        // fondu. Le pied qui balaie vers le ballon n'est jamais épinglé.
        const float SupportPinHeight=.12f,SupportPinRise=.08f,SupportPinRelease=.15f; // m (cheville, 1,82 m), s, s
        int pinFoot=-1;float pinWeight;Vector3 pinPoint;
        void PinSupportFoot(Actor actor,float dt,bool reset)
        {
            bool active=MatchSimulation.PreparingFootDelivery(actor); // tacle et contrôle exclus : film fluidity7, l'épingle y aggravait le glissement
            if(reset||dt<=0){pinWeight=0;pinFoot=-1;return;}
            float scale=transform.localScale.y;int best=-1;float bestMove=float.MaxValue;
            if(active)for(int i=0;i<2;i++){var f=Limb(Sides[i]).foot.position;if(f.y>=SupportPinHeight*scale)continue;var d=f-previousFeet[i];d.y=0;if(d.magnitude<bestMove){bestMove=d.magnitude;best=i;}}
            if(best>=0&&best!=pinFoot){pinFoot=best;pinPoint=previousFeet[best];pinWeight=0;}
            if(pinFoot<0)return;
            pinWeight=Mathf.MoveTowards(pinWeight,best>=0?1:0,dt/(best>=0?SupportPinRise:SupportPinRelease));
            if(pinWeight<=0){pinFoot=-1;return;}
            var side=Sides[pinFoot];var foot=Limb(side).foot;var rotation=foot.rotation;var posed=foot.position;
            var target=Vector3.Lerp(posed,new Vector3(pinPoint.x,posed.y,pinPoint.z),pinWeight);
            SolveLeg(side,target);foot.rotation=rotation;
            var reached=foot.position;var miss=reached-target;miss.y=0;if(miss.sqrMagnitude>.0004f)pinPoint=new Vector3(reached.x,pinPoint.y,reached.z); // hors de portée : l'appui suit le corps au lieu de s'étirer
        }
        void SolveLeg(string side,Vector3 target,Vector3 bendPole=default)
        {
            var hip=Limb(side).upperLeg;var knee=Limb(side).lowerLeg;var foot=Limb(side).foot;
            float upper=Vector3.Distance(hip.position,knee.position),lower=Vector3.Distance(knee.position,foot.position);var delta=target-hip.position;float distance=Mathf.Clamp(delta.magnitude,.10f,upper+lower-.005f);var direction=delta.normalized;
            var bend=Vector3.ProjectOnPlane(bendPole.sqrMagnitude>.001f?bendPole:transform.forward,direction).normalized;
            if(bend.sqrMagnitude<.001f)bend=Vector3.ProjectOnPlane(transform.up,direction).normalized;
            float along=(upper*upper+distance*distance-lower*lower)/(2*distance);float lift=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));var desiredKnee=hip.position+direction*along+bend*lift;
            hip.rotation=Quaternion.FromToRotation(knee.position-hip.position,desiredKnee-hip.position)*hip.rotation;
            knee.rotation=Quaternion.FromToRotation(foot.position-knee.position,target-knee.position)*knee.rotation;
        }
        void SolveArm(string side,Vector3 target,Vector3 elbowPole=default)
        {
            var shoulder=Limb(side).upperArm;var elbow=Limb(side).lowerArm;var hand=Limb(side).wrist;float upper=Vector3.Distance(shoulder.position,elbow.position),lower=Vector3.Distance(elbow.position,hand.position);var delta=target-shoulder.position;float distance=Mathf.Clamp(delta.magnitude,.05f,upper+lower-.005f);var direction=delta.normalized;var bend=Vector3.ProjectOnPlane(elbowPole.sqrMagnitude>.001f?elbowPole:body.forward,direction).normalized;float along=(upper*upper+distance*distance-lower*lower)/(2*distance);var desired=shoulder.position+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));shoulder.rotation=Quaternion.FromToRotation(elbow.position-shoulder.position,desired-shoulder.position)*shoulder.rotation;elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,target-elbow.position)*elbow.rotation;
        }
        // Film et audit temoins (nom contenant « sans-fluide ») : memes images sans les corrections d'a-coups de feat/anim-fluide.
        public static bool FluidLayers=true;
        // Bras amene vers une cible avec un poids. Le solveur replace le coude dans son plan par defaut meme quand la cible est le poignet
        // actuel : viser un point intermediaire faisait sauter le bras des que le poids quittait zero (gardien en course : 579 a-coups de
        // plus de 1500 degres/s par match). Ici la cible entiere est resolue, puis les rotations sont melangees a celles de la pose ; a poids 1, meme resultat.
        void SolveArmWeighted(string side,Vector3 target,float weight,Vector3 elbowPole=default)
        {
            var limb=Limb(side);
            if(!FluidLayers){SolveArm(side,Vector3.Lerp(limb.wrist.position,target,weight),elbowPole);return;}
            var shoulder=limb.upperArm.rotation;var elbow=limb.lowerArm.rotation;
            SolveArm(side,target,elbowPole);
            if(weight>=1)return;
            var solvedElbow=limb.lowerArm.rotation;
            limb.upperArm.rotation=Quaternion.Slerp(shoulder,limb.upperArm.rotation,weight);limb.lowerArm.rotation=Quaternion.Slerp(elbow,solvedElbow,weight);
        }
        // Signal du bras (appel de balle, main levee) : le bras part du long du corps vers le haut. Melanger les rotations (SolveArmWeighted) prend le mauvais cote
        // pres de 180 degres (main a 27 m/s, RequestBallAnimationTests) ; la main suit donc une droite et le plan du coude passe de la pose au plan demande avec le poids.
        void SolveArmInPlane(string side,Vector3 target,float weight,Vector3 elbowPole)
        {
            if(!FluidLayers){SolveArm(side,target,elbowPole);return;}
            var limb=Limb(side);var shoulder=limb.upperArm.position;var pose=Vector3.ProjectOnPlane(limb.lowerArm.position-shoulder,target-shoulder).normalized;
            SolveArm(side,target,Vector3.Slerp(pose,Vector3.ProjectOnPlane(elbowPole,target-shoulder).normalized,Mathf.Clamp01(weight)));
        }
        // Jambe amenee vers une cible en gardant le plan de flexion de la pose (genou ou il est deja) au lieu du plan « vers l'avant » par defaut :
        // a correction nulle la pose ne change pas, donc l'entree et la sortie d'un contact ne font plus sauter la cuisse. Le pied atteint la meme cible.
        // Le plan rejoint « vers l'avant » avec le poids du contact : tenu sur la pose jusqu'au bout, il suivait la foulee du sprint et la cuisse tournait pendant le controle.
        void SolveLegInPlane(string side,Vector3 target,float weight)
        {
            if(!FluidLayers){SolveLeg(side,target);return;}
            var leg=Limb(side);var hip=leg.upperLeg.position;var pose=Vector3.ProjectOnPlane(StableKneePole(leg.lowerLeg.position-hip,hip,target),target-hip).normalized;var forward=Vector3.ProjectOnPlane(transform.forward,target-hip).normalized;
            SolveLeg(side,target,Vector3.Slerp(pose,forward,Mathf.Clamp01(weight)));
        }
        void Rotate(string name,float x,float y,float z){if(bones.TryGetValue(name,out var b))b.localRotation=Quaternion.Euler(x,y,z);}
        public static Material Material(Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetFloat("_Smoothness",.16f);return m;}
        static void Dispose(UnityEngine.Object item){if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);}
        void OnDestroy(){DisposeMecanim();ReleasePrint();if(hairStyleMaterial!=null)Dispose(hairStyleMaterial);if(ownedMaterials!=null)foreach(var material in ownedMaterials)Dispose(material);if(glovePalm!=null)Dispose(glovePalm);if(gloveBack!=null)Dispose(gloveBack);}
    }
}


