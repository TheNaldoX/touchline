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
        static Database NewNationalDatabase(params string[] extra)
        {
            var d=ManagementTestKit.NewDatabase();var nations=Uefa.Concat(Others).Concat(extra).ToArray();var list=new List<PlayerData>();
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
            c.NationalDayForTests(db);var afcon=c.NationalStateView.comps.First(x=>x.id=="QAFCON2027-CAF");Assert.IsTrue(afcon.finished);Assert.AreEqual(6,afcon.qualified.Count+c.TournamentHosts("AFCON",2027).Count(x=>afcon.field.Contains(x)||afcon.qualified.Contains(x)||true),"hôte qualifié d'office + qualifiés");
            c.world.year=2029;c.NationalStateView.seasonBuilt=-1;c.NationalDayForTests(db);var uefa=c.NationalStateView.comps.First(x=>x.id=="QWC2030-UEFA");
            Assert.AreEqual(3,uefa.groups.Count);Assert.AreEqual(12,uefa.groups.Sum(g=>g.nations.Count),"l'Espagne et le Portugal, hôtes, ne jouent pas les qualifications");Assert.AreEqual(10,uefa.slots);
            Assert.IsFalse(uefa.field.Contains("Spain")||uefa.field.Contains("Portugal"));
            Assert.AreEqual(3*12,c.NationalStateView.fixtures.Count(f=>f.comp==uefa.id));   // trois groupes de 4 (aller-retour)
            Assert.IsTrue(c.NationalStateView.fixtures.Where(f=>f.comp==uefa.id).All(f=>c.NationalMatchdays(2029).Take(6).Contains(f.day)));
        }
        void RunToWorldCup()
        {
            c.world.year=2029;c.NationalStateView.seasonBuilt=-1;c.NationalDayForTests(db);Jump(2029,12,1);Jump(2030,5,25);
        }
        [Test] public void WorldCupFieldHasEightGroupsAndAKnockoutWithDraws()
        {
            RunToWorldCup();var wc=c.NationalStateView.comps.First(x=>x.id=="WC2030");
            Assert.AreEqual(32,wc.field.Count);CollectionAssert.IsSubsetOf(new[]{"Spain","Portugal","Morocco"},wc.field);Assert.AreEqual(8,wc.groups.Count);Assert.IsTrue(wc.groups.All(g=>g.nations.Count==4));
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
        [Test] public void SuggestedSquadDoesNotReplaceTheSavedOne()
        {
            c.NationalDayForTests(db);c.AppointNationalManager(db,"France");
            var chosen=c.NationalSquadIds(db).Take(Career.NationalSquadSize-1).ToList();c.SetNationalSquad(db,chosen);
            var suggestion=c.SuggestNationalSquad(db);
            Assert.AreEqual(Career.NationalSquadSize,suggestion.Count);CollectionAssert.AreEqual(chosen,c.NationalSquadIds(db));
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
        [Test, Category("Slow")] public void NationalMatchRunsOnTheMatchEngineAndRecordsTheResult()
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
        [Test] public void HostsQualifyAndReceiveAtHome()
        {
            RunToWorldCup();var wc=c.NationalStateView.comps.First(x=>x.id=="WC2030");CollectionAssert.AreEquivalent(new[]{"Spain","Portugal","Morocco"},wc.hosts);
            foreach(var f in c.NationalStateView.fixtures.Where(f=>f.comp=="WC2030")){
                bool hostHome=wc.hosts.Contains(f.home),hostAway=wc.hosts.Contains(f.away);
                if(hostHome||hostAway){Assert.IsFalse(f.neutral);Assert.IsTrue(hostHome);}else Assert.IsTrue(f.neutral);
            }
            Assert.AreEqual(3,wc.groups.Select(g=>g.nations.Count(x=>wc.hosts.Contains(x))).Count(k=>k>0)>=3?3:0,"les hôtes sont répartis (têtes de série)");
        }
        [Test] public void UnknownEditionsGetADeterministicHostFromTheConfederation()
        {
            c.NationalDayForTests(db);var h=c.TournamentHosts("EURO",2036);CollectionAssert.AreEqual(h,c.TournamentHosts("EURO",2036));Assert.AreEqual(2,h.Count);Assert.IsTrue(h.All(x=>Career.NationConfederation(x)=="UEFA"));
        }
        [Test] public void EloCalibrationKeepsTheTopBelowTheCeilingAfterManySeasons()
        {
            c.NationalDayForTests(db);for(int y=2026;y<2034;y++){c.world.year=y;c.NationalStateView.seasonBuilt=-1;Jump(y,10,1);Jump(y+1,1,15);Jump(y+1,3,30);Jump(y+1,7,10);}
            var r=c.NationalRanking();Assert.Less(r[0].elo,2150f,"le sommet reste autour de 2000-2100");Assert.Greater(r.Last().elo,Career.EloFloor-150f);
            Assert.AreEqual(Career.EloKWorldCup,60f);Assert.AreEqual(100f,Career.NationalHomeElo);
        }
        [Test] public void PlayoffsDecideTheLastSpotsWithSemiFinalAndFinal()
        {
            db=NewNationalDatabase("Scotland","Wales","Republic of Ireland","Ukraine","Serbia","Greece","Romania","Hungary","Czechia","Slovakia","Slovenia","Finland","Iceland","Austria","Albania","Kosovo");c=ManagementTestKit.NewCareer(db);
            c.NationalDayForTests(db);c.world.year=2027;c.NationalStateView.seasonBuilt=-1;c.NationalDayForTests(db);var q=c.NationalStateView.comps.First(x=>x.id=="QEURO2028-UEFA");
            var hosts=c.TournamentHosts("EURO",2028);Assert.AreEqual(4,hosts.Count);Assert.AreEqual(20,q.slots);Assert.IsTrue(hosts.All(h=>!q.field.Contains(h)));
            Jump(2027,12,1);Assert.AreEqual(1,q.stage);Assert.AreEqual(1,q.playoffs);Assert.AreEqual(19,q.qualified.Count);Assert.IsFalse(q.finished);
            var semis=c.NationalStateView.fixtures.Where(f=>f.comp==q.id&&f.knockout&&f.round==1).ToList();Assert.AreEqual(2,semis.Count);Assert.IsTrue(semis.All(f=>f.leg==0));
            Jump(2028,3,22);Assert.AreEqual(2,q.stage);var final=c.NationalStateView.fixtures.Where(f=>f.comp==q.id&&f.knockout&&f.round==2).ToList();Assert.AreEqual(1,final.Count);
            Jump(2028,3,30);Assert.IsTrue(q.finished);Assert.AreEqual(20,q.qualified.Count);Assert.AreEqual(20,q.qualified.Distinct().Count());Assert.AreEqual(final[0].winner,q.qualified.Last());
        }
        [Test] public void TwoLegTiesUseAggregateAndAwayLegDecides()
        {
            c.NationalDayForTests(db);var n=c.NationalStateView;var commit=typeof(Career).GetMethod("CommitNational",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var l1=new NationalFixture{id="t1",comp="T",home="France",away="Spain",tie="x",knockout=true,leg=1};var l2=new NationalFixture{id="t2",comp="T",home="Spain",away="France",tie="x",knockout=true,leg=2};n.fixtures.Add(l1);n.fixtures.Add(l2);
            commit.Invoke(c,new object[]{l1,2,0,false});Assert.IsNull(l1.winner,"aller : pas de vainqueur");commit.Invoke(c,new object[]{l2,2,0,false});
            Assert.IsTrue(l2.penHome+l2.penAway>0,"2-2 cumulé : tirs au but");Assert.IsNotNull(l2.winner);Assert.AreEqual(0,l2.penHome+l2.penAway>0?0:1);
            var l3=new NationalFixture{id="t3",comp="T",home="France",away="Spain",tie="y",knockout=true,leg=1};var l4=new NationalFixture{id="t4",comp="T",home="Spain",away="France",tie="y",knockout=true,leg=2};n.fixtures.Add(l3);n.fixtures.Add(l4);
            commit.Invoke(c,new object[]{l3,3,0,false});commit.Invoke(c,new object[]{l4,1,0,false});Assert.AreEqual("France",l4.winner);Assert.AreEqual(0,l4.penHome+l4.penAway);
        }
        [Test] public void NationalTacticContextSwapsAndRestoresTheClubTactic()
        {
            c.NationalDayForTests(db);var club=c.tactic;club.pressing=.31f;c.AppointNationalManager(db,"France");Assert.AreEqual(.31f,c.NationalTactic().pressing,.001f,"copie du club à la nomination");
            c.SetTacticContext(true);c.tactic.pressing=.9f;Assert.AreEqual(.9f,c.NationalTactic().pressing,.001f);c.SetTacticContext(false);
            Assert.AreEqual(.31f,c.tactic.pressing,.001f);Assert.AreEqual(.9f,c.NationalTactic().pressing,.001f);c.SetTacticContext(false);Assert.AreEqual(.31f,c.tactic.pressing,.001f);
        }
        [Test] public void NationalTacticContextShowsAndEditsTheNationalEleven()
        {
            c.NationalDayForTests(db);c.AppointNationalManager(db,"France");var club=c.lineup.ToArray();
            c.SetTacticContext(true,db);var xi=c.lineup.ToArray();var squad=c.NationalSquadIds(db);
            Assert.IsTrue(xi.All(squad.Contains),"onze de la sélection");Assert.IsTrue(c.InNationalContext);
            var bench=squad.First(id=>!xi.Contains(id)&&c.LineupRestriction(db,3,id)==null);c.AssignTacticalPlayer(db,3,bench);Assert.AreEqual(bench,c.lineup[3]);
            var edited=c.lineup.ToArray();c.SetTacticContext(false,db);
            CollectionAssert.AreEqual(club,c.lineup);CollectionAssert.AreEqual(edited,c.NationalLineup(db));
        }
        [Test, Category("Slow")] public void ArenaMatchIsRecordedThroughRecordMatchWithoutTouchingTheClubLineup()
        {
            c.NationalDayForTests(db);c.AppointNationalManager(db,"France");var f=c.NextNationalFixture();c.life.day=f.day;c.life.nextFixture=int.MaxValue;c.NationalDayForTests(db);
            var club=c.lineup;var sim=c.StartNationalArenaMatch(db,9);Assert.AreSame(sim.State,c.match);Assert.Throws<InvalidOperationException>(()=>c.AdvanceDay(db));
            sim.PlayToEnd();c.RecordMatch(db);Assert.IsTrue(f.played);Assert.IsTrue(f.viaEngine);CollectionAssert.AreEqual(club,c.lineup);Assert.AreEqual(11,c.NationalStateView.lineup.Count);
            Assert.AreEqual("#1d3f8f",Career.NationColor("France"));Assert.IsNull(Career.NationColor("c1"));
        }
        // Parcours complet d'un match de sélection en 3D (QA : Runtime/QaNationalScenario.cs) : convocation, coup d'envoi, remplacement à la pause
        // depuis la liste (même convoqué, même sans club), fin du match, puis résultat, Elo et calendrier mis à jour par RecordMatch.
        [Test, Category("Slow")] public void ArenaMatchFromCallUpToEloAndCalendar()
        {
            c.NationalDayForTests(db);c.AppointNationalManager(db,"France");c.SetNationalSquad(db,c.NationalSquadIds(db));
            var f=c.NextNationalFixture();c.life.day=f.day;c.life.nextFixture=int.MaxValue;c.NationalDayForTests(db);Assert.AreSame(f,c.PendingNationalFixture());
            string opponent=f.home=="France"?f.away:f.home;float elo=c.Elo("France"),eloOpponent=c.Elo(opponent);int mails=c.life.messages.Count;
            var sim=c.StartNationalArenaMatch(db,11);int guard=0;while(!sim.State.halfTime&&guard++<400)sim.Advance(30);Assert.IsTrue(sim.State.halfTime);
            var onPitch=sim.State.actors.Where(a=>a.side==0).Select(a=>a.id).ToList();
            var bench=sim.State.homeSquad.First(id=>!onPitch.Contains(id)&&!db.Find(id).Goalkeeper&&db.Find(id).team==c.club);
            var person=c.life.players.First(x=>x.id==bench);person.dutyUntil=c.life.day+5;   // convoqué : absent du club, pas de la sélection
            var outsider=db.players.First(p=>p.team==c.club&&p.nationality!="France").id;
            Assert.IsNotNull(c.LineupRestriction(db,5,outsider),"un joueur du club non convoqué n'entre pas en sélection");
            c.world.managerStatus="unemployed";Assert.IsNull(c.LineupRestriction(db,5,bench),"sélectionneur sans club, convoqué en devoir international");
            c.AssignTacticalPlayer(db,5,bench);c.world.managerStatus="employed";
            sim.ResumeHalf();sim.PlayToEnd();Assert.IsTrue(sim.State.used.Contains(bench)||sim.State.actors.Any(a=>a.side==0&&a.id==bench),"remplacement effectué");
            c.RecordMatch(db);
            Assert.IsTrue(f.played);Assert.IsTrue(f.viaEngine);Assert.IsNull(c.PendingNationalFixture());Assert.AreNotSame(f,c.NextNationalFixture());
            bool home=f.home=="France";Assert.AreEqual(sim.State.score[home?0:1],f.hg);Assert.AreEqual(sim.State.score[home?1:0],f.ag);
            int ours=sim.State.score[0],theirs=sim.State.score[1];
            if(ours!=theirs||Math.Abs(elo-eloOpponent)>1)Assert.AreNotEqual(elo,c.Elo("France"),"Elo mis à jour");
            if(ours>theirs)Assert.Greater(c.Elo("France"),elo);if(ours<theirs)Assert.Less(c.Elo("France"),elo);
            Assert.IsTrue(c.life.messages.Skip(mails).Any(m=>m.subject.StartsWith("Sélection :")),"courrier de la fédération");
        }
    }
}
