using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // IA des autres clubs : statistiques estimées, staff spécialisé, blessures, contrats et clauses libératoires.
    public class AiDepthTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);}
        static uint Hash(string k){uint h=2166136261;foreach(char ch in k)h=unchecked((h^ch)*16777619);h^=h>>16;h=unchecked(h*0x7feb352d);h^=h>>15;return h;}
        List<PlayerData> Squad(string club)=>db.players.Where(p=>p.team==club).ToList();
        Fixture Fx(string id,string home,string away,int hg,int ag)=>new Fixture{id=id,league="fra.1",home=home,away=away,hg=hg,ag=ag,played=true,day=1};

        [Test] public void EstimatedLinesMatchTheScoreAndStayPlausible()
        {
            var squad=Squad("c1");int goals=0,assists=0;
            for(int m=0;m<60;m++){
                var lines=AiMatchStats.Estimate(squad,m%4,1,0,"m"+m,Hash);
                Assert.GreaterOrEqual(lines.Count,11);Assert.LessOrEqual(lines.Count,11+AiMatchStats.MaxSubstitutions);
                Assert.AreEqual(m%4,lines.Sum(l=>l.goals));Assert.LessOrEqual(lines.Sum(l=>l.assists),lines.Sum(l=>l.goals));
                foreach(var l in lines){Assert.That(l.minutes,Is.InRange(1,90));Assert.That(l.rating,Is.InRange(PlayerStats.MinRating,PlayerStats.MaxRating));}
                Assert.AreEqual(1,lines.Count(l=>db.Find(l.id).Goalkeeper&&l.minutes>=60));
                goals+=lines.Sum(l=>l.goals);assists+=lines.Sum(l=>l.assists);
            }
            Assert.AreEqual(90,goals);Assert.Greater(assists,goals*.5f);
        }
        [Test] public void EstimationIsDeterministicAndUsesRoleAndAvailability()
        {
            var squad=Squad("c2");var a=AiMatchStats.Estimate(squad,3,0,0,"x",Hash);var b=AiMatchStats.Estimate(squad,3,0,0,"x",Hash);
            CollectionAssert.AreEqual(a.Select(l=>l.id+":"+l.goals+":"+l.minutes),b.Select(l=>l.id+":"+l.goals+":"+l.minutes));
            int fw=0,total=0;for(int m=0;m<80;m++)foreach(var l in AiMatchStats.Estimate(squad,2,1,0,"r"+m,Hash)){if(l.goals>0){total+=l.goals;if(PlayerStats.Group(db.Find(l.id).position)=="FW")fw+=l.goals;}}
            Assert.Greater(fw,total*.5f);                                   // les attaquants marquent l'essentiel
            squad[5].unavailableDays=20;var injured=squad[5].id;
            for(int m=0;m<20;m++)Assert.IsFalse(AiMatchStats.Estimate(squad,1,1,0,"i"+m,Hash).Any(l=>l.id==injured));
            Assert.IsTrue(AiMatchStats.Estimate(squad,0,2,0,"clean",Hash).All(l=>!l.cleanSheet));
        }
        [Test] public void SimulatedFixtureRecordsEstimatedStatsForBothSidesAndFriendliesAreIgnored()
        {
            var f=new Fixture{id="t1",league="fra.1",home="c1",away="c2",day=1};c.world.fixtures.Add(f);c.SimulateFixture(db,f);
            var lines=c.SeasonStatLines(db);Assert.Greater(lines.Count(l=>l.club=="c1"),10);Assert.Greater(lines.Count(l=>l.club=="c2"),10);
            Assert.IsTrue(lines.Where(l=>l.club=="c1"||l.club=="c2").All(l=>l.estimated));Assert.AreEqual(f.hg+f.ag,lines.Sum(l=>l.goals));
            var friendly=new Fixture{id="t2",league="friendly",home="c1",away="c2",day=2};c.world.fixtures.Add(friendly);c.SimulateFixture(db,friendly);
            Assert.AreEqual(f.hg+f.ag,c.SeasonStatLines(db).Sum(l=>l.goals));
            string scorer=lines.Where(l=>l.goals>0).Select(l=>l.id).FirstOrDefault();
            if(scorer!=null)Assert.AreEqual(1,c.AnyPlayerStatHistory(scorer).Count);                  // profil d'un joueur d'un autre club
        }
        [Test] public void LeagueTablesAndSeasonAwardsComeFromEstimatedStats()
        {
            int id=0;foreach(var home in new[]{"c1","c2","c3"})foreach(var away in new[]{"c1","c2","c3"})if(home!=away)for(int r=0;r<6;r++){var f=Fx("f"+id++,home,away,0,0);f.played=false;c.world.fixtures.Add(f);c.SimulateFixture(db,f);}
            var scorers=c.LeagueLeaders(db,"fra.1","goals",5);Assert.Greater(scorers.Count,0);
            for(int i=1;i<scorers.Count;i++)Assert.GreaterOrEqual(scorers[i-1].goals,scorers[i].goals);
            var assisters=c.LeagueLeaders(db,"fra.1","assists",5);Assert.Greater(assisters.Count,0);
            c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1","c2","c3"}});
            foreach(var p in db.players.Where(p=>p.team=="c2"&&p.age<=21))p.age=19;
            int mail=c.life.messages.Count;int year=c.world.year;c.AiSeasonEndForTests(db);
            var awards=c.AwardsOf(year);Assert.IsTrue(awards.Any(a=>a.kind=="best"));Assert.IsTrue(awards.Any(a=>a.kind=="scorer"));Assert.IsTrue(awards.Any(a=>a.kind=="young"&&db.Find(a.player).age<=Career.AwardYoungMaxAge));
            Assert.Greater(c.life.messages.Count,mail);Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Trophées")));
            Assert.AreEqual(0,c.SeasonStatLines(db).Count(l=>l.club!="c0"));                       // saison remise à zéro
            var champion=awards.First(a=>a.kind=="best").player;var history=c.AnyPlayerStatHistory(champion);Assert.AreEqual(1,history.Count);Assert.IsTrue(history[0].estimated);Assert.Greater(history[0].apps,0);
        }
        [Test] public void AiStatsSurviveSaveAndReloadInACompactForm()
        {
            var f=new Fixture{id="s1",league="fra.1",home="c1",away="c3",day=1};c.world.fixtures.Add(f);c.SimulateFixture(db,f);
            c.FlushAiStats();var before=c.SeasonStatLines(db).OrderBy(l=>l.id).Select(l=>l.id+l.club+l.apps+l.goals+l.minutes+l.keyPasses).ToList();
            var json=UnityEngine.JsonUtility.ToJson(c);var back=UnityEngine.JsonUtility.FromJson<Career>(json);back.world.fixtures=c.world.fixtures;
            var after=back.SeasonStatLines(db).OrderBy(l=>l.id).Select(l=>l.id+l.club+l.apps+l.goals+l.minutes+l.keyPasses).ToList();CollectionAssert.AreEqual(before,after);
            Assert.Less(c.world.aiDepth.statRows.Sum(r=>r.Length)/System.Math.Max(1,c.world.aiDepth.statRows.Count),60);   // une ligne par joueur, moins de 60 caractères
        }
        [Test] public void OpponentOfTheManagedClubKeepsRealLines()
        {
            var lines=new List<PlayerMatchLine>{new PlayerMatchLine{id="p24",minutes=90,goals=1,rating=7.5f}};var f=Fx("o1","c0","c1",0,1);
            typeof(Career).GetMethod("RecordOpponentStats",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(c,new object[]{db,f,lines});
            var l=c.SeasonStatLines(db).Single(x=>x.id=="p24");Assert.IsFalse(l.estimated);Assert.AreEqual(1,l.goals);
        }

        // ---- staff ----
        [Test] public void SpecialistSkillScalesWithRevenueAndStaysInsideTheEnvelope()
        {
            long small=5000000,big=500000000;int lowLevel=Career.AiSkillForTarget(small,(long)(Career.AiSpecialistEnvelope(small)*.35f),6,0),highLevel=Career.AiSkillForTarget(big,(long)(Career.AiSpecialistEnvelope(big)*.35f),18,0);
            Assert.Greater(highLevel,lowLevel);
            foreach(long revenue in new[]{small,50000000,big}){
                long envelope=Career.AiSpecialistEnvelope(revenue);long total=0;
                foreach(float share in new[]{.35f,.25f,.25f,.15f}){int skill=Career.AiSkillForTarget(revenue,(long)(envelope*share),20,0);if(skill>0)total+=Career.AiSpecialistWage(revenue,skill);}
                Assert.LessOrEqual(total,envelope);
            }
        }
        [Test] public void AiClubsHireSpecialistsAndPaySigningFeesOnRenewal()
        {
            foreach(var t in db.clubs)t.annualRevenue=300000000;c.EnsureAiClubAccounts(db);foreach(var a in c.world.aiAccounts)a.cash=200000000;
            c.AiStaffReviewForTests(db);var staff=c.world.aiDepth.staff;Assert.AreEqual(3,staff.Count);Assert.IsTrue(staff.All(s=>s.club!="c0"));
            foreach(var s in staff){Assert.Greater(s.physio+s.attack+s.defence+s.goalkeeping,0);Assert.LessOrEqual(s.wage,Career.AiSpecialistEnvelope(300000000));Assert.Greater(s.until,c.life.day);}
            Assert.AreEqual(0,c.world.aiDepth.staffSpent);                                         // état de départ : aucune signature
            long cash=c.world.aiAccounts.First(a=>a.club=="c1").cash;c.life.day+=Career.AiStaffReviewDays;c.AiStaffReviewForTests(db);Assert.AreEqual(0,c.world.aiDepth.staffSpent);Assert.AreEqual(cash,c.world.aiAccounts.First(a=>a.club=="c1").cash);   // salaires déjà dans la projection d'exploitation
            c.life.day+=Career.AiStaffContractDays;c.AiStaffReviewForTests(db);Assert.Greater(c.world.aiDepth.staffSpent,0);Assert.Less(c.world.aiAccounts.First(a=>a.club=="c1").cash,cash);   // renouvellement : signature
            Assert.AreEqual(3,c.world.aiDepth.staff.Count);
        }
        [Test] public void BrokeClubsCannotRenewTheirStaffAndHaveNeutralEffectsWithoutIt()
        {
            c.EnsureAiClubAccounts(db);c.AiStaffReviewForTests(db);var first=c.world.aiDepth.staff.First(s=>s.club=="c1");int until=first.until;
            foreach(var a in c.world.aiAccounts)a.cash=0;c.life.day+=Career.AiStaffContractDays;c.AiStaffReviewForTests(db);
            Assert.Less(c.world.aiDepth.staff.First(s=>s.club=="c1").until,until+Career.AiStaffContractDays);            // pas renouvelé pour deux ans
            Assert.AreEqual(1f,c.AiCoachFactor("c9","FW"),.0001f);Assert.AreEqual(1f,c.AiPhysioRiskFactor("c9"),.0001f);   // club sans staff : neutre
        }
        [Test] public void BetterAiStaffImprovesTrainingAndReducesInjuries()
        {
            c.world.aiDepth.staff.Add(new AiClubStaff{club="c1",attack=18,defence=18,goalkeeping=18,physio=18,until=999999,wage=1});
            c.world.aiDepth.staff.Add(new AiClubStaff{club="c2",attack=4,defence=4,goalkeeping=4,physio=0,until=999999,wage=1});
            Assert.Greater(c.AiCoachFactor("c1","FW"),1f);Assert.Less(c.AiCoachFactor("c2","DF"),1f);Assert.Greater(c.AiCoachFactor("c1","GK"),c.AiCoachFactor("c2","GK"));
            Assert.Less(c.AiPhysioRiskFactor("c1"),c.AiPhysioRiskFactor("c2"));
            // Blessures sur 40 semaines : moins de jours perdus avec un bon kiné, et les blessures s'éteignent.
            foreach(var t in db.clubs)foreach(var p in db.players.Where(p=>p.team==t.id))p.injuryProneness=1;
            int with=0,without=0;
            for(int w=0;w<40;w++){c.life.day+=7;c.AiInjuryWeekForTests(db);with+=db.players.Count(p=>p.team=="c1"&&p.unavailableDays>0);without+=db.players.Count(p=>p.team=="c2"&&p.unavailableDays>0);}
            Assert.Greater(without,0);Assert.Less(with,without);
            c.life.day+=400;c.AiInjuryWeekForTests(db);Assert.AreEqual(0,db.players.Count(p=>p.unavailableDays>0&&p.team!="c0"&&c.world.aiDepth.injuries.All(i=>i.player!=p.id)));
        }

        // ---- contrats ----
        [Test] public void AiRenewalUsesTheContractModelWithBoundedCounterOffers()
        {
            var team=db.clubs[1];var reference=new ClubDevelopmentReference{club=team.id,rating=65,wage=5000,value=1000000,revenue=team.annualRevenue,squadSize=24};
            var star=db.players.First(p=>p.team=="c1"&&p.position=="ATT");star.rating=80;star.wage=20000;star.value=30000000;star.age=26;
            var generous=c.AiRenewalTermsForTests(star,team,reference,0,40000,100000);Assert.IsTrue(generous.accepted);Assert.AreEqual(40000,generous.wage);Assert.Greater(generous.goalBonus,0);Assert.AreEqual(0,generous.cleanSheetBonus);Assert.Greater(generous.agentFee,0);
            var stingy=c.AiRenewalTermsForTests(star,team,reference,0,5000,100000);Assert.IsFalse(stingy.accepted);
            var keeper=db.players.First(p=>p.team=="c1"&&p.Goalkeeper);keeper.age=27;var gk=c.AiRenewalTermsForTests(keeper,team,reference,3,keeper.wage*2,keeper.wage*10);Assert.AreEqual(0,gk.goalBonus);Assert.Greater(gk.cleanSheetBonus,0);
            Assert.AreEqual((long)(ContractModel.AgentFee(gk.wage,gk.years,keeper.rating,true)*Career.AiRenewalAgentShare),gk.agentFee);
        }
        [Test] public void AiTransferWageFollowsTheDemandAndIsCapped()
        {
            var team=db.clubs[1];var p=db.players.First(x=>x.team=="c2");p.rating=75;p.age=26;p.wage=10000;long wage=c.AiTransferWage(p,team,65,0);
            Assert.GreaterOrEqual(wage,11000);Assert.LessOrEqual(wage,13500);
        }
        [Test] public void RichAiClubTriggersAReleaseClauseWithinTheWindow()
        {
            c.life.day=Enumerable.Range(0,400).First(d=>{c.life.day=d;return c.WindowOpen;});c.world.managerStatus="employed";
            foreach(var t in db.clubs){t.annualRevenue=t.id=="c3"?900000000:100000000;}c.EnsureAiClubAccounts(db);foreach(var a in c.world.aiAccounts)a.cash=a.club=="c3"?800000000:0;
            var star=db.players.First(p=>p.team=="c1");star.rating=90;star.value=40000000;star.age=25;
            var contract=c.world.contracts.First(x=>x.player==star.id);contract.releaseClause=60000000;contract.until=c.life.day+800;
            for(int w=0;w<200&&star.team=="c1";w++){c.life.day+=7;if(!c.WindowOpen)continue;c.AiClauseWeekForTests(db);}
            Assert.AreEqual("c3",star.team);Assert.AreEqual("c3",contract.club);Assert.AreEqual(1,c.world.aiDepth.clauseTriggers);Assert.Greater(c.world.aiDepth.agentFeesPaid,0);
            Assert.Less(c.world.aiAccounts.First(a=>a.club=="c3").cash,800000000-60000000+1);
        }
        [Test] public void GoalAndCleanSheetBonusesArePaidOncePerSeason()
        {
            var striker=db.players.First(p=>p.team=="c1"&&p.position=="ATT");var contract=c.world.contracts.First(x=>x.player==striker.id);contract.goalBonus=1000;
            c.EnsureAiClubAccounts(db);var account=c.world.aiAccounts.First(a=>a.club=="c1");long before=account.cash;
            var typed=typeof(Career).GetMethod("AiPaySeasonBonuses",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            typed.Invoke(c,new object[]{db,new List<PlayerStatLine>{new PlayerStatLine{id=striker.id,club="c1",goals=10,apps=30,group="FW"}}});
            Assert.AreEqual(before-10000,account.cash);
        }
    }
}
