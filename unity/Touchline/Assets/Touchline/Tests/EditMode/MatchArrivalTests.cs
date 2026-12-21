using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Lot « match naturel » 2 : déplacements de soutien sans pompage.
    public class MatchArrivalTests
    {
        [Test] public void CruiseFactorStaysWithinTheSpreadAndDiffersBetweenPlayers()
        {
            var factors=Enumerable.Range(0,200).Select(i=>MatchSimulation.CruiseFactor("p-"+i)).ToArray();
            Assert.GreaterOrEqual(factors.Min(),1-MatchSimulation.CruiseSpread-.0001f);Assert.LessOrEqual(factors.Max(),1+MatchSimulation.CruiseSpread+.0001f);
            Assert.Greater(factors.Max()-factors.Min(),MatchSimulation.CruiseSpread,"les joueurs n'ont pas tous la même vitesse de croisière");
            Assert.AreEqual(MatchSimulation.CruiseFactor("x"),MatchSimulation.CruiseFactor("x"),"stable pour un joueur");
        }
        [Test] public void JogCeilingGrowsWithDistance()
        {
            Assert.AreEqual(MatchSimulation.JogBase,MatchSimulation.JogCeiling(0),1e-4f);
            Assert.Greater(MatchSimulation.JogCeiling(12),MatchSimulation.JogCeiling(2));
            Assert.Less(MatchSimulation.JogCeiling(2),5f,"un petit ajustement de position se fait au trot");
        }
        [Test] public void SupportPlayersRarelySprintOverShortDistances()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var clubs=db.clubs.Where(c=>c.playable).Take(2).ToArray();var career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);
            var sim=MatchSimulation.Create(db,career,clubs[1].id,9,2700);
            int support=0,fast=0;
            for(int tick=0;tick<3000;tick++){sim.Advance(.1);if(tick<300||sim.State.restart>0)continue;
                for(int i=0;i<22;i++){var a=sim.State.actors[i];if(a.slot==0||a.sentOff||a.intent!="support")continue;if(Point.Distance(sim.MovementTarget(i),a.position)>3f)continue;support++;if(a.velocity.Length>6.5f)fast++;}}
            Assert.Greater(support,500);Assert.Less(fast/(double)support,.03,"près de sa destination, un joueur en soutien ne sprinte pas");
        }
    }
}
