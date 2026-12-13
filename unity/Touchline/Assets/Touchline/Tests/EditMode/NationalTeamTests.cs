using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Selections nationales : Elo, qualifications, tournois d'ete, absences des clubs, mandat du sélectionneur, sauvegardes.
    public class NationalTeamTests
    {
        static readonly string[] Uefa={"France","Spain","Italy","Germany","Portugal","Netherlands","Belgium","England","Sweden","Norway","Denmark","Poland","Croatia","Switzerland"};
        static readonly string[] Others={"Morocco","Senegal","Nigeria","Ghana","Algeria","Egypt","Brazil","Argentina","Uruguay","Colombia","Chile","USA","Mexico","Canada","Panama","Japan","Korea Republic","Australia","Qatar","New Zealand"};
        Database db;Career c;
        static Database NewNationalDatabase()
        {
            var d=ManagementTestKit.NewDatabase();var nations=Uefa.Concat(Others).ToArray();var list=new List<PlayerData>();
            for(int i=0;i<nations.Length;i++)for(int k=0;k<24;k++){
                int n=list.Count;list.Add(new PlayerData{id="n"+n,name="Joueur "+nations[i]+" "+k,team="c"+(n%4),nationality=nations[i],age=26,rating=82-i,potential=82-i,fitness=100,morale=75,wage=5000,value=1000000,
                    position=k<3?"GB":k<10?"DEF":k<17?"MIL":"ATT",positions=new[]{k<3?"GK":k<10?"CB":k<17?"CM":"ST"},attributes=ManagementTestKit.AttributeKeys.Select(key=>new AttributeValue{key=key,value=60}).ToArray()});
            }
            d.players=list.ToArray();return d;
        }
        [SetUp] public void Setup(){db=NewNationalDatabase();c=ManagementTestKit.NewCareer(db);}
        void Jump(int year,int month,int day){c.life.day=(new DateTime(year,month,day)-Career.Epoch).Days;c.NationalDayForTests(db);}

        [Test] public void AliasesAndConfederationsAreCanonical()
        {
            Assert.AreEqual("Côte d'Ivoire",Career.NationOf("Ivory Coast"));Assert.AreEqual("Türkiye",Career.NationOf("Turkey"));Assert.AreEqual("",Career.NationOf("Non documentée"));Assert.AreEqual("",Career.NationOf(null));
            Assert.AreEqual("UEFA",Career.NationConfederation("France"));Assert.AreEqual("CAF",Career.NationConfederation("Morocco"));Assert.AreEqual("",Career.NationConfederation("fra"));
        }
        [Test] public void TournamentCalendarFollowsFourYearCycle()
        {
            CollectionAssert.AreEqual(new[]{"WC"},Career.TournamentKinds(2030));CollectionAssert.AreEqual(new[]{"EURO","COPA"},Career.TournamentKinds(2028));
            CollectionAssert.AreEqual(new[]{"EURO","COPA"},Career.TournamentKinds(2032));CollectionAssert.AreEqual(new[]{"WC"},Career.TournamentKinds(2034));CollectionAssert.AreEqual(new[]{"AFCON"},Career.TournamentKinds(2027));
        }
        [Test] public void RatingsAreSeededFromBestPlayersAndOnlyForExistingNations()
        {
            c.NationalDayForTests(db);var r=c.NationalRanking();Assert.GreaterOrEqual(r.Count,Uefa.Length+Others.Length);
            Assert.AreEqual("France",r[0].nation);Assert.AreEqual(Career.SeedElo(82f),r[0].elo,.01f);Assert.Greater(r[0].elo,r.Last().elo);
            Assert.AreEqual(1,c.NationalRank("France"));
            var small=db.players.Where(p=>p.nationality=="Qatar").Skip(5).ToList();foreach(var p in small)p.nationality="Oman";   // 5 puis 19 joueurs : Oman existe, pas le Qatar
            var d2=ManagementTestKit.NewCareer(db);d2.NationalDayForTests(db);Assert.IsNotNull(d2.RatingOf("Oman"));Assert.IsNull(d2.RatingOf("Qatar"));
        }
        [Test] public void FriendlyRoundsKeepEloZeroSumAndAreDeterministic()
        {
            c.NationalDayForTests(db);float before=c.NationalStateView.ratings.Sum(x=>x.elo);
            Jump(2026,12,1);Assert.AreEqual(before,c.NationalStateView.ratings.Sum(x=>x.elo),.05f,"l'Elo est a somme nulle");
            Assert.Greater(c.NationalStateView.ratings.Sum(x=>x.played),0);
            var other=ManagementTestKit.NewCareer(NewNationalDatabase());var db2=NewNationalDatabase();other=ManagementTestKit.NewCareer(db2);other.NationalDayForTests(db2);other.life.day=c.life.day;other.NationalDayForTests(db2);
            CollectionAssert.AreEqual(c.NationalRanking().Select(x=>x.nation+x.elo.ToString("0.0")),other.NationalRanking().Select(x=>x.nation+x.elo.ToString("0.0")));
        }
        [Test] public void NationalCalendarDoesNotConsumeCareerRandomness()
        {
            uint seed=c.life.seed;c.NationalDayForTests(db);Jump(2026,12,1);Assert.AreEqual(seed,c.life.seed);
        }
        [Test] public void SmallConfederationsQualifyDirectlyAndLargeOnesPlayGroups()
        {
            c.NationalDayForTests(db);var afcon=c.NationalStateView.comps.First(x=>x.id=="QAFCON2027-CAF");Assert.IsTrue(afcon.finished);Assert.AreEqual(6,afcon.qualified.Count);
            c.world.year=2029;c.NationalStateView.seasonBuilt=-1;c.NationalDayForTests(db);var uefa=c.NationalStateView.comps.First(x=>x.id=="QWC2030-UEFA");
            Assert.AreEqual(3,uefa.groups.Count);Assert.AreEqual(14,uefa.groups.Sum(g=>g.nations.Count));Assert.AreEqual(12,uefa.slots);
            Assert.AreEqual(2*10+12,c.NationalStateView.fixtures.Count(f=>f.comp==uefa.id));   // deux groupes de 5 (simple) + un groupe de 4 (aller-retour)
            Assert.IsTrue(c.NationalStateView.fixtures.Where(f=>f.comp==uefa.id).All(f=>c.NationalMatchdays(2029).Take(6).Contains(f.day)));
        }
        void RunToWorldCup()
        {
            c.world.year=2029;c.NationalStateView.seasonBuilt=-1;c.NationalDayForTests(db);Jump(2029,12,1);Jump(2030,5,25);
        }
        [Test] public void WorldCupFieldHasEightGroupsAndAKnockoutWithDraws()
        {
            RunToWorldCup();var wc=c.NationalStateView.comps.First(x=>x.id=="WC2030");
            Assert.AreEqual(32,wc.field.Count);Assert.AreEqual(8,wc.groups.Count);Assert.IsTrue(wc.groups.All(g=>g.nations.Count==4));
            Assert.AreEqual(8*6,c.NationalStateView.fixtures.Count(f=>f.comp=="WC2030"));
            Jump(2030,7,10);
            Assert.IsTrue(wc.finished);Assert.IsFalse(string.IsNullOrEmpty(wc.champion));var final=c.NationalStateView.fixtures.Where(f=>f.comp=="WC2030"&&f.knockout).OrderBy(f=>f.round).Last();
            Assert.AreEqual(wc.champion,final.winner);Assert.AreEqual(15,c.NationalStateView.fixtures.Count(f=>f.comp=="WC2030"&&f.knockout));
            Assert.IsTrue(c.NationalStateView.fixtures.Where(f=>f.comp=="WC2030"&&f.knockout&&f.hg==f.ag).All(f=>f.penHome!=f.penAway&&!string.IsNullOrEmpty(f.winner)));
            Assert.AreEqual(1,c.NationalStateView.honours.Count(h=>h.comp=="WC2030"));
            Assert.Greater(c.Elo(wc.champion),c.NationalStateView.ratings.Average(r=>r.elo),"le champion finit au-dessus de la moyenne");
        }
        [Test] public void TournamentPlayersMissClubsThenReturnTired()
        {
            RunToWorldCup();var wc=c.NationalStateView.comps.First(x=>x.id=="WC2030");Jump(2030,6,8);
            var abroad=db.players.Where(p=>wc.field.Contains(p.nationality)&&p.team!="c0").ToList();Assert.Greater(abroad.Count,100);
            var away=abroad.Where(p=>p.unavailableDays>0).ToList();Assert.Greater(away.Count,wc.field.Count*10,"les 23 de chaque nation sont absents des clubs");
            var own=c.life.players.Where(p=>wc.field.Contains(db.Find(p.id).nationality)&&p.dutyUntil>c.life.day).ToList();Assert.Greater(own.Count,0);Assert.IsTrue(own.All(p=>!c.Available(p.id)));
            var star=own[0];float fitness=star.fitness;int days=c.NationalStateView.absences.Count;Assert.AreEqual(32,days);
            Jump(2030,7,10);
            Assert.IsTrue(c.NationalStateView.absences.All(a=>a.resting||a.until>c.life.day-1));
            Assert.Less(star.fitness,fitness,"retour fatigué");Assert.Greater(star.restUntil,c.life.day,"repos avant la reprise");Assert.AreEqual(0,star.dutyUntil);
            var resting=db.players.Where(p=>p.team!="c0"&&wc.field.Contains(p.nationality)&&p.unavailableDays>0).ToList();Assert.Greater(resting.Count,50,"les clubs reprennent avec des joueurs au repos");
            Jump(2030,9,1);Assert.AreEqual(0,c.NationalStateView.absences.Count);
        }
        [Test] public void ManagerAppointmentBuildsSquadAndBlocksTheCalendarOnMatchDays()
        {
            c.NationalDayForTests(db);c.AppointNationalManager(db,"France");Assert.IsTrue(c.ManagesNation);
            var squad=c.NationalSquadIds(db);Assert.AreEqual(23,squad.Count);Assert.IsTrue(squad.All(id=>db.Find(id).nationality=="France"));Assert.GreaterOrEqual(squad.Count(id=>db.Find(id).Goalkeeper),3);
            var next=c.NextNationalFixture();Assert.IsNotNull(next);Assert.AreEqual("FR",next.comp);
            c.life.day=next.day;c.life.nextFixture=int.MaxValue;c.NationalDayForTests(db);Assert.IsNotNull(c.PendingNationalFixture());
            var ex=Assert.Throws<InvalidOperationException>(()=>c.AdvanceDay(db));StringAssert.Contains("sélection",ex.Message);
            c.PlayNationalMatch(db,false);Assert.IsNull(c.PendingNationalFixture());Assert.IsTrue(next.played);Assert.IsFalse(next.viaEngine);
        }
        [Test] public void SquadSelectionIsValidated()
        {
            c.NationalDayForTests(db);Assert.Throws<InvalidOperationException>(()=>c.SetNationalSquad(db,new[]{"n0"}));
            c.AppointNationalManager(db,"France");var french=db.players.Where(p=>p.nationality=="France").Select(p=>p.id).ToList();
            Assert.Throws<InvalidOperationException>(()=>c.SetNationalSquad(db,french.Take(10)));
            Assert.Throws<InvalidOperationException>(()=>c.SetNationalSquad(db,french.Take(11).Concat(db.players.Where(p=>p.nationality=="Spain").Take(5).Select(p=>p.id))));
            Assert.Throws<InvalidOperationException>(()=>c.SetNationalSquad(db,french.Where(id=>!db.Find(id).Goalkeeper).Take(14)));
            c.SetNationalSquad(db,french.Take(15));CollectionAssert.AreEqual(french.Take(15).ToList(),c.NationalSquadIds(db));
            var lineup=c.NationalLineup(db);Assert.AreEqual(11,lineup.Length);Assert.IsTrue(lineup.All(id=>french.Take(15).Contains(id)));
        }
        [Test] public void NationalMatchRunsOnTheMatchEngineAndRecordsTheResult()
        {
            c.NationalDayForTests(db);c.AppointNationalManager(db,"France");var f=c.NextNationalFixture();c.life.day=f.day;c.life.nextFixture=int.MaxValue;c.NationalDayForTests(db);
            var squad=c.NationalSquadIds(db);var sim=c.PrepareNationalMatch(db,5);Assert.AreEqual(squad.Count,sim.State.homeSquad.Count);Assert.IsTrue(sim.State.actors.Take(11).All(a=>squad.Contains(a.id)));
            Assert.IsTrue(sim.State.actors.Skip(11).All(a=>sim.State.BelongsTo(db.Find(a.id),1)&&!sim.State.BelongsTo(db.Find(a.id),0)));
            sim.PlayToEnd();Assert.IsTrue(sim.State.finished);c.RecordNationalMatch(db,sim.State);
            Assert.IsTrue(f.played);Assert.IsTrue(f.viaEngine);bool home=f.home=="France";Assert.AreEqual(sim.State.score[0],home?f.hg:f.ag);
            Assert.IsTrue(c.life.messages.Any(m=>m.sender=="Fédération"&&m.subject.StartsWith("Sélection :")));
            Assert.AreEqual(sim.State.events.Count(e=>e.kind=="goal"&&e.side==0&&!string.IsNullOrEmpty(e.player)),db.players.Sum(p=>p.capGoals));
        }
        [Test] public void ClubMatchesAreNotAffectedByTheSquadMarkers()
        {
            var sim=MatchSimulation.Create(db,c,"c1",3,2700);Assert.AreEqual(0,sim.State.homeSquad.Count);var p=db.players.First(x=>x.team=="c0");var q=db.players.First(x=>x.team=="c1");
            Assert.IsTrue(sim.State.BelongsTo(p,0));Assert.IsFalse(sim.State.BelongsTo(q,0));Assert.IsTrue(sim.State.BelongsTo(q,1));
        }
        [Test] public void CalledUpSquadOfTheManagedNationReplacesTheAutomaticOne()
        {
            c.NationalDayForTests(db);c.AppointNationalManager(db,"France");var chosen=db.players.Where(p=>p.nationality=="France"&&!p.team.StartsWith("academy-")).OrderBy(p=>p.rating).ThenBy(p=>p.id).Take(16).Select(p=>p.id).ToList();
            if(!chosen.Any(id=>db.Find(id).Goalkeeper))chosen[0]=db.players.First(p=>p.nationality=="France"&&p.Goalkeeper).id;c.SetNationalSquad(db,chosen);
            c.life.day=c.InternationalWindowStarts().First();c.InternationalDayForTests(db);
            var called=db.players.Where(p=>p.nationality=="France"&&c.OnInternationalDuty(p.id)).Select(p=>p.id).OrderBy(x=>x).ToList();CollectionAssert.AreEqual(chosen.Distinct().OrderBy(x=>x).ToList(),called);
        }
        [Test] public void FederationSacksAManagerWhoLosesConfidenceAfterTheGracePeriod()
        {
            c.NationalDayForTests(db);c.AppointNationalManager(db,"Qatar");var n=c.NationalStateView;n.federationTrust=5;c.life.day+=Career.FederationGraceDays-1;c.NationalDayForTests(db);Assert.IsTrue(c.ManagesNation,"période de grâce");
            c.life.day+=40;c.NationalDayForTests(db);Assert.IsFalse(c.ManagesNation);Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Fin de votre mandat")));Assert.IsTrue(n.news.Any(x=>x.text.Contains("met fin")));
        }
        [Test] public void FailingToQualifyHitsFederationTrustHarderWhenQualificationWasRequired()
        {
            c.world.year=2029;c.NationalDayForTests(db);c.AppointNationalManager(db,"France");var n=c.NationalStateView;Assert.AreEqual(2,n.mustQualify);
            var comp=n.comps.First(x=>x.id=="QWC2030-UEFA");comp.field.Remove("France");comp.qualified=new List<string>();var before=n.federationTrust;
            typeof(Career).GetMethod("ReviewQualification",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(c,new object[]{db,(NationalCompetition)comp});
            comp.field.Add("France");Assert.AreEqual(before-Career.MustQualifyPenalty,n.federationTrust,.01f);
        }
        [Test] public void JobOffersAndApplicationsDependOnReputation()
        {
            c.NationalDayForTests(db);c.life.reputation=20;Assert.Throws<InvalidOperationException>(()=>c.ApplyForNationalJob(db,"France"));
            c.life.reputation=95;c.ApplyForNationalJob(db,"France");Assert.Throws<InvalidOperationException>(()=>c.ApplyForNationalJob(db,"Spain"));
            Assert.Greater(c.NationalRequirement("France"),80);
            for(int i=0;i<Career.JobApplicationDays+1&&c.NationalStateView.jobs.Any(j=>j.status=="pending");i++){c.life.day++;c.NationalDayForTests(db);}
            var job=c.NationalStateView.jobs.Last();
            if(job.status=="open"){c.AcceptNationalJob(db,"France");Assert.AreEqual("France",c.ManagedNation);Assert.Throws<InvalidOperationException>(()=>c.AcceptNationalJob(db,"France"));}else Assert.AreEqual("declined",job.status);
        }
        [Test] public void StateSurvivesSaveRoundTripAndOldSavesStartEmpty()
        {
            Assert.IsFalse(new NationalState().initialized);Assert.AreEqual("",new NationalState().managed);
            c.NationalDayForTests(db);c.AppointNationalManager(db,"France");c.NationalSquadIds(db);Jump(2026,12,1);
            var copy=UnityEngine.JsonUtility.FromJson<NationalState>(UnityEngine.JsonUtility.ToJson(c.NationalStateView));
            Assert.AreEqual(c.NationalStateView.ratings.Count,copy.ratings.Count);Assert.AreEqual(c.NationalStateView.fixtures.Count,copy.fixtures.Count);Assert.AreEqual("France",copy.managed);CollectionAssert.AreEqual(c.NationalStateView.squad,copy.squad);
            var old=UnityEngine.JsonUtility.FromJson<CareerWorld>("{\"year\":2026}");Assert.IsNotNull(old.national);Assert.AreEqual(0,old.national.fixtures.Count);
        }
    }
}
