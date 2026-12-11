using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Reduction des effectifs trop gros, revenus des championnats ajoutes, historique reel (tools/DbImport, docs/open-data.md).
    public class DbCompleteTests
    {
        static PlayerData P(string id,string pos,float rating,int age,float potential=0)=>new PlayerData{id=id,position=pos,rating=rating,age=age,potential=potential<=0?rating:potential};
        static List<PlayerData> Squad(int n)
        {
            var l=new List<PlayerData>();
            for(int i=0;i<n;i++)l.Add(P("p"+i,i<5?"GB":i<20?"DEF":i<35?"MIL":"ATT",90-i*.5f,i%7==0?19:28,i%7==0?70+i%5:0));
            return l;
        }
        [Test] public void TrimKeepsTargetSizeThreeKeepersAndEveryLine()
        {
            var kept=SquadTrim.Select(Squad(55),new HashSet<string>(),30);
            Assert.AreEqual(30,kept.Count);Assert.GreaterOrEqual(kept.Count(p=>p.Goalkeeper),SquadTrim.Goalkeepers);
            foreach(var g in new[]{"DEF","MIL","ATT"})Assert.GreaterOrEqual(kept.Count(p=>p.position==g),5,g);
        }
        [Test] public void TrimKeepsProtectedPlayersAndTheBestYouth()
        {
            var squad=Squad(55);var weak=squad.Last();var kept=SquadTrim.Select(squad,new HashSet<string>{weak.id},30);
            Assert.IsTrue(kept.Contains(weak));
            Assert.GreaterOrEqual(kept.Count(p=>p.age<=SquadTrim.YouthMaxAge),SquadTrim.Youth);
        }
        [Test] public void TrimIsDeterministicAndLeavesSmallSquadsAlone()
        {
            Assert.AreEqual(SquadTrim.Select(Squad(50),new HashSet<string>(),30).Select(p=>p.id),SquadTrim.Select(Squad(50),new HashSet<string>(),30).Select(p=>p.id));
            Assert.AreEqual(25,SquadTrim.Select(Squad(25),new HashSet<string>(),30).Count);
        }
        [Test] public void LeagueRevenuesFollowStrengthWithMedianNearTheLeagueLevel()
        {
            var clubs=Enumerable.Range(0,16).Select(i=>("c"+i,80f-i,false)).ToList();clubs.Add(("res",50f,true));
            var r=LeagueRevenueModel.Revenues(10e6,clubs);
            Assert.Greater(r["c0"],r["c1"]);Assert.Greater(r["c1"],r["c15"]);
            Assert.AreEqual(10e6*2.45,r["c0"],10e6*.05);Assert.AreEqual(10e6*.41,r["c15"],10e6*.03);
            Assert.AreEqual(4e6,r["res"],1000);
        }
    }
}
