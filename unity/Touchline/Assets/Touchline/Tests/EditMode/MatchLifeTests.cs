using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Inscriptions et joueurs formes localement, jour de cloture du mercato, rapport d'adversaire, presse et rumeurs.
    public class MatchLifeTests
    {
        Database db;Career c;
        static int DayOn(int y,int m,int d)=>(int)(new DateTime(y,m,d)-Career.Epoch).TotalDays;
        [SetUp] public void Setup()
        {
            db=ManagementTestKit.NewDatabase();foreach(var t in db.clubs)t.country="Italie";db.leagues[0].country="Italie";
            foreach(var p in db.players)p.nationality="Italy";
            c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);c.life.day=DayOn(2026,7,10);   // mercato d'ete ouvert
            c.world.cups.Add(new Tournament{id="ucl",european=true,entrants=new List<string>{"c0","c1"}});
        }
        PlayerPath Trained(string id,string clubId,float years){var p=new PlayerPath{player=id,club=clubId,since=30};p.clubYears.Add(new PathYears{key=clubId,years=years});p.nationYears.Add(new PathYears{key="Italy",years=years});c.world.matchLife.paths.Add(p);return p;}

        // ---- formation ----
        [Test] public void ClubTrainedNeedsThreeYearsBetween15And21()
        {
            var a=db.players.First(p=>p.team=="c0");a.age=19;var path=new PlayerPath{player=a.id,club="c0",since=14};c.world.matchLife.paths.Add(path);   // 14 -> 19,5 ans : 4,5 ans dans la fenetre
            Assert.AreEqual(4.5f,c.YearsTrainedAtClub(db,a,"c0"),.01f);Assert.IsTrue(c.IsClubTrained(db,a,"c0"));
            path.since=18;Assert.AreEqual(1.5f,c.YearsTrainedAtClub(db,a,"c0"),.01f);Assert.IsFalse(c.IsClubTrained(db,a,"c0"));
            path.since=15;a.age=30;Assert.AreEqual(6f,c.YearsTrainedAtClub(db,a,"c0"),.01f,"les annees apres 21 ans ne comptent pas");
        }
        [Test] public void AssociationTrainedCountsYearsInTheCountryOfTheClub()
        {
            var a=db.players.First(p=>p.team=="c0");Trained(a.id,"c9",3.5f);a.team="c0";
            Assert.IsTrue(c.IsAssociationTrained(db,a,"c0"),"3,5 ans en Italie, club italien");Assert.IsFalse(c.IsClubTrained(db,a,"c0"));
            db.clubs.First(x=>x.id=="c0").country="France";Assert.IsFalse(c.IsAssociationTrained(db,a,"c0"),"autre pays");
        }
        [Test] public void MovingPlayerKeepsHisYearsAtTheOldClub()
        {
            var a=db.players.First(p=>p.team=="c0");a.age=20;c.RegistrationDayForTests(db);float before=c.YearsTrainedAtClub(db,a,"c0");
            a.team="c1";c.RegistrationDayForTests(db);
            Assert.AreEqual(before,c.YearsTrainedAtClub(db,a,"c0"),.01f,"annees au club quitte conservees");Assert.AreEqual(0,c.YearsTrainedAtClub(db,a,"c1"),.01f);
            Assert.AreEqual(1,c.world.matchLife.paths.Count(x=>x.player==a.id));
        }
        [Test] public void UnknownHistoryIsStableAndDerivedFromTheId()
        {
            var a=db.players.First(p=>p.team=="c0");float first=c.YearsTrainedAtClub(db,a,"c0");var again=ManagementTestKit.NewCareer(db);again.EnsureWorld(db);
            Assert.AreEqual(first,again.YearsTrainedAtClub(db,a,"c0"));
        }

        // ---- listes ----
        [Test] public void EuropeanListIsCappedAt25AndKeepsEightHomegrown()
        {
            for(int i=0;i<24;i++){var p=db.players[i];p.team="c0";}
            foreach(var p in db.players.Where(p=>p.team=="c0").Take(6))Trained(p.id,"c0",5);   // 6 formes au club
            foreach(var p in db.players.Where(p=>p.team=="c0").Skip(6).Take(3))Trained(p.id,"c9",4);   // 3 formes dans la nation
            for(int i=24;i<30;i++){db.players[i].team="c0";db.players[i].rating=90;}   // 30 joueurs, dont les meilleurs ne sont pas formes localement
            var rule=c.RegistrationRule(db,Career.EuropeKey);Assert.AreEqual(25,rule.max);
            var list=c.AutoSelect(db,"c0",rule);var check=c.CheckRegistration(db,"c0",rule,list);
            Assert.LessOrEqual(check.count,25);Assert.GreaterOrEqual(check.homegrown,8);Assert.GreaterOrEqual(check.clubTrained,4);Assert.IsTrue(check.valid,string.Join("|",check.issues));
        }
        [Test] public void MissingHomegrownShrinksTheListInsteadOfBreakingTheRule()
        {
            foreach(var p in db.players.Take(30)){p.team="c0";p.age=25;}
            foreach(var p in db.players.Where(p=>p.team=="c0"))Trained(p.id,"c9",0);   // aucun forme localement
            var rule=c.RegistrationRule(db,Career.EuropeKey);var list=c.AutoSelect(db,"c0",rule);
            Assert.AreEqual(17,c.CheckRegistration(db,"c0",rule,list).count,"25 moins 8 formes localement manquants");
        }
        [Test] public void LeagueRulesDependOnTheCountry()
        {
            Assert.AreEqual(4,Career.RuleFor(Career.LeagueKey,"Italie").clubTrained);Assert.AreEqual(0,Career.RuleFor(Career.LeagueKey,"Angleterre").clubTrained);
            Assert.IsFalse(Career.RuleFor(Career.LeagueKey,"France").Applies);Assert.IsTrue(c.RegistrationKeys(db).SequenceEqual(new[]{Career.LeagueKey,Career.EuropeKey}));
        }
        [Test] public void RegistrationEditsAreRefusedWhenFullAndWhenTheWindowIsClosed()
        {
            c.RegistrationDayForTests(db);
            for(int i=0;i<24;i++){db.players[i].age=25;Trained(db.players[i].id,"c0",5);}   // tous formes au club : 24 joueurs seulement
            c.EnsureSquadLists(db);var l=c.world.matchLife.lists.First(x=>x.key==Career.EuropeKey);var extra=db.players.First(p=>p.team=="c0"&&!l.players.Contains(p.id)&&!l.exempt.Contains(p.id));
            var ids=db.Squad("c0").Select(p=>p.id).Where(id=>!l.exempt.Contains(id)).ToList();
            c.UnregisterPlayer(db,Career.EuropeKey,ids[0]);Assert.IsFalse(c.IsRegistered(Career.EuropeKey,ids[0]));
            c.RegisterPlayer(db,Career.EuropeKey,ids[0]);Assert.IsTrue(c.IsRegistered(Career.EuropeKey,ids[0]));
            c.life.day=DayOn(2026,10,10);   // mercato clos
            Assert.Throws<InvalidOperationException>(()=>c.UnregisterPlayer(db,Career.EuropeKey,ids[0]));
            Assert.Throws<InvalidOperationException>(()=>c.RegisterPlayer(db,Career.EuropeKey,ids[0]));
        }
        [Test] public void FullListRefusesAnotherPlayer()
        {
            for(int i=0;i<30;i++){db.players[i].team="c0";db.players[i].age=25;}foreach(var p in db.players.Where(p=>p.team=="c0"))Trained(p.id,"c0",5);
            c.RegistrationDayForTests(db);var l=c.world.matchLife.lists.First(x=>x.key==Career.EuropeKey);
            Assert.AreEqual(25,l.players.Count);var out1=db.players.First(p=>p.team=="c0"&&!l.players.Contains(p.id)&&!l.exempt.Contains(p.id));
            Assert.Throws<InvalidOperationException>(()=>c.RegisterPlayer(db,Career.EuropeKey,out1.id));
            c.UnregisterPlayer(db,Career.EuropeKey,l.players[0]);c.RegisterPlayer(db,Career.EuropeKey,out1.id);Assert.AreEqual(25,l.players.Count);
        }
        [Test] public void UnregisteredPlayerCannotPlayTheCompetitionButCanPlayOthers()
        {
            c.RegistrationDayForTests(db);var l=c.world.matchLife.lists.First(x=>x.key==Career.EuropeKey);var mine=db.players.First(p=>p.team=="c0"&&!l.exempt.Contains(p.id));
            l.players.Remove(mine.id);var lg=c.world.fixtures.Where(f=>f.home=="c0"||f.away=="c0").OrderBy(f=>f.day).First();
            c.world.fixtures.Add(new Fixture{id="eu1",league="ucl",home="c0",away="c1",day=c.life.day+1});
            foreach(var f in c.world.fixtures.Where(f=>!f.played&&f.id!="eu1"&&(f.home=="c0"||f.away=="c0")))f.day+=100;
            c.RefreshRegistrationFocus(db);Assert.IsFalse(c.Available(mine.id));
            c.world.fixtures.First(f=>f.id=="eu1").league="friendly";c.RefreshRegistrationFocus(db);Assert.IsTrue(c.Available(mine.id),"amical : pas d'inscription");
        }
        [Test] public void YoungClubTrainedPlayersAreListBAndCountOutsideTheCap()
        {
            var kid=db.players.First(p=>p.team=="c0");kid.age=18;c.world.matchLife.paths.Add(new PlayerPath{player=kid.id,club="c0",since=15});
            Assert.IsTrue(c.IsListB(db,kid,"c0"));c.RegistrationDayForTests(db);
            Assert.IsTrue(c.IsRegistered(Career.EuropeKey,kid.id));Assert.IsFalse(c.world.matchLife.lists.First(l=>l.key==Career.EuropeKey).players.Contains(kid.id));
        }
        [Test] public void AiClubsRegisterAutomaticallyAndDeterministically()
        {
            var a=c.AiRegistration(db,"c2",Career.EuropeKey);var b=c.AiRegistration(db,"c2",Career.EuropeKey);Assert.AreEqual(a,b);
            var rule=c.RegistrationRule(db,Career.EuropeKey);Assert.IsTrue(c.CheckRegistration(db,"c2",rule,a).valid);Assert.LessOrEqual(a.Count,25);
        }
        [Test] public void ClosingTheWindowRepairsTheListAndLocksIt()
        {
            c.RegistrationDayForTests(db);var l=c.world.matchLife.lists.First(x=>x.key==Career.EuropeKey);l.players.Clear();   // liste vide laissee par le manager
            c.RegistrationDayForTests(db);Assert.IsTrue(c.world.matchLife.windowWasOpen);
            c.life.day=DayOn(2026,9,2);c.RegistrationDayForTests(db);
            Assert.Greater(l.players.Count,0);Assert.AreEqual(c.life.day,l.lockedDay);Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Liste close")));
        }
        [Test] public void ReminderIsSentAWeekBeforeTheDeadline()
        {
            c.RegistrationDayForTests(db);var l=c.world.matchLife.lists.First(x=>x.key==Career.EuropeKey);l.players.RemoveAt(0);
            c.life.day=DayOn(2026,9,1)-Career.RegistrationWarningDays;c.RegistrationDayForTests(db);
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Inscriptions")&&m.text.Contains("non inscrit")));
        }
        [Test] public void MatchLifeStateRoundTripsAndOldSavesGetAnEmptyState()
        {
            Assert.IsNotNull(new CareerWorld().matchLife);c.RegistrationDayForTests(db);Trained(db.players[0].id,"c0",4);
            var copy=UnityEngine.JsonUtility.FromJson<MatchLifeState>(UnityEngine.JsonUtility.ToJson(c.world.matchLife));
            Assert.AreEqual(c.world.matchLife.lists.Count,copy.lists.Count);Assert.AreEqual(1,copy.paths.Count);Assert.AreEqual(c.world.matchLife.lists[0].players,copy.lists[0].players);
        }

        // ---- jour de cloture ----
        void GoToDeadline(){c.life.day=DayOn(2026,9,1);c.life.nextFixture=int.MaxValue;c.DeadlineDayForTests(db);}
        [Test] public void DeadlineDayIsTheLastDayOfEachWindow()
        {
            c.life.day=DayOn(2026,9,1);Assert.IsTrue(c.IsDeadlineDay);c.life.day=DayOn(2027,1,31);Assert.IsTrue(c.IsDeadlineDay);
            c.life.day=DayOn(2026,8,31);Assert.IsFalse(c.IsDeadlineDay);c.life.day=DayOn(2027,1,30);Assert.IsFalse(c.IsDeadlineDay);c.life.day=DayOn(2026,10,1);Assert.IsFalse(c.IsDeadlineDay);
        }
        [Test] public void ClockRunsFrom8To23AndTheWindowCloses()
        {
            GoToDeadline();Assert.AreEqual(Career.DeadlineOpeningHour,c.DeadlineHourNow);Assert.IsTrue(c.WindowOpen);
            for(int h=Career.DeadlineOpeningHour;h<Career.DeadlineClosingHour;h++){Assert.IsTrue(c.WindowOpen,"ouvert a "+h+" h");c.DeadlineStep(db);}
            Assert.IsTrue(c.DeadlineClosed);Assert.IsFalse(c.WindowOpen);Assert.Throws<InvalidOperationException>(()=>c.DeadlineStep(db));
            Assert.IsTrue(c.DeadlineTicker(60).Any(t=>t.text.StartsWith("Le mercato est clos")));Assert.IsTrue(c.life.messages.Any(m=>m.subject=="Mercato clos"));
        }
        [Test] public void ContinueFinishesTheDeadlineDayAndTheNextDayIsClosed()
        {
            GoToDeadline();int day=c.life.day;c.AdvanceDay(db);Assert.AreEqual(day+1,c.life.day);Assert.IsFalse(c.WindowOpen);Assert.IsTrue(c.DeadlineState.ticker.Any(t=>t.kind=="close"&&t.text.StartsWith("Le mercato est clos")));
        }
        [Test] public void NegotiationContinuesHourByHourUntilTheDeadline()
        {
            GoToDeadline();var target=db.players.First(p=>p.team=="c2");target.value=300000;target.wage=3000;
            c.ProposeTransfer(db,target.id,(long)(target.value*1.2),target.wage*2,3,"starter");var offer=c.world.offers.Last();
            Assert.AreEqual(c.life.day,offer.due,"reponse a l'heure suivante, pas dans deux jours");Assert.AreEqual("pending",offer.status);
            c.DeadlineStep(db);Assert.AreNotEqual("pending",offer.status);
        }
        [Test] public void LastMinuteSaleOffersExpireAtTheDeadlineAndAreCapped()
        {
            foreach(var p in db.players.Where(p=>p.team=="c0")){p.value=2000000;p.wage=20000;}
            GoToDeadline();for(int h=Career.DeadlineOpeningHour;h<Career.DeadlineClosingHour;h++)c.DeadlineStep(db);
            Assert.LessOrEqual(c.DeadlineState.offers,Career.DeadlineMaxInbound);
            foreach(var o in c.world.offers.Where(o=>o.status=="sale"&&o.destination=="c0"))Assert.AreEqual(c.life.day,o.due);
        }
        [Test] public void CounterOfferOnDeadlineDayIsAnsweredNextHour()
        {
            GoToDeadline();var p=db.players.First(x=>x.team=="c0");var o=new TransferOffer{player=p.id,seller="c2",destination="c0",fee=1000000,saleInitialFee=1000000,status="sale",due=c.life.day};c.world.offers.Add(o);
            p.value=1000000;c.CounterSale(db,o,1100000);Assert.AreEqual("sale-pending",o.status);Assert.AreEqual(c.life.day,o.saleResponseDay);
            c.DeadlineStep(db);Assert.AreNotEqual("sale-pending",o.status);
        }
        [Test] public void AiPanicMovesAreDeterministicAndRecorded()
        {
            string Run(){var d=ManagementTestKit.NewDatabase();foreach(var t in d.clubs)t.country="Italie";var k=ManagementTestKit.NewCareer(d);k.EnsureWorld(d);k.life.day=DayOn(2026,9,1);k.life.nextFixture=int.MaxValue;k.DeadlineDayForTests(d);
                for(int h=Career.DeadlineOpeningHour;h<Career.DeadlineClosingHour;h++)k.DeadlineStep(d);
                return string.Join("|",k.DeadlineState.ticker.Select(t=>t.hour+t.kind+t.text))+"#"+k.world.aiTransfers.Count;}
            Assert.AreEqual(Run(),Run());
        }

        // ---- rapport d'adversaire ----
        [Test] public void ReportDescribesTheOpponentAndSuggestsInstructions()
        {
            c.life.day=DayOn(2026,8,1);var r=c.BuildOppositionReport(db);Assert.IsNotNull(r);
            Assert.IsNotEmpty(r.formation);Assert.IsNotEmpty(r.style);Assert.GreaterOrEqual(r.keyPlayers.Count,Career.ReportMinKeyPlayers);Assert.GreaterOrEqual(r.advice.Count,1);
            Assert.IsTrue(r.fixture.home==r.club||r.fixture.away==r.club);
        }
        [Test] public void ReportQualityFollowsAssistantAndScout()
        {
            c.Staff("assistant").tactics=20;c.Staff("scout").judging=20;var good=c.BuildOppositionReport(db);Assert.AreEqual(1f,good.quality,.001f);
            c.Staff("assistant").tactics=1;c.Staff("scout").judging=1;var bad=c.BuildOppositionReport(db);Assert.Less(bad.quality,.1f);
            Assert.Greater(good.keyPlayers.Count,bad.keyPlayers.Count);Assert.LessOrEqual(bad.advice.Count,2);
            float Err(OppositionReport r)=>Math.Abs(r.aerial-good.aerial)+Math.Abs(r.pace-good.pace)+Math.Abs(r.setPieces-good.setPieces)+Math.Abs(r.discipline-good.discipline);
            Assert.AreEqual(0,Err(good));Assert.Greater(Err(bad),0,"un mauvais staff se trompe");
            Assert.AreEqual(Err(bad),Err(c.BuildOppositionReport(db)),.001f,"erreur stable : meme rapport a chaque ouverture");
        }
        [Test] public void AdviceAppliesInOneTap()
        {
            var r=c.BuildOppositionReport(db);var a=r.advice.First();c.ApplyReportAdvice(a);
            Assert.AreEqual(MatchInstructionShortcuts.Value(a.level),MatchInstructionShortcuts.Read(c.tactic,a.instruction),.001f);
        }

        // ---- presse ----
        [Test] public void JournalistsAreSeededWithAStance()
        {
            var m=c.Media();Assert.GreaterOrEqual(m.journalists.Count,4);Assert.IsTrue(m.journalists.All(j=>j.stance>=-20&&j.stance<=20));
            Assert.AreEqual(m.journalists.Select(j=>j.name).ToArray(),ManagementTestKitFreshMedia().journalists.Select(j=>j.name).ToArray());
        }
        MediaState ManagementTestKitFreshMedia(){var d=ManagementTestKit.NewDatabase();var k=ManagementTestKit.NewCareer(d);k.EnsureWorld(d);return k.Media();}
        [Test] public void PressAnswersMoveStancesAccordingToTheJournalistsTaste()
        {
            var m=c.Media();var calm=m.journalists.OrderBy(j=>j.sensational).First();var loud=m.journalists.OrderByDescending(j=>j.sensational).First();
            Assert.Greater(Career.ToneAppeal(PressDepth.Blame,loud,"before",0),Career.ToneAppeal(PressDepth.Blame,calm,"before",0));
            Assert.Greater(Career.ToneAppeal("calm",calm,"before",0),Career.ToneAppeal("calm",loud,"before",0));
            c.life.day=c.world.fixtures.Where(f=>f.home=="c0"||f.away=="c0").OrderBy(f=>f.day).First().day-1;float calmBefore=calm.stance,loudBefore=loud.stance;
            c.PressInterview("before",new[]{PressDepth.Blame,PressDepth.Blame,PressDepth.Blame});
            Assert.Less(calm.stance,calmBefore);Assert.Greater(loud.stance,loudBefore);Assert.IsTrue(m.feed.Any(f=>f.kind=="press"));
        }
        [Test] public void ResultsDriveTheClimateWeekly()
        {
            var m=c.Media();var f=c.world.fixtures.First(x=>x.home=="c0"||x.away=="c0");f.played=true;f.hg=f.home=="c0"?3:0;f.ag=f.home=="c0"?0:3;f.day=c.life.day;
            float before=c.MediaClimate();c.life.day=(c.life.day/7+1)*7;f.day=c.life.day-1;c.MediaDayForTests(db);Assert.Greater(c.MediaClimate(),before);
        }
        [Test] public void RumoursComeFromInterestedClubsAndWeighOnMoraleThenFade()
        {
            foreach(var p in db.players.Where(p=>p.team=="c0")){p.value=3000000;}
            Rumour first=null;for(int w=0;w<80&&first==null;w++){c.life.day=DayOn(2026,7,10)+w*7;c.WeeklyRumoursForTests(db);first=c.Media().rumours.FirstOrDefault(x=>x.Live(c.life.day));}
            Assert.IsNotNull(first,"une rumeur doit apparaitre en quelques mois");Assert.AreNotEqual("c0",first.club);Assert.IsTrue(db.clubs.Any(x=>x.id==first.club));
            Assert.Less(c.RumourMoodValue(first.player),0);var withRumour=c.Happiness(db,first.player);
            c.life.day=first.until+1;Assert.AreEqual(0,c.RumourMoodValue(first.player));Assert.Greater(c.Happiness(db,first.player),withRumour);
        }
        [Test] public void DenialRemovesTheMoodPenaltyUnlessThePressIsHostile()
        {
            foreach(var p in db.players.Where(p=>p.team=="c0"))p.value=3000000;
            Rumour r=null;for(int w=0;w<80&&r==null;w++){c.life.day=DayOn(2026,7,10)+w*7;c.WeeklyRumoursForTests(db);r=c.Media().rumours.FirstOrDefault(x=>x.Live(c.life.day));}
            Assert.IsNotNull(r);foreach(var j in c.Media().journalists)j.stance=-90;Assert.Throws<InvalidOperationException>(()=>c.DenyRumour(db,r.id));
            foreach(var j in c.Media().journalists)j.stance=10;c.DenyRumour(db,r.id);Assert.IsTrue(r.denied);Assert.AreEqual(0,c.RumourMoodValue(r.player));
        }
        [Test] public void RumoursUnsettleAmbitiousPlayersAndTheyAreAskedAbout()
        {
            var p=db.players.First(x=>x.team=="c0");var m=c.Media();var j=m.journalists[0];
            for(int i=0;i<4;i++)m.rumours.Add(new Rumour{id=100+i,player=p.id,club="c2",day=c.life.day,until=c.life.day+10,strength=1f,journalist=j.name});
            c.MediaDayForTests(db);Assert.IsTrue(c.Unsettled(p.id));Assert.IsTrue(c.life.messages.Any(x=>x.subject=="Les rumeurs le perturbent"&&x.player==p.id));
        }
    }
}
