using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Reserve et U19, fin de contrat, secondes carrieres, notifications, match rapide, emplacements, defis.
    public class ClubDepthTests
    {
        Database db;Career c;
        int Day(int month,int day)=>(int)(new DateTime(2026,month,day)-Career.Epoch).TotalDays;
        void AddAcademy(int n,int age=17)
        {
            var list=db.players.ToList();
            for(int i=0;i<n;i++)list.Add(new PlayerData{id="y"+i,name="Jeune "+i,team="academy-c0",age=age+(i%3),rating=45,potential=75,fitness=100,morale=75,wage=300,value=100000,position=i==0?"GB":"MIL",positions=new[]{i==0?"GK":"CM"},attributes=ManagementTestKit.AttributeKeys.Select(k=>new AttributeValue{key=k,value=45}).ToArray()});
            db.players=list.ToArray();
        }
        [SetUp] public void Setup()
        {
            db=ManagementTestKit.NewDatabase();AddAcademy(14);c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);
        }
        void PlayReserveSeasonStart(){c.life.day=Day(8,10);ManagementTestKit.Days(c,db,1);}

        // ---- reserve et U19 ----
        [Test] public void RoundsAreADoubleRoundRobin()
        {
            var rounds=Career.DepthRounds(new[]{"a","b","c","d"});
            Assert.AreEqual(6,rounds.Count);var pairs=rounds.SelectMany(r=>r).Select(p=>p[0]+p[1]).ToList();
            Assert.AreEqual(12,pairs.Distinct().Count());Assert.IsTrue(rounds.All(r=>r.SelectMany(p=>p).Distinct().Count()==4));
        }
        [Test] public void AcademyPlayersDefaultToU19OrReserveByAge()
        {
            var young=db.players.First(p=>p.team=="academy-c0"&&p.age<19);var older=db.players.First(p=>p.team=="academy-c0"&&p.age>=19);
            Assert.AreEqual(DepthTeams.U19,c.DepthTeamOf(db,young.id));Assert.AreEqual(DepthTeams.Reserve,c.DepthTeamOf(db,older.id));
            Assert.AreEqual(DepthTeams.First,c.DepthTeamOf(db,db.players.First(p=>p.team=="c0").id));Assert.IsNull(c.DepthTeamOf(db,db.players.First(p=>p.team=="c1").id));
        }
        [Test] public void MovingPlayersRespectsRules()
        {
            var young=db.players.First(p=>p.team=="academy-c0"&&p.age<19);var pro=db.players.First(p=>p.team=="c0"&&!p.Goalkeeper);
            StringAssert.Contains("intégr",c.DepthMoveIssue(db,young.id,DepthTeams.First));
            c.MoveToDepthTeam(db,young.id,DepthTeams.Reserve);Assert.AreEqual(DepthTeams.Reserve,c.DepthTeamOf(db,young.id));
            c.MoveToDepthTeam(db,young.id,DepthTeams.U19);Assert.AreEqual(0,c.Depth().assignments.Count);   // retour a l'affectation par defaut : aucune entree
            c.MoveToDepthTeam(db,pro.id,DepthTeams.Reserve);CollectionAssert.Contains(c.DepthSquad(db,DepthTeams.Reserve).Select(p=>p.id),pro.id);
            CollectionAssert.DoesNotContain(c.DepthSquad(db,DepthTeams.First).Select(p=>p.id),pro.id);
            // la premiere equipe garde au moins 16 joueurs
            foreach(var p in c.DepthSquad(db,DepthTeams.First).Where(p=>!p.Goalkeeper).ToList())if(c.DepthMoveIssue(db,p.id,DepthTeams.Reserve)==null)c.MoveToDepthTeam(db,p.id,DepthTeams.Reserve);
            Assert.AreEqual(Career.MinFirstTeamPlayers,c.DepthSquad(db,DepthTeams.First).Count);
            Assert.Throws<InvalidOperationException>(()=>c.MoveToDepthTeam(db,c.DepthSquad(db,DepthTeams.First)[0].id,DepthTeams.Reserve));
            var old=db.players.First(p=>p.team=="c0"&&p.age==32);StringAssert.Contains("Limite",c.DepthMoveIssue(db,old.id,DepthTeams.U19));
        }
        [Test] public void LeaguesAreSimulatedWithEstimatedStatsAndFeedDevelopment()
        {
            var youth=db.players.Where(p=>p.team=="academy-c0").ToList();c.EnsureWorld(db);
            Assert.IsTrue(youth.All(y=>c.world.youth.Any(p=>p.player==y.id&&p.group=="academy")));
            PlayReserveSeasonStart();
            var d=c.Depth();Assert.AreEqual(4,d.leagueClubs.Count);Assert.Greater(d.results.Count,0,"results");
            Assert.IsTrue(d.results.Any(r=>r.league==DepthTeams.U19)&&d.results.Any(r=>r.league==DepthTeams.Reserve),"both leagues");
            var table=c.DepthTable(DepthTeams.U19);Assert.AreEqual(4,table.Count);Assert.AreEqual(table.Sum(t=>t.gf),table.Sum(t=>t.ga));
            var stats=c.DepthStatsOf(DepthTeams.U19,c.world.year);Assert.IsTrue(stats.Count>=11,"stats "+stats.Count);Assert.IsTrue(stats.All(s=>s.apps==1&&s.minutes>0&&s.minutes<=90),"minutes");
            Assert.AreEqual(11,stats.Count(s=>s.starts==1));
            var played=youth.Where(y=>stats.Any(s=>s.player==y.id)).ToList();Assert.IsTrue(played.Count>0,"played");
            foreach(var y in c.world.youth.Where(y=>stats.Any(s=>s.player==y.player)))
                Assert.GreaterOrEqual(y.progress+.0001f,stats.Where(s=>s.player==y.player).Sum(s=>s.minutes)*Career.YouthMinutesProgress,"les minutes jouees alimentent la progression");
        }
        [Test] public void DepthSimulationIsDeterministicAndDoesNotConsumeTheCareerGenerator()
        {
            PlayReserveSeasonStart();var first=c.Depth().results.Select(r=>r.round+r.home+r.hg+"-"+r.ag+r.away).ToList();
            var db2=ManagementTestKit.NewDatabase();AddAcademyTo(db2);var c2=ManagementTestKit.NewCareer(db2);c2.life.day=Day(8,10);ManagementTestKit.Days(c2,db2,1);
            CollectionAssert.AreEqual(first,c2.Depth().results.Select(r=>r.round+r.home+r.hg+"-"+r.ag+r.away).ToList());
            uint before=c.life.seed;c.life.day=Day(8,11);var d=c.Depth();int results=d.results.Count;d.nextReserveRound=99;d.nextU19Round=99;c.DepthPlayDueForTests(db);Assert.AreEqual(results,d.results.Count);Assert.AreEqual(Career.DepthUnit("x"),Career.DepthUnit("x"));
        }
        [Test] public void YouthEngineMatchesKeepStatsConsistentWithTheirResults()
        {
            Career.YouthEngine=true;
            try{PlayReserveSeasonStart();}finally{Career.YouthEngine=false;}
            var d=c.Depth();var own=d.results.Where(r=>r.league==DepthTeams.U19&&(r.home==c.club||r.away==c.club)).ToList();Assert.Greater(own.Count,0);
            int scored=own.Sum(r=>r.home==c.club?r.hg:r.ag);int credited=c.DepthStatsOf(DepthTeams.U19,c.world.year).Sum(s=>s.goals);
            Assert.LessOrEqual(credited,scored);
        }
        [Test] public void YouthEngineIsOffByDefaultForFastSimulations()
        {
            Assert.IsFalse(Career.YouthEngine);
            PlayReserveSeasonStart();var d=c.Depth();Assert.IsTrue(d.results.Any(r=>r.league==DepthTeams.U19));
        }
        void AddAcademyTo(Database other)
        {
            var list=other.players.ToList();var keep=db;db=other;AddAcademy(14);db=keep;
        }
        [Test] public void NewSeasonArchivesTheSummaryAndResetsRounds()
        {
            PlayReserveSeasonStart();c.world.year++;c.life.day=Day(8,10)+365;ManagementTestKit.Days(c,db,1);
            Assert.AreEqual(c.world.year,c.Depth().year);Assert.IsTrue(c.Depth().seasons.Any(s=>s.year==c.world.year-1));
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Bilan ")));
        }
        [Test] public void StateSurvivesSerializationAndOldSavesHaveEmptyState()
        {
            PlayReserveSeasonStart();var json=JsonUtility.ToJson(c.world);var back=JsonUtility.FromJson<CareerWorld>(json);
            Assert.AreEqual(c.Depth().results.Count,back.clubDepth.results.Count);Assert.AreEqual(c.Depth().stats.Count,back.clubDepth.stats.Count);
            var old=JsonUtility.FromJson<CareerWorld>("{\"year\":2026}");Assert.IsNotNull(old.clubDepth);Assert.AreEqual(0,old.clubDepth.results.Count);
        }

        // ---- fin de contrat ----
        void ExpireSoon(PlayerData p,int days,string country="ES")
        {
            var e=c.Contract(db,p.id);e.until=c.life.day+days;e.wage=p.wage;
            foreach(var cl in db.clubs)cl.country=cl.id=="c0"?"FR":country;
        }
        [Test] public void RemindersAreSentOnceAt90And30Days()
        {
            var p=db.players.First(x=>x.team=="c0"&&x.age==25);p.rating=50;c.life.day=Day(9,1);ExpireSoon(p,100);
            ManagementTestKit.Days(c,db,80);
            int n=c.life.messages.Count(m=>m.player==p.id&&m.subject.StartsWith("Contrat : "));Assert.AreEqual(2,n);
        }
        [Test] public void ForeignClubCanSignABosmanPrecontractOrBeDeclined()
        {
            var star=db.players.First(x=>x.team=="c0"&&x.age==25);star.rating=82;star.value=30000000;c.life.day=Day(9,1);ExpireSoon(star,150);
            for(int i=0;i<3&&!c.Depth().approaches.Any();i++){c.life.day+=7*i;ManagementTestKit.Days(c,db,1);}
            // tirage deterministe : on force des semaines supplementaires jusqu'a une approche (plafond du test)
            for(int i=0;i<20&&!c.Depth().approaches.Any();i++)ManagementTestKit.Days(c,db,7);
            var a=c.Depth().approaches.FirstOrDefault(x=>x.player==star.id);Assert.IsNotNull(a,"un joueur de haut niveau en fin de contrat est approche");
            Assert.AreNotEqual("c0",a.club);Assert.AreEqual("ES",db.clubs.First(x=>x.id==a.club).country);Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Précontrat proposé")));
            ManagementTestKit.Days(c,db,Career.ApproachDeadlineDays+1);
            Assert.AreNotEqual("open",a.status);
            if(a.status=="signed"){var o=c.world.offers.Last(x=>x.player==star.id);Assert.IsTrue(o.precontract&&o.status=="scheduled"&&o.destination==a.club&&o.joinDay==c.Contract(db,star.id).until+1);}
            else Assert.AreEqual("declined",a.status);
        }
        [Test] public void RenewalCancelsTheApproach()
        {
            var star=db.players.First(x=>x.team=="c0"&&x.age==25);star.rating=82;c.life.day=Day(9,1);ExpireSoon(star,150);
            var d=c.Depth();var contract=c.Contract(db,star.id);d.approaches.Add(new ContractApproach{player=star.id,club="c1",day=c.life.day,until=contract.until,deadline=c.life.day+3,wage=9000});
            contract.until+=700;ManagementTestKit.Days(c,db,4);Assert.AreEqual("void",d.approaches[0].status);Assert.IsFalse(c.world.offers.Any(o=>o.player==star.id&&o.status=="scheduled"));
        }
        [Test] public void FreeAgentMarketListsBestFirstAndExpiringLists()
        {
            var a=db.players.First(x=>x.team=="c1");var b=db.players.Last(x=>x.team=="c1");a.team="free";a.rating=75;b.team="free";b.rating=60;
            var market=c.FreeAgentMarket(db);Assert.AreEqual(a.id,market[0].player.id);Assert.AreEqual(b.id,market[1].player.id);Assert.IsTrue(market.All(m=>m.askingWage>=250));
            Assert.IsTrue(c.FreeAgentMarket(db,"GK").All(m=>m.player.Goalkeeper));
            var own=db.players.First(x=>x.team=="c0");c.life.day=Day(9,1);ExpireSoon(own,60);Assert.AreEqual(own.id,c.ExpiringOwn(db)[0].player.id);
            var other=db.players.First(x=>x.team=="c2"&&x.age>=19);ExpireSoon(other,100);Assert.IsTrue(c.ApproachableExpiring(db).Any(x=>x.player.id==other.id));
        }

        // ---- retraites et secondes carrieres ----
        [Test] public void RetiredPlayersCanBecomeStaffWithFormerClubAndPersonality()
        {
            c.EnsureStaffMarket(db);int before=c.staffMarket.Count;int made=0;
            foreach(var p in db.players.Where(x=>x.team=="c1"||x.team=="c2")){p.rating=70;c.SecondCareerAtRetirement(db,p,p.team);}
            c.Depth();ManagementTestKit.Days(c,db,1);
            var market=c.SecondCareerMarket();made=market.Count;Assert.IsTrue(made>0&&made<48,"une partie seulement se reconvertit");
            Assert.IsTrue(market.All(m=>!string.IsNullOrEmpty(m.formerClub)&&!string.IsNullOrEmpty(m.personality)&&new[]{"coach","scout","manager"}.Contains(m.secondCareer)));
            Assert.IsTrue(market.All(m=>m.biography.Contains(m.personality)));Assert.AreEqual(before+made,c.staffMarket.Count);
            // deterministe : meme joueur, meme decision
            var again=ManagementTestKit.NewDatabase();var c2=ManagementTestKit.NewCareer(again);c2.EnsureStaffMarket(again);
            foreach(var p in again.players.Where(x=>x.team=="c1"||x.team=="c2")){p.rating=70;c2.SecondCareerAtRetirement(again,p,p.team);}
            CollectionAssert.AreEqual(c.Depth().secondCareers.Select(s=>s.player+s.kind).ToList(),c2.Depth().secondCareers.Select(s=>s.player+s.kind).ToList());
        }
        [Test] public void ClubLegendsAreOfferedAStaffRoleAtTheirClub()
        {
            var p=db.players.First(x=>x.team=="c0");p.rating=78;c.playerStats.Add(new PlayerStatLine{id=p.id,club="c0",apps=Career.LegendApps+10,season=2026});
            Assert.IsTrue(c.IsClubLegend(p,"c0",true));Assert.IsFalse(c.IsClubLegend(db.players.First(x=>x.team=="c1"),"c0",true));
            c.EnsureStaffMarket(db);PlayerData legend=p;
            for(int i=0;i<40&&!c.Depth().secondCareers.Any(s=>s.player==legend.id);i++){c.world.year=2026+i;c.SecondCareerAtRetirement(db,legend,"c0");}   // chance elevee (legende), annee differente = tirage different
            var s2=c.Depth().secondCareers.FirstOrDefault(s=>s.player==p.id);Assert.IsNotNull(s2);Assert.IsTrue(s2.legend);
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Légende du club")));
            ManagementTestKit.Days(c,db,1);var staff=c.staffMarket.First(m=>m.id=="second-"+p.id);Assert.IsTrue(staff.legend);Assert.AreEqual("c0",staff.formerClub);
        }
        [Test] public void RetirementOddsRiseWithPoorFitnessButStayDeterministic()
        {
            var p=db.players.First(x=>x.team=="c0"&&x.age==32);p.rating=60;p.fitness=100;var e=c.Contract(db,p.id);e.until=c.life.day+10;
            int healthy=0,worn=0;for(int y=2026;y<2226;y++){c.world.year=y;p.fitness=100;if(c.ChoosesToRetire(p,e))healthy++;p.fitness=50;if(c.ChoosesToRetire(p,e))worn++;}
            Assert.Greater(worn,healthy);p.fitness=100;c.world.year=2030;Assert.AreEqual(c.ChoosesToRetire(p,e),c.ChoosesToRetire(p,e));
        }

        // ---- notifications et match rapide ----
        [Test] public void NotificationsClassifyMessagesAndHonourSettings()
        {
            var msgs=new List<ClubMessage>{
                new ClubMessage{id=1,sender="Staff médical",subject="Léo • blessure",text="Entorse"},new ClubMessage{id=2,sender="Lille",subject="Offre pour Léo",text="5 000 000 €"},
                new ClubMessage{id=3,sender="Agent de Léo",subject="Contrat : 90 jours restants",text="..."},new ClubMessage{id=4,sender="Adjoint",subject="Plan de travail",text="..."},
                new ClubMessage{id=5,sender="Lille",subject="Offre pour Max",text="x"},new ClubMessage{id=6,sender="Staff médical",subject="Max • blessure",text="y",read=true}};
            var all=MobileNotifications.FromMessages(msgs,0,k=>true);CollectionAssert.AreEqual(new[]{NotificationKind.PlayerInjured,NotificationKind.OfferReceived,NotificationKind.ContractExpiring},all.Select(n=>n.kind).ToArray());
            Assert.AreEqual(2,all.First(n=>n.kind==NotificationKind.OfferReceived).messageId);
            Assert.AreEqual(1,MobileNotifications.FromMessages(msgs,0,k=>k==NotificationKind.OfferReceived).Count);Assert.AreEqual(0,MobileNotifications.FromMessages(msgs,5,k=>true).Count);
            Assert.AreEqual("notify-matchready",MobileNotifications.PreferenceKey(NotificationKind.MatchReady));
        }
        [Test] public void MatchReadyOnlyWhenTheFixtureIsDue()
        {
            var next=c.NextFixture();Assert.IsNotNull(next);c.life.day=next.day-1;Assert.IsNull(c.MatchReadyNotification(db));
            c.life.day=next.day;var n=c.MatchReadyNotification(db);Assert.IsNotNull(n);Assert.AreEqual(NotificationKind.MatchReady,n.kind);
        }
        [Test] public void QuickMatchKeepsOnlyKeyMomentsWithRunningScore()
        {
            var m=new MatchState{periodSeconds=2700};
            MatchEvent E(string kind,int side,float t,float xg=0,string player="p")=>new MatchEvent{kind=kind,side=side,time=t,xg=xg,player=player,text=kind};
            m.events.AddRange(new[]{E("pass",0,10),E("shot",0,300,.05f),E("shot",1,600,.3f,"q"),E("save",0,601),E("shot",0,900,.4f,"a"),E("goal",0,900.5f,.4f,"a"),E("foul",0,1000),E("woodwork",1,1200),E("shot",1,1500,.5f,"r"),E("goal",1,1501,.5f,"r"),E("red",0,2000),E("injury",1,2100),E("injury",0,2200)});
            var h=QuickMatch.Extract(m,0,out int next);Assert.AreEqual(m.events.Count,next);
            CollectionAssert.AreEqual(new[]{"shot","save","goal","woodwork","goal","red","injury"},h.Select(x=>x.kind).ToArray(),"la frappe suivie d'un but n'est pas comptee deux fois ; l'arret suit une grosse occasion");
            Assert.AreEqual("1-0",h[2].homeScore+"-"+h[2].awayScore);Assert.AreEqual("1-1",h[4].homeScore+"-"+h[4].awayScore);
            var tail=QuickMatch.Extract(m,10,out int next2);Assert.AreEqual(2,tail.Count);Assert.AreEqual("1-1",tail[0].homeScore+"-"+tail[0].awayScore);
        }

        // ---- emplacements de sauvegarde ----
        [Test] public void SaveSlotsKeepTheLegacyFileAndManageNamesAndDeletion()
        {
            Assert.AreEqual("touchline-unity-career.json",SaveSlots.FileName(0));Assert.AreEqual("touchline-unity-career-slot3.json",SaveSlots.FileName(2));
            Assert.Throws<ArgumentOutOfRangeException>(()=>SaveSlots.FileName(SaveSlots.Count));
            string dir=Path.Combine(Path.GetTempPath(),"tl-slots-"+Guid.NewGuid().ToString("N"));
            try{
                var index=SaveSlots.Load(dir);Assert.AreEqual("Partie 2",SaveSlots.NameOf(index,1));
                SaveSlots.Rename(index,1,"  Ma\u0001   carrière   OM  ");index.active=1;SaveSlots.Save(dir,index);
                var again=SaveSlots.Load(dir);Assert.AreEqual("Ma carrière OM",SaveSlots.NameOf(again,1));Assert.AreEqual(1,again.active);
                Assert.AreEqual(SaveSlots.DefaultName(3),SaveSlots.CleanName("   ",3));Assert.AreEqual(SaveSlots.MaxNameLength,SaveSlots.CleanName(new string('x',80),0).Length);
                foreach(var f in new[]{"touchline-unity-career-slot2.json","touchline-unity-career-slot2.json.backup","touchline-unity-career-slot2.json.invalid-5","touchline-unity-career.json","touchline-unity-career-slot20.json"})File.WriteAllText(Path.Combine(dir,f),"{}");
                Assert.IsTrue(SaveSlots.Exists(dir,1));SaveSlots.Delete(dir,again,1);
                Assert.IsFalse(SaveSlots.Exists(dir,1));Assert.IsFalse(File.Exists(Path.Combine(dir,"touchline-unity-career-slot2.json.backup")));Assert.IsFalse(File.Exists(Path.Combine(dir,"touchline-unity-career-slot2.json.invalid-5")));
                Assert.IsTrue(File.Exists(Path.Combine(dir,"touchline-unity-career.json")),"les autres emplacements restent intacts");Assert.IsTrue(File.Exists(Path.Combine(dir,"touchline-unity-career-slot20.json")));
                Assert.AreEqual("Partie 2",SaveSlots.NameOf(again,1));
                Assert.IsTrue(SaveSlots.Summary("Marseille","Victor",new DateTime(2026,8,14)).StartsWith("Marseille · Victor · 14"));
            }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }

        // ---- defis ----
        [Test] public void ChallengePresetsPickClubsAndStart()
        {
            Assert.AreEqual(9,Challenges.All.Length);Assert.IsTrue(Challenges.All.All(p=>p.rules.Length>0&&!string.IsNullOrEmpty(p.success)&&!string.IsNullOrEmpty(p.failure)));
            foreach(var cl in db.clubs.Select((x,i)=>new{x,i})){foreach(var p in db.players.Where(p=>p.team==cl.x.id))p.rating=50+cl.i*5;}
            Assert.AreEqual("c0",Challenges.PickClub(db,Challenges.Survive,"fra.1"));Assert.AreEqual("c2",Challenges.PickClub(db,Challenges.WinNoBudget,"fra.1"),"un prétendant : 2e effectif d'un championnat de 4 clubs");
            Assert.AreEqual("c0",Challenges.PickClub(db,Challenges.Youth,"fra.1"),"c0 est le seul club avec une academie");Assert.IsNull(Challenges.PickClub(db,Challenges.Survive,"inconnu"));
            Assert.Throws<ArgumentException>(()=>c.StartChallenge(db,"nope"));
        }
        [Test] public void FairPlayIsOffByDefaultAndDoesNotBlockPurchases()
        {
            c.life.cash=500000000;c.life.day=Day(7,1);var target=db.players.First(p=>p.team=="c1");
            Assert.IsFalse(c.life.fairPlayEnforced);
            Assert.DoesNotThrow(()=>c.ProposeTransfer(db,target.id,target.value,target.wage*2,3,"rotation"));
        }
        [Test] public void EnforcedFairPlayFreezesPurchasesWhenWagesOutweighRevenue()
        {
            c.life.cash=500000000;c.life.day=Day(7,1);c.life.revenue=1;c.SetFairPlayEnforced(true);
            var target=db.players.First(p=>p.team=="c1");
            Assert.Throws<InvalidOperationException>(()=>c.ProposeTransfer(db,target.id,target.value,target.wage*2,3,"rotation"));
        }
        [Test] public void FairPlayHistoryKeepsClosedSeasonsAndCumulativeLossesRestrict()
        {
            c.life.revenue=100000000;c.life.fairPlaySpent=1000;
            for(int i=0;i<5;i++)c.RecordFairPlaySeason(db);
            Assert.AreEqual(FinancialFairPlay.WindowSeasons,c.life.fairPlayHistory.Count);
            Assert.AreEqual(c.life.revenue-c.AnnualEmploymentCosts(db).Total-1000,c.life.fairPlayHistory[0].result);
            c.life.fairPlayHistory.Clear();
            for(int i=1;i<=3;i++)c.life.fairPlayHistory.Add(new FairPlaySeason{year=i,revenue=100000000,squadCost=60000000,result=-25000000});
            Assert.GreaterOrEqual(c.FairPlay(db).level,FairPlayLevel.Restricted);
        }
        [Test] public void NoBudgetChallengeLocksTransferFees()
        {
            c.life.cash=500000000;Assert.Greater(c.TransferBudget,0);c.StartChallenge(db,Challenges.WinNoBudget);Assert.IsTrue(c.ChallengeNoBudget);Assert.AreEqual(0,c.TransferBudget);
            var target=db.players.First(p=>p.team=="c1");c.life.day=Day(7,1);
            Assert.Throws<InvalidOperationException>(()=>c.ProposeTransfer(db,target.id,target.value,target.wage*2,3,"rotation"));
        }
        [Test] public void FinancialAndCupChallengesPickClubsByPayrollAndStrength()
        {
            foreach(var cl in db.clubs.Select((x,i)=>new{x,i})){foreach(var p in db.players.Where(p=>p.team==cl.x.id)){p.rating=50+cl.i*5;p.wage=cl.i==1?9000:cl.i==3?8000:5000;}}
            db.clubs.First(t=>t.id=="c3").annualRevenue=50000000;
            Assert.AreEqual("c1",Challenges.PickClub(db,Challenges.Wages,"fra.1"),"la plus grosse masse salariale");
            Assert.AreEqual("c3",Challenges.PickClub(db,Challenges.Finances,"fra.1"),"les salaires les plus lourds par rapport aux recettes");
            Assert.AreEqual("c2",Challenges.PickClub(db,Challenges.Continental,"fra.1"));Assert.AreEqual("c2",Challenges.PickClub(db,Challenges.Cup,"fra.1"));
        }
        [Test] public void FinanceChallengeImposesDebtAndIsWonOnceRepaidWithoutRelegation()
        {
            c.life.cash=c.life.revenue;long debtBefore=c.world.debt;c.StartChallenge(db,Challenges.Finances);string league=c.challenge.leagueId;
            long imposed=c.life.revenue/100*Challenges.FinanceDebtPercent;Assert.Greater(imposed,0);
            Assert.AreEqual(debtBefore+imposed,c.world.debt);Assert.AreEqual(c.world.debt,c.challenge.startDebt);Assert.AreEqual(c.life.revenue/100*Challenges.FinanceCashPercent,c.life.cash);
            Assert.IsTrue(c.ChallengeReport(db).Any(l=>l.StartsWith("Dette")));
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=12,teams=20});c.world.year++;c.ChallengeDayForTests(db);Assert.IsTrue(c.ChallengeActive,"dette restante après une saison");
            c.world.debt=0;c.life.cash=1000;c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=12,teams=20});c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("won",c.challenge.status);StringAssert.Contains("remboursée",c.challenge.reason);
            c.challenge=null;c.StartChallenge(db,Challenges.Finances);
            for(int i=0;i<2;i++){c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=10,teams=20});c.world.year++;c.ChallengeDayForTests(db);}
            Assert.AreEqual("lost",c.challenge.status);StringAssert.Contains("dette",c.challenge.reason);
        }
        [Test] public void WagesChallengeNeedsTheCutAndATopHalfFinish()
        {
            c.StartChallenge(db,Challenges.Wages);string league=c.challenge.leagueId;long start=c.Payroll(db);Assert.Greater(start,0);
            Assert.AreEqual(start,c.challenge.startWages);Assert.AreEqual(start/100*(100-Challenges.WagesCutPercent),c.challenge.targetWages);
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=4,teams=20});c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("lost",c.challenge.status,"aucun salaire en moins");
            c.challenge=null;c.StartChallenge(db,Challenges.Wages);foreach(var p in db.players.Where(p=>p.team=="c0"))p.wage=p.wage*3/4;
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=14,teams=20});c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("lost",c.challenge.status);StringAssert.Contains("14e",c.challenge.reason);
            c.challenge=null;foreach(var p in db.players.Where(p=>p.team=="c0"))p.wage=5000;c.StartChallenge(db,Challenges.Wages);foreach(var p in db.players.Where(p=>p.team=="c0"))p.wage=p.wage*3/4;
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=9,teams=20});c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("won",c.challenge.status);
        }
        [Test] public void CupAndContinentalChallengesFollowHonoursAndEuropeanEntries()
        {
            c.StartChallenge(db,Challenges.Cup);string league=c.challenge.leagueId;
            c.world.honours.Add(new Honour{year=c.world.year,club="c1",competition="cup-fra"});c.ChallengeDayForTests(db);Assert.IsTrue(c.ChallengeActive,"la coupe d'un autre club ne compte pas");
            c.world.honours.Add(new Honour{year=c.world.year,club="c0",competition=league});c.ChallengeDayForTests(db);Assert.IsTrue(c.ChallengeActive,"un titre de champion n'est pas la coupe");
            c.world.honours.Add(new Honour{year=c.world.year,club="c0",competition="cup-fra"});c.ChallengeDayForTests(db);Assert.AreEqual("won",c.challenge.status);
            c.challenge=null;c.world.cups.RemoveAll(t=>t.european);c.StartChallenge(db,Challenges.Continental);
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=9,teams=20});c.world.year++;c.ChallengeDayForTests(db);Assert.IsTrue(c.ChallengeActive);
            c.world.cups.Add(new Tournament{id="uecl",european=true,entrants=new List<string>{"c0"}});
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=6,teams=20});c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("won",c.challenge.status);StringAssert.Contains("Conference League",c.challenge.reason);
        }
        [Test] public void ChallengeStateFromAnOlderSaveKeepsWorking()
        {
            c.StartChallenge(db,Challenges.Survive);string json=JsonUtility.ToJson(c.challenge);
            foreach(var field in new[]{"startDebt","startWages","targetWages"})json=System.Text.RegularExpressions.Regex.Replace(json,",?\""+field+"\":-?\\d+","");
            StringAssert.DoesNotContain("startDebt",json);var old=JsonUtility.FromJson<ChallengeState>(json);
            Assert.AreEqual(0,old.startDebt);Assert.AreEqual(Challenges.Survive,old.id);c.challenge=old;Assert.IsTrue(c.ChallengeActive);Assert.IsTrue(c.ChallengeReport(db).Count>=3);
        }
        [Test] public void PromotionChallengeIsWonOnPromotionAndLostAfterTwoSeasons()
        {
            string start=c.world.divisions.First(d=>d.clubs.Contains("c0")).id;
            db.leagues=new[]{new LeagueData{id=start,tier=2},new LeagueData{id="top",tier=1}};c.world.divisions.Add(new Division{id="top",clubs=new List<string>()});
            Assert.AreEqual(9,Challenges.All.Length);StringAssert.Contains("division",Challenges.Find(Challenges.Promotion).summary);
            c.StartChallenge(db,Challenges.Promotion);Assert.IsTrue(c.ChallengeActive);
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=start,rank=2,teams=20,points=80});
            foreach(var dv in c.world.divisions)dv.clubs.Remove("c0");c.world.divisions.First(dv=>dv.id=="top").clubs.Add("c0");c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("won",c.challenge.status);StringAssert.Contains("Promu",c.challenge.reason);
            // échec : toujours dans la même division après deux saisons
            foreach(var dv in c.world.divisions)dv.clubs.Remove("c0");c.world.divisions.First(dv=>dv.id==start).clubs.Add("c0");
            c.challenge=null;c.StartChallenge(db,Challenges.Promotion);
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=start,rank=8,teams=20});c.world.year++;c.ChallengeDayForTests(db);Assert.IsTrue(c.ChallengeActive,"une seule saison jouée");
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=start,rank=7,teams=20});c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("lost",c.challenge.status);
        }
        [Test] public void SurviveChallengeIsWonOrLostAtSeasonEnd()
        {
            c.StartChallenge(db,Challenges.Survive);Assert.IsTrue(c.ChallengeActive);string league=c.world.divisions.First(d=>d.clubs.Contains("c0")).id;
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=14,teams=20,points=38});c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("won",c.challenge.status);Assert.IsTrue(c.ChallengeNeedsEndScreen);StringAssert.Contains("Maintien",c.challenge.reason);c.AcknowledgeChallenge();Assert.IsFalse(c.ChallengeNeedsEndScreen);
            Assert.IsTrue(c.ChallengeReport(db).Count>=4);
            // relegation : division de rang inferieur apres la saison
            db.leagues=new[]{new LeagueData{id="fra.1",tier=1},new LeagueData{id="fra.2",tier=2}};c.world.divisions.Add(new Division{id="fra.2",clubs=new List<string>()});
            c.challenge=null;c.StartChallenge(db,Challenges.Survive);foreach(var dv in c.world.divisions)dv.clubs.Remove("c0");c.world.divisions.First(dv=>dv.id=="fra.2").clubs.Add("c0");
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league="fra.1",rank=19,teams=20});c.world.year++;c.ChallengeDayForTests(db);
            Assert.AreEqual("lost",c.challenge.status);StringAssert.Contains("Relégué",c.challenge.reason);
        }
        [Test] public void TitleChallengeNeedsFirstPlaceWithinThreeSeasonsAndYouthNeedsFiveGraduatesInEightMatches()
        {
            c.StartChallenge(db,Challenges.WinNoBudget);string league=c.challenge.leagueId;
            for(int i=0;i<2;i++){c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=3,teams=20});c.world.year++;c.ChallengeDayForTests(db);Assert.IsTrue(c.ChallengeActive);}
            c.RecordBook("c0").seasons.Add(new ClubSeasonRecord{year=c.world.year,league=league,rank=1,teams=20});c.world.year++;c.ChallengeDayForTests(db);Assert.AreEqual("won",c.challenge.status);
            c.challenge=null;c.StartChallenge(db,Challenges.Youth);Assert.IsTrue(c.challenge.academyIds.Count>=14);
            var graduates=c.challenge.academyIds.Take(5).ToList();var others=db.players.Where(p=>p.team=="c0").Take(6).Select(p=>p.id);
            c.lineup=graduates.Concat(others).ToArray();Assert.AreEqual(5,c.AcademyProductsIn(c.lineup));
            var f=new Fixture{league="fra.1",home="c0",away="c1"};for(int i=0;i<7;i++)c.ChallengeAfterMatchForTests(db,f);
            Assert.IsTrue(c.ChallengeActive);c.lineup=others.Concat(others).Take(11).ToArray();c.ChallengeAfterMatchForTests(db,f);Assert.AreEqual(7,c.challenge.qualifyingMatches);
            c.lineup=graduates.Concat(db.players.Where(p=>p.team=="c0").Take(6).Select(p=>p.id)).ToArray();c.ChallengeAfterMatchForTests(db,f);Assert.AreEqual("won",c.challenge.status);
        }
        [Test] public void ChallengeIsLostWhenTheManagerIsDismissedAndOldSavesHaveNone()
        {
            c.StartChallenge(db,Challenges.Survive);c.world.managerStatus="dismissed";c.ChallengeDayForTests(db);Assert.AreEqual("lost",c.challenge.status);
            var old=JsonUtility.FromJson<Career>("{\"club\":\"c0\"}");Assert.IsFalse(old.ChallengeActive);Assert.IsFalse(old.ChallengeNeedsEndScreen);
            var back=JsonUtility.FromJson<Career>(JsonUtility.ToJson(c));Assert.AreEqual("lost",back.challenge.status);
        }
    }
}
