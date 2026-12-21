using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class LifeMotionTests
    {
        [Test]
        public void GazeFadesIntoTheSprintAndStaysWithinNeckLimits()
        {
            Assert.AreEqual(1,LifeMotion.GazeWeight(0),1e-5f);Assert.AreEqual(0,LifeMotion.GazeWeight(9),1e-5f);
            float previous=1;for(float v=0;v<=9;v+=.25f){float w=LifeMotion.GazeWeight(v);Assert.LessOrEqual(w,previous+1e-6f);previous=w;}
            var behind=LifeMotion.GazeAngles(new Vector3(0,0,-5));Assert.AreEqual(LifeMotion.GazeYawLimit,Mathf.Abs(behind.y),1e-3f,"Un ballon derrière ne retourne pas la tête");
            var above=LifeMotion.GazeAngles(new Vector3(0,40,1));Assert.AreEqual(-LifeMotion.GazePitchUp,above.x,1e-3f);
            var below=LifeMotion.GazeAngles(new Vector3(0,-5,1));Assert.AreEqual(LifeMotion.GazePitchDown,below.x,1e-3f);
        }
        [Test]
        public void BreathingGrowsWithEffortAndPlayersAreOutOfPhase()
        {
            Assert.Greater(LifeMotion.BreathHz(1),LifeMotion.BreathHz(0));Assert.Greater(LifeMotion.BreathDegrees(1),LifeMotion.BreathDegrees(0));
            Assert.Greater(LifeMotion.EffortTarget(7,100),LifeMotion.EffortTarget(0,100));Assert.Greater(LifeMotion.EffortTarget(0,40),LifeMotion.EffortTarget(0,100));
            Assert.AreNotEqual(LifeMotion.BreathOffset(11),LifeMotion.BreathOffset(12));
        }
        static Vector3[] RunStanding(bool life,int fps,out float worst,out float headRelative,out float bearing)
        {
            Assert.IsTrue(PlayerView.MecanimReady,"Les clips capturés sont requis");bool mecanimBefore=PlayerView.UseMecanim;PlayerView.UseMecanim=true;LifeMotion.Enabled=life;var go=new GameObject("Gaze");worst=0;
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="life-gaze",heightCm=182},0,9,Color.blue);
                var actor=new Actor{id="life-gaze",slot=9,action="idle"};var ball=new Vector3(8,.11f,4);
                var context=new PlayerMotionContext{hasSimulationClock=true,simulationClock=100};
                view.Render(actor,1,0,ball,context);
                float previous=Mathf.DeltaAngle(go.transform.eulerAngles.y,view.HeadWorldYaw());
                for(int f=1;f<=fps*3;f++){
                    context.simulationClock=100+Mathf.Floor(f/(float)fps*10)/10;view.Render(actor,1,1f/fps,ball,context);
                    float yaw=Mathf.DeltaAngle(go.transform.eulerAngles.y,view.HeadWorldYaw());if(f>fps/5)worst=Mathf.Max(worst,Mathf.Abs(Mathf.DeltaAngle(previous,yaw))*fps);previous=yaw;
                }
                var local=go.transform.InverseTransformPoint(ball);bearing=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
                headRelative=Mathf.DeltaAngle(go.transform.eulerAngles.y,view.HeadWorldYaw());
                return new[]{view.FootPosition(true),view.FootPosition(false)};
            }finally{Object.DestroyImmediate(go);LifeMotion.Enabled=true;PlayerView.UseMecanim=mecanimBefore;}
        }
        [TestCase(30)][TestCase(60)][TestCase(120)]
        public void StandingPlayerLooksTowardTheBallContinuouslyWithoutMovingTheFeet(int fps)
        {
            var withLife=RunStanding(true,fps,out float worst,out float headRelative,out float bearing);
            var without=RunStanding(false,fps,out float worstWithout,out float headWithout,out _);
            Assert.AreEqual(Mathf.Sign(bearing),Mathf.Sign(headRelative),"La tête se tourne du côté du ballon");
            Assert.Greater(Mathf.Sign(bearing)*(headRelative-headWithout),Mathf.Min(Mathf.Abs(bearing),LifeMotion.GazeYawLimit)*.25f,$"Le regard est visible par rapport au calque coupé (avec {headRelative:F1}, sans {headWithout:F1}, direction {bearing:F1})");
            Assert.LessOrEqual(Mathf.Abs(headRelative),LifeMotion.GazeYawLimit+8,"Amplitude limitée");
            Assert.Less(worst,Mathf.Max(worstWithout,0)+LifeMotion.GazeTurnRate+30,"Aucun à-coup de la tête");
            for(int i=0;i<2;i++)Assert.Less(Vector3.Distance(withLife[i],without[i]),.002f,"Le calque ne déplace pas les appuis");
        }
    }
}
