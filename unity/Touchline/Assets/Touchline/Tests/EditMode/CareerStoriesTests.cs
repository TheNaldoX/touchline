using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class CareerStoriesTests
    {
        Database db;Career c;string pid;
        [SetUp] public void Setup()
        {
            db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureManagement();c.EnsureStories();
            pid=c.life.players.First(p=>db.Find(p.id).age>=24&&db.Find(p.id).age<=26&&!db.Find(p.id).Goalkeeper).id;c.life.players.ForEach(p=>p.lastTalk=-100);
            ManagementTestKit.Days(c,db,1);   // première passe de l'observateur : pas d'histoire pour le passé
        }
        Fixture Played(string rival,int own,int other,int dayOffset=0)
        {
            var f=new Fixture{id="story-"+rival+c.life.day,league="fra.1",home=c.club,away=rival,day=c.life.day+dayOffset,hg=own,ag=other,played=true};c.world.fixtures.Add(f);return f;
        }
        [Test] public void ArchetypeFollowsPersonalityAndAge()
        {
            Assert.AreEqual("Râleur",StoryRules.Archetype("Ambitieux",30));Assert.AreEqual("Sensible",StoryRules.Archetype("Réservé",22));
            Assert.AreEqual("Leader",StoryRules.Archetype("Exigeant",31));Assert.AreEqual("Pro",StoryRules.Archetype("Collectif",21));
        }
        [Test] public void IgnoringAGrumblerCostsMoreThanAPromiseAndMoreForRaleurs()
        {
            foreach(var a in new[]{"Râleur","Sensible","Leader","Pro"}){
                var ignore=StoryRules.GrievanceEffect(a,"ignore");var promise=StoryRules.GrievanceEffect(a,"promise");Assert.Less(ignore.morale,0);Assert.Greater(promise.morale,ignore.morale);
            }
            Assert.Less(StoryRules.GrievanceEffect("Râleur","ignore").morale,StoryRules.GrievanceEffect("Pro","ignore").morale);
            Assert.Greater(StoryRules.GrievanceEffect("Sensible","reassure").morale,StoryRules.GrievanceEffect("Râleur","reassure").morale);
        }
        [Test] public void UnusedUnhappyKeyPlayerOpensAGrievanceThatCanBeResolved()
        {
            c.life.matches=20;for(int i=0;i<8;i++)c.world.fixtures.Add(new Fixture{id="gr"+i,league="fra.1",home=c.club,away="c2",day=c.life.day,hg=1,ag=1,played=true});var p=c.Person(pid);p.appearances=0;p.morale=40;c.world.contracts.First(x=>x.player==pid&&x.club==c.club).role="key";
            while(c.life.day%7!=3)ManagementTestKit.Days(c,db,1);p.morale=40;ManagementTestKit.Days(c,db,7);
            var story=c.OpenStories().FirstOrDefault(e=>e.kind==StoryRules.Grievance&&e.player==pid);Assert.IsNotNull(story,"plainte attendue");
            var mail=c.life.messages.Last(m=>m.action=="story");Assert.IsTrue(c.MessageNeedsDecision(mail));Assert.AreEqual(story.due,c.MessageDecisionDeadline(mail));
            float before=p.morale;c.ResolveStory(db,story.id,"promise");Assert.AreEqual("resolved",story.status);Assert.IsFalse(c.MessageNeedsDecision(mail));
            Assert.Greater(p.morale,before-.01f);Assert.IsTrue(c.OpenPromises(pid).Any());
            Assert.Throws<InvalidOperationException>(()=>c.ResolveStory(db,story.id,"reassure"));
        }
        [Test] public void UnansweredGrievanceExpiresWithAPenalty()
        {
            var p=c.Person(pid);var d=db.Find(pid);var s=c.EnsureStories();
            var e=new StoryEvent{id=++s.serial,day=c.life.day,due=c.life.day+1,kind=StoryRules.Grievance,player=pid,title="t",text="x",options=StoryRules.Options(StoryRules.Grievance).Select(o=>o.key).ToArray()};s.events.Add(e);
            p.morale=60;ManagementTestKit.Days(c,db,3);Assert.AreEqual("expired",e.status);Assert.AreEqual("ignore",e.choice);Assert.Less(p.morale,60);
        }
        [Test] public void HeavyDefeatCreatesARevengeRivalryThatFlavoursTheNextMeeting()
        {
            Played("c1",0,5);ManagementTestKit.Days(c,db,1);var r=c.RivalryWith("c1");Assert.IsNotNull(r);Assert.AreEqual("revanche",r.origin);Assert.Greater(r.heat,StoryRules.StoryHeat);
            Played("c2",1,1);ManagementTestKit.Days(c,db,1);Assert.IsNull(c.RivalryWith("c2"));
            float board=c.life.boardTrust;Played("c1",2,0);ManagementTestKit.Days(c,db,1);Assert.AreEqual(1,c.RivalryWith("c1").wins);Assert.Greater(c.life.boardTrust,board);
        }
        [Test] public void DerbyTableMatchesRealNamesBothWays()
        {
            Assert.IsTrue(StoryRules.IsDerby("AC Milan","Inter Milan"));Assert.IsTrue(StoryRules.IsDerby("Inter Milan","AC Milan"));Assert.IsFalse(StoryRules.IsDerby("Club 0","Club 1"));
        }
        [Test] public void RivalryStoryOpensBeforeTheMatchAndFireRaisesAmbitiousMorale()
        {
            var s=c.EnsureStories();s.rivalries.Add(new RivalryRecord{rival="c1",origin="derby",heat=70,since=c.life.day});
            var fx=new Fixture{id="rv1",league="fra.1",home=c.club,away="c1",day=c.life.day+2};c.world.fixtures.Add(fx);c.life.nextFixture=fx.day;
            ManagementTestKit.Days(c,db,1);var e=c.OpenStories().FirstOrDefault(x=>x.kind==StoryRules.Rivalry);Assert.IsNotNull(e);
            var amb=c.life.players.First(p=>c.CareerPersonality(p.id)=="Ambitieux");float m=amb.morale;c.ResolveStory(db,e.id,"fire");Assert.Greater(amb.morale,m);Assert.AreEqual("fire",c.RivalryWith("c1").stance);
        }
        [Test] public void RivalryHeatDecaysButDerbyKeepsAFloor()
        {
            var s=c.EnsureStories();s.rivalries.Add(new RivalryRecord{rival="c1",origin="derby",heat=41});s.rivalries.Add(new RivalryRecord{rival="c2",origin="revanche",heat=.3f});
            while(c.life.day%7!=2)ManagementTestKit.Days(c,db,1);ManagementTestKit.Days(c,db,1+7);
            Assert.GreaterOrEqual(c.RivalryWith("c1").heat,StoryRules.DerbyFloor);Assert.IsNull(c.RivalryWith("c2"));
        }
        [Test] public void BrokenPromisesAndPoorMoraleSplitTheDressingRoom()
        {
            c.life.matches=10;foreach(var p in c.life.players){p.morale=30;p.trust=25;}var s=c.EnsureStories();s.cohesion=40;
            for(int i=0;i<4;i++)c.management.promises.Add(new PromiseRecord{id=i+1,player=pid,kind="starts",status="broken",resolved=c.life.day});
            Assert.Less(c.CohesionTarget(db),StoryRules.DivisionBelow);
            for(int i=0;i<30&&!c.OpenStories().Any(e=>e.kind==StoryRules.Division);i++)ManagementTestKit.Days(c,db,1);
            var e2=c.OpenStories().FirstOrDefault(e=>e.kind==StoryRules.Division);Assert.IsNotNull(e2);Assert.Less(c.DressingRoomModifier(),0);
            float coh=s.cohesion;c.ResolveStory(db,e2.id,"meeting");Assert.Greater(s.cohesion,coh);
        }
        [Test] public void LeadersAreTheMostExperiencedAndTrustedAndModifierIsBounded()
        {
            var leaders=c.DressingLeaders(db);Assert.AreEqual(StoryRules.LeadersCount,leaders.Count);
            Assert.Greater(c.LeaderScore(db,leaders[0]),c.LeaderScore(db,c.life.players.Where(p=>!leaders.Contains(p.id)).First().id)-.001f);
            Assert.AreEqual(StoryRules.CohesionModifierMax,StoryRules.ModifierFor(100),1e-6f);Assert.AreEqual(-StoryRules.CohesionModifierMax,StoryRules.ModifierFor(0),1e-6f);
        }
        [Test] public void ReassureWorksOnSensitivePlayersAndUnfairCriticismOfALeaderHurtsCohesion()
        {
            var p=c.Person(pid);p.morale=50;var o=c.PrivateChat(db,pid,PrivateChats.Reassure);Assert.IsTrue(o.deserved);Assert.GreaterOrEqual(o.morale,.5f);
            Assert.Greater(PrivateChats.Resolve("Réservé",PrivateChats.Reassure,true,0).morale,PrivateChats.Resolve("Ambitieux",PrivateChats.Reassure,true,0).morale);
            var lead=c.DressingLeaders(db)[0];c.Person(lead).lastTalk=-100;var s=c.EnsureStories();s.cohesion=60;
            c.PrivateChat(db,lead,PrivateChats.Criticize);Assert.LessOrEqual(s.cohesion,60);
        }
        [Test] public void PressQuotesBecomeHeadlinesAndAnEchoStoryFollowsALoss()
        {
            Assert.AreNotEqual(StoryRules.QuoteHeadline("ambition","after",-1),StoryRules.QuoteHeadline("ambition","after",1));Assert.IsNull(StoryRules.QuoteHeadline("calm","after",-1));
            var s=c.EnsureStories();var f=Played("c1",0,1);s.quotes.Add(new PressQuote{day=c.life.day,tone="ambition",phase="before",fixture=f.id});
            ManagementTestKit.Days(c,db,1);var e=c.OpenStories().FirstOrDefault(x=>x.kind==StoryRules.Echo);Assert.IsNotNull(e);
            float supporters=c.world.supporterTrust;c.ResolveStory(db,e.id,"own");Assert.Greater(c.world.supporterTrust,supporters);
        }
        [Test] public void LowBoardConfidenceIssuesAnUltimatumWhoseOutcomeIsJudged()
        {
            c.life.boardTrust=30;while(c.life.day%7!=3)ManagementTestKit.Days(c,db,1);c.life.boardTrust=30;ManagementTestKit.Days(c,db,7);
            var e=c.OpenStories().FirstOrDefault(x=>x.kind==StoryRules.Ultimatum);Assert.IsNotNull(e);c.ResolveStory(db,e.id,"commit");Assert.Greater(c.management.stories.ultimatumDue,c.life.day);
            float trust=c.life.boardTrust;for(int i=0;i<2;i++){Played("c1",0,2);ManagementTestKit.Days(c,db,1);}
            ManagementTestKit.Days(c,db,StoryRules.UltimatumDays+1);Assert.Less(c.life.boardTrust,trust);Assert.AreEqual(-1,c.management.stories.ultimatumDue);
        }
        [Test] public void ResigningFreesTheJobCostsReputationAndVoidsOpenStories()
        {
            var s=c.EnsureStories();s.events.Add(new StoryEvent{id=++s.serial,kind=StoryRules.Division,options=new[]{"ignore"}});float rep=c.life.reputation;
            Assert.IsTrue(c.CanResign);c.ResignManager(db);Assert.AreEqual("dismissed",c.world.managerStatus);Assert.Less(c.life.reputation,rep);Assert.IsFalse(s.events.Any(e=>e.status=="open"));
            Assert.Throws<InvalidOperationException>(()=>c.ResignManager(db));Assert.IsNotEmpty(Career.ReputationTier(c.life.reputation));
        }
        [Test] public void StoriesSurviveSerializationAndOldSavesGetEmptyState()
        {
            var s=c.EnsureStories();s.rivalries.Add(new RivalryRecord{rival="c1",origin="derby",heat=55});s.cohesion=42;s.events.Add(new StoryEvent{id=++s.serial,kind=StoryRules.Echo,title="t",options=new[]{"own","soften"}});
            var back=JsonUtility.FromJson<ManagementState>(JsonUtility.ToJson(c.management));Assert.AreEqual(55,back.stories.rivalries[0].heat,.01f);Assert.AreEqual(42,back.stories.cohesion,.01f);Assert.AreEqual(2,back.stories.events[0].options.Length);
            var old=JsonUtility.FromJson<ManagementState>("{\"scheduleOn\":false}");Assert.AreEqual(0,old.stories?.events.Count??0); // JsonUtility d’Unity instancie la classe absente (vide) ; la forme null n’existe que hors Unityvar c2=new Career{club="c0"};c2.management=old;c2.life=c.life;Assert.IsNotNull(c2.EnsureStories());Assert.AreEqual(StoryRules.StartCohesion,c2.EnsureStories().cohesion,.01f);
        }
    }
}
