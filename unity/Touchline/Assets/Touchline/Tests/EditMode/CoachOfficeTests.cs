using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class CoachOfficeTests
    {
        Database db;Career c;OfficeState o;
        [SetUp] public void Setup()
        {
            db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureManagement();o=c.EnsureOffice();c.life.players.ForEach(p=>p.lastTalk=-100);
            ManagementTestKit.Days(c,db,1);
        }
        Fixture Played(string rival,int own,int other,int dayOffset=0)
        {
            var f=new Fixture{id="office-"+rival+c.life.day+"-"+own+other,league="fra.1",home=c.club,away=rival,day=c.life.day+dayOffset,hg=own,ag=other,played=true};c.world.fixtures.Add(f);return f;
        }
        Fixture Upcoming(string rival,int inDays,bool knockout=false)
        {
            var f=new Fixture{id="office-next-"+rival+inDays,league="fra.1",home=c.club,away=rival,day=c.life.day+inDays,knockout=knockout};c.world.fixtures.Add(f);return f;
        }
        StoryEvent Open(string kind)=>c.OpenStories().FirstOrDefault(e=>e.kind==kind);

        [Test] public void EveryOfficeKindHasOptionsAndAnExpiryChoiceAmongThem()
        {
            foreach(var k in new[]{OfficeRules.CallPress,OfficeRules.CallAgent,OfficeRules.CallPraise,OfficeRules.CallWorry,OfficeRules.OwnerRumor,OfficeRules.OwnerNew,OfficeRules.Protest,OfficeRules.LifeBirth,OfficeRules.LifeWedding,OfficeRules.LifeHomesick,OfficeRules.LifeCaptain}){
                Assert.IsTrue(OfficeRules.Handles(k));var keys=StoryRules.Options(k).Select(x=>x.key).ToArray();Assert.GreaterOrEqual(keys.Length,2,k);Assert.IsTrue(Array.IndexOf(keys,OfficeRules.ExpiryChoice(k))>=0,k);
            }
            Assert.IsFalse(OfficeRules.Handles(StoryRules.Grievance));
        }
        [Test] public void AHeavyDefeatBringsAJournalistCallWhoseAnswerMovesTrust()
        {
            Played("c1",0,4);c.life.matches=10;ManagementTestKit.Days(c,db,1);var e=Open(OfficeRules.CallPress);Assert.IsNotNull(e);Assert.IsNotEmpty(e.rival);
            float board=c.life.boardTrust;c.ResolveStory(db,e.id,"deny");Assert.AreNotEqual(board,c.life.boardTrust);Assert.AreEqual(1,o.calls.Count);Assert.AreEqual("deny",o.calls[0].choice);
        }
        [Test] public void OnlyOneCallIsOpenAtATimeAndTheCooldownHolds()
        {
            c.life.matches=10;Played("c1",0,4);ManagementTestKit.Days(c,db,1);Played("c2",0,5);ManagementTestKit.Days(c,db,1);
            Assert.LessOrEqual(c.OpenStories().Count(x=>OfficeRules.IsCall(x.kind)),1);
        }
        [Test] public void AnAgentCallConcernsAContractAndCanBeAnsweredOrExpire()
        {
            c.life.matches=10;var squad=c.life.players.Select(p=>db.Find(p.id)).Where(d=>d.team==c.club).OrderByDescending(d=>d.rating).First();
            c.world.contracts.RemoveAll(x=>x.player==squad.id);c.world.contracts.Add(new Employment{player=squad.id,club=c.club,until=c.life.day+60});
            Assert.IsTrue(c.OpenAgentCall(db,o));var e=Open(OfficeRules.CallAgent);Assert.IsNotNull(e);
            var p=c.Person(e.player);float trust=p.trust;ManagementTestKit.Days(c,db,OfficeRules.CallDueDays+2);Assert.AreEqual("expired",e.status);Assert.AreEqual("firm",e.choice);Assert.Less(p.trust,trust);
        }
        [Test] public void TakeoverRunsFromRumorToNewOwnerWithCashAndName()
        {
            c.StartOwnerRumor(db,o);Assert.AreEqual(1,o.ownerStage);var rumor=Open(OfficeRules.OwnerRumor);Assert.IsNotNull(rumor);float sup=c.world.supporterTrust;c.ResolveStory(db,rumor.id,"reassure");Assert.Greater(c.world.supporterTrust,sup);
            c.OwnerArrives(db,o);Assert.AreEqual(2,o.ownerStage);Assert.AreEqual(o.ownerName,c.world.owner);var e=Open(OfficeRules.OwnerNew);Assert.IsNotNull(e);
            long cash=c.life.cash;c.ResolveStory(db,e.id,"welcome");Assert.Greater(c.life.cash,cash);Assert.AreEqual(o.ownerName,c.OwnerName);
        }
        [Test] public void GuaranteesBringSupportersButAFasterSmallerInjectionThanWelcome()
        {
            c.life.revenue=100000000;c.OwnerArrives(db,o);var e=Open(OfficeRules.OwnerNew);long cash=c.life.cash;float sup=c.world.supporterTrust;c.ResolveStory(db,e.id,"guarantees");
            Assert.Greater(c.world.supporterTrust,sup);long gain=c.life.cash-cash;Assert.Greater(gain,0);Assert.Less(gain,(long)(c.life.revenue*OfficeRules.OwnerInjectionShare));
        }
        [Test] public void LowTrustAndBadResultsRaiseBannersWhoseIgnoringCosts()
        {
            c.life.matches=10;c.world.supporterTrust=20;for(int i=0;i<4;i++)Played("c1",0,2,-i);
            c.OpenProtest(db,o);var e=Open(OfficeRules.Protest);Assert.IsNotNull(e);float sup=c.world.supporterTrust;ManagementTestKit.Days(c,db,OfficeRules.ProtestDueDays+2);
            Assert.AreEqual("ignore",e.choice);Assert.Less(c.world.supporterTrust,sup);Assert.GreaterOrEqual(o.lastProtest,0);
        }
        [Test] public void FrontPageIsDeterministicAndPrioritisesProtestsThenResults()
        {
            Played("c1",3,0);var a=c.LocalFront(db);var b=c.LocalFront(db);Assert.AreEqual(a.headline,b.headline);Assert.AreEqual("lime",a.tone);Assert.AreEqual(OfficeRules.PaperName,a.paper);
            c.OpenProtest(db,o);Assert.AreEqual("BANDEROLES",c.LocalFront(db).kicker);
        }
        [Test] public void FanSurveyStoresGroupsAndKeepsOnlyTheLastFour()
        {
            for(int i=0;i<6;i++){c.life.day+=OfficeRules.SurveyEveryDays;c.RunSurvey(db,o);}
            Assert.AreEqual(OfficeRules.MaxSurveys,o.surveys.Count);var s=o.surveys.Last();Assert.AreEqual(s.groupNames.Length,s.groupMoods.Length);Assert.IsTrue(s.coach>=0&&s.coach<=100);Assert.AreEqual(-1,s.owner,.001f);
            c.OwnerArrives(db,o);Assert.GreaterOrEqual(c.RunSurvey(db,o).owner,0);
        }
        [Test] public void LifeEventsCoverBirthWeddingHomesicknessAndCaptain()
        {
            c.life.matches=10;Assert.IsTrue(c.OpenFamilyEvent(db,o),"famille");var fam=c.OpenStories().First(x=>x.kind==OfficeRules.LifeBirth||x.kind==OfficeRules.LifeWedding);
            var p=c.Person(fam.player);float morale=p.morale;c.ResolveStory(db,fam.id,fam.options[0]);Assert.Greater(p.morale,morale);Assert.IsTrue(o.lifeLog.Any(l=>l.player==fam.player));
            var other=c.life.players.First(x=>x.id!=fam.player&&db.Find(x.id).team==c.club&&!db.Find(x.id).Goalkeeper);db.Find(other.id).nationality="Autrelande";other.joinedDay=0;other.morale=50;
            foreach(var x in c.life.players.Where(x=>x.id!=other.id))db.Find(x.id).nationality=db.Find(x.id).nationality??"Testland";
            Assert.IsTrue(c.OpenHomesick(db,o),"mal du pays");var h=Open(OfficeRules.LifeHomesick);float m0=other.morale;c.ResolveStory(db,h.id,"family");Assert.Greater(other.morale,m0);Assert.Greater(other.restUntil,c.life.day);
            Assert.IsNotNull(c.TeamCaptain(db));Assert.IsTrue(c.OpenCaptainVoice(db,o),"capitaine");var cap=Open(OfficeRules.LifeCaptain);c.Person(cap.player).trust=80;float coh=c.DressingCohesion;c.ResolveStory(db,cap.id,"allow");Assert.Greater(c.DressingCohesion,coh);
        }
        [Test] public void ConsultantsPredictBigMatchesResolveThemAndKeepATally()
        {
            var f=Upcoming("c1",1,knockout:true);ManagementTestKit.Days(c,db,0);c.OfficeDay(db,c.management.stories);
            var picks=c.PicksFor(f.id);Assert.AreEqual(OfficeRules.Consultants.Length,picks.Count);
            var again=c.PredictFixture(db,new OfficeState(),f);for(int i=0;i<picks.Count;i++){Assert.AreEqual(picks[i].own,again[i].own);Assert.AreEqual(picks[i].other,again[i].other);}
            f.played=true;f.hg=3;f.ag=0;c.OfficeDay(db,c.management.stories);Assert.IsTrue(c.PicksFor(f.id).All(p=>p.resolved));Assert.AreEqual(picks.Count,o.tally.Sum(t=>t.total));
        }
        [Test] public void PredictionsFollowStrengthAndPersonaWithoutTouchingTheRandomSeed()
        {
            var strongHome=OfficeRules.Predict(OfficeRules.Consultants[1],80,60,true,false,0);Assert.Greater(strongHome.own,strongHome.other);
            var weak=OfficeRules.Predict(OfficeRules.Consultants[0],55,80,false,false,0);Assert.LessOrEqual(weak.own,weak.other);
            var contrarian=OfficeRules.Predict(OfficeRules.Consultants[2],80,55,true,false,0);Assert.LessOrEqual(contrarian.own,contrarian.other);
            uint seed=c.life.seed;c.OfficeDay(db,c.management.stories);c.LocalFront(db);c.OfficeAgenda(db,7);Assert.AreEqual(seed,c.life.seed);
        }
        [Test] public void AgendaListsFixturesDossiersAndContractEnds()
        {
            Upcoming("c2",2);var first=c.life.players.Select(p=>db.Find(p.id)).First(d=>d.team==c.club);c.world.contracts.RemoveAll(x=>x.player==first.id);c.world.contracts.Add(new Employment{player=first.id,club=c.club,until=c.life.day+3});
            c.OpenProtest(db,o);var a=c.OfficeAgenda(db,7);Assert.IsTrue(a.Any(x=>x.kind=="match"));Assert.IsTrue(a.Any(x=>x.kind=="dossier"));Assert.IsTrue(a.Any(x=>x.kind=="contrat"));
            for(int i=1;i<a.Count;i++)Assert.GreaterOrEqual(a[i].day,a[i-1].day);
        }
        [Test] public void OfficeStateSurvivesSerializationAndOldSavesGetAnEmptyOne()
        {
            c.StartOwnerRumor(db,o);o.surveys.Add(new FanSurvey{day=5,coach=61,groupNames=new[]{"A","B"},groupMoods=new[]{40f,70f}});o.picks.Add(new ConsultantPick{fixture="x",consultant="Hugo Valcourt",own=2,other=1});o.tally.Add(new ConsultantTally{consultant="Hugo Valcourt",right=1,total=2});o.calls.Add(new PhoneCall{day=3,caller="Marc",role="Agent",choice="listen"});
            var back=JsonUtility.FromJson<ManagementState>(JsonUtility.ToJson(c.management));var b=back.stories.office;Assert.AreEqual(1,b.ownerStage);Assert.AreEqual(o.ownerName,b.ownerName);Assert.AreEqual(70f,b.surveys[0].groupMoods[1],.01f);Assert.AreEqual(2,b.picks[0].own);Assert.AreEqual(2,b.tally[0].total);Assert.AreEqual("listen",b.calls[0].choice);
            var old=JsonUtility.FromJson<ManagementState>("{\"stories\":{\"serial\":3}}");Assert.IsNull(old.stories.office);var c2=new Career{club="c0"};c2.management=old;c2.life=c.life;Assert.IsNotNull(c2.EnsureOffice());Assert.AreEqual(OfficeRules.Consultants.Length,3);
        }
    }
}
