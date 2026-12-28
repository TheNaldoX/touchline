using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    public class WalkClipTests
    {
        [Test]
        public void GaitKeepsItsStateBetweenTheTwoThresholds()
        {
            Assert.AreEqual(1,PlayerView.WalkTarget(0,1.2f),"A slow player walks");
            Assert.AreEqual(0,PlayerView.WalkTarget(1,2.6f),"A fast player jogs");
            Assert.AreEqual(1,PlayerView.WalkTarget(1,1.9f),"A walker keeps walking inside the band");
            Assert.AreEqual(0,PlayerView.WalkTarget(0,1.9f),"A jogger keeps jogging inside the band");
        }
        // Le cycle de marche (base CMU) doit etre importe en Humanoid ; sinon le joueur lent retombe sur le trot au ralenti.
        [Test]
        public void WalkCycleIsImportedAsHumanoid()=>Assert.IsTrue(PlayerView.WalkReady,"Resources/Animations/CMU/Walk Forward.fbx is not a Humanoid clip");
        [TestCase(30)] [TestCase(60)]
        public void SlowPlayerWalksWithOneFootOnTheGround(int fps)
        {
            bool before=PlayerView.UseMecanim;var root=new GameObject("Walker");
            try{
                PlayerView.UseMecanim=true;var view=root.AddComponent<PlayerView>();view.Build(new PlayerData{id="walker",heightCm=182},0,9,Color.blue);
                Assert.IsTrue(PlayerView.MecanimReady&&PlayerView.WalkReady);
                var actor=new Actor{id="walker",slot=9,action="run"};float highestLow=0,leftPeak=0,rightPeak=0;
                for(int frame=0;frame<=fps*4;frame++){
                    actor.velocity=new Point(0,1.3f);actor.previous=actor.position;actor.position+=actor.velocity/fps;
                    view.Render(actor,1,1f/fps,default,new PlayerMotionContext{hasSimulationClock=true,simulationClock=100+frame/(float)fps});
                    if(frame<fps)continue; // entree dans l'allure
                    float left=view.FootPosition(true).y,right=view.FootPosition(false).y;
                    highestLow=Mathf.Max(highestLow,Mathf.Min(left,right));leftPeak=Mathf.Max(leftPeak,left);rightPeak=Mathf.Max(rightPeak,right);
                }
                Assert.Greater(view.WalkWeight,.99f,"Walk fully weighted at 1.3 m/s");
                Assert.Less(highestLow,.17f,"A walker never has both feet off the ground");
                Assert.Greater(leftPeak,.13f,"Left foot swings");Assert.Greater(rightPeak,.13f,"Right foot swings");
            }finally{PlayerView.UseMecanim=before;Object.DestroyImmediate(root);}
        }
    }
}
