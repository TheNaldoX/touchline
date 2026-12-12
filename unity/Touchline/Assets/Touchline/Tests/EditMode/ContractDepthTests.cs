using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class ContractDepthTests
    {
        Database db;Career c;string pid;
        static ContractContext Ctx(float rating=65,float squad=65,float rep=70,int age=26,bool renewal=false,float happy=55,string role="starter",long legacy=10000)
            =>new ContractContext{rating=rating,squadAverage=squad,clubReputation=rep,age=age,years=3,renewal=renewal,happiness=happy,role=role,position="MF",legacyWage=legacy,value=5000000,currentWage=legacy};
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureManagement();pid=c.life.players.First(p=>db.Find(p.id).age>=24&&db.Find(p.id).age<=26).id;}

        // ---- modèle ----
        [Test] public void NeutralPlayerKeepsTheLegacyDemand(){Assert.AreEqual(1f,ContractModel.WageFactor(Ctx()),.001f);Assert.AreEqual(10000,ContractModel.DemandedWeekly(Ctx()));}
        [Test] public void DemandRisesWithRatingSmallClubsAndKeyStatus()
        {
            long baseWage=ContractModel.DemandedWeekly(Ctx());
            Assert.Greater(ContractModel.DemandedWeekly(Ctx(rating:80)),baseWage);Assert.Greater(ContractModel.DemandedWeekly(Ctx(rep:35)),baseWage);Assert.Greater(ContractModel.DemandedWeekly(Ctx(role:"key")),baseWage);
            Assert.Less(ContractModel.DemandedWeekly(Ctx(age:19)),baseWage);Assert.Less(ContractModel.DemandedWeekly(Ctx(age:35)),baseWage);Assert.Less(ContractModel.DemandedWeekly(Ctx(role:"youth")),baseWage);
        }
        [Test] public void UnhappyPlayersAskMoreToRenew()
        {
            Assert.Greater(ContractModel.DemandedWeekly(Ctx(renewal:true,happy:20)),ContractModel.DemandedWeekly(Ctx(renewal:true,happy:80)));
        }
        [Test] public void AgentFeeScalesWithRatingYearsAndHalvesOnRenewal()
        {
            long star=ContractModel.AgentFee(100000,4,82,false),mid=ContractModel.AgentFee(100000,4,72,false),low=ContractModel.AgentFee(100000,4,60,false);
            Assert.Greater(star,mid);Assert.Greater(mid,low);Assert.AreEqual(star/2,ContractModel.AgentFee(100000,4,82,true),2);Assert.Greater(ContractModel.AgentFee(100000,5,72,false),mid);
        }
        [Test] public void BonusesAndClausesCountTowardsThePackage()
        {
            var none=ContractModel.PackageWeekly(10000,0,null,3,"MF",70);
            Assert.AreEqual(10000,none);
            Assert.Greater(ContractModel.PackageWeekly(10000,2000,null,3,"MF",70),none);
            Assert.Greater(ContractModel.PackageWeekly(10000,0,new ContractExtras{goalBonus=10000},3,"FW",70),ContractModel.PackageWeekly(10000,0,new ContractExtras{goalBonus=10000},3,"DF",70));
            Assert.Greater(ContractModel.PackageWeekly(10000,0,new ContractExtras{cleanSheetBonus=10000},3,"GK",70),ContractModel.PackageWeekly(10000,0,new ContractExtras{cleanSheetBonus=10000},3,"FW",70));
            Assert.Greater(ContractModel.PackageWeekly(10000,0,new ContractExtras{yearlyRisePercent=10},4,"MF",70),none);Assert.Greater(ContractModel.PackageWeekly(10000,0,new ContractExtras{signingFee=520000},3,"MF",70),none);
        }
        [Test] public void VerdictAcceptsCountersOrRefusesCoherently()
        {
            var ctx=Ctx();Assert.AreEqual(ContractVerdict.Accept,ContractModel.Evaluate(ctx,10000,0,null).verdict);
            var counter=ContractModel.Evaluate(ctx,8500,0,null);Assert.AreEqual(ContractVerdict.Counter,counter.verdict);Assert.AreEqual(10000,counter.counterWage);
            Assert.AreEqual(ContractVerdict.Refuse,ContractModel.Evaluate(ctx,4000,0,null).verdict);
            // des primes comblent l'écart : le salaire demandé baisse d'autant
            var withBonus=ContractModel.Evaluate(ctx,8500,0,new ContractExtras{signingFee=52*3*1600});Assert.AreEqual(ContractVerdict.Accept,withBonus.verdict);
            var old=Ctx(age:35);old.years=4;Assert.AreEqual(ContractVerdict.Refuse,ContractModel.Evaluate(old,50000,0,null).verdict);
        }
        // ---- carrière ----
        [Test] public void RenewalGoesThroughTheModelAndExtrasAreChargedAndRecorded()
        {
            var p=db.Find(pid);var contract=c.world.contracts.First(x=>x.player==pid&&x.club==c.club);
            var extras=new ContractExtras{signingFee=100000,goalBonus=5000,cleanSheetBonus=3000,yearlyRisePercent=5,minFeeHigherDivision=9000000};
            c.life.cash=c.life.revenue;c.ProposeTransfer(db,pid,0,(long)(p.wage*1.6),3,"starter",extras:extras);
            ManagementTestKit.Days(c,db,3);var o=c.world.offers.Last(x=>x.player==pid);Assert.AreEqual("accepted",o.status);
            long cash=c.life.cash;c.SignTransfer(db,pid);Assert.Less(c.life.cash,cash-100000+1);   // prime de signature + frais d'agent
            var rec=c.ClausesOf(pid);Assert.IsNotNull(rec);Assert.AreEqual(5000,rec.goalBonus);Assert.AreEqual(9000000,rec.minFeeHigherDivision);Assert.Greater(rec.agentFeePaid,0);
        }
        [Test] public void InsultingOfferIsWithdrawnAndLowOfferGetsACounter()
        {
            var p=db.Find(pid);c.ProposeTransfer(db,pid,0,Math.Max(1,p.wage/3),2,"starter");ManagementTestKit.Days(c,db,3);Assert.AreEqual("withdrawn",c.world.offers.Last(x=>x.player==pid).status);
            c.world.offers.Last(x=>x.player==pid).due=-100;ManagementTestKit.Days(c,db,31);
            c.ProposeTransfer(db,pid,0,(long)(p.wage*1.0),2,"starter");ManagementTestKit.Days(c,db,3);var o=c.world.offers.Last(x=>x.player==pid);Assert.AreEqual("counter",o.status);Assert.Greater(o.wage,(long)(p.wage*1.0));
        }
        [Test] public void InvalidExtrasAreRejected()
        {
            var p=db.Find(pid);Assert.Throws<ArgumentException>(()=>c.ProposeTransfer(db,pid,0,p.wage*2,2,"starter",extras:new ContractExtras{yearlyRisePercent=50}));
            Assert.Throws<ArgumentException>(()=>c.ProposeTransfer(db,pid,0,p.wage*2,2,"starter",extras:new ContractExtras{goalBonus=-1}));
        }
        [Test] public void GoalAndCleanSheetBonusesArePaidThroughTheLedger()
        {
            var fw=c.life.players.First(x=>PlayerStats.Group(db.Find(x.id).position)=="FW").id;var gk=c.life.players.First(x=>db.Find(x.id).Goalkeeper).id;
            c.ContractClauses().Add(new ClauseRecord{player=fw,goalBonus=7000});c.ContractClauses().Add(new ClauseRecord{player=gk,cleanSheetBonus=4000});
            long cash=c.life.cash;var events=new System.Collections.Generic.List<MatchEvent>{new MatchEvent{kind="goal",side=0,player=fw},new MatchEvent{kind="goal",side=0,player=fw}};
            c.PayMatchClauseBonuses(db,new[]{fw,gk},events,0);Assert.AreEqual(cash-2*7000-4000,c.life.cash);
            c.PayMatchClauseBonuses(db,new[]{fw,gk},new System.Collections.Generic.List<MatchEvent>(),1);Assert.AreEqual(cash-2*7000-4000,c.life.cash);
        }
        [Test] public void YearlyRiseRaisesTheWageOnTheAnniversaryOnly()
        {
            var contract=c.world.contracts.First(x=>x.player==pid&&x.club==c.club);contract.until=c.life.day+2000;var rec=new ClauseRecord{player=pid,yearlyRisePercent=10,lastRiseDay=c.life.day};c.ContractClauses().Add(rec);
            long wage=db.Find(pid).wage;c.life.day=(c.life.day/7+1)*7;c.ClauseRisesDay(db);Assert.AreEqual(wage,db.Find(pid).wage);
            rec.lastRiseDay=c.life.day-366;c.ClauseRisesDay(db);Assert.AreEqual((long)(wage*1.1f),db.Find(pid).wage);Assert.AreEqual(db.Find(pid).wage,contract.wage);
        }
        [Test] public void MinimumFeeAppliesOnlyToHigherDivisionBuyers()
        {
            db.leagues=new[]{new LeagueData{id="fra.1",tier=1},new LeagueData{id="fra.2",tier=2}};db.clubs.First(x=>x.id=="c0").league="fra.2";
            c.ContractClauses().Add(new ClauseRecord{player=pid,minFeeHigherDivision=8000000});
            Assert.AreEqual(8000000,c.MinimumSaleFee(db,pid,"c1"));db.clubs.First(x=>x.id=="c2").league="fra.2";Assert.AreEqual(0,c.MinimumSaleFee(db,pid,"c2"));Assert.AreEqual(0,c.MinimumSaleFee(db,"p90","c1"));
        }
        [Test] public void ReleaseClauseCanBeTriggeredByARicherClubOnlyInTheWindow()
        {
            var contract=c.world.contracts.First(x=>x.player==pid&&x.club==c.club);contract.releaseClause=db.Find(pid).value;contract.until=c.life.day+2000;
            c.life.day=100;Assert.IsFalse(c.WindowOpen);c.ReleaseClauseDay(db);Assert.AreEqual(c.club,db.Find(pid).team);   // 23 septembre : fenêtre fermée
            string buyer=null;for(int d=0;d<=600&&buyer==null;d+=10){c.life.day=d;if(!c.WindowOpen)continue;c.ReleaseClauseDay(db);if(db.Find(pid).team!=c.club)buyer=db.Find(pid).team;}
            Assert.IsNotNull(buyer);Assert.AreEqual(buyer,contract.club);Assert.IsFalse(c.life.players.Any(x=>x.id==pid));
        }
        [Test] public void NoClauseMeansNoForcedDeparture()
        {
            for(int d=0;d<=600;d+=10){c.life.day=d;c.ReleaseClauseDay(db);}Assert.AreEqual(c.club,db.Find(pid).team);
        }
        [Test] public void ClausesSurviveSerializationAndOldSavesHaveNone()
        {
            c.ContractClauses().Add(new ClauseRecord{player=pid,goalBonus=1,yearlyRisePercent=3});var back=JsonUtility.FromJson<ManagementState>(JsonUtility.ToJson(c.management));
            Assert.AreEqual(1,back.clauses.Count);Assert.AreEqual(3,back.clauses[0].yearlyRisePercent);Assert.IsNull(new Career().management);
        }
    }
}
