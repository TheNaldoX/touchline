using NUnit.Framework;
using Touchline.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Touchline.Tests
{
    // Deplacements captures de la base CMU : arret de course, virage a 90 degres, pas chasses.
    public class CmuMovementTests
    {
        [Test]
        public void StopClipTimeFollowsTheCaptureSpeed()
        {
            Assert.AreEqual(0,PlayerView.RunStopTimeFor(4.2f),1e-4f,"Faster than the capture: start of the clip");
            Assert.AreEqual(2f,PlayerView.RunStopTimeFor(0),1e-4f,"Standing: the capture has stopped");
            float last=-1;
            for(float speed=4.4f;speed>=0;speed-=.05f){float time=PlayerView.RunStopTimeFor(speed);Assert.GreaterOrEqual(time,last-1e-4f,"Clip time never goes back while braking");last=time;}
        }

        // Le moteur avance par pas de 0,1 s ; l'affichage interpole a 30 images par seconde, comme en match.
        static string Brake(float decel,out bool ended)
        {
            bool before=PlayerView.UseMecanim,stop=PlayerView.CmuStopEnabled;var root=new GameObject("Runner");string seen=null;ended=false;
            try{
                PlayerView.UseMecanim=true;PlayerView.CmuStopEnabled=true;var view=root.AddComponent<PlayerView>();view.Build(new PlayerData{id="runner",heightCm=182},0,9,Color.blue);
                Assert.IsTrue(PlayerView.MecanimReady);
                var actor=new Actor{id="runner",slot=9,action="run",velocity=new Point(0,4.2f)};float clock=0;const int Fps=30;
                for(int frame=0;frame<Fps*6;frame++){
                    float t=frame/(float)Fps;
                    while(clock+MatchSimulation.Step<=t+1e-4f){
                        clock+=MatchSimulation.Step;actor.previous=actor.position;
                        float speed=clock<1f?4.2f:Mathf.Max(0,actor.velocity.Length-decel*MatchSimulation.Step);
                        actor.velocity=new Point(0,speed);actor.action=speed>0?"run":"idle";actor.position=actor.previous+actor.velocity*MatchSimulation.Step;
                    }
                    view.Render(actor,Mathf.Clamp01((t-clock)/MatchSimulation.Step),frame==0?0:1f/Fps,default,default);
                    if(view.RunStopActive)seen=view.MecanimGestureClip;
                }
                ended=!view.RunStopActive;
            }finally{PlayerView.UseMecanim=before;PlayerView.CmuStopEnabled=stop;Object.DestroyImmediate(root);}
            return seen;
        }

        [Test]
        public void HardBrakePlaysTheCapturedStopThenReleasesIt()
        {
            string clip=Brake(6f,out bool ended);
            Assert.IsNotNull(clip,"A runner braking at 6 m/s2 plays the captured stop");
            StringAssert.StartsWith("Run Stop",clip);
            Assert.IsTrue(ended,"The stop gesture is over once the player stands");
        }

        [Test]
        public void GentlePaceChangeKeepsTheLocomotionLoops()=>Assert.IsNull(Brake(1.5f,out _),"A placement pace change (1.5 m/s2) is not a stop gesture");

        // DIAGNOSTIC TEMPORAIRE : pose brute des clips sur l'avatar (hauteurs, inclinaisons), puis en jeu.
        [Test]
        public void DiagnosticClipPoses()
        {
            var root=new GameObject("Diag");var text=new System.Text.StringBuilder();
            try{
                var view=root.AddComponent<PlayerView>();view.Build(new PlayerData{id="diag",heightCm=182},0,9,Color.blue);
                var animator=view.RigRoot.gameObject.GetComponent<Animator>();if(animator==null)animator=view.RigRoot.gameObject.AddComponent<Animator>();
                animator.avatar=view.HumanoidAvatar();animator.applyRootMotion=false;
                var clips=new System.Collections.Generic.List<AnimationClip>();clips.AddRange(Resources.LoadAll<AnimationClip>("Animations/CMU"));clips.AddRange(Resources.LoadAll<AnimationClip>("Animations/Mixamo"));
                string Pose(){
                    Transform B(HumanBodyBones b)=>animator.GetBoneTransform(b);
                    var hips=B(HumanBodyBones.Hips).position;var head=B(HumanBodyBones.Head).position;var lf=B(HumanBodyBones.LeftFoot);var rf=B(HumanBodyBones.RightFoot);var lt=B(HumanBodyBones.LeftToes);var rt=B(HumanBodyBones.RightToes);
                    float Pitch(Transform foot,Transform toe)=>toe==null?999:Mathf.Asin(Mathf.Clamp((toe.position-foot.position).normalized.y,-1,1))*Mathf.Rad2Deg;
                    var spine=head-hips;float lean=Mathf.Atan2(new Vector2(spine.x,spine.z).magnitude,spine.y)*Mathf.Rad2Deg;
                    return System.FormattableString.Invariant($"hips {hips.y:F2} head {head.y:F2} lean {lean:F0} headZ {head.z-hips.z:F2} footY {lf.position.y:F2}/{rf.position.y:F2} toeY {(lt?lt.position.y:-1):F2}/{(rt?rt.position.y:-1):F2} toePitch {Pitch(lf,lt):F0}/{Pitch(rf,rt):F0} body {view.RigRoot.localPosition.y:F2}");
                }
                foreach(var name in new[]{"Walk Forward","Jog Forward","Run Stop","Run Turn 90","Shuffle Strafe","Shot Instep B"}){
                    var clip=clips.Find(c=>c.name==name);if(clip==null){text.AppendLine(name+" ABSENT");continue;}
                    var settings=UnityEditor.AnimationUtility.GetAnimationClipSettings(clip);
                    text.AppendLine(System.FormattableString.Invariant($"{name} len {clip.length:F2} human {clip.humanMotion} loop {settings.loopTime} keepOri {settings.keepOriginalOrientation} keepY {settings.keepOriginalPositionY} bakeRot {settings.loopBlendOrientation} bakeY {settings.loopBlendPositionY} level {settings.level:F2} oriOffset {settings.orientationOffsetY:F1}"));
                    foreach(bool ik in new[]{false,true}){
                        var graph=UnityEngine.Playables.PlayableGraph.Create("diag");graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                        var output=UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"d",animator);var playable=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);playable.SetApplyFootIK(ik);output.SetSourcePlayable(playable);
                        foreach(float u in new[]{0f,.5f,.95f}){view.RigRoot.localPosition=Vector3.zero;view.RigRoot.localRotation=Quaternion.identity;playable.SetTime(clip.length*u);graph.Evaluate(0);text.AppendLine($"  ik {ik} u {u:F2} : {Pose()}");}
                        graph.Destroy();
                    }
                }
                // En jeu : pas chasses a 2,4 m/s, puis marche a 1,3 m/s.
                foreach(var (label,velocity) in new[]{("jeu pas chasses",new Point(2.4f,0)),("jeu marche",new Point(0,1.3f)),("jeu trot",new Point(0,2.6f))}){
                    var actor=new Actor{id="diag",slot=9,action="run",velocity=velocity};float clock=0;view.ResetPresentation();
                    for(int frame=0;frame<75;frame++){
                        float t=frame/30f;
                        while(clock+MatchSimulation.Step<=t+1e-4f){clock+=MatchSimulation.Step;actor.previous=actor.position;actor.position=actor.previous+actor.velocity*MatchSimulation.Step;}
                        view.Render(actor,Mathf.Clamp01((t-clock)/MatchSimulation.Step),frame==0?0:1f/30,default,default);
                        if(frame>=60&&frame%5==0)text.AppendLine($"  {label} image {frame} : {Pose()} | {view.MotionDiagnostics}");
                    }
                }
            }finally{Object.DestroyImmediate(root);}
            TestContext.Out.WriteLine(text.ToString());Assert.Fail("diagnostic");
        }
    }
}
