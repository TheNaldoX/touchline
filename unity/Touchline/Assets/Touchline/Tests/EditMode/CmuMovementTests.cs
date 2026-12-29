using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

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
