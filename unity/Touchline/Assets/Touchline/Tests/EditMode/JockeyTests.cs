using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Cadrage du porteur (MatchJockey) : le presseur se tient a distance loin de son but et ne colle plus au porteur.
    public class JockeyTests
    {
        [Test] public void StandOffShrinksWithPressingAndVanishesNearTheGoal()
        {
            float neutral=MatchSimulation.JockeyStandDistance(.5f,60),high=MatchSimulation.JockeyStandDistance(1f,60),low=MatchSimulation.JockeyStandDistance(0f,60);
            Assert.AreEqual(MatchSimulation.JockeyDistance,neutral,.001f);
            Assert.Less(high,neutral);Assert.Greater(low,neutral);
            Assert.AreEqual(0,MatchSimulation.JockeyStandDistance(.5f,MatchSimulation.JockeyDangerNear),"contact dans la zone de tir");
            Assert.AreEqual(0,MatchSimulation.JockeyStandDistance(.5f,10));
            float mid=MatchSimulation.JockeyStandDistance(.5f,(MatchSimulation.JockeyDangerNear+MatchSimulation.JockeyDangerFar)/2);
            Assert.Greater(mid,0);Assert.Less(mid,neutral);
        }
        // Sur un match : part du temps ou le porteur de champ a un adversaire de champ a moins de 2 m, hors de la zone de but (JockeyDangerFar).
        // Sur ce match : 41,6 % sans le cadrage, 35,9 % avec (`tools/Calibration --jockey-match`, TUNE=JockeyEnabled=0 pour le temoin).
        [Test,Category("Slow")] public void CarrierIsNotShadowedAtArmsLengthAwayFromGoal()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var career=new Career{club="176"};career.lineup=Career.Select(db,career.club,career.tactic);
            int steps=0,close=0;bool engaged=false;
            // Six matchs : sur un seul, la part varie de 31 a 40 % selon la graine et la plateforme (les matchs divergent) ; 36,4 % sur 16 matchs (`--jockey-match 16`).
            for(uint seed=731;seed<737;seed++){var s=MatchSimulation.Create(db,career,"160",seed);var m=s.State;
            while(!m.finished){
                if(m.halfTime){s.ResumeHalf();continue;}
                s.Advance(.1);
                if(m.phase!="play"||m.ball.owner==null)continue;
                Actor o=null;foreach(var a in m.actors)if(a.id==m.ball.owner)o=a;
                if(o==null||o.slot==0)continue;
                float goalX=-s.Direction(1-o.side)*52.5f;if(Point.Distance(o.position,new Point(goalX,0))<MatchSimulation.JockeyDangerFar)continue;
                float nearest=1e9f;foreach(var a in m.actors){if(a.sentOff||a.side==o.side||a.slot==0)continue;nearest=Mathf.Min(nearest,Point.Distance(a.position,o.position));if(a.pressCommit>0)engaged=true;}
                steps++;if(nearest<2)close++;
            }}
            Assert.Greater(steps,12000);
            Assert.IsTrue(engaged,"un presseur s'engage au contact au moins une fois");
            Assert.Less(close/(float)steps,.39f,"porteur avec un adversaire a moins de 2 m : "+close+" / "+steps);
        }
    }
}
