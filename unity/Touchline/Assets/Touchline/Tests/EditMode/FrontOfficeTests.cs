using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class FrontOfficeTests
    {
        Database db;Career c;
        [SetUp] public void Setup()
        {
            db=new Database{
                leagues=new[]{new LeagueData{id="fra.1",name="Ligue de test"}},
                clubs=Enumerable.Range(0,4).Select(i=>new ClubData{id="c"+i,name="Club "+i,league="fra.1",stadium="Stade "+i,playable=true,annualRevenue=100000000+i*1000000}).ToArray(),
                players=Enumerable.Range(0,96).Select(i=>new PlayerData{id="p"+i,name="Joueur "+i,team="c"+(i/24),age=24,rating=65,potential=75,fitness=100,morale=75,wage=500,value=100000,
                    position=i%24<2?"GB":i%24<10?"DEF":i%24<18?"MIL":"ATT",positions=new[]{i%24<2?"GK":i%24<10?"CB":i%24<18?"CM":"ST"}}).ToArray()
            };
            c=new Career{club="c0"};c.lineup=Career.Select(db,c.club,c.tactic);c.EnsureWorld(db);c.EnsureFrontOffice(db);
        }
        static BoardContext Healthy()=>new BoardContext{cash=20000000,debt=0,annualRevenue=100000000,confidence=70};

        // ---- conseil ----
        [Test] public void BoardRefusesWhenInTheRedAndExplains()
        {
            var ctx=Healthy();ctx.cash=-1;var v=FrontOfficeBoard.Review(BoardProjectKind.Facilities,1000000,ctx);
            Assert.IsFalse(v.approved);StringAssert.Contains("dans le rouge",v.Summary);
        }
        [Test] public void BoardChecksDebtAndUnpaidInvestments()
        {
            var ctx=Healthy();ctx.debt=40000000;ctx.unpaidInvestments=5000000;var v=FrontOfficeBoard.Review(BoardProjectKind.Youth,1000000,ctx);
            Assert.IsFalse(v.approved);Assert.AreEqual(2,v.blockers.Count);
        }
        [Test] public void BoardApprovesAHealthyClubAndFundsItsShare()
        {
            var v=FrontOfficeBoard.Review(BoardProjectKind.Facilities,5000000,Healthy());
            Assert.IsTrue(v.approved);Assert.AreEqual(2500000,v.contribution);
        }
        [Test] public void LowConfidenceBlocksTheStadiumButAMajorityStakeholderBypassesIt()
        {
            var ctx=Healthy();ctx.confidence=40;Assert.IsFalse(FrontOfficeBoard.Review(BoardProjectKind.Stadium,5000000,ctx).approved);
            ctx.stakePercent=51;Assert.IsTrue(FrontOfficeBoard.Review(BoardProjectKind.Stadium,5000000,ctx).approved);
        }
        [Test] public void BudgetRequestHasAFixedAmountAndCreditsCash()
        {
            c.life.cash=c.life.revenue/5;long before=c.life.cash;var v=c.RequestBudget(db,2);
            Assert.IsTrue(v.approved);Assert.AreEqual(before+FrontOfficeBoard.BudgetRequestAmount(c.life.revenue,2),c.life.cash);
            Assert.Throws<System.InvalidOperationException>(()=>c.RequestBudget(db,1));   // délai entre deux demandes
        }
        [Test] public void BudgetRequestIsRefusedInTheRed()
        {
            c.life.cash=-5;var v=c.RequestBudget(db,1);Assert.IsFalse(v.approved);Assert.AreEqual(-5,c.life.cash);
        }
        [Test] public void ChairmanWantsToSellWhenTheClubSinksAndStopsAfterATitle()
        {
            uint seed=1;float will=15;for(int i=0;i<12;i++)will=FrontOfficeBoard.NextSellWill(will,20,true,.4f,false,false,ref seed);
            Assert.GreaterOrEqual(will,FrontOfficeBoard.SellThreshold);
            Assert.Less(FrontOfficeBoard.NextSellWill(will,80,false,0,true,false,ref seed),will);
            Assert.AreEqual(0,FrontOfficeBoard.NextSellWill(will,20,true,0,false,true,ref seed));
        }
        [Test] public void FortuneGrowsMonthlyFromTheSalary()
        {
            long f0=FrontOfficeBoard.InitialFortune(100000000);long f1=FrontOfficeBoard.NextFortune(f0,100000000);
            Assert.Greater(f1-f0,FrontOfficeBoard.MonthlySavings(100000000)-1);Assert.Greater(f0,0);
        }
        [Test] public void StakePurchaseIsCappedAtMajorityAndNeedsFortune()
        {
            var s=c.frontOffice;s.personalFortune=long.MaxValue/4;s.sellWill=90;
            c.BuyStake(db,30);Assert.AreEqual(30,s.stakePercent);c.BuyStake(db,21);Assert.AreEqual(51,s.stakePercent);Assert.AreEqual(c.manager,c.world.owner);
            Assert.Throws<System.InvalidOperationException>(()=>c.BuyStake(db,1));
            s.stakePercent=0;s.personalFortune=10;Assert.Throws<System.InvalidOperationException>(()=>c.BuyStake(db,5));
        }
        [Test] public void ReluctantChairmanRefusesBeyondThirtyPercent()
        {
            var s=c.frontOffice;s.personalFortune=long.MaxValue/4;s.sellWill=10;
            StringAssert.Contains("refuse",FrontOfficeBoard.StakeBlocker(s,c.life.revenue,0,35));
            Assert.IsNull(FrontOfficeBoard.StakeBlocker(s,c.life.revenue,0,20));
        }
        [Test] public void StakeProtectsTheJob()
        {
            Assert.AreEqual(25,FrontOfficeBoard.DismissalThreshold(0));Assert.AreEqual(10,FrontOfficeBoard.DismissalThreshold(25));
        }

        // ---- stade ----
        [Test] public void ExpansionIsCoFundedWithinTheCouncilBudgetAndCapped()
        {
            var s=c.frontOffice;long budget=FrontOfficeStadium.CouncilBudget(c.life.revenue);
            Assert.AreEqual(budget,FrontOfficeStadium.CouncilRemaining(s,2026,c.life.revenue));
            Assert.AreEqual(1000,FrontOfficeStadium.CouncilContribution(1000000,.2f,50,1000));
            s.councilSpent=budget;Assert.AreEqual(0,FrontOfficeStadium.CouncilRemaining(s,2027,c.life.revenue));
            Assert.AreEqual(budget,FrontOfficeStadium.CouncilRemaining(s,2026+FrontOfficeStadium.CouncilTermYears,c.life.revenue)); // nouveau mandat
        }
        [Test] public void EveryStadiumOptionHasAVerdict()
        {
            c.life.cash=c.life.revenue;
            foreach(var o in c.StadiumExpansions(db).Concat(c.NamingOptions(db)).Concat(c.StadiumRentals(db)).Append(c.NewStadiumOption(db)))Assert.IsFalse(string.IsNullOrEmpty(o.reason),o.id);
        }
        [Test] public void ExpansionRunsOverSeveralMonthsAndAddsSeats()
        {
            c.life.cash=c.life.revenue*3;int cap=c.world.capacity;var opt=c.StadiumExpansions(db).First(o=>o.verdict!=Verdict.Blocked);
            c.StartStadiumWorks(db,opt.id);Assert.AreEqual("expansion",c.frontOffice.works.kind);
            for(int i=0;i<opt.months+1;i++){c.life.day+=30;c.life.cash=c.life.revenue*3;c.FrontOfficeMonthForTests(db);}
            Assert.AreEqual("none",c.frontOffice.works.kind);Assert.AreEqual(cap+opt.seats,c.world.capacity);
        }
        [Test] public void NewStadiumTakesMonthsReportsProgressAndSuspendsWithoutCash()
        {
            var w=new StadiumWorks{kind="new",totalMonths=18,installment=1000};
            Assert.IsFalse(FrontOfficeStadium.AdvanceWorks(w,5000,out long pay,out bool susp));Assert.AreEqual(1000,pay);Assert.AreEqual(5,FrontOfficeStadium.Progress(w));
            FrontOfficeStadium.AdvanceWorks(w,10,out pay,out susp);Assert.IsTrue(susp);Assert.AreEqual(0,pay);Assert.AreEqual(1,w.paidMonths);
            for(int i=0;i<17;i++)FrontOfficeStadium.AdvanceWorks(w,5000,out pay,out susp);Assert.AreEqual(100,FrontOfficeStadium.Progress(w));
        }
        [Test] public void NewStadiumIsBlockedWithoutAGroundAndRentalRequiresOne()
        {
            c.frontOffice.ownsGround=false;c.life.cash=c.life.revenue;
            Assert.AreEqual(Verdict.Blocked,c.NewStadiumOption(db).verdict);
            c.RentStadium(db,FrontOfficeStadium.RentSeatsMedium);Assert.AreEqual(FrontOfficeStadium.RentSeatsMedium,c.world.capacity);
            long cash=c.life.cash;c.life.day+=30;c.FrontOfficeMonthForTests(db);Assert.Less(c.life.cash,cash);
            c.frontOffice.ownsGround=true;c.frontOffice.rentedCapacity=0;Assert.AreEqual(Verdict.Blocked,c.StadiumRentals(db)[0].verdict);
        }
        [Test] public void NamingRightsComeInThreeTermsWithTradeOff()
        {
            var opts=FrontOfficeStadium.Naming(c.frontOffice,100000000,5000000,0,70,0,false);
            Assert.AreEqual(new[]{10,15,25},opts.Select(o=>o.years).ToArray());
            Assert.Greater(opts[0].annualIncome,opts[2].annualIncome);Assert.Greater(FrontOfficeStadium.TraditionAnger(25),FrontOfficeStadium.TraditionAnger(10));
            Assert.AreEqual(Verdict.Discouraged,opts[2].verdict);
        }
        [Test] public void SigningNamingPaysUpfrontCreatesTheDealAndAngersTraditionalists()
        {
            c.life.cash=c.life.revenue;long cash=c.life.cash;float mood=FrontOfficeFans.Group(c.frontOffice,"historiques").mood;
            c.SignNaming(db,15);
            Assert.Greater(c.life.cash,cash);Assert.IsTrue(c.world.sponsors.Any(d=>d.slot=="naming"&&d.status=="signed"&&d.years==15));
            Assert.Less(FrontOfficeFans.Group(c.frontOffice,"historiques").mood,mood);
            Assert.Throws<System.InvalidOperationException>(()=>c.SignNaming(db,10));
        }

        // ---- supporteurs ----
        [Test] public void NeutralClubHasNoAttendanceBonus()=>Assert.AreEqual(0,FrontOfficeFans.AttendanceBonus(70,70,1.4f,10,0),1e-6);
        [Test] public void AttendanceRisesWithResultsReputationAndTitlesAndFallsWithAngryFans()
        {
            float neutral=FrontOfficeFans.AttendanceBonus(70,70,1.4f,10,0);
            Assert.Greater(FrontOfficeFans.AttendanceBonus(70,70,2.4f,10,0),neutral);Assert.Greater(FrontOfficeFans.AttendanceBonus(70,90,1.4f,10,0),neutral);
            Assert.Greater(FrontOfficeFans.AttendanceBonus(70,70,1.4f,10,2),neutral);Assert.Less(FrontOfficeFans.AttendanceBonus(30,70,1.4f,10,0),neutral);
        }
        [Test] public void AttendanceStaysWithinCapacityAndIsSeeded()
        {
            uint a=5,b=5;Assert.AreEqual(FrontOfficeFans.Attendance(30000,.9f,ref a),FrontOfficeFans.Attendance(30000,.9f,ref b));
            Assert.LessOrEqual(FrontOfficeFans.Attendance(30000,1f,ref a),30000);
        }
        [Test] public void PriceRiseAngersPriceSensitiveGroupsMost()
        {
            var g=FrontOfficeFans.DefaultGroups();FrontOfficeFans.OnPriceChange(g,30,45);
            Assert.Less(g.First(x=>x.id=="familles").mood,g.First(x=>x.id=="entreprises").mood);Assert.Less(g.First(x=>x.id=="familles").mood,70);
        }
        [Test] public void GroupsReactDifferentlyToResults()
        {
            var g=FrontOfficeFans.DefaultGroups();FrontOfficeFans.OnMatch(g,3);
            Assert.Greater(g.First(x=>x.id=="ultras").mood,g.First(x=>x.id=="familles").mood);
            FrontOfficeFans.OnTradition(g,-10);Assert.Less(g.First(x=>x.id=="historiques").mood,g.First(x=>x.id=="ultras").mood);
        }
        [Test] public void SettingTheTicketPriceMovesFanMoodAndOccupancy()
        {
            c.life.day=30;c.world.lastTicketDay=0;float before=c.frontOffice.groups.Average(x=>x.mood);
            c.SetTicketPrice((int)(c.world.ticket*1.4f)+1);Assert.Less(c.frontOffice.groups.Average(x=>x.mood),before);
        }
        [Test] public void FollowersGrowWithTitlesAndResults()
        {
            uint a=3,b=3;Assert.Greater(FrontOfficeFans.NextFollowers(1000000,2.5f,true,80,ref a),FrontOfficeFans.NextFollowers(1000000,.5f,false,40,ref b));
        }
        [Test] public void ShopSellsAMonthlyCurveThenClearsStock()
        {
            uint seed=9;var shop=FrontOfficeFans.Launch(2026,"moderne",50000);
            int first=FrontOfficeFans.MonthlySales(shop,2000000,70,0,ref seed),second=FrontOfficeFans.MonthlySales(shop,2000000,70,0,ref seed);
            Assert.Greater(first,second);Assert.AreEqual(50000-first-second,shop.stock);
            long clear=FrontOfficeFans.ClearStock(shop);Assert.Greater(clear,0);Assert.AreEqual(0,shop.stock);Assert.IsFalse(shop.active);
            Assert.Throws<System.ArgumentException>(()=>FrontOfficeFans.Launch(2026,"classique",10));
        }
        [Test] public void LaunchingACollectionCostsProductionAndSellsMonthly()
        {
            c.life.cash=c.life.revenue;long cash=c.life.cash;c.LaunchShirtCollection(db,"classique",20000);
            Assert.AreEqual(cash-20000*FrontOfficeFans.ShirtCost,c.life.cash);long afterCost=c.life.cash;c.life.day+=30;c.FrontOfficeMonthForTests(db);
            Assert.Greater(c.life.cash,afterCost-10000000);Assert.Greater(c.frontOffice.shop.sold,0);
            Assert.Throws<System.InvalidOperationException>(()=>c.LaunchShirtCollection(db,"retro",20000));
        }
        [Test] public void SponsorObjectivesAreTailoredToTheClubSlot()
        {
            var shirt=FrontOfficeFans.Objective("A","maillot",5000000,2026,3,20,.8f,1000000);
            var kit=FrontOfficeFans.Objective("B","équipementier",2000000,2026,3,20,.8f,1000000);
            var naming=FrontOfficeFans.Objective("C","naming",1000000,2026,3,20,.8f,1000000);
            Assert.AreEqual("rank",shirt.kind);Assert.AreEqual("shop",kit.kind);Assert.AreEqual("attendance",naming.kind);
            Assert.AreEqual(500000,shirt.bonus);Assert.IsTrue(FrontOfficeFans.Achieved(shirt,shirt.target));Assert.IsFalse(FrontOfficeFans.Achieved(shirt,shirt.target+1));
            Assert.Greater(FrontOfficeFans.Objective("A","maillot",5000000,2026,12,20,.8f,1000000).target,shirt.target-1);
        }
        [Test] public void SponsorObjectiveBonusIsPaidAtSeasonEnd()
        {
            c.life.cash=c.life.revenue/10;c.world.sponsors.Add(new CommercialDeal{name="Test · naming",slot="naming",status="signed",annual=1000000,until=9999});
            c.life.day=30;c.FrontOfficeMonthForTests(db);var o=c.frontOffice.sponsorObjectives.First(x=>x.slot=="naming");
            c.frontOffice.statAttendance=100;c.frontOffice.statCapacity=100;long cash=c.life.cash;c.FoSeasonEndForTests(db);
            Assert.AreEqual("achieved",o.status);Assert.AreEqual(cash+o.bonus,c.life.cash);
        }

        // ---- vie du club ----
        [Test] public void ToursAreOnlyBookableInPreseason()
        {
            Assert.IsFalse(FrontOfficeClubLife.Tours(100000000,1000000,false,false).Any(t=>t.available));
            Assert.IsTrue(FrontOfficeClubLife.Tours(100000000,1000000,true,false).All(t=>t.available&&t.feePerMatch>0));
            Assert.IsFalse(FrontOfficeClubLife.Tours(100000000,1000000,true,true).Any(t=>t.available));
        }
        [Test] public void TourMatchesAreScheduledAndPayRevenuePerMatchPlayed()
        {
            c.life.day=3;Assert.IsTrue(c.Preseason);c.life.cash=c.life.revenue;c.BookTour(db,"golfe");
            var ids=c.frontOffice.tour.fixtureIds;Assert.AreEqual(2,ids.Count);Assert.IsTrue(ids.All(id=>c.world.fixtures.Any(f=>f.id==id&&f.neutral)));
            long cash=c.life.cash;c.CommitFixture(c.world.fixtures.First(f=>f.id==ids[0]),2,0);
            Assert.AreEqual(1,c.frontOffice.tour.played);Assert.Greater(c.life.cash,cash);
            Assert.Throws<System.InvalidOperationException>(()=>c.BookTour(db,"asie"));
        }
        [Test] public void FoundationFundOnlyPaysItsOwnProjects()
        {
            c.life.cash=c.life.revenue;c.SetFoundationContribution(db,1f);c.life.day=30;long cash=c.life.cash;c.FrontOfficeMonthForTests(db);
            Assert.Less(c.life.cash,cash);Assert.Greater(c.frontOffice.foundation.fund,0);
            Assert.Throws<System.InvalidOperationException>(()=>c.RunFoundationProject(db,"sante"));
            c.frontOffice.foundation.fund=100000000;float goodwill=c.frontOffice.cityGoodwill;long clubCash=c.life.cash;c.RunFoundationProject(db,"ecole");
            Assert.Greater(c.frontOffice.cityGoodwill,goodwill);Assert.AreEqual(clubCash,c.life.cash);
        }
        [Test] public void OnlyOneCityGesturePerMonth()
        {
            c.life.cash=c.life.revenue;float g=c.frontOffice.cityGoodwill;c.DoCityGesture(db,"entrainement");Assert.Greater(c.frontOffice.cityGoodwill,g);
            Assert.Throws<System.InvalidOperationException>(()=>c.DoCityGesture(db,"hopital"));
            c.life.day+=31;c.DoCityGesture(db,"hopital");
        }

        // ---- légendes ----
        [Test] public void RichClubGetsTransferRoomAboveTheRevenuePercentageButAPoorOneDoesNot()
        {
            long revenue=800000000;
            Assert.AreEqual(0,FrontOfficeBoard.SurplusTransferRoom(revenue/10,revenue));   // sous la réserve de 12 % : rien en plus
            long room=FrontOfficeBoard.SurplusTransferRoom(revenue/4,revenue);             // 200 M€ de trésorerie
            // Tolérance de 2 : la réserve est tronquée en long avant la part (float), l'attente exacte en double diffère de 1 unité sur 41,6 M.
            Assert.AreEqual((revenue/4-revenue*(double)FrontOfficeBoard.TransferReserveShare)*FrontOfficeBoard.SurplusTransferShare,room,2);
            Assert.Greater(room,0);Assert.Less(FrontOfficeBoard.SurplusTransferRoom(revenue/4,revenue),FrontOfficeBoard.SurplusTransferRoom(revenue/2,revenue));
            Assert.Greater(FrontOfficeBoard.SurplusTransferRoom(revenue/8,revenue)+1,0);   // la marge ne devient jamais négative
        }
        [Test] public void LegendsBuildAnAllTimeXIAndPodium()
        {
            var all=new System.Collections.Generic.List<LegendRecord>();
            for(int i=0;i<25;i++){string pos=i<3?"GB":i<11?"DEF":i<18?"MIL":"ATT";for(int a=0;a<=i;a++)FrontOfficeLegends.Appearance(all,"p"+i,"Joueur "+i,pos,2026+a%3,a%2,0,a%5==0);}
            var xi=FrontOfficeLegends.AllTimeXI(all);Assert.AreEqual(11,xi.Count);
            Assert.AreEqual(1,xi.Count(r=>r.group=="GK"));Assert.AreEqual(4,xi.Count(r=>r.group=="DF"));Assert.AreEqual(3,xi.Count(r=>r.group=="MF"));Assert.AreEqual(3,xi.Count(r=>r.group=="FW"));
            var podium=FrontOfficeLegends.Podium(all);Assert.AreEqual("p24",podium[0].id);Assert.Greater(FrontOfficeLegends.Score(podium[0]),FrontOfficeLegends.Score(podium[2]));
        }
        [Test] public void HallOfFameInductsOnceAtTheThreshold()
        {
            var all=new System.Collections.Generic.List<LegendRecord>();
            for(int a=0;a<300;a++)FrontOfficeLegends.Appearance(all,"x","X","ATT",2026,0,0,false);
            Assert.AreEqual(1,FrontOfficeLegends.UpdateHall(all,2030).Count);Assert.AreEqual(0,FrontOfficeLegends.UpdateHall(all,2031).Count);Assert.AreEqual(2030,all[0].inductedYear);
        }
        [Test] public void PositionGroupsAreRecognised()
        {
            Assert.AreEqual("GK",FrontOfficeLegends.Group("GB"));Assert.AreEqual("DF",FrontOfficeLegends.Group("CB"));Assert.AreEqual("MF",FrontOfficeLegends.Group("MIL"));Assert.AreEqual("FW",FrontOfficeLegends.Group("ST"));
        }
        [Test] public void TitleBoostsCityFansBoardAndFollowers()
        {
            var s=c.frontOffice;float city=s.cityGoodwill,mood=s.groups[0].mood,trust=c.life.boardTrust=60;long followers=s.followers;
            c.world.honours.Add(new Honour{year=2026,club=c.club,competition="fra.1"});c.life.day=30;c.FrontOfficeMonthForTests(db);
            Assert.Greater(s.cityGoodwill,city);Assert.Greater(s.groups[0].mood,mood);Assert.Greater(c.life.boardTrust,trust);Assert.Greater(s.followers,followers);
        }

        // ---- sauvegarde ----
        [Test] public void FrontOfficeSurvivesSaveReloadAndOldSavesGetDefaults()
        {
            c.life.cash=c.life.revenue;c.DoCityGesture(db,"hopital");c.frontOffice.stakePercent=12;c.frontOffice.legends.Add(new LegendRecord{id="a",name="A",group="FW",apps=3});
            var restored=JsonUtility.FromJson<Career>(JsonUtility.ToJson(c));restored.EnsureFrontOffice(db);
            Assert.AreEqual(12,restored.frontOffice.stakePercent);Assert.AreEqual(c.frontOffice.chairman,restored.frontOffice.chairman);Assert.AreEqual(1,restored.frontOffice.legends.Count);Assert.AreEqual(4,restored.frontOffice.groups.Count);
            c.frontOffice=null;var old=JsonUtility.FromJson<Career>(JsonUtility.ToJson(c));old.EnsureFrontOffice(db);
            Assert.IsNotNull(old.frontOffice);Assert.AreEqual(4,old.frontOffice.groups.Count);Assert.Greater(old.frontOffice.followers,0);
        }
        [Test] public void MonthlyTickIsDeterministicForTheSameSeed()
        {
            var json=JsonUtility.ToJson(c);var a=JsonUtility.FromJson<Career>(json);var b=JsonUtility.FromJson<Career>(json);
            foreach(var k in new[]{a,b}){k.EnsureFrontOffice(db);k.life.day=60;k.FrontOfficeMonthForTests(db);}
            Assert.AreEqual(JsonUtility.ToJson(a.frontOffice),JsonUtility.ToJson(b.frontOffice));
        }
        [Test] public void DismissalThresholdUsesTheStake()
        {
            c.life.boardTrust=15;c.frontOffice.stakePercent=30;Assert.GreaterOrEqual(c.life.boardTrust,FrontOfficeBoard.DismissalThreshold(c.frontOffice.stakePercent));
        }
        [Test] public void FacilityRequestIsRefusedWithReasonsWhenInTheRed()
        {
            c.life.cash=-1000;c.life.boardTrust=80;c.life.projects.Add(new FacilityProject{kind="training",level=2,cost=1000000,requested=0,due=0,status="requested",funding="board"});
            c.AdvanceDay(db);var p=c.life.projects.Last();Assert.AreEqual("refused",p.status);
            Assert.IsTrue(c.life.messages.Any(m=>m.subject=="Projet refusé : trésorerie négative"&&m.text.Contains("rouge")));
        }
        // ---- satellites ----
        [Test] public void SatelliteMustBeSmallerAndLimitedInNumber()
        {
            Assert.IsNotNull(FrontOfficeSatellites.EligibilityBlocker(100,80,0,false,false));Assert.IsNotNull(FrontOfficeSatellites.EligibilityBlocker(100,10,2,false,false));
            Assert.IsNotNull(FrontOfficeSatellites.EligibilityBlocker(100,10,0,true,false));Assert.IsNull(FrontOfficeSatellites.EligibilityBlocker(100,10,0,false,false));
        }
        [Test] public void AffiliationChargesTheFeeAndRegistersTheSatellite()
        {
            db.clubs[1].annualRevenue=20000000;c.life.cash=c.life.revenue;long cash=c.life.cash;
            c.AffiliateSatellite(db,"c1");Assert.AreEqual(1,c.frontOffice.satellites.Count);Assert.Less(c.life.cash,cash);
            Assert.Throws<System.InvalidOperationException>(()=>c.AffiliateSatellite(db,"c1"));
        }
        [Test] public void SatelliteCanDeclineThenAcceptsAfterAnInjection()
        {
            var sat=new SatelliteClub{club="c1",willingness=5,clubSharePercent=25};uint seed=1;int declines=0;
            for(int i=0;i<20;i++){sat.lastDeclineDay=-999;if(!FrontOfficeSatellites.Accepts(sat,100,80,60,ref seed,out _))declines++;}
            Assert.Greater(declines,10);
            sat.lastDeclineDay=95;Assert.IsFalse(FrontOfficeSatellites.Accepts(sat,100,60,60,ref seed,out string why));StringAssert.Contains("récemment",why);
            FrontOfficeSatellites.Inject(sat,50000000,20000000);Assert.Greater(sat.willingness,5);Assert.AreEqual(-999,sat.lastDeclineDay);
        }
        [Test] public void SatelliteRefusesBeyondItsLoanQuota()
        {
            var sat=new SatelliteClub{club="c1",willingness=100,clubSharePercent=100};for(int i=0;i<FrontOfficeSatellites.MaxLoansPerSatellite;i++)sat.loaned.Add("p"+i);uint seed=2;
            Assert.IsFalse(FrontOfficeSatellites.Accepts(sat,0,60,60,ref seed,out _));
        }
        [Test] public void InjectionMovesMoneyToTheSatelliteAccount()
        {
            db.clubs[1].annualRevenue=20000000;c.life.cash=c.life.revenue;c.AffiliateSatellite(db,"c1");long cash=c.life.cash;float w=c.Satellite("c1").willingness;
            c.InjectIntoSatellite(db,"c1",2000000);Assert.AreEqual(cash-2000000,c.life.cash);Assert.Greater(c.Satellite("c1").willingness,w);
        }
        // ---- élections ----
        [Test] public void ElectionPromisesAreCappedAndLocked()
        {
            var e=new ElectionState{membersClub=true,nextYear=2030};
            Assert.IsNull(FrontOfficeElections.CommitBlocker(e,"prix"));e.promises.Add(new ElectionPromise{id="prix"});e.promises.Add(new ElectionPromise{id="stade"});e.promises.Add(new ElectionPromise{id="titre"});
            Assert.IsNotNull(FrontOfficeElections.CommitBlocker(e,"comptes"));e.promises.RemoveAt(2);e.committed=true;Assert.IsNotNull(FrontOfficeElections.CommitBlocker(e,"comptes"));
            Assert.IsNotNull(FrontOfficeElections.CommitBlocker(new ElectionState(),"prix"));
        }
        [Test] public void KeptPromisesWinTheElectionAndBrokenOnesLoseIt()
        {
            Assert.Greater(FrontOfficeElections.Support(70,60,3,0),FrontOfficeElections.Support(70,60,0,3));
            Assert.GreaterOrEqual(FrontOfficeElections.Support(60,60,0,0),50);Assert.Less(FrontOfficeElections.Support(30,30,0,3),50);
        }
        [Test] public void PromiseCheckUsesTheBaseline()
        {
            var now=new FrontOfficeElections.Snapshot{ticket=30,capacity=40000,academyLevel=3,titles=1,debt=0};
            Assert.IsTrue(FrontOfficeElections.IsKept("prix",30,now));Assert.IsFalse(FrontOfficeElections.IsKept("prix",25,now));
            Assert.IsTrue(FrontOfficeElections.IsKept("stade",30000,now));Assert.IsFalse(FrontOfficeElections.IsKept("titre",1,now));Assert.IsTrue(FrontOfficeElections.IsKept("comptes",100,now));
        }
        [Test] public void LostElectionChangesTheChairmanAndHurtsConfidence()
        {
            c.frontOffice.election=new ElectionState{membersClub=true,nextYear=c.world.year};c.frontOffice.fanMood=30;c.life.boardTrust=30;string old=c.frontOffice.chairman;
            c.frontOffice.election.promises.Add(new ElectionPromise{id="titre",baseline=5});c.FoElectionForTests(db);
            Assert.AreEqual("battu",c.frontOffice.election.lastOutcome);Assert.Less(c.life.boardTrust,30);Assert.AreEqual(c.world.year+4,c.frontOffice.election.nextYear);Assert.AreEqual(0,c.frontOffice.election.promises.Count);
        }
        [Test] public void WonElectionKeepsTheChairman()
        {
            c.frontOffice.election=new ElectionState{membersClub=true,nextYear=c.world.year};c.frontOffice.fanMood=80;c.life.boardTrust=70;string old=c.frontOffice.chairman;
            c.frontOffice.election.promises.Add(new ElectionPromise{id="prix",baseline=c.world.ticket});c.FoElectionForTests(db);
            Assert.AreEqual("réélu",c.frontOffice.election.lastOutcome);Assert.AreEqual(old,c.frontOffice.chairman);
        }
        // ---- économie ----
        [Test] public void MinorityStakeInASmallClubIsReachableAfterAFewSuccessfulSeasons()
        {
            long revenue=15000000;long fortune=FrontOfficeBoard.InitialFortune(revenue)+FrontOfficeBoard.Bonus(revenue,FrontOfficeBoard.SigningBonusMonths);
            for(int season=0;season<3;season++){for(int m=0;m<12;m++)fortune=FrontOfficeBoard.NextFortune(fortune,revenue);fortune+=FrontOfficeBoard.Bonus(revenue,FrontOfficeBoard.ObjectiveBonusMonths);}
            fortune+=FrontOfficeBoard.Bonus(revenue,FrontOfficeBoard.TitleBonusMonths);
            Assert.GreaterOrEqual(fortune,FrontOfficeBoard.StakePrice(revenue,0,3,15));  // 3 % au moins, président réticent
        }
        [Test] public void MonthlyWorksPaymentsStayProportionalToClubSize()
        {
            foreach(long revenue in new long[]{3000000,15000000,100000000,500000000}){
                var s=new FrontOfficeState();var o=FrontOfficeStadium.NewStadium(s,(int)Math.Max(4000,Math.Sqrt(revenue)*3),revenue,2026,new BoardContext{cash=revenue,annualRevenue=revenue,confidence=90},70);
                if(o.verdict==Verdict.Acceptable)Assert.LessOrEqual(o.installment*12,revenue*.25f,"installment "+revenue); else Assert.AreNotEqual(Verdict.Recommended,o.verdict);
                Assert.LessOrEqual(o.months,FrontOfficeStadium.MaxWorksMonths);
            }
        }
        [Test] public void ReputationScalesCostsAndIncomes()
        {
            Assert.Greater(FrontOfficeStadium.ExpansionCost(8000,100),FrontOfficeStadium.ExpansionCost(8000,40));
            Assert.Greater(FrontOfficeStadium.NamingAnnual(100000000,1000000,10,100),FrontOfficeStadium.NamingAnnual(100000000,1000000,10,40));
            Assert.Greater(FrontOfficeFans.ShirtPriceFor(100),FrontOfficeFans.ShirtPriceFor(40));
            Assert.Greater(FrontOfficeClubLife.Tours(100000000,1000000,true,false,100)[0].feePerMatch,FrontOfficeClubLife.Tours(100000000,1000000,true,false,40)[0].feePerMatch);
        }
        [Test] public void ChangingClubResetsClubStateButKeepsTheFortune()
        {
            c.frontOffice.personalFortune=777777;c.frontOffice.stakePercent=20;c.club="c1";c.EnsureFrontOffice(db);
            Assert.AreEqual(0,c.frontOffice.stakePercent);Assert.GreaterOrEqual(c.frontOffice.personalFortune,777777);Assert.AreEqual("c1",c.frontOffice.foClub);
        }
        [Test] public void FiveYearsOfNeutralPlayNeverDrainsOrInflatesTheClubCash()
        {
            foreach(long revenue in new long[]{5000000,100000000,600000000}){
                var k=new Career{club="c0"};db.clubs[0].annualRevenue=revenue;k.lineup=Career.Select(db,k.club,k.tactic);k.EnsureWorld(db);k.EnsureFrontOffice(db);k.life.revenue=revenue;k.life.cash=revenue/10;
                long start=k.life.cash;long fortune=k.frontOffice.personalFortune;
                for(int month=1;month<=60;month++){k.life.day=month*30;k.life.cash=Math.Max(k.life.cash,0);k.FrontOfficeMonthForTests(db);}
                Assert.GreaterOrEqual(k.life.cash,0,"cash "+revenue);Assert.LessOrEqual(Math.Abs(k.life.cash-start),revenue*5/100,"drift "+revenue);Assert.Greater(k.frontOffice.personalFortune,fortune);Assert.GreaterOrEqual(k.world.debt,0);
            }
        }

        // ---- économie d'un grand club en jeu neutre ----
        [Test] public void SurplusBeyondTheReserveIsPaidOutAndBoundsCashOverFiveYears()
        {
            Assert.AreEqual(0,FrontOfficeBoard.Dividend(100,1000));Assert.AreEqual(0,FrontOfficeBoard.Surplus(250,1000));
            long revenue=600000000;c.life.revenue=revenue;c.life.cash=revenue*80/100;long before=c.life.cash;
            c.FoSeasonEndForTests(db);
            Assert.AreEqual(before-FrontOfficeBoard.Dividend(before,revenue),c.life.cash);Assert.Less(c.life.cash,before);
            // Cinq saisons passives à +30 % des recettes de résultat net : sans dividende 1,75 x recettes, avec dividende sous 0,5 x.
            c.life.cash=revenue/4;
            for(int year=0;year<5;year++){c.life.cash+=revenue*30/100;c.world.year++;c.FoSeasonEndForTests(db);}
            Assert.LessOrEqual(c.life.cash,revenue/2);Assert.GreaterOrEqual(c.life.cash,revenue/4);
        }
        [Test] public void NoDividendBelowTheReserveOrForAMajorityOwnerAndSurplusRaisesTheTransferCeiling()
        {
            long revenue=100000000;c.life.revenue=revenue;c.life.cash=revenue/5;c.FoSeasonEndForTests(db);Assert.AreEqual(revenue/5,c.life.cash);
            c.life.cash=revenue*2;c.frontOffice.stakePercent=FrontOfficeBoard.MajorityStake;c.FoSeasonEndForTests(db);Assert.AreEqual(revenue*2,c.life.cash);
            c.frontOffice.stakePercent=0;c.world.transferSpent=0;
            c.life.cash=revenue*3/10;long normal=c.TransferBudget;c.life.cash=revenue*2;long rich=c.TransferBudget;
            Assert.Greater(rich,normal);Assert.Greater(rich,revenue*12/100);
        }

        // ---- clubs de membres ----
        [Test] public void MembersClubFollowsTheCountryTraditionAndIsStable()
        {
            int de=0,en=0,unknown=0;
            for(int i=0;i<2000;i++){string id="club"+i;bool a=FrontOfficeElections.IsMembersClub(id,"Allemagne"),b=FrontOfficeElections.IsMembersClub(id,"Angleterre");
                if(a)de++;if(b)en++;if(FrontOfficeElections.IsMembersClub(id))unknown++;
                if(b)Assert.IsTrue(a,"Monotone : membre en Angleterre implique membre en Allemagne pour le même identifiant.");
                Assert.AreEqual(a,FrontOfficeElections.IsMembersClub(id,"Allemagne"));}
            Assert.That(de,Is.InRange(1350,1650));Assert.That(en,Is.InRange(120,280));Assert.That(unknown,Is.InRange(420,580));
            Assert.AreEqual(FrontOfficeElections.UnknownCountryMembersPercent,FrontOfficeElections.MembersPercent(null));
        }
        [Test] public void ElectionUsesTheClubCountryFromTheDatabase()
        {
            db.clubs[0].country="Allemagne";bool expected=FrontOfficeElections.IsMembersClub("c0","Allemagne");
            var k=new Career{club="c0"};k.lineup=Career.Select(db,k.club,k.tactic);k.EnsureWorld(db);k.EnsureFrontOffice(db);k.frontOffice.election.nextYear=0;k.frontOffice.election.membersClub=!expected;k.life.day=30;k.FrontOfficeMonthForTests(db);
            Assert.AreEqual(expected,k.frontOffice.election.membersClub);
        }
    }
}
