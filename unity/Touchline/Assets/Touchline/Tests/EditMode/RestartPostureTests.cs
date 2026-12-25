using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Tenue pendant les arrêts de jeu : tireur tourné vers sa cible, places distinctes ; allure affichée (DisplayPace).
    public class RestartPostureTests
    {
        Database db;
        [SetUp] public void Setup(){db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);}
        MatchSimulation Sim(){var career=new Career{club="176"};career.lineup=Career.Select(db,career.club,career.tactic);return MatchSimulation.Create(db,career,"160",731,2700);}
        static float Gap(float a,float b){float d=(float)((a-b)*180/Math.PI);while(d>180)d-=360;while(d<-180)d+=360;return Math.Abs(d);}
        [Test] public void TakersFaceTheirTargetAndNobodySharesASpotOverAMatch()
        {
            var s=Sim();var m=s.State;int kicks=0;
            while(!m.finished){
                if(m.halfTime){s.ResumeHalf();continue;}
                bool stopped=m.restart>0;var angles=m.actors.Select(a=>a.angle).ToArray();string phase=m.phase;
                if(stopped&&m.restart<.25f)for(int i=0;i<22;i++)for(int j=i+1;j<22;j++){var a=m.actors[i];var b=m.actors[j];
                    if(!a.sentOff&&!b.sentOff&&!MatchSimulation.GroundedAction(a)&&!MatchSimulation.GroundedAction(b))Assert.Greater(Point.Distance(a.position,b.position),.4f,phase+" "+m.clock+" : "+i+" et "+j);}
                s.Advance(.1);
                if(!stopped||m.restart>0||m.phase!="play")continue;
                int k=Array.FindIndex(m.actors,a=>(a.action=="kick"||a.action=="throw")&&a.id==m.ball.from);if(k<0)continue;
                kicks++;Assert.Less(Gap(m.actors[k].angle,angles[k]),100,phase+" "+m.clock);
                if(phase=="kickoff")Assert.Less(Gap(m.actors[k].angle,angles[k]),20,"engagement "+m.clock);
            }
            Assert.Greater(kicks,30);
        }
        [Test] public void DisplayPaceHasNoLagAtConstantSpeedAndReturnsToTheEngineNearTheBall()
        {
            var pace=new DisplayPace();const float dt=1f/30;var v=new Point(5,0);var p=new Point();pace.Advance(p,v,1,dt);
            for(int i=0;i<90;i++){p+=v*dt;pace.Advance(p,v,1,dt);}
            Assert.Less(pace.Offset.Length,.1f);
            float peak=0;for(int i=0;i<30;i++){v=new Point(Math.Max(1,v.x-8*dt),0);p+=v*dt;peak=Math.Max(peak,pace.Advance(p,v,1,dt).Length);}
            Assert.Greater(peak,.2f);Assert.Less(peak,3f);
            for(int i=0;i<45;i++){p+=v*dt;pace.Advance(p,v,0,dt);}
            Assert.AreEqual(0,pace.Offset.Length,.02f);
        }
        [Test] public void DisplayPaceIsExactDuringGesturesAndCarrying()
        {
            var far=new Point(40,0);
            foreach(var action in new[]{"kick","tackle","control","header","slide","dive"})Assert.AreEqual(0,DisplayPace.Freedom(new Actor{slot=5,action=action},far));
            Assert.AreEqual(0,DisplayPace.Freedom(new Actor{slot=5,action="run",intent="carry"},far));Assert.AreEqual(0,DisplayPace.Freedom(new Actor{slot=0,action="run"},far));
            Assert.AreEqual(1,DisplayPace.Freedom(new Actor{slot=5,action="run",intent="support"},far));
        }
    }
}
