using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    // Buteur qui marche : avant, aucun geste entre 0,7 et 1,5 m/s. Le poing leve est pose sur les jambes de la marche.
    public class WalkingCelebrationTests
    {
        [TestCase(30)] [TestCase(60)]
        public void WalkingScorerRaisesAFistAndKeepsWalking(int fps)
        {
            bool before=PlayerView.UseMecanim;var root=new GameObject("Walking scorer");
            try{
                PlayerView.UseMecanim=true;var view=root.AddComponent<PlayerView>();view.Build(new PlayerData{id="walking-scorer",heightCm=182},0,9,Color.blue);
                Assert.IsTrue(PlayerView.MecanimReady&&PlayerView.WalkReady);
                var actor=new Actor{id="walking-scorer",slot=9,action="run"};float dt=1f/fps,highestHand=0,highestLow=0,restHand=0;
                float time=0,clock=0; // pas du moteur de 0,1 s, image interpolee : la vitesse affichee vaut bien 1,1 m/s
                void Step(PlayerMotionContext context){
                    actor.velocity=new Point(0,1.1f);time+=dt;
                    while(clock+MatchSimulation.Step<=time+1e-4f){clock+=MatchSimulation.Step;actor.previous=actor.position;actor.position=actor.previous+actor.velocity*MatchSimulation.Step;}
                    view.Render(actor,Mathf.Clamp01((time-clock)/MatchSimulation.Step),dt,default,context);
                }
                float Hand()=>Mathf.Max(view.Bone("wrist.L").position.y,view.Bone("wrist.R").position.y);
                for(int frame=0;frame<fps;frame++){Step(new PlayerMotionContext());restHand=Mathf.Max(restHand,Hand());}
                Assert.AreEqual(0,view.WalkingCelebrationWeight,"No layer outside a celebration");
                for(int frame=0;frame<=Mathf.RoundToInt(2.2f*fps);frame++){
                    Step(new PlayerMotionContext{reaction=2,reactionTime=frame*dt});
                    Assert.IsNull(view.MecanimGestureClip,"The walker keeps its locomotion: no full-body gesture");
                    if(frame*dt<1)continue;
                    highestHand=Mathf.Max(highestHand,Hand());
                    highestLow=Mathf.Max(highestLow,Mathf.Min(view.FootPosition(true).y,view.FootPosition(false).y));
                }
                Assert.Greater(view.WalkingCelebrationWeight,.99f,"Upper-body celebration fully weighted");
                Assert.Greater(highestHand,restHand+.5f,"A fist goes up while walking");
                Assert.Greater(view.WalkWeight,.99f,"Legs still walk");
                Assert.Less(highestLow,.20f,"One foot stays on the ground");
                for(int frame=0;frame<fps;frame++)Step(new PlayerMotionContext());
                Assert.AreEqual(0,view.WalkingCelebrationWeight,"Layer removed after the celebration");
                Assert.Less(Hand(),restHand+.1f,"Arms back to the walk");
            }finally{PlayerView.UseMecanim=before;Object.DestroyImmediate(root);}
        }
    }
}
