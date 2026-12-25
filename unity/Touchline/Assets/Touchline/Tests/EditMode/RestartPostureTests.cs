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
        Database db;bool spread;
        [SetUp] public void Setup(){spread=MatchSimulation.RestartSpreadEnabled;MatchSimulation.RestartSpreadEnabled=true;db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);}
        MatchSimulation Sim(){var career=new Career{club="176"};career.lineup=Career.Select(db,career.club,career.tactic);return MatchSimulation.Create(db,career,"160",731);}
        static float Gap(float a,float b){float d=(float)((a-b)*180/Math.PI);while(d>180)d-=360;while(d<-180)d+=360;return Math.Abs(d);}
        [TearDown] public void Restore(){MatchSimulation.RestartSpreadEnabled=spread;}
        [Test] public void TakersFaceTheirTargetAndNobodySharesASpot()
        {
            var s=Sim();var m=s.State;int kicks=0,late=0;
            while(!m.finished){
                if(m.halfTime){s.ResumeHalf();continue;}
                bool stopped=m.restart>0;var angles=m.actors.Select(a=>s.RestartLookPoint(a,out var look)?(float)Math.Atan2(look.x-a.position.x,look.z-a.position.z):a.angle).ToArray();string phase=m.phase;
                if(stopped&&m.restart<.25f&&phase!="goal"&&phase!="kickoff")for(int i=0;i<22;i++)for(int j=i+1;j<22;j++){var a=m.actors[i];var b=m.actors[j];
                    if(a.velocity.Length<.5f&&b.velocity.Length<.5f&&!a.sentOff&&!b.sentOff&&!MatchSimulation.GroundedAction(a)&&!MatchSimulation.GroundedAction(b))if(Point.Distance(a.position,b.position)<=.4f)Assert.Fail(phase+" "+m.clock+" : "+i+" et "+j);}
                s.Advance(.1);
                if(!stopped||m.restart>0||m.phase!="play")continue;
                int k=Array.FindIndex(m.actors,a=>(a.action=="kick"||a.action=="throw")&&a.id==m.ball.from);if(k<0)continue;
                kicks++;if(Gap(m.actors[k].angle,angles[k])>60)late++;
                if(phase=="kickoff")Assert.Less(Gap(m.actors[k].angle,angles[k]),20,"engagement "+m.clock);
            }
            Assert.Greater(kicks,10);Assert.LessOrEqual(late,kicks/10,"tireurs non tournés vers leur cible");
        }
    }
}
