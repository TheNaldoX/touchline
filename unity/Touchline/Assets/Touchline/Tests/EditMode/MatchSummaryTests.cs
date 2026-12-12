using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class MatchSummaryTests
    {
        static MatchState Match()
        {
            var m=new MatchState{away="opp",periodSeconds=2700,clock=5400,venueSide=1};
            m.score[0]=2;m.score[1]=1;m.shots[0]=14;m.shots[1]=6;m.metrics[0].xg=1.8f;m.metrics[1].xg=.7f;m.metrics[0].shotsOnTarget=6;m.metrics[1].shotsOnTarget=2;
            m.metrics[0].possessionSeconds=3000;m.metrics[1].possessionSeconds=1000;
            for(int i=0;i<22;i++)m.used.Add((i<11?"h":"a")+i);
            m.events.Add(new MatchEvent{kind="goal",side=0,player="h9",assist="h8",time=23*60+10});
            m.events.Add(new MatchEvent{kind="goal",side=1,player="a9",time=50*60});
            m.events.Add(new MatchEvent{kind="goal",side=0,player="a3",text="but contre son propre but",time=80*60}); // côté 0 marque : l'auteur est adverse
            return m;
        }
        static string Name(string id)=>"N"+id;
        static string Group(string id)=>"MF";
        [Test] public void BuildsScorersTeamStatsAndPlayerOfTheMatch()
        {
            var s=MatchSummaries.Build(Match(),Name,Group,10,"ligue1");
            Assert.AreEqual(2,s.goalsFor);Assert.AreEqual(1,s.goalsAgainst);Assert.IsFalse(s.home);Assert.AreEqual("V",s.Result);
            Assert.AreEqual(75,s.possessionFor);Assert.AreEqual(90,s.minutesPlayed);
            Assert.AreEqual(new[]{"Nh9 23'","Na3 80' (c.s.c.)"},s.scorers.ToArray());
            Assert.AreEqual(new[]{"Na9 50'"},s.opponentScorers.ToArray());
            Assert.AreEqual("h9",s.motm);Assert.AreEqual("Nh9",s.motmName);
        }
        [Test] public void KeepsOnlyTheLatestSummaries()
        {
            var all=new List<MatchSummary>();
            for(int i=0;i<MatchSummaries.Keep+5;i++)MatchSummaries.Add(all,new MatchSummary{day=i});
            Assert.AreEqual(MatchSummaries.Keep,all.Count);Assert.AreEqual(5,all[0].day);
        }
    }
}
