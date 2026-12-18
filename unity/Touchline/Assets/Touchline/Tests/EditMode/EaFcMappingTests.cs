using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Mapping EA SPORTS FC 27 -> modele du jeu, potentiel, salaires, appariements (tools/DbImport, docs/open-data.md).
    public class EaFcMappingTests
    {
        static EaFcRow Row(int overall=80,string pos="ST",string birth="2000-01-01",int level=70)
        {
            var r=new EaFcRow{id="1",first="Jean",last="Dupont",overall=overall,position=pos,alternates="CF LW",club="X",league="L",nationality="France",foot="Left",birth=birth};
            foreach(var (key,col) in EaFcMapping.Direct)r.stat[col]=level;
            r.stat["attacking_finishing"]=95;r.stat["goalkeeping_diving"]=10;return r;
        }
        [Test] public void MapsAllFortyAttributeKeysFromTheirEaColumns()
        {
            var at=EaFcMapping.Attributes(Row());
            Assert.AreEqual(40,at.Length);Assert.AreEqual(40,at.Select(a=>a.key).Distinct().Count());
            Assert.AreEqual(95,at.Single(a=>a.key=="finishing").value);Assert.AreEqual(10,at.Single(a=>a.key=="gkDiving").value);
            Assert.AreEqual(70,at.Single(a=>a.key=="sprintSpeed").value);Assert.AreEqual(70,at.Single(a=>a.key=="pac").value);
            foreach(var k in new[]{"acceleration","ballControl","defensiveAwareness","freeKickAccuracy","gkPositioning","phy","sho","pas","dri","def"})Assert.IsTrue(at.Any(a=>a.key==k),k);
        }
        [Test] public void RatingIsTheEaOverallClampedToTheGameScale()
        {
            Assert.AreEqual(91f,EaFcMapping.RatingFrom(Row(91)));Assert.AreEqual(94f,EaFcMapping.RatingFrom(Row(97)));Assert.AreEqual(30f,EaFcMapping.RatingFrom(Row(12)));
        }
        [Test] public void AttributesStayInRangeAndFlatteningKeepsTheRelativeProfile()
        {
            var old=EaFcMapping.AttributeSlope;
            try
            {
                EaFcMapping.AttributeSlope=.5f;var at=EaFcMapping.Attributes(Row(80));
                Assert.IsTrue(at.All(a=>a.value>=5&&a.value<=99));
                Assert.Greater(at.Single(a=>a.key=="finishing").value,at.Single(a=>a.key=="sprintSpeed").value);
                Assert.AreEqual(10,at.Single(a=>a.key=="gkDiving").value,"Les attributs de gardien ne sont pas recentres.");
            }
            finally{EaFcMapping.AttributeSlope=old;}
        }
        [TestCase("GK","GB")][TestCase("CB","DEF")][TestCase("RWB","DEF")][TestCase("CDM","MIL")][TestCase("CAM","MIL")][TestCase("LM","MIL")][TestCase("LW","ATT")][TestCase("ST","ATT")]
        public void PositionGroups(string ea,string group)=>Assert.AreEqual(group,EaFcMapping.Group(ea));
        [Test] public void PositionsPutThePrimaryFirstAndKeepAlternatesOnce()
        {
            CollectionAssert.AreEqual(new[]{"ST","CF","LW"},EaFcMapping.Positions(Row()));
            Assert.AreEqual("Gauche",EaFcMapping.Foot("Left"));Assert.AreEqual("2000-01-31",EaFcMapping.IsoDate("31-01-2000"));Assert.AreEqual("",EaFcMapping.IsoDate(""));
        }
        [Test] public void PotentialNeverBelowRatingAndIsDeterministic()
        {
            for(int age=16;age<=40;age++)
            {
                float a=PotentialModel.Compute("p1",72,age,"fra.1",1,0),b=PotentialModel.Compute("p1",72,age,"fra.1",1,0);
                Assert.AreEqual(a,b);Assert.GreaterOrEqual(a,72f);Assert.LessOrEqual(a,PotentialModel.MaxPotential);
            }
            Assert.AreEqual(80f,PotentialModel.Compute("p2",80,31,"eng.1",1,0));
        }
        [Test] public void YoungHighValuePlayersGetHighPotentialAndOldOnesDoNot()
        {
            float cheap=PotentialModel.Compute("y",64,18,"fra.1",1,500000),dear=PotentialModel.Compute("y",64,18,"fra.1",1,40000000);
            Assert.Greater(dear,cheap+5);Assert.GreaterOrEqual(dear,78f);
            Assert.AreEqual(PotentialModel.Compute("o",70,28,"fra.1",1,0),PotentialModel.Compute("o",70,28,"fra.1",1,90000000),"Pas de bonus de valeur apres 26 ans.");
            Assert.Greater(PotentialModel.Compute("a",65,18,"fra.1",1,0),PotentialModel.Compute("a",65,26,"fra.1",1,0));
            Assert.GreaterOrEqual(PotentialModel.Compute("z",65,19,"eng.1",1,0)+.01f,PotentialModel.Compute("z",65,19,"jpn.1",1,0));
        }
        [Test] public void WagesGrowWithRatingAndFollowClubRevenue()
        {
            Assert.Less(WageModel.Raw(65,0),WageModel.Raw(80,0));Assert.Less(WageModel.Raw(75,1000000),WageModel.Raw(75,60000000));
            PlayerData P(string id,float r,long v)=>new PlayerData{id=id,rating=r,value=v};
            var squad=new[]{P("a",85,90000000),P("b",70,8000000),P("c",60,500000)};
            WageModel.ScaleSquad(squad,400000000);long rich=squad.Sum(p=>p.wage);
            var poor=new[]{P("a",85,90000000),P("b",70,8000000),P("c",60,500000)};WageModel.ScaleSquad(poor,40000000);
            Assert.Greater(rich,poor.Sum(p=>p.wage));Assert.Greater(squad[0].wage,squad[1].wage);Assert.Greater(squad[1].wage,squad[2].wage);
            Assert.IsTrue(squad.Concat(poor).All(p=>p.wage>=WageModel.MinWage));
        }
        [Test] public void NameAndClubMatchingHandleAbbreviationsAndAccents()
        {
            Assert.AreEqual(3,NameMatch.Compat("Kylian Mbappé","Kylian Mbappe"));Assert.GreaterOrEqual(NameMatch.Compat("Kylian Mbappé Lottin","Mbappé"),1);
            Assert.GreaterOrEqual(NameMatch.Compat("Vinicius Junior","Vini Junior"),1);Assert.AreEqual(0,NameMatch.Compat("Paul Pogba","Luka Modric"));
            Assert.Greater(ClubNameMatch.Similarity("Man Utd","Manchester United"),.9f);Assert.Greater(ClubNameMatch.Similarity("Brighton","Brighton & Hove Albion"),.7f);
            Assert.Greater(ClubNameMatch.Similarity("Paris SG","Paris Saint-Germain"),.9f);Assert.Less(ClubNameMatch.Similarity("Real Madrid","Real Betis"),.8f);
            Assert.Less(ClubNameMatch.Similarity("Arsenal","Liverpool"),.1f);
        }
        [Test] public void TransfermarktMatchNeedsExactBirthDateAndAcceptsOnlyCompatibleNames()
        {
            var idx=new TmIndex(new[]{new TmProfile{id="1",name="Kylian Mbappé",birth="1998-12-20",club="Real Madrid",citizenship="France,Cameroon",value=180000000},
                new TmProfile{id="2",name="Karim Benzema",birth="1998-12-20",club="Al-Ittihad",citizenship="France"}});
            Assert.AreEqual("1",idx.Find("Kylian Mbappé Lottin","1998-12-20","Real Madrid","France").id);
            Assert.IsNull(idx.Find("Kylian Mbappé","1998-12-21","Real Madrid","France"));
            Assert.IsNull(idx.Find("Someone Else","1998-12-20","Chelsea","Brazil"));
        }
        [Test] public void ProvenanceLabelNamesEaAndTransfermarktOnlyWhenTheValueComesFromIt()
        {
            var both=ProvenanceLabels.Assessment(new PlayerProvenance{ratingProvider="EA SPORTS",ratingEdition="FC 27",valueUrl="https://www.transfermarkt.com/-/profil/spieler/1"},100);
            StringAssert.Contains("Notes : EA SPORTS FC 27 (jeu de données communautaire), valeurs et carrières : Transfermarkt (jeu de données salimt/football-datasets)",both);
            var eaOnly=ProvenanceLabels.Assessment(new PlayerProvenance{ratingProvider="EA SPORTS",ratingEdition="FC 27"},100);
            StringAssert.DoesNotContain("Transfermarkt",eaOnly);
        }
        [Test] public void ContractAndInjuryConversions()
        {
            Assert.AreEqual("2028-06-30",TmMerge.ContractUntil("2028-06-30",2027));Assert.AreEqual("",TmMerge.ContractUntil("2026-06-30",2027));Assert.AreEqual("",TmMerge.ContractUntil("",2027));
            Assert.AreEqual(0f,TmMerge.InjuryProneness(-1));Assert.AreEqual(1f,TmMerge.InjuryProneness(25),.001f);
            Assert.AreEqual(1.6f,TmMerge.InjuryProneness(500));Assert.AreEqual(.6f,TmMerge.InjuryProneness(0));
        }
    }

    // Invariants de la base apres importation EA + Transfermarkt.
    public class EaTmDatabaseTests
    {
        static Database Db()=>JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
        [Test, Category("Slow")] public void EveryPlayerHasCoherentRatingPotentialValueWageAndAttributes()
        {
            var db=Db();
            foreach(var p in db.players)
            {
                Assert.GreaterOrEqual(p.potential,p.rating,p.id);Assert.Greater(p.value,0,p.id);Assert.Greater(p.wage,0,p.id);
                Assert.GreaterOrEqual(p.attributes.Length,31,p.id);if(p.id.StartsWith("ea-"))Assert.AreEqual(40,p.attributes.Length,p.id);Assert.IsTrue(p.attributes.All(a=>a.value>=0&&a.value<=99),p.id);
            }
        }
        [Test, Category("Slow")] public void StarsCarryEaRatingTransfermarktValueAndNationalCaps()
        {
            var db=Db();var haaland=db.players.Where(p=>p.name=="Erling Haaland").OrderByDescending(p=>p.rating).First();
            Assert.AreEqual(91,haaland.rating);Assert.IsFalse(string.IsNullOrEmpty(haaland.tmId));Assert.Greater(haaland.value,100000000);Assert.Greater(haaland.caps,30);
            StringAssert.Contains("Transfermarkt",haaland.valueSource);
        }
        [Test, Category("Slow")] public void EaPlayersAreAddedWithTheirSourceAndUniqueIds()
        {
            var db=Db();var ea=db.players.Where(p=>p.id.StartsWith("ea-")).ToArray();
            Assert.Greater(ea.Length,1000);Assert.AreEqual(db.players.Length,db.players.Select(p=>p.id).Distinct().Count());
            Assert.IsTrue(ea.All(p=>p.source.Contains("EA SPORTS")&&!string.IsNullOrEmpty(p.birthDate)&&(p.team=="free"||db.clubs.Any(c=>c.id==p.team))));
        }
        [Test, Category("Slow")] public void LeagueAveragesFollowTheStrengthOrderOfTheLeagues()
        {
            var db=Db();var club=db.clubs.ToDictionary(c=>c.id);
            float Avg(string l)=>db.players.Where(p=>club.TryGetValue(p.team,out var c)&&c.league==l).Average(p=>p.rating);
            Assert.Greater(Avg("eng.1"),Avg("fra.1"));Assert.Greater(Avg("fra.1"),Avg("fra.2"));Assert.Greater(Avg("eng.1"),Avg("eng.2"));Assert.Greater(Avg("eng.2"),Avg("eng.4"));
        }
    }
}
