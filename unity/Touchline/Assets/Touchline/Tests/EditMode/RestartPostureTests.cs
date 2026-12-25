using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Tenue pendant les arrêts de jeu : tireur tourné vers sa cible, places distinctes.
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
    }
}
