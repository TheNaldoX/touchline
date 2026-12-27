using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Ordres rapides, cris, suggestions de remplacement de l'adjoint et ambiance sonore du match.
    public sealed class MatchOrdersTests
    {
        static Database Db()=>new Database{
            leagues=new[]{new LeagueData{id="fra.1",name="Ligue de test"}},
            clubs=Enumerable.Range(0,4).Select(i=>new ClubData{id="c"+i,name="Club "+i,league="fra.1",playable=true,annualRevenue=10000000}).ToArray(),
            players=Enumerable.Range(0,96).Select(i=>new PlayerData{id="p"+i,name="Joueur "+i,team="c"+(i/24),age=i%3==0?20:29,rating=70,potential=75,fitness=100,morale=75,wage=500,value=100000,
                position=i%24<2?"GB":i%24<10?"DEF":i%24<18?"MIL":"ATT",positions=new[]{i%24<2?"GK":i%24<4?"LB":i%24<6?"RB":i%24<10?"CB":i%24<14?"CM":i%24<16?"DM":i%24<18?"LW":i%24<20?"RW":"ST"}}).ToArray()};
        static MatchSimulation Sim(Database db,bool mind=true)
        {
            var c=new Career{club="c0"};c.lineup=Career.Select(db,"c0",c.tactic);var sim=MatchSimulation.Create(db,c,"c1",11,2700);sim.State.professionalRules=true;
            if(mind)sim.State.mindset=new[]{TeamMindset.Neutral(),TeamMindset.Neutral()};sim.State.clock=1200;return sim;
        }
        static void Expire(MatchSimulation sim)=>typeof(MatchSimulation).GetMethod("OrderExpiry",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(sim,null);

        [Test] public void OrdersMoveSeveralLeversThenGiveThemBack()
        {
            var sim=Sim(Db());var t=sim.State.homeTactic;float mentality=t.mentality,line=t.line,tempo=t.tempo;
            sim.Order("allOut");Assert.Greater(t.mentality,mentality);Assert.Greater(t.line,line);Assert.Greater(t.tempo,tempo);Assert.AreEqual("order",sim.State.events.Last().kind);
            Expire(sim);Assert.Greater(t.mentality,mentality,"pas encore échu");
            sim.State.clock+=MatchSimulation.OrderMinutes*sim.State.SecondsPerMinute+1;Expire(sim);
            Assert.AreEqual(mentality,t.mentality,1e-5f);Assert.AreEqual(line,t.line,1e-5f);Assert.AreEqual(tempo,t.tempo,1e-5f);
        }
        [Test] public void ALeverChangedByTheManagerIsNotRestoredOverHisChoice()
        {
            var sim=Sim(Db());var t=sim.State.homeTactic;float line=t.line;sim.Order("pressHigh");t.tempo=.9f;
            sim.State.clock+=MatchSimulation.OrderMinutes*sim.State.SecondsPerMinute+1;Expire(sim);
            Assert.AreEqual(.9f,t.tempo,1e-5f);Assert.AreEqual(line,t.line,1e-5f);
        }
        [Test] public void OrdersHaveACooldownAndRefuseUnknownKindsOrNoCareerMatch()
        {
            var sim=Sim(Db());sim.Order("keepBall");Assert.IsFalse(sim.CanOrder());Assert.Throws<InvalidOperationException>(()=>sim.Order("timeWaste"));
            sim.State.clock+=MatchSimulation.OrderCooldownMinutes*sim.State.SecondsPerMinute+1;Assert.IsTrue(sim.CanOrder());
            Assert.Throws<ArgumentException>(()=>sim.Order("sabotage"));Assert.Throws<InvalidOperationException>(()=>Sim(Db(),false).Order("allOut"));
        }
        [Test] public void EveryOrderPushesItsLeversInTheAnnouncedDirectionAndStaysInRange()
        {
            Assert.Greater(MatchSimulation.OrderDelta("pressHigh")[0],0);Assert.Less(MatchSimulation.OrderDelta("timeWaste")[2],0);
            Assert.Greater(MatchSimulation.OrderDelta("allOut")[3],0);Assert.Less(MatchSimulation.OrderDelta("keepBall")[4],0);
            foreach(var kind in MatchSimulation.OrderKinds){var sim=Sim(Db());var t=sim.State.homeTactic;t.pressing=t.line=t.tempo=t.mentality=t.directness=t.width=.95f;sim.Order(kind);
                foreach(var v in new[]{t.pressing,t.line,t.tempo,t.mentality,t.directness,t.width})Assert.That(v,Is.InRange(0f,1f));}
        }
        [Test] public void EncourageAndDemandAreLightAndOpposed()
        {
            Assert.Less(Math.Abs(MatchSimulation.EncourageComposure),.15f);Assert.Greater(MatchSimulation.EncourageDrive,0);Assert.Less(MatchSimulation.EncourageDrive,.2f);
            Assert.Greater(MatchSimulation.DemandDrive,MatchSimulation.EncourageDrive);Assert.Less(MatchSimulation.DemandComposure,0);
            var sim=Sim(Db());var p=sim.State.actors[5];sim.Shout("encourage");Assert.Greater(sim.Drive(p),0);Assert.AreEqual("encourage",sim.State.mindset[0].lastShoutKind);
        }
        [Test] public void AssistantSuggestsInjuredBookedAndTiredPlayersAndNothingOnceTheSubstitutionsAreUsed()
        {
            var sim=Sim(Db());var m=sim.State;m.clock=70*m.SecondsPerMinute;var us=m.actors.Where(a=>a.side==0&&a.slot>0).ToArray();
            Assert.IsEmpty(MatchAssistant.SubstitutionSuggestions(m));
            us[0].fitness=40;us[1].yellows=1;us[2].injured=true;var tips=MatchAssistant.SubstitutionSuggestions(m);
            Assert.AreEqual("injury",tips[0].reason);Assert.AreEqual(us[2].id,tips[0].outgoing);Assert.AreEqual(new[]{"injury","card","fatigue"},tips.Select(x=>x.reason).Take(3).ToArray());
            m.substitutions[0]=MatchAssistant.MaxSubstitutions;Assert.IsEmpty(MatchAssistant.SubstitutionSuggestions(m));
        }
        [Test] public void ChasingTheGameLateSuggestsAFreshAttacker()
        {
            var sim=Sim(Db());var m=sim.State;m.clock=70*m.SecondsPerMinute;m.score[1]=1;
            Assert.AreEqual("tactic",MatchAssistant.SubstitutionSuggestions(m).Single().reason);
        }
        [Test] public void CrowdGrowsNearAGoalAndLateInATightMatch()
        {
            var sim=Sim(Db());var m=sim.State;m.ball.position=new Point(0,0);m.clock=0;float calm=CrowdAudioModel.Target(m);
            m.ball.position=new Point(50,0);Assert.Greater(CrowdAudioModel.Target(m),calm+.1f);
            m.ball.position=new Point(0,0);m.clock=80*m.SecondsPerMinute;Assert.Greater(CrowdAudioModel.Target(m),calm+CrowdAudioModel.TightFinishLevel);
        }
        [Test] public void GoalsRoarThenFadeAndFoulsWhistle()
        {
            var sim=Sim(Db());var m=sim.State;var crowd=new CrowdAudioModel(7);crowd.Sync(m);
            m.events.Add(new MatchEvent{kind="goal",side=0,time=m.clock});var cues=crowd.Step(m,.02f);
            Assert.IsTrue(cues.Any(c=>c.cue==AudioCue.Goal));Assert.Greater(crowd.Excitement,.9f);
            for(int i=0;i<400;i++)crowd.Step(m,.02f);Assert.Less(crowd.Excitement,.2f);
            m.events.Add(new MatchEvent{kind="foul",side=1,time=m.clock});Assert.IsTrue(crowd.Step(m,.02f).Any(c=>c.cue==AudioCue.Whistle));
            m.events.Add(new MatchEvent{kind="yellow",side=0,time=m.clock});Assert.IsTrue(crowd.Step(m,.02f).Any(c=>c.cue==AudioCue.Boo));
        }
        [Test] public void StadiumFallsSilentWhenTheVisitorsScore()
        {
            var sim=Sim(Db());var m=sim.State;m.venueSide=0;var crowd=new CrowdAudioModel(7);crowd.Sync(m);for(int i=0;i<200;i++)crowd.Step(m,.05f);float before=crowd.Level;
            m.events.Add(new MatchEvent{kind="goal",side=1,time=m.clock});m.score[1]=1;var cues=crowd.Step(m,.02f);
            Assert.AreEqual(CrowdAudioModel.AwayGoalCheer,cues.Single(c=>c.cue==AudioCue.Goal).strength,1e-4f,"seul le parcage se fait entendre");Assert.Less(crowd.Excitement,.3f);
            for(int i=0;i<200;i++)crowd.Step(m,.05f);Assert.Less(crowd.Level,before*.8f,"stade sonné");
            m.clock+=(CrowdAudioModel.StunMinutes+1)*m.SecondsPerMinute;for(int i=0;i<200;i++)crowd.Step(m,.05f);Assert.Greater(crowd.Level,before*.9f,"le public revient");
            m.venueSide=-1;m.events.Add(new MatchEvent{kind="goal",side=1,time=m.clock});Assert.AreEqual(1f,crowd.Step(m,.02f).Single(c=>c.cue==AudioCue.Goal).strength,1e-4f,"terrain neutre : deux camps");
        }
        [Test] public void CrowdFollowsTheHostsTheScoreTheStakesAndTheGate()
        {
            var sim=Sim(Db());var m=sim.State;m.clock=0;m.venueSide=0;m.ball.position=new Point(50,0);float homeAttack=CrowdAudioModel.Target(m);
            m.ball.position=new Point(-50,0);float awayAttack=CrowdAudioModel.Target(m);Assert.Greater(homeAttack,awayAttack+.05f);
            m.venueSide=1;Assert.AreEqual(homeAttack,CrowdAudioModel.Target(m),1e-4f,"le public suit le club qui reçoit");
            m.venueSide=0;m.clock=m.HalfDuration+1;m.ball.position=new Point(50,0);float second=CrowdAudioModel.Target(m);m.ball.position=new Point(-50,0);Assert.Greater(CrowdAudioModel.Target(m),second+.05f,"camps inversés en seconde période");
            m.clock=0;m.ball.position=new Point(0,0);float level=CrowdAudioModel.Target(m);
            m.score[0]=1;Assert.Greater(CrowdAudioModel.Target(m),level);m.score[0]=0;m.score[1]=2;Assert.Less(CrowdAudioModel.Target(m),level);m.score[1]=0;
            Assert.Greater(CrowdAudioModel.Target(m,1,1),level);Assert.Less(CrowdAudioModel.Target(m,.4f,0),level);
            Assert.AreEqual(0,CrowdAudioModel.StakesOf(0));Assert.AreEqual(1,CrowdAudioModel.StakesOf(3));
        }
        [Test] public void FinalWhistleIsCheeredOrBooedByTheHomeCrowd()
        {
            var sim=Sim(Db());var m=sim.State;m.venueSide=1;m.score[1]=2;var crowd=new CrowdAudioModel(3);crowd.Sync(m);
            m.events.Add(new MatchEvent{kind="fulltime",time=m.clock});Assert.IsTrue(crowd.Step(m,.02f).Any(c=>c.cue==AudioCue.Goal&&c.strength==CrowdAudioModel.FullTimeCheer));
            m.score[0]=3;m.events.Add(new MatchEvent{kind="fulltime",time=m.clock});Assert.IsTrue(crowd.Step(m,.02f).Any(c=>c.cue==AudioCue.Boo));
            m.events.Add(new MatchEvent{kind="red",side=0,time=m.clock});var red=crowd.Step(m,.02f);Assert.IsFalse(red.Any(c=>c.cue==AudioCue.Boo),"expulsion d'un visiteur");Assert.IsTrue(red.Any(c=>c.cue==AudioCue.Chance));
        }
        [Test] public void CrowdAudioIsReproducibleAndDoesNotReplayOldEvents()
        {
            string Run(uint seed){var sim=Sim(Db());var m=sim.State;m.venueSide=-1;var crowd=new CrowdAudioModel(seed);   // terrain neutre : les tirs des deux camps comptent autant (le public partisan a ses propres tests)
                crowd.Sync(m);var log=new System.Text.StringBuilder();
                for(int i=0;i<4000;i++){m.clock=i*.5f;if(i%97==0)m.events.Add(new MatchEvent{kind="shot",side=i%2,time=m.clock,xg=.2f});
                    foreach(var c in crowd.Step(m,.5f))log.Append(i).Append(c.cue).Append(c.strength.ToString("0.00")).Append(';');}
                return log.ToString();}
            Assert.AreEqual(Run(5),Run(5));Assert.AreNotEqual(Run(5),Run(6));Assert.IsTrue(Run(5).Contains("Chant"));
            var s=Sim(Db());s.State.events.Add(new MatchEvent{kind="goal"});var late=new CrowdAudioModel(1);late.Sync(s.State);Assert.IsFalse(late.Step(s.State,.1f).Any(c=>c.cue==AudioCue.Goal));
        }
    }
}
