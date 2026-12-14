using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Tenues 2026-27 (format, couverture, repli) et partenariats négociables.
    public class SponsorshipTests
    {
        static readonly string[] Patterns={"uni","rayures","cerceaux","moitie","bandes-epaules","diagonale","manches"};
        static readonly string[] TopFive={"fra.1","eng.1","esp.1","ita.1","ger.1"};
        static KitCatalogFile File()=>JsonUtility.FromJson<KitCatalogFile>(Resources.Load<TextAsset>("Data/kits-2026-27").text);
        Database db;Career c;

        [SetUp] public void Setup()
        {
            KitCatalog.Shared=new KitCatalog(File());
            string Team(int i)=>i/24==0?"176":"c"+(i/24);
            db=new Database{leagues=new[]{new LeagueData{id="fra.1",name="L1"},new LeagueData{id="fra.2",name="L2",tier=2}},
                clubs=Enumerable.Range(0,8).Select(i=>new ClubData{id=i==0?"176":"c"+i,name=i==0?"Marseille":"Club "+i,league=i<4?"fra.1":"fra.2",country="France",color="#ffffff",stadium="Stade Vélodrome",playable=true,annualRevenue=84000000+i*1000000}).ToArray(),
                players=Enumerable.Range(0,8*24).Select(i=>new PlayerData{id="p"+i,name="Alex "+i,team=Team(i),age=24,position=i%24==0||i%24==12?"GB":i%24<8?"DEF":i%24<16?"MIL":"ATT",positions=new[]{i%24==0||i%24==12?"GK":i%24<8?"CB":i%24<16?"CM":"ST"},rating=65,potential=80,value=100000,wage=500,fitness=100,morale=75,attributes=new[]{new AttributeValue{key="shortPassing",value=65},new AttributeValue{key="sprintSpeed",value=65}}}).ToArray()};
            c=new Career{club="176"};c.lineup=Career.Select(db,c.club,c.tactic);c.EnsureWorld(db);
        }
        [TearDown] public void TearDown(){KitCatalog.Shared=null;}

        [Test] public void KitFileUsesFactualTextAndValidColoursOnly()
        {
            var text=Resources.Load<TextAsset>("Data/kits-2026-27").text;
            StringAssert.DoesNotContain(".png",text);StringAssert.DoesNotContain(".svg",text);StringAssert.DoesNotContain("\"logo\"",text);
            var file=File();Assert.AreEqual("2026-27",file.season);Assert.Greater(file.kits.Length,150);
            var hex=new Regex("^#[0-9A-F]{6}$");
            foreach(var k in file.kits){
                StringAssert.Contains("http",k.source,k.clubId);StringAssert.Contains("consulté",k.source,k.clubId);
                foreach(var spec in new[]{k.home,k.away,k.goalkeeper}){
                    CollectionAssert.Contains(Patterns,spec.pattern,k.clubId);
                    foreach(var col in new[]{spec.primary,spec.secondary,spec.accent,spec.shorts,spec.socks,spec.numberColor,spec.sponsorTextColor})Assert.IsTrue(hex.IsMatch(col),k.clubId+" "+col);
                }
                Assert.IsNotNull(file.facts.FirstOrDefault(f=>f.clubId==k.clubId),k.clubId);
            }
            Assert.AreEqual(file.kits.Length,file.kits.Select(k=>k.clubId).Distinct().Count());
        }

        [Test] public void EveryTopFiveLeagueClubHasSourcedKits()
        {
            var all=Resources.Load<TextAsset>("Data/database").text;int from=all.IndexOf("\"clubs\":[",StringComparison.Ordinal),to=all.IndexOf("\"players\":[",from,StringComparison.Ordinal);var raw=all.Substring(from,(to>from?to:all.Length)-from);var catalog=new KitCatalog(File());
            var ids=Regex.Matches(raw,"\\{\"id\":\"(\\d+)\",\"league\":\"([a-z]{3}\\.1)\"").Cast<Match>().Where(m=>TopFive.Contains(m.Groups[2].Value)).Select(m=>m.Groups[1].Value).Distinct().ToArray();
            Assert.GreaterOrEqual(ids.Length,90);
            var missing=ids.Where(id=>!catalog.IsSourced(id)).ToArray();
            Assert.IsEmpty(missing,"Clubs sans tenue sourcée : "+string.Join(",",missing));
        }

        [Test] public void UnknownClubFallsBackToClubColourAndIsMarkedEstimated()
        {
            var catalog=new KitCatalog(File(),new[]{new ClubData{id="x",color="c8102e"}});
            var k=catalog.Get("x");Assert.AreEqual("#C8102E",k.home.primary);StringAssert.StartsWith("estimé",k.source);Assert.AreEqual("#FFFFFF",k.away.primary);
            Assert.IsNull(catalog.Get("176").third,"Un third absent du fichier ne doit pas devenir un maillot blanc par défaut.");
            Assert.AreEqual("#FFFFFF",catalog.Get("176").home.primary);Assert.AreEqual("CMA CGM",catalog.Get("176").home.sponsorText);
        }

        [Test] public void CareerStartsWithRealCurrentPartnersAndShowsThemOnTheShirt()
        {
            Assert.AreEqual("CMA CGM",Career.SponsorBrandName(c.ActiveSponsor(SponsorSlots.Shirt)));
            Assert.AreEqual("Puma",Career.SponsorBrandName(c.ActiveSponsor(SponsorSlots.Kit)));
            Assert.AreEqual("CMA CGM",c.CurrentKits(db).home.sponsorText);
            Assert.IsTrue(c.world.sponsors.Where(d=>d.status=="offer").All(d=>d.sector!=SponsorBrands.Alcohol),"Loi Évin : aucune marque d'alcool pour un club français.");
            Assert.IsTrue(c.world.sponsors.Any(d=>d.slot==SponsorSlots.Boards&&d.status=="offer"),"Un emplacement libre reçoit une offre.");
            CollectionAssert.Contains(c.MatchBannerTexts(db,new Fixture{home="176",away="c1"}),"CMA CGM");
        }

        [Test] public void StartingContractsAreNeutralForTheBudget()
        {
            long implicitShare=SponsorSlots.All.Where(s=>c.ActiveSponsor(s)!=null).Sum(s=>SponsorMarket.ReferenceValue(s,c.life.revenue));
            long paid=c.world.sponsors.Where(d=>d.status=="signed").Sum(d=>d.annual);
            Assert.That(paid,Is.InRange(implicitShare*85/100,implicitShare*115/100));
        }

        [Test] public void SignedSlotIsLockedUntilTheRenewalWindowThenIncumbentProposesRenewal()
        {
            var shirt=c.ActiveSponsor(SponsorSlots.Shirt);shirt.until=c.life.day+400;Assert.IsTrue(c.SponsorSlotLocked(SponsorSlots.Shirt));
            shirt.until=c.life.day+SponsorMarket.RenewalWindowDays-10;Assert.IsFalse(c.SponsorSlotLocked(SponsorSlots.Shirt));
            c.SponsorMonth(db);
            var renewal=c.world.sponsors.Single(d=>d!=shirt&&d.slot==SponsorSlots.Shirt&&d.status=="offer"&&d.incumbent);
            Assert.AreEqual("CMA CGM",Career.SponsorBrandName(renewal));Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Renouvellement proposé")));
            int i=c.world.sponsors.IndexOf(renewal);c.NegotiateSponsor(i,renewal.annual,renewal.years,0,0,0,false);c.SignSponsor(i);
            Assert.AreEqual(shirt.until,renewal.startDay,"Le renouvellement commence à l'échéance du contrat en cours.");
            Assert.AreSame(shirt,c.ActiveSponsor(SponsorSlots.Shirt));Assert.IsTrue(c.SponsorSlotLocked(SponsorSlots.Shirt));
        }

        [Test] public void BrandAcceptsWithinBudgetCountersOrWithdrawsBeyond()
        {
            var d=new CommercialDeal{ceiling=1000000,preferredYears=3,years=3};
            Assert.AreEqual(SponsorVerdict.Accept,SponsorMarket.Evaluate(d,900000,3,0,0,0,false,2,0).verdict);
            Assert.AreEqual(SponsorVerdict.Withdraw,SponsorMarket.Evaluate(d,1500000,3,0,0,0,false,2,0).verdict);
            var counter=SponsorMarket.Evaluate(d,1500000,3,0,0,0,false,2,.99f);
            Assert.AreEqual(SponsorVerdict.Counter,counter.verdict);Assert.LessOrEqual(counter.asking,1000000);
            Assert.AreEqual(SponsorVerdict.Accept,SponsorMarket.Evaluate(d,1050000,3,0,0,0,true,2,0).verdict,"Accorder l'exclusivité augmente le budget.");
            Assert.Less(SponsorMarket.Evaluate(d,1500000,1,0,0,0,false,2,.99f).asking,counter.asking,"Une durée éloignée du souhait coûte.");
            Assert.Greater(SponsorMarket.PreviewRisk(d,2000000,3,0,0,0,false,2),SponsorMarket.PreviewRisk(d,1200000,3,0,0,0,false,2));
        }

        [Test] public void ValuesFollowClubSizeAndReputation()
        {
            long small=SponsorMarket.FairValue(SponsorSlots.Shirt,10000000,50,1,1.4f),real=SponsorMarket.FairValue(SponsorSlots.Shirt,1161000000,95,1,1.4f);
            Assert.That(real,Is.InRange(70000000L,110000000L),"Real Madrid : ordre de grandeur de l'accord Emirates.");
            Assert.That(small,Is.InRange(300000L,700000L));
            Assert.Greater(SponsorMarket.FairValue(SponsorSlots.Shirt,84000000,80,1,1.4f),SponsorMarket.FairValue(SponsorSlots.Shirt,84000000,40,1,1.4f));
            Assert.Greater(SponsorMarket.FairValue(SponsorSlots.Kit,1161000000,95,1,1.4f),100000000L,"Équipementier des géants : plus de 100 M€.");
        }

        [Test] public void RealRulesFilterBrands()
        {
            var pl=new ClubData{id="359",league="eng.1",country="Angleterre"};var bet=SponsorBrands.Find("bet365");
            Assert.IsFalse(SponsorBrands.Eligible(bet,SponsorSlots.Shirt,pl,2));Assert.IsTrue(SponsorBrands.Eligible(bet,SponsorSlots.Sleeve,pl,2));
            Assert.IsFalse(SponsorBrands.Eligible(SponsorBrands.Find("Heineken"),SponsorSlots.Boards,new ClubData{id="160",country="France"},1));
            Assert.IsTrue(SponsorBrands.Eligible(SponsorBrands.Find("Corsica Linea"),SponsorSlots.Shirt,new ClubData{id="176",country="France"},2));
            Assert.IsFalse(SponsorBrands.Eligible(SponsorBrands.Find("Corsica Linea"),SponsorSlots.Shirt,new ClubData{id="160",country="France"},2));
            Assert.IsFalse(SponsorBrands.Eligible(SponsorBrands.Find("Nike"),SponsorSlots.Shirt,pl,1));
        }

        [Test] public void SeasonBonusesAndSeededOffersAreReproducible()
        {
            var other=new Career{club="176"};other.lineup=Career.Select(db,other.club,other.tactic);other.EnsureWorld(db);
            Assert.AreEqual(string.Join(";",c.world.sponsors.Select(d=>d.name+d.annual)),string.Join(";",other.world.sponsors.Select(d=>d.name+d.annual)));
            foreach(var d in c.world.sponsors){d.bonusTitle=d.bonusEurope=d.bonusSurvival=0;d.relegationRelease=false;}
            var shirt=c.ActiveSponsor(SponsorSlots.Shirt);shirt.bonusTitle=1;shirt.bonusEurope=10;shirt.bonusSurvival=100;long cash=c.life.cash;
            var table=c.Table("fra.1");int rank=table.FindIndex(t=>t.club=="176")+1;
            c.SponsorSeasonEnd(db);Assert.AreEqual(cash+(rank==1?1:0)+(rank<=Career.EuropeRankMax?10:0)+(rank<=table.Count-3?100:0),c.life.cash);
        }

        [Test] public void TerminationCostsAnIndemnityAndFreesTheSlot()
        {
            var kit=c.ActiveSponsor(SponsorSlots.Kit);long cost=c.SponsorTerminationCost(kit);Assert.Greater(cost,0);c.life.cash=cost*2;
            c.TerminateSponsor(c.world.sponsors.IndexOf(kit));Assert.IsNull(c.ActiveSponsor(SponsorSlots.Kit));Assert.AreEqual(cost,c.life.cash);
        }
    }
}
