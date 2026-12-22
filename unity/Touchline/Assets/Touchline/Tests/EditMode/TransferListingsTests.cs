using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Liste des transferts et des prêts des clubs IA : règles, invariants, déterminisme, exécution.
    public sealed class TransferListingsTests
    {
        Database db;Career c;
        static string[] Pos(int i)=>new[]{i==0||i==13?"GK":i<10?"CB":i<20?"CM":"ST"};
        // Huit clubs de 27 joueurs répartis dans deux championnats ; c0 est dirigé.
        Database MakeDb()=>new Database{leagues=new[]{new LeagueData{id="fra.1",name="L1"},new LeagueData{id="fra.2",name="L2",tier=2}},
            clubs=Enumerable.Range(0,8).Select(i=>new ClubData{id="c"+i,name="Club "+i,league=i<4?"fra.1":"fra.2",playable=true,annualRevenue=40000000+i*2000000}).ToArray(),
            players=Enumerable.Range(0,8*27).Select(i=>{int k=i%27;return new PlayerData{id="p"+i,name="Alex "+i,team="c"+(i/27),age=19+k%14,position=k==0||k==13?"GB":k<10?"DEF":k<20?"MIL":"ATT",positions=Pos(k),rating=48+(26-k)*1.1f+(i/27)%3,potential=75,value=300000+(26-k)*120000,wage=900+(26-k)*150,fitness=100,morale=75,
                attributes=new[]{new AttributeValue{key="shortPassing",value=65},new AttributeValue{key="sprintSpeed",value=65}}};}).ToArray()};
        Career MakeCareer(Database d,int year=2026,int month=6,int dayOfMonth=16){var k=new Career{club="c0"};k.lineup=Career.Select(d,k.club,k.tactic);k.EnsureWorld(d);k.world.year=year;k.life.day=(int)(new DateTime(year,month,dayOfMonth)-Career.Epoch).TotalDays;k.world.transferListings.Clear();k.world.listingDone.Clear();k.world.listingStats.Clear();return k;}
        [SetUp] public void Setup(){db=MakeDb();c=MakeCareer(db);}
        static string Signature(Career k)=>string.Join("|",k.world.transferListings.OrderBy(l=>l.player,StringComparer.Ordinal).Select(l=>l.player+":"+l.club+":"+l.loan+":"+l.reason+":"+l.asking+":"+l.loanEndDay+":"+l.wagePercent));

        [Test] public void StagesAreDeterministic()
        {
            var db2=MakeDb();var c2=MakeCareer(db2);
            c.ListingStageForTests(db,"2026-E/open");c2.ListingStageForTests(db2,"2026-E/open");
            Assert.That(c.world.transferListings.Count,Is.GreaterThan(0));Assert.AreEqual(Signature(c),Signature(c2));
        }
        [Test] public void ReloadedWorldMakesTheSameDecisions()
        {
            var db2=MakeDb();var c2=MakeCareer(db2);
            foreach(var d in new[]{db,db2})foreach(var p in d.players.Where(p=>p.team!="c0"))p.value=20000;
            for(int i=0;i<30;i++){
                c.life.day++;c2.life.day++;c.TransferListDayForTests(db);c2.TransferListDayForTests(db2);
                if(i==12)c2.world=UnityEngine.JsonUtility.FromJson<CareerWorld>(UnityEngine.JsonUtility.ToJson(c2.world));
            }
            Assert.That(c.world.transferListings.Count,Is.GreaterThan(0));Assert.AreEqual(Signature(c),Signature(c2));
            CollectionAssert.AreEqual(db.players.Select(p=>p.team).ToArray(),db2.players.Select(p=>p.team).ToArray());
        }
        [Test] public void ListingsRespectCapsAndNeverTouchStars()
        {
            foreach(var stage in new[]{"open","mid","panic"})c.ListingStageForTests(db,"2026-E/"+stage);
            foreach(var g in c.world.transferListings.GroupBy(l=>l.club)){
                Assert.That(g.Count(l=>!l.loan),Is.LessThanOrEqualTo(TransferListRules.MaxSalePerClubWindow),g.Key);
                Assert.That(g.Count(l=>l.loan),Is.LessThanOrEqualTo(TransferListRules.MaxLoanPerClubWindow),g.Key);
                var ordered=db.Squad(g.Key).OrderByDescending(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).Select(p=>p.id).ToList();
                var top=db.Squad(g.Key).OrderByDescending(p=>p.value).ThenBy(p=>p.id,StringComparer.Ordinal).Take(3).Select(p=>p.id).ToList();
                foreach(var l in g){Assert.That(ordered.IndexOf(l.player),Is.GreaterThanOrEqualTo(TransferListRules.StarRanks),"étoile listée");CollectionAssert.DoesNotContain(top,l.player);}
                Assert.That(db.Squad(g.Key).Count-g.Count(),Is.GreaterThanOrEqualTo(TransferListRules.MinSquadAfterListing));
            }
            Assert.IsFalse(c.world.transferListings.Any(l=>l.club=="c0"),"le club géré n'est pas listé par l'IA");
        }
        [Test] public void SurplusAtOnePositionIsListed()
        {
            foreach(var p in db.Squad("c3").Where(p=>p.position=="MIL").Take(8)){p.positions=new[]{"ST"};p.position="ATT";p.rating=50;}
            c.ListingStageForTests(db,"2026-E/open");
            var forwards=db.Squad("c3").Where(p=>p.position=="ATT").Select(p=>p.id).ToList();
            Assert.That(c.world.transferListings.Any(l=>l.club=="c3"&&forwards.Contains(l.player)&&(l.reason==TransferListRules.ReasonSurplus||l.reason==TransferListRules.ReasonDepth)),"un attaquant en surnombre est proposé");
        }
        [Test] public void FinanciallyStrainedClubListsItsHighestWages()
        {
            var a=c.world.aiAccounts.Single(x=>x.club=="c4");a.operatingDebt=40000000*3;foreach(var p in db.Squad("c4").OrderBy(p=>p.rating).Take(3)){p.wage=60000;p.age=27;}
            c.ListingStageForTests(db,"2026-E/open");
            var listed=c.world.transferListings.Where(l=>l.club=="c4"&&l.reason==TransferListRules.ReasonFinance).ToList();
            Assert.That(listed.Count,Is.InRange(1,2));
        }
        [Test] public void BlockedYoungstersGetLoanListingsWithCoherentTerms()
        {
            foreach(var p in db.Squad("c2").OrderBy(p=>p.rating+p.development).Skip(3).Take(4)){p.age=19;p.potential=90;c.world.contracts.Add(new Employment{player=p.id,club="c2",until=c.life.day+900,wage=p.wage});}
            c.ListingStageForTests(db,"2026-E/open");
            var loans=c.world.transferListings.Where(x=>x.club=="c2"&&x.loan&&x.reason==TransferListRules.ReasonYouth).ToList();Assert.That(loans.Count,Is.InRange(1,TransferListRules.MaxLoanPerClubWindow),string.Join(",",c.world.transferListings.Where(x=>x.club=="c2").Select(x=>x.player+"/"+x.reason+"/"+x.loan+"/"+db.Find(x.player).age)));
            foreach(var l in loans){Assert.That(l.wagePercent,Is.InRange(40,60));Assert.That(l.loanEndDay,Is.GreaterThan(c.life.day+27));Assert.That(l.loanEndDay,Is.LessThan(c.life.day+366));Assert.That(l.optionFee,Is.GreaterThan(0));}
        }
        [Test] public void AskingPriceIsCoherent()
        {
            long v=10000000;
            Assert.That(TransferListRules.AskingPrice(v,25,1500,20000,false,0),Is.InRange(v*.95,v*1.05));
            Assert.Less(TransferListRules.AskingPrice(v,25,150,20000,false,0),TransferListRules.AskingPrice(v,25,1500,20000,false,0),"contrat court : remise");
            Assert.Less(TransferListRules.AskingPrice(v,34,1500,20000,false,0),TransferListRules.AskingPrice(v,28,1500,20000,false,0),"âge : remise");
            Assert.Greater(TransferListRules.AskingPrice(v,25,1500,20000,false,1),TransferListRules.AskingPrice(v,25,1500,20000,false,-.5f),"demande : prime");
            Assert.GreaterOrEqual(TransferListRules.AskingPrice(1,25,1500,1,false,0),25000);
            long cut=TransferListRules.CutPrice(v,v);Assert.Less(cut,v);Assert.GreaterOrEqual(TransferListRules.CutPrice(v*3/10,v),v*3/10);
            foreach(var l in Enumerable.Empty<TransferListing>())Assert.Fail();
        }
        [Test] public void ListedPlayersAreSoldAndAccountsBalance()
        {
            foreach(var p in db.players.Where(p=>p.team!="c0"))p.value=20000;   // acheteurs solvables
            // Trois clubs plus faibles (acheteurs) et des vétérans coûteux à céder ailleurs.
            foreach(var p in db.players.Where(p=>p.team=="c5"||p.team=="c6"||p.team=="c7"))p.rating-=16;
            foreach(var t in new[]{"c1","c2","c3","c4"})foreach(var p in db.Squad(t).OrderByDescending(p=>p.rating).Skip(16).Take(3)){p.age=33;p.wage=6000;}
            c.ListingStageForTests(db,"2026-E/open");int listed=c.world.transferListings.Count(l=>!l.loan);Assert.That(listed,Is.GreaterThan(0));
            for(int i=0;i<70;i++){c.life.day++;c.ListingMarketForTests(db);}
            var sold=c.world.transferListings.Where(l=>l.status==1).ToList();
            foreach(var l in sold){var p=db.Find(l.player);Assert.AreEqual(l.buyer,p.team);Assert.AreNotEqual(l.club,p.team);}
            long fees=c.world.aiTransfers.Sum(t=>t.fee);
            Assert.AreEqual(fees,c.world.aiAccounts.Sum(a=>a.ledger.Where(e=>e.label.StartsWith("Vente IA")).Sum(e=>e.amount)));
            Assert.AreEqual(-fees,c.world.aiAccounts.Sum(a=>a.ledger.Where(e=>e.label.StartsWith("Recrutement IA")).Sum(e=>e.amount)));
            foreach(var t in db.clubs)Assert.That(db.Squad(t.id).Count,Is.GreaterThanOrEqualTo(20),t.id);
        }
        [Test] public void LoansGoToAdaptedNonRivalClubs()
        {
            foreach(var p in db.players.Where(p=>p.team!="c0"))p.value=20000;
            var young=db.Squad("c1").OrderBy(p=>p.rating+p.development).First();young.age=19;young.potential=90;young.rating=50;
            c.world.contracts.Add(new Employment{player=young.id,club="c1",until=c.life.day+900,wage=young.wage});
            c.ListingStageForTests(db,"2026-E/open");var l=c.world.transferListings.FirstOrDefault(x=>x.club=="c1"&&x.loan);Assert.NotNull(l);young=db.Find(l.player);
            for(int i=0;i<60&&l.Active;i++){c.life.day++;c.ListingMarketForTests(db);}
            if(l.status==2){
                var host=db.clubs.First(t=>t.id==l.buyer);var owner=db.clubs.First(t=>t.id=="c1");
                Assert.AreNotEqual(owner.league,host.league,"pas de prêt vers un rival du même championnat");
                Assert.AreEqual(l.buyer,young.team);var e=c.world.contracts.First(x=>x.player==young.id);Assert.AreEqual("c1",e.parent);Assert.AreEqual(l.loanEndDay,e.loanUntil);
                float level=db.Squad(host.id).Where(p=>p.id!=young.id).Select(p=>p.rating+p.development).OrderByDescending(v=>v).Take(11).Average();
                Assert.That(young.rating+young.development,Is.InRange(level-4,level+8),"niveau d'accueil adapté");
            }
        }
        [Test] public void ListingsLeaveWhenPlayerMovesAndExpireAfterWindow()
        {
            c.ListingStageForTests(db,"2026-E/open");var l=c.world.transferListings.First();
            db.Find(l.player).team="free";c.life.day=l.until+1;c.TransferListDayForTests(db);
            Assert.IsFalse(l.Active);Assert.IsNull(c.ListingFor(l.player));
        }
        [Test] public void ListingsSurviveJsonRoundTrip()
        {
            c.ListingStageForTests(db,"2026-E/open");string json=UnityEngine.JsonUtility.ToJson(c.world);var back=UnityEngine.JsonUtility.FromJson<CareerWorld>(json);
            Assert.AreEqual(c.world.transferListings.Count,back.transferListings.Count);Assert.AreEqual(c.world.transferListings[0].asking,back.transferListings[0].asking);
            Assert.AreEqual(c.world.listingStats.Count,back.listingStats.Count);
        }
        [Test] public void ManagedClubCanListAndUnlistAndGetsNoStarSuggestion()
        {
            var star=db.Squad("c0").OrderByDescending(p=>p.rating).First();
            var sug=c.TransferListSuggestions(db);foreach(var s in sug)Assert.AreNotEqual(star.id,s.player);
            var mid=db.Squad("c0").OrderBy(p=>p.rating).Skip(5).First();
            c.world.contracts.Add(new Employment{player=mid.id,club="c0",until=c.life.day+700,wage=mid.wage});
            c.ListMyPlayer(db,mid.id,false);var l=c.ListingFor(mid.id);Assert.NotNull(l);Assert.IsTrue(l.human);StringAssert.Contains("Transférable",c.ListingLabel(mid.id));
            Assert.Throws<InvalidOperationException>(()=>c.ListMyPlayer(db,mid.id,true));
            c.UnlistMyPlayer(db,mid.id);Assert.IsNull(c.ListingFor(mid.id));
        }
    }
}
