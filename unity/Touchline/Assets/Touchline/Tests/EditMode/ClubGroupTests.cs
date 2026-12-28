using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Groupe de clubs : rachat, accord du conseil, jeunes placés, transferts internes, bilan annuel, multipropriété, revente.
    public class ClubGroupTests
    {
        Database db;Career c;
        [SetUp] public void Setup()
        {
            var clubs=new List<ClubData>();var players=new List<PlayerData>();
            for(int i=0;i<8;i++){
                bool top=i<4;string id=(top?"c":"d")+(i%4);
                clubs.Add(new ClubData{id=id,name=(top?"Club ":"Petit ")+(i%4),league=top?"fra.1":"fra.2",stadium="Stade "+i,playable=true,annualRevenue=top?100000000+i*1000000:10000000+i*100000});
                for(int k=0;k<24;k++)players.Add(new PlayerData{id=id+"p"+k,name="Joueur "+id+" "+k,team=id,age=k<4?20:25,rating=top?65:55,potential=top?78:70,fitness=100,morale=75,wage=top?500:100,value=top?1000000:200000,
                    position=k<2?"GB":k<10?"DEF":k<18?"MIL":"ATT",positions=new[]{k<2?"GK":k<10?"CB":k<18?"CM":"ST"}});
            }
            db=new Database{leagues=new[]{new LeagueData{id="fra.1",name="Division 1"},new LeagueData{id="fra.2",name="Division 2",tier=2}},clubs=clubs.ToArray(),players=players.ToArray()};
            c=new Career{club="c0"};c.lineup=Career.Select(db,c.club,c.tactic);c.EnsureWorld(db);c.EnsureFrontOffice(db);
            c.life.cash=40000000;c.life.boardTrust=70;c.world.debt=0;
        }
        static GroupReviewContext Healthy()=>new GroupReviewContext{board=new BoardContext{cash=40000000,debt=0,annualRevenue=100000000,confidence=70},targetRevenue=10000000,price=15000000,upfront=15000000};

        // ---- règles pures ----
        [Test] public void PriceFollowsRevenueSquadValueAndDebt()
        {
            long plain=ClubGroup.Valuation(10000000,0,0);Assert.AreEqual(12000000,plain);
            Assert.AreEqual(plain+1000000,ClubGroup.Valuation(10000000,0,4000000));
            Assert.AreEqual(plain-2000000,ClubGroup.Valuation(10000000,2000000,0));
            Assert.AreEqual(1000000,ClubGroup.Valuation(10000000,50000000,0));   // plancher : un dixième des recettes
            Assert.Greater(ClubGroup.PurchasePrice(plain),plain);Assert.Less(ClubGroup.ResalePrice(plain),plain);Assert.Less(ClubGroup.ForcedSalePrice(plain),ClubGroup.ResalePrice(plain));
        }
        [Test] public void InstalmentsCostMoreButLessUpFront()
        {
            long price=10000000,total=ClubGroup.TotalPrice(price,true);
            Assert.Greater(total,price);Assert.Less(ClubGroup.Upfront(total,true),price);
            Assert.AreEqual(total,ClubGroup.Upfront(total,true)+ClubGroup.Instalment(total)*ClubGroup.InstalmentCount,2);
            Assert.AreEqual(price,ClubGroup.Upfront(ClubGroup.TotalPrice(price,false),false));
        }
        [Test] public void BoardApprovesAHealthyPurchase()=>Assert.IsTrue(ClubGroup.Review(Healthy()).approved);
        [Test] public void BoardExplainsEachRefusal()
        {
            void Refused(Action<GroupReviewContext> change,string title){var x=Healthy();change(x);var v=ClubGroup.Review(x);Assert.IsFalse(v.approved,title);CollectionAssert.Contains(v.titles,title);}
            Refused(x=>x.targetRevenue=60000000,"club trop grand");
            Refused(x=>x.sameDivision=true,"même championnat");
            Refused(x=>x.sameEurope=true,"même compétition européenne");
            Refused(x=>x.owned=ClubGroup.MaxOwned,"groupe complet");
            Refused(x=>x.alreadyOwned=true,"déjà dans le groupe");
            Refused(x=>x.unpaidInstalments=true,"rachat précédent non soldé");
            Refused(x=>x.price=90000000,"prix trop élevé");
            Refused(x=>x.board.cash=24000000,"trésorerie insuffisante");
            Refused(x=>x.board.cash=-1,"trésorerie négative");
            Refused(x=>x.instalment=7000000,"annuités trop lourdes");
            Refused(x=>x.board.debt=40000000,"dette trop élevée");
            Refused(x=>x.board.confidence=50,"confiance insuffisante");
            Refused(x=>x.fairPlay=FairPlayLevel.Restricted,"fair-play financier");
        }
        [Test] public void MajorityOwnerStillNeedsTheCash()
        {
            var x=Healthy();x.board.confidence=10;x.board.stakePercent=51;Assert.IsTrue(ClubGroup.Review(x).approved);
            x.board.cash=1000000;Assert.IsFalse(ClubGroup.Review(x).approved);
        }
        [Test] public void AnnualResultPaysADividendOrAsksForCover()
        {
            var profit=ClubGroup.Annual(2000000,10000000,5000000,0);
            Assert.AreEqual(1000000,profit.dividend);Assert.AreEqual(0,profit.cover);Assert.AreEqual(profit.dividend+profit.synergy-profit.structure,profit.Net);Assert.Greater(profit.synergy,profit.structure);
            Assert.AreEqual(200000,ClubGroup.Annual(2000000,10000000,1200000,0).dividend);   // le club garde sa réserve
            Assert.AreEqual(0,ClubGroup.Annual(2000000,10000000,500000,0).dividend);
            var loss=ClubGroup.Annual(-3000000,10000000,0,2000000);Assert.AreEqual(2000000,loss.cover);Assert.AreEqual(0,loss.dividend);Assert.Less(loss.Net,0);
        }
        [Test] public void EuropeSeparatesTwoClubsOfTheSameGroup()
        {
            var ranking=Enumerable.Range(0,120).Select(i=>"k"+i).ToList();var group=new HashSet<string>{"k3","k20"};
            var moved=ClubGroup.SeparateEurope(ranking,group);
            CollectionAssert.AreEqual(new[]{"k20"},moved);Assert.AreEqual(3,ranking.IndexOf("k3"));Assert.AreEqual(36,ranking.IndexOf("k20"));Assert.AreEqual(20,ranking.IndexOf("k36"));
            Assert.AreEqual(120,ranking.Distinct().Count());
        }
        [Test] public void EuropeCascadesAndCanLeaveEurope()
        {
            var ranking=Enumerable.Range(0,120).Select(i=>"k"+i).ToList();
            ClubGroup.SeparateEurope(ranking,new HashSet<string>{"k1","k2","k40"});
            Assert.AreEqual(0,ranking.IndexOf("k1")/36);Assert.AreEqual(1,ranking.IndexOf("k2")/36);Assert.AreEqual(2,ranking.IndexOf("k40")/36);
            ranking=Enumerable.Range(0,120).Select(i=>"k"+i).ToList();
            ClubGroup.SeparateEurope(ranking,new HashSet<string>{"k80","k100"});Assert.AreEqual(108,ranking.IndexOf("k100"));
            ranking=Enumerable.Range(0,120).Select(i=>"k"+i).ToList();var before=ranking.ToList();
            Assert.AreEqual(0,ClubGroup.SeparateEurope(ranking,new HashSet<string>{"k3","k50"}).Count);CollectionAssert.AreEqual(before,ranking);
        }

        // ---- carrière ----
        [Test] public void BuyingAClubChargesThePriceAndRegistersIt()
        {
            var offer=c.AcquisitionOffer(db,"d0",false);Assert.IsTrue(offer.verdict.approved,offer.verdict.Summary);
            Assert.AreEqual(ClubGroup.PurchasePrice(c.GroupValuation(db,"d0")),offer.price);long cash=c.life.cash;
            c.AcquireClub(db,"d0",false);
            Assert.AreEqual(cash-offer.price,c.life.cash);Assert.IsNotNull(c.Owned("d0"));Assert.AreEqual(offer.price,c.Owned("d0").price);
            Assert.IsTrue(c.life.ledger.Any(e=>e.amount==-offer.price&&e.label.Contains("Petit 0")));
            Assert.Throws<InvalidOperationException>(()=>c.AcquireClub(db,"d0",false));
        }
        [Test] public void RefusedPurchaseCostsNothingAndIsExplained()
        {
            c.life.boardTrust=30;long cash=c.life.cash;
            var e=Assert.Throws<InvalidOperationException>(()=>c.AcquireClub(db,"d0",false));StringAssert.Contains("confiance",e.Message);
            Assert.AreEqual(cash,c.life.cash);Assert.AreEqual(0,c.GroupClubs.Count);Assert.AreEqual("refused",c.frontOffice.boardRequests.Last().status);
            Assert.IsFalse(c.AcquisitionOffer(db,"c1",false).verdict.approved);   // même championnat, trop grand
        }
        [Test] public void InstalmentsArePaidAtSeasonEndThenStop()
        {
            var offer=c.AcquisitionOffer(db,"d0",true);long cash=c.life.cash;c.AcquireClub(db,"d0",true);
            Assert.AreEqual(cash-offer.upfront,c.life.cash);Assert.AreEqual(ClubGroup.InstalmentCount,c.Owned("d0").instalmentsLeft);
            Assert.IsFalse(c.AcquisitionOffer(db,"d1",false).verdict.approved);   // rachat précédent non soldé
            for(int i=0;i<ClubGroup.InstalmentCount+1;i++)c.GroupSeasonEndForTests(db);
            Assert.AreEqual(0,c.Owned("d0").instalmentsLeft);Assert.AreEqual(ClubGroup.InstalmentCount,c.life.ledger.Count(e=>e.label.StartsWith("Groupe • annuité")));
        }
        [Test] public void GroupIsLimitedInSize()
        {
            c.life.cash=90000000;c.AcquireClub(db,"d0",false);c.AcquireClub(db,"d1",false);
            Assert.IsFalse(c.AcquisitionOffer(db,"d2",false).verdict.approved);
        }
        [Test] public void AffiliatedSatelliteBecomesAGroupClub()
        {
            c.AffiliateSatellite(db,"d0");c.Satellite("d0").loaned.Add("x");c.AcquireClub(db,"d0",false);
            Assert.IsNull(c.Satellite("d0"));CollectionAssert.Contains(c.Owned("d0").placed,"x");
        }
        [Test] public void ResaleReturnsLessThanThePriceAndSettlesInstalments()
        {
            c.AcquireClub(db,"d0",true);var o=c.Owned("d0");long due=o.instalment*o.instalmentsLeft,resale=c.OwnedResalePrice(db,"d0"),cash=c.life.cash;
            Assert.Less(resale,o.price);c.SellOwnedClub(db,"d0");
            Assert.AreEqual(cash+resale-due,c.life.cash);Assert.AreEqual(0,c.GroupClubs.Count);
            Assert.Throws<InvalidOperationException>(()=>c.SellOwnedClub(db,"d0"));
        }
        [Test] public void BuyingAndResellingAtOnceLosesMoney()
        {
            long cash=c.life.cash;c.AcquireClub(db,"d0",false);c.SellOwnedClub(db,"d0");Assert.Less(c.life.cash,cash);
        }
        [Test] public void YoungPlayerIsPlacedPlaysMoreAndCanBeRecalled()
        {
            c.AcquireClub(db,"d0",false);string id="c0p2";int squad=db.Squad("c0").Count;
            Assert.IsNotNull(c.GroupPlacementBlocker(db,"c0p10","d0"));   // 25 ans
            Assert.IsNull(c.GroupPlacementBlocker(db,id,"d0"));c.PlaceInGroup(db,id,"d0");
            Assert.AreEqual("d0",db.Find(id).team);Assert.IsTrue(c.HasActiveLoan(id));Assert.AreEqual(squad-1,db.Squad("c0").Count);
            Assert.AreEqual(1,c.GroupPlaced(db,"d0").Count);Assert.AreEqual(ClubGroup.PlacedWagePercent,c.Contract(db,id).terms.loanWagePercent);
            c.RecallFromGroup(db,id);Assert.AreEqual("c0",db.Find(id).team);Assert.IsFalse(c.HasActiveLoan(id));
        }
        [Test] public void PlacedPlayerProgressesFasterThanOnAnOrdinaryLoan()
        {
            float Progress(bool owned)
            {
                Setup();if(owned){c.AcquireClub(db,"d0",false);c.PlaceInGroup(db,"c0p2","d0");}else c.LoanYouth(db,"c0p2","d0");
                foreach(var f in c.world.fixtures.Where(f=>f.home=="d0"||f.away=="d0").Take(6)){f.played=true;f.day=c.life.day+1;}
                c.life.day+=2;c.ReviewOutgoingLoanAppearances(db);var path=c.world.youth.First(y=>y.player=="c0p2");return path.progress+(db.Find("c0p2").rating-65);
            }
            float ordinary=Progress(false);Assert.Greater(ordinary,0);
            float group=Progress(true);
            Assert.Greater(group,ordinary*1.2f);
        }
        [Test] public void PlacedPlayersDoNotInflateTheResalePrice()
        {
            c.AcquireClub(db,"d0",false);long before=c.OwnedResalePrice(db,"d0");db.Find("c0p2").value=50000000;
            c.PlaceInGroup(db,"c0p2","d0");Assert.AreEqual(before,c.OwnedResalePrice(db,"d0"));
        }
        [Test] public void PlacementsAreCappedPerClub()
        {
            c.AcquireClub(db,"d0",false);foreach(var p in db.players.Where(p=>p.team=="c0"))p.age=20;
            StringAssert.Contains("gardiens",c.GroupPlacementBlocker(db,"c0p0","d0"));
            for(int i=2;i<2+ClubGroup.MaxPlaced;i++)c.PlaceInGroup(db,"c0p"+i,"d0");
            Assert.Throws<InvalidOperationException>(()=>c.PlaceInGroup(db,"c0p8","d0"));
            c.Owned("d0").placed.Clear();StringAssert.Contains("effectif",c.GroupPlacementBlocker(db,"c0p8","d0"));   // 18 joueurs restants
        }
        [Test] public void InternalPurchaseIsImmediateAtTheGroupRate()
        {
            c.AcquireClub(db,"d0",false);string id="d0p12";long fee=c.GroupFee(db,id),cash=c.life.cash;Assert.AreEqual(180000,fee);
            Assert.IsNull(c.GroupBuyBlocker(db,id),c.GroupBuyBlocker(db,id));c.BuyFromGroup(db,id);
            Assert.AreEqual("c0",db.Find(id).team);Assert.LessOrEqual(c.life.cash,cash-fee);Assert.AreEqual(ClubGroup.MaxMovesPerSeason-1,c.GroupMovesLeft("d0"));
            Assert.IsNotNull(c.GroupBuyBlocker(db,"d1p12"));   // hors groupe
        }
        [Test] public void InternalMovesAreCappedPerSeason()
        {
            c.AcquireClub(db,"d0",false);for(int i=12;i<12+ClubGroup.MaxMovesPerSeason;i++)c.BuyFromGroup(db,"d0p"+i);
            StringAssert.Contains("Trois",c.GroupBuyBlocker(db,"d0p16"));c.world.year++;Assert.AreEqual(ClubGroup.MaxMovesPerSeason,c.GroupMovesLeft("d0"));
        }
        [Test] public void InternalSaleMovesThePlayerAndPaysWhatTheClubCanAfford()
        {
            c.AcquireClub(db,"d0",false);string id="c0p12";db.Find(id).wage=100;long fee=c.GroupSaleFee(db,id,"d0"),cash=c.life.cash;
            Assert.IsNull(c.GroupSaleBlocker(db,id,"d0"),c.GroupSaleBlocker(db,id,"d0"));Assert.LessOrEqual(fee,ClubGroup.GroupFee(db.Find(id).value));
            c.SellToGroup(db,id,"d0");Assert.AreEqual("d0",db.Find(id).team);Assert.AreEqual(cash+fee,c.life.cash);
            db.Find("c0p13").rating=40;StringAssert.Contains("rien",c.GroupSaleBlocker(db,"c0p13","d0"));
        }
        [Test] public void SeasonEndSettlesTheGroupAndFeedsFairPlay()
        {
            c.AcquireClub(db,"d0",false);var forecast=c.GroupAnnualForecast(db,"d0");long cash=c.life.cash;
            c.GroupSeasonEndForTests(db);var o=c.Owned("d0");
            Assert.AreEqual(c.world.year,o.lastNetYear);Assert.AreEqual(cash+o.lastNet,c.life.cash);
            Assert.AreEqual(forecast.structure,-c.life.ledger.Last(e=>e.label.Contains("frais de structure")).amount);
            Assert.AreEqual(Math.Max(0,-o.lastNet),c.life.fairPlaySpent);
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Bilan du groupe")));
        }
        [Test] public void LossMakingClubIsCoveredAndCountsForFairPlay()
        {
            c.AcquireClub(db,"d0",false);foreach(var p in db.players.Where(p=>p.team=="d0"))p.wage=20000;
            Call("AfterFinancialTermsChange",db,new[]{"d0"});long cash=c.life.cash;
            c.GroupSeasonEndForTests(db);var o=c.Owned("d0");
            Assert.Greater(o.covered,0);Assert.Less(c.life.cash,cash);Assert.Greater(c.life.fairPlaySpent,0);
        }
        [Test] public void CapitalRepaysDebtFirst()
        {
            c.AcquireClub(db,"d0",false);var a=c.world.aiAccounts.First(x=>x.club=="d0");a.operatingDebt=200000;long cash=c.life.cash,sub=a.cash,amount=ClubGroup.CapitalAmount(db.clubs.First(x=>x.id=="d0").annualRevenue);
            c.InjectCapital(db,"d0");Assert.AreEqual(cash-amount,c.life.cash);Assert.AreEqual(0,a.operatingDebt);Assert.AreEqual(sub+amount-200000,a.cash);Assert.AreEqual(amount,c.Owned("d0").invested);
        }
        [Test] public void SameDivisionForcesASale()
        {
            c.AcquireClub(db,"d0",false);long cash=c.life.cash;
            c.GroupDivisionCheckForTests(db);Assert.AreEqual(1,c.GroupClubs.Count);
            c.world.divisions.First(d=>d.id=="fra.2").clubs.Remove("d0");c.world.divisions.First(d=>d.id=="fra.1").clubs.Add("d0");
            c.GroupDivisionCheckForTests(db);Assert.AreEqual(0,c.GroupClubs.Count);Assert.Greater(c.life.cash,cash);
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Cession imposée")));
        }
        [Test] public void EuropeanDrawKeepsGroupClubsApart()
        {
            c.AcquireClub(db,"d0",false);var ranking=Enumerable.Range(0,110).Select(i=>"k"+i).ToList();ranking[2]="c0";ranking[9]="d0";
            c.GroupSeparateEuropeForTests(db,ranking);Assert.AreEqual(2,ranking.IndexOf("c0"));Assert.AreEqual(36,ranking.IndexOf("d0"));
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Multipropriété")));
        }
        [Test] public void WithoutAGroupNothingChanges()
        {
            long cash=c.life.cash;int mails=c.life.messages.Count;var ranking=new List<string>{"c0","d0"};
            c.GroupSeasonEndForTests(db);c.GroupDivisionCheckForTests(db);c.GroupSeparateEuropeForTests(db,ranking);
            Assert.AreEqual(cash,c.life.cash);Assert.AreEqual(mails,c.life.messages.Count);Assert.AreEqual(0,c.life.fairPlaySpent);
        }

        // ---- sauvegardes ----
        [Test] public void OldSaveWithoutAGroupLoadsWithAnEmptyOne()
        {
            c.frontOffice.owned=null;var s=c.EnsureFrontOffice(db);Assert.IsNotNull(s.owned);Assert.AreEqual(0,c.GroupClubs.Count);
            string json=JsonUtility.ToJson(c.frontOffice);int at=json.IndexOf("\"owned\"",StringComparison.Ordinal);Assert.Greater(at,0);
            var old=JsonUtility.FromJson<FrontOfficeState>(json.Substring(0,at).TrimEnd(',')+"}");Assert.IsNotNull(old.owned);Assert.AreEqual(0,old.owned.Count);
        }
        [Test] public void GroupSurvivesTheBinarySave()
        {
            c.AcquireClub(db,"d0",true);c.PlaceInGroup(db,"c0p2","d0");
            var copy=SaveFile.Decode<FrontOfficeState>(SaveFile.Encode(c.frontOffice));
            Assert.AreEqual(1,copy.owned.Count);Assert.AreEqual("d0",copy.owned[0].club);Assert.AreEqual(c.Owned("d0").price,copy.owned[0].price);
            Assert.AreEqual(ClubGroup.InstalmentCount,copy.owned[0].instalmentsLeft);CollectionAssert.AreEqual(new[]{"c0p2"},copy.owned[0].placed);
        }
        object Call(string name,params object[] args)=>typeof(Career).GetMethod(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(c,args);
    }
}
