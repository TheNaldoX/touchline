using System.IO;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Historique de carriere : lieu de naissance, club de formation, cartons, tableau saison par saison (Core/PlayerCareerTable.cs, Core/RealCareerHistory.cs).
    public class PlayerCareerTests
    {
        [Test] public void BirthPlaceFormationAndCardsRoundTrip()
        {
            string text=RealCareerHistory.Encode("5",new RealTransfer[0],new[]{new RealSeason{season="21/22",club="B",apps=30,goals=4,assists=7,minutes=2500,yellows=5,reds=1}},"Marseille","France","Marseille")
                +RealCareerHistory.Encode("6",new RealTransfer[0],new RealSeason[0]);
            var h=new RealCareerHistory(text);var c=h.Find("5");
            Assert.AreEqual("Marseille",c.birthPlace);Assert.AreEqual("France",c.birthCountry);Assert.AreEqual("Marseille",c.formationClub);
            Assert.AreEqual(5,c.seasons[0].yellows);Assert.AreEqual(1,c.seasons[0].reds);Assert.AreEqual("Marseille (France)",PlayerCareerTable.BirthLine(c));
            var none=h.Find("6");Assert.AreEqual("",none.birthPlace);Assert.AreEqual("",none.formationClub);Assert.AreEqual("",PlayerCareerTable.BirthLine(none));
        }
        [Test] public void OldFormatSeasonLinesStillRead()
        {
            var c=new RealCareerHistory("P\t9\nS\t20/21\tX\t10\t1\t2\t900\n").Find("9");
            Assert.AreEqual(10,c.seasons[0].apps);Assert.AreEqual(0,c.seasons[0].yellows);Assert.AreEqual("",c.formationClub);
        }
        [Test] public void CareerTableGroupsByClubAndKeepsGameSeasonsAfterRealOnes()
        {
            var real=new[]{new RealSeason{season="24/25",club="A",apps=30,goals=10,assists=3,minutes=2500,yellows=2},new RealSeason{season="23/24",club="A",apps=20,goals=5,assists=1,minutes=1500}};
            var game=new[]{new PlayerStatLine{id="p",club="c1",season=2026,apps=10,goals=2,assists=1,minutes=800,yellows=1,ratingSum=70f}};
            var blocks=PlayerCareerTable.Build(real,game,id=>id=="c1"?"B":id,out var total);
            Assert.AreEqual(2,blocks.Count);Assert.AreEqual("A",blocks[0].club);Assert.AreEqual(50,blocks[0].total.apps);Assert.AreEqual("2023–2024",blocks[0].rows[0].season);
            Assert.AreEqual("B",blocks[1].club);Assert.AreEqual(7f,blocks[1].rows[0].Rating,.001f);Assert.IsFalse(blocks[1].rows[0].real);
            Assert.AreEqual(60,total.apps);Assert.AreEqual(17,total.goals);Assert.AreEqual(3,total.yellows);
        }
        [Test] public void EmptyCareerGivesNoBlocks()
        {
            Assert.AreEqual(0,PlayerCareerTable.Build(null,null,id=>id,out var total).Count);Assert.AreEqual(0,total.apps);
        }
        [Test] public void ArchiveRowKeepsCardsAndReadsOldRows()
        {
            var l=new PlayerStatLine{id="p",club="c",group="MF",season=2027,apps=20,minutes=1700,goals=3,assists=4,yellows=6,reds=1,ratingSum=140f};
            var back=AiStatCodec.ReadArchive(AiStatCodec.WriteArchive(l));Assert.AreEqual(6,back.yellows);Assert.AreEqual(1,back.reds);Assert.AreEqual(4,back.assists);
            var old=AiStatCodec.ReadArchive("2026|p|c|MF|20|1700|3|4|0|70|0");Assert.AreEqual(0,old.yellows);Assert.AreEqual(20,old.apps);
        }
        [Test] public void ShippedHistoryFileHasOriginsWhereTheSourceDocumentsThem()
        {
            string path=Path.Combine(Application.dataPath,"Touchline","Resources","Data","career-history.bytes");
            Assert.IsTrue(File.Exists(path));var h=RealCareerHistory.FromGzip(File.ReadAllBytes(path));
            Assert.Greater(h.Count,10000);int withPlace=0,withForm=0,sample=0;
            foreach(var id in new[]{"8198","28003","418560","342229","132098"}){var c=h.Find(id);if(c==null)continue;sample++;if(c.birthPlace.Length>0)withPlace++;if(c.formationClub.Length>0)withForm++;}
            Assert.Greater(sample,0);Assert.GreaterOrEqual(withPlace,1);
        }
    }
}
