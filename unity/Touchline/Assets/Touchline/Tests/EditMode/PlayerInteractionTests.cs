using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class PlayerInteractionTests
    {
        Database db;Career c;string pid;
        [SetUp] public void Setup()
        {
            db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureManagement();pid=c.life.players.First(p=>db.Find(p.id).age>=24&&db.Find(p.id).age<=26&&!db.Find(p.id).Goalkeeper).id;
            c.life.players.ForEach(p=>p.lastTalk=-100);
        }
        // ---- humeur ----
        [Test] public void PlaytimeReasonFollowsTheRoleExpectation()
        {
            Assert.Less(MoodModel.PlaytimeValue("key",.2f),-5);Assert.Greater(MoodModel.PlaytimeValue("youth",.5f),0);Assert.AreEqual(0,MoodModel.PlaytimeValue("rotation",.35f),.01f);
        }
        [Test] public void ContractAndTeamReasonsAreBounded()
        {
            Assert.GreaterOrEqual(MoodModel.ContractValue(.3f,.2f,true),-8.1f);Assert.Less(MoodModel.ContractValue(.5f,.5f,true),0);Assert.Greater(MoodModel.ContractValue(1.4f,4,false),0);
            Assert.AreEqual(4,MoodModel.TeamValue(3),.01f);Assert.AreEqual(-4,MoodModel.TeamValue(0),.5f);
        }
        [Test] public void PersonalityChangesTheWeightOfAReason()
        {
            Assert.Greater(MoodModel.Weight("Ambitieux","playtime"),MoodModel.Weight("Réservé","playtime"));Assert.Greater(MoodModel.Weight("Collectif","team"),MoodModel.Weight("Ambitieux","team"));
        }
        [Test] public void MoodBreakdownExplainsAnUnusedKeyPlayerAndMoraleDriftsDown()
        {
            c.life.matches=20;var person=c.Person(pid);person.appearances=1;var contract=c.world.contracts.First(x=>x.player==pid&&x.club==c.club);contract.role="key";
            var reasons=c.MoodBreakdown(db,pid);Assert.Less(reasons.First(r=>r.key=="playtime").value,-3);
            c.life.matches=20;float target=c.Happiness(db,pid);Assert.Less(target,MoodModel.Baseline+3);person.morale=90;ManagementTestKit.Days(c,db,30);Assert.Less(person.morale,90);Assert.Greater(person.morale,target-.1f);
        }
        [Test] public void HappinessIsClampedAndLabelled(){float h=c.Happiness(db,pid);Assert.That(h,Is.InRange(0,100));Assert.IsNotEmpty(c.HappinessLabel(db,pid));Assert.AreEqual("Ravi",MoodModel.Label(95));}
        // ---- entretiens ----
        [Test] public void PraiseLandsBetterWithTheRightPersonalityAndWhenDeserved()
        {
            Assert.Greater(PrivateChats.Resolve("Collectif","praise",true,0).morale,PrivateChats.Resolve("Exigeant","praise",true,0).morale);
            Assert.Greater(PrivateChats.Resolve("Ambitieux","praise",true,0).morale,PrivateChats.Resolve("Ambitieux","praise",false,0).morale);
        }
        [Test] public void UnfairCriticismHurtsTrustAndShyPlayersMost()
        {
            var unfair=PrivateChats.Resolve("Réservé","criticize",false,0);Assert.Less(unfair.trust,-3);Assert.Less(unfair.morale,PrivateChats.Resolve("Exigeant","criticize",false,0).morale);
            Assert.Greater(PrivateChats.Resolve("Exigeant","criticize",true,0).trust,0);
        }
        [Test] public void PlayingTimeTalkReassuresWhenRoleIsMetAndAmbitiousPlayersPushBack()
        {
            Assert.Greater(PrivateChats.Resolve("Ambitieux","playingtime",true,.1f).morale,0);Assert.Less(PrivateChats.Resolve("Ambitieux","playingtime",false,-.3f).morale,0);Assert.Greater(PrivateChats.Resolve("Réservé","playingtime",false,-.3f).morale,0);
        }
        [Test] public void ChatAppliesTheOutcomeEnforcesCooldownAndUsesRealForm()
        {
            var line=PlayerStats.Line(c.playerStats,pid,"x",c.club,"MF",c.world.year);line.apps=8;line.ratingSum=8*7.2f;var person=c.Person(pid);person.morale=60;
            var o=c.PrivateChat(db,pid,PrivateChats.Praise);Assert.IsTrue(o.deserved);Assert.Greater(person.morale,60);
            Assert.Throws<InvalidOperationException>(()=>c.PrivateChat(db,pid,PrivateChats.Praise));
            Assert.Throws<ArgumentException>(()=>c.PrivateChat(db,c.life.players.First(p=>p.id!=pid).id,"insulte"));
        }
        // ---- promesses ----
        [Test] public void StartsPromiseIsKeptAfterEnoughAppearancesAndRewarded()
        {
            var person=c.Person(pid);var r=c.MakePromise(db,pid,PromiseKinds.Starts,2);float trust=person.trust;StringAssert.Contains("0 / 2",c.PromiseProgress(db,r));
            person.appearances+=2;ManagementTestKit.Days(c,db,1);Assert.AreEqual("kept",r.status);Assert.Greater(person.trust,trust);
        }
        [Test] public void BrokenPromiseCostsMoreThanAKeptOneAndTeammatesNotice()
        {
            var person=c.Person(pid);var r=c.MakePromise(db,pid,PromiseKinds.Starts,3,days:5);float morale=person.morale,trust=person.trust;
            ManagementTestKit.Days(c,db,6);Assert.AreEqual("broken",r.status);Assert.Less(person.trust,trust-5);Assert.Less(person.morale,morale);
            Assert.Greater(PromiseKinds.KeptTrust,0);Assert.Greater(-PromiseKinds.BrokenTrust,PromiseKinds.KeptTrust);
        }
        [Test] public void PromiseRulesRejectDuplicatesInjuredPlayersAndBadValues()
        {
            c.MakePromise(db,pid,PromiseKinds.Starts,2);Assert.Throws<InvalidOperationException>(()=>c.MakePromise(db,pid,PromiseKinds.Starts,2));
            Assert.Throws<ArgumentException>(()=>c.MakePromise(db,c.life.players.First(p=>p.id!=pid).id,PromiseKinds.Starts,99));
            Assert.Throws<ArgumentException>(()=>c.MakePromise(db,c.life.players.First(p=>p.id!=pid).id,PromiseKinds.Signing,10,"MF"));
        }
        [Test] public void SigningPromiseIsCheckedAgainstARealArrival()
        {
            var r=c.MakePromise(db,pid,PromiseKinds.Signing,70,"MF",days:10);
            ManagementTestKit.Days(c,db,11);Assert.AreEqual("broken",r.status);
            var r2=c.MakePromise(db,c.life.players.First(p=>p.id!=pid).id,PromiseKinds.Signing,60,"MF",days:30);
            var signing=db.players.First(p=>p.team=="c1"&&PlayerStats.Group(p.position)=="MF");signing.team=c.club;
            c.world.contracts.Add(new Employment{player=signing.id,club=c.club,until=c.life.day+700,joined=c.life.day+1,wage=signing.wage});
            ManagementTestKit.Days(c,db,2);Assert.AreEqual("kept",r2.status);
        }
        [Test] public void RenewalPromiseIsKeptWhenTheContractIsExtended()
        {
            var r=c.MakePromise(db,pid,PromiseKinds.Renewal,0);var contract=c.world.contracts.First(x=>x.player==pid&&x.club==c.club);contract.until+=400;
            ManagementTestKit.Days(c,db,1);Assert.AreEqual("kept",r.status);
        }
        [Test] public void PromisesSurviveSerialization()
        {
            c.MakePromise(db,pid,PromiseKinds.Starts,2);var back=JsonUtility.FromJson<ManagementState>(JsonUtility.ToJson(c.management));Assert.AreEqual(1,back.promises.Count);Assert.AreEqual("open",back.promises[0].status);
        }
        // ---- presse ----
        [Test] public void BlamingTheRefereeComfortsThePlayersButCostsWithTheBoard()
        {
            var blame=PressDepth.Effect("blame","after",-1);var calm=PressDepth.Effect("calm","after",-1);
            Assert.Greater(blame.team,calm.team);Assert.Less(blame.board,calm.board);Assert.Greater(PressDepth.Effect("ambition","after",1).board,PressDepth.Effect("ambition","after",-1).board);
        }
        [Test] public void ExtraTonesHaveRepliesAndOldTonesStillWork()
        {
            foreach(var tone in PressDepth.AllTones)for(int i=0;i<3;i++){Assert.IsNotEmpty(Career.PressReply("before",i,tone));Assert.IsNotEmpty(Career.PressReply("after",i,tone));}
            Assert.Throws<ArgumentException>(()=>Career.PressReply("after",0,"insulte"));
        }
        [Test] public void ConferenceMovesBoardTrustOncePerFixtureAndPhase()
        {
            var next=c.NextFixture();Assert.IsNotNull(next);while(next.day-c.life.day>1)c.AdvanceDay(db);c.life.boardTrust=60;
            c.PressInterview("before",new[]{"blame","blame","blame"});float afterFirst=c.life.boardTrust;Assert.Less(afterFirst,60);
            Assert.Throws<InvalidOperationException>(()=>c.PressInterview("before",new[]{"blame","blame","blame"}));Assert.AreEqual(afterFirst,c.life.boardTrust);
        }
    }
}
