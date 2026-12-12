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
        [Test] public void RealCareerHistoryRoundTripsAndFindsOnePlayerAmongMany()
        {
            string text=RealCareerHistory.Encode("10",new[]{new RealTransfer{date="2020-07-01",from="A",to="B",fee=5000000,type="Transfer"}},new[]{new RealSeason{season="20/21",club="B",apps=30,goals=4,assists=7,minutes=2500}})
                +RealCareerHistory.Encode("11",new RealTransfer[0],new[]{new RealSeason{season="21/22",club="C",apps=1,goals=0,assists=0,minutes=0}});
            var h=new RealCareerHistory(text);var c=h.Find("10");
            Assert.AreEqual(2,h.Count);Assert.AreEqual(1,c.transfers.Count);Assert.AreEqual(5000000,c.transfers[0].fee);Assert.AreEqual("B",c.transfers[0].to);
            Assert.AreEqual(1,c.seasons.Count);Assert.AreEqual(2500,c.seasons[0].minutes);Assert.AreEqual(7,c.seasons[0].assists);
            Assert.AreEqual(0,h.Find("11").transfers.Count);Assert.AreEqual("C",h.Find("11").seasons[0].club);Assert.IsNull(h.Find("12"));Assert.IsNull(h.Find(null));
        }
        [Test] public void RealCareerHistoryReadsGzipAndToleratesEmptyInput()
        {
            string text=RealCareerHistory.Encode("7",new[]{new RealTransfer{date="2019-01-01",from="X",to="Y",fee=0,type="Loan"}},new RealSeason[0]);
            byte[] gz;using(var ms=new System.IO.MemoryStream()){using(var z=new System.IO.Compression.GZipStream(ms,System.IO.Compression.CompressionMode.Compress)){var b=System.Text.Encoding.UTF8.GetBytes(text);z.Write(b,0,b.Length);}gz=ms.ToArray();}
            Assert.AreEqual("Loan",RealCareerHistory.FromGzip(gz).Find("7").transfers[0].type);Assert.AreEqual(0,RealCareerHistory.FromGzip(null).Count);
        }
    }
}
