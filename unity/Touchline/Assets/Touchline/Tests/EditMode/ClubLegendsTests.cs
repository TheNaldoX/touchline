using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public sealed class ClubLegendsTests
    {
        static PlayerStatLine L(string id,string club,int season,int apps,int goals,int assists=0,string group="FW",int cs=0)
            =>new PlayerStatLine{id=id,name="N"+id,club=club,season=season,apps=apps,goals=goals,assists=assists,group=group,cleanSheets=cs};
        [Test] public void OnlyTheClubsSeasonsCountAndTotalsAreSummed()
        {
            var lines=new List<PlayerStatLine>{L("a","c1",1,30,20),L("a","c1",2,30,25),L("a","c2",3,30,30),L("b","c1",1,20,2)};
            var legends=ClubLegends.Compute(lines,"c1");
            var a=legends.First(l=>l.playerId=="a");Assert.That(a.apps,Is.EqualTo(60));Assert.That(a.goals,Is.EqualTo(45));Assert.That(a.seasons,Is.EqualTo(2));
            Assert.That(legends[0].playerId,Is.EqualTo("a"));
        }
        [Test] public void HallOfFameNeedsTheScoreThresholdAndTitlesHelp()
        {
            var lines=new List<PlayerStatLine>{L("a","c1",1,100,40),L("a","c1",2,100,40),L("b","c1",1,60,10)};
            var plain=ClubLegends.Compute(lines,"c1");Assert.That(plain.First(l=>l.playerId=="a").hallOfFame,Is.True);Assert.That(plain.First(l=>l.playerId=="b").hallOfFame,Is.False);
            var withTitles=ClubLegends.Compute(lines,"c1",new Dictionary<string,int>{{"b",25}});Assert.That(withTitles.First(l=>l.playerId=="b").hallOfFame,Is.True);
        }
        [Test] public void GoalkeepersEarnScoreFromCleanSheetsAndTopLimitApplies()
        {
            var lines=Enumerable.Range(0,15).Select(i=>L("p"+i.ToString("D2"),"c1",1,10+i,i)).ToList();lines.Add(L("gk","c1",1,38,0,0,"GK",20));
            Assert.That(ClubLegends.Compute(lines,"c1").Count,Is.EqualTo(10));
            Assert.That(ClubLegends.Compute(lines,"c1",top:100).First(l=>l.playerId=="gk").cleanSheets,Is.EqualTo(20));
            Assert.IsEmpty(ClubLegends.Compute(null,"c1"));Assert.IsEmpty(ClubLegends.Compute(lines,"c1",top:0));
        }
        [Test] public void TiesAreOrderedByIdentifier()
        {
            var lines=new List<PlayerStatLine>{L("z","c1",1,10,1),L("y","c1",1,10,1)};
            Assert.That(ClubLegends.Compute(lines,"c1").Select(l=>l.playerId).ToArray(),Is.EqualTo(new[]{"y","z"}));
        }
    }
}
