using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    // Deplacement capture de la base CMU : virage a 90 degres en course.
    public class CmuMovementTests
    {
        // Quart de tour en course : meme scenario que le film proto (cap change d'un coup, vitesse constante).
        static string TurnClip(float speed,float turn)
        {
            bool before=PlayerView.UseMecanim,enabled=PlayerView.CmuTurnEnabled;var root=new GameObject("Turner");string seen=null;
            try{
                PlayerView.UseMecanim=true;PlayerView.CmuTurnEnabled=true;var view=root.AddComponent<PlayerView>();view.Build(new PlayerData{id="turner",heightCm=182},0,9,Color.blue);
                Assert.IsTrue(PlayerView.MecanimReady);
                var actor=new Actor{id="turner",slot=9,action="run",velocity=new Point(0,speed)};float clock=0;const int Fps=30;
                for(int frame=0;frame<Fps*2;frame++){
                    float t=frame/(float)Fps;
                    while(clock+MatchSimulation.Step<=t+1e-4f){
                        clock+=MatchSimulation.Step;actor.previous=actor.position;float heading=(clock<1f?0:turn)*Mathf.Deg2Rad;
                        actor.angle=heading;actor.velocity=new Point(Mathf.Sin(heading),Mathf.Cos(heading))*speed;actor.position=actor.previous+actor.velocity*MatchSimulation.Step;
                    }
                    view.Render(actor,Mathf.Clamp01((t-clock)/MatchSimulation.Step),frame==0?0:1f/Fps,default,default);
                    if(view.MecanimGestureClip!=null&&seen==null)seen=view.MecanimGestureClip;
                }
            }finally{PlayerView.UseMecanim=before;PlayerView.CmuTurnEnabled=enabled;Object.DestroyImmediate(root);}
            return seen;
        }

        [TestCase(-90f)] [TestCase(90f)]
        public void QuarterTurnAtRunningPacePlaysTheCapturedTurn(float turn)
        {
            string clip=TurnClip(3.2f,turn);
            Assert.IsNotNull(clip,"A 90 degree turn at 3.2 m/s is a turn gesture");
            StringAssert.StartsWith("Run Turn 90",clip);
        }

        [Test]
        public void QuarterTurnAtSprintKeepsTheSprintTurn()
        {
            string clip=TurnClip(6f,90);
            Assert.IsTrue(clip==null||!clip.StartsWith("Run Turn 90"),"Above 4.5 m/s the captured jog turn is not used: "+clip);
        }
    }
}
