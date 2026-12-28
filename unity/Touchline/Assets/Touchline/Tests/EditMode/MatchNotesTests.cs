using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Notes de match par joueur : calcul par poste, journal du club géré, agrégats par compétition, archive et sauvegarde.
    public class MatchNotesTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);}
        static uint Hash(string k){uint h=2166136261;foreach(char ch in k)h=unchecked((h^ch)*16777619);h^=h>>16;h=unchecked(h*0x7feb352d);h^=h>>15;return h;}
        static List<string> Used()=>Enumerable.Range(0,22).Select(i=>(i<11?"h":"a")+i).ToList();
        static string GroupOf(string id)=>id=="h0"?"GK":id=="h1"||id=="h2"?"DF":id=="h9"?"FW":"MF";
        static MatchEvent Ev(string kind,int side,string player,float time,string text=null)=>new MatchEvent{kind=kind,side=side,player=player,time=time,text=text};
        static MethodInfoBox Private(string name)=>new MethodInfoBox(typeof(Career).GetMethod(name,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance));
        sealed class MethodInfoBox{readonly System.Reflection.MethodInfo m;public MethodInfoBox(System.Reflection.MethodInfo m){this.m=m;}public void Call(Career c,params object[] a)=>m.Invoke(c,a);}
        Fixture Fx(string id,string league,string home,string away,int hg,int ag,int day=1)=>new Fixture{id=id,league=league,home=home,away=away,hg=hg,ag=ag,played=true,day=day};
        static PlayerMatchLine Line(string id,float rating,int goals=0,int assists=0,int minutes=90)=>new PlayerMatchLine{id=id,minutes=minutes,goals=goals,assists=assists,rating=rating};

        [Test] public void DefensiveWorkIsWeightedByPositionAndMistakesCost()
        {
            var work=new PlayerMatchLine{minutes=90,tackles=3,clearances=4};var none=new PlayerMatchLine{minutes=90};
            Assert.Greater(PlayerStats.Rating(work,"DF"),PlayerStats.Rating(none,"DF")+.5f);
            Assert.AreEqual(PlayerStats.Rating(none,"FW")+Mathf.Min(PlayerStats.TackleCap,.3f),PlayerStats.Rating(work,"FW"),.001f);   // les dégagements ne comptent que pour les défenseurs
            var sloppy=new PlayerMatchLine{minutes=90,fouls=3,miscontrols=4,errors=1};
            Assert.Less(PlayerStats.Rating(sloppy,"MF"),PlayerStats.Rating(none,"MF")-PlayerStats.ErrorMalus);
            var keeper=new PlayerMatchLine{minutes=90,saves=5,claims=3,conceded=1,result=1};Assert.Greater(PlayerStats.Rating(keeper,"GK"),7.5f);
            Assert.AreEqual(PlayerStats.MinRating,PlayerStats.Rating(new PlayerMatchLine{minutes=90,reds=1,errors=3,ownGoals=2,result=-1},"DF"));
        }
        [Test] public void AMiscontrolBeforeAConcededGoalIsAnErrorButNotALongBeforeOne()
        {
            var events=new List<MatchEvent>{Ev("miscontrol",0,"h5",100),Ev("goal",1,"a9",105),Ev("miscontrol",0,"h6",900),Ev("goal",1,"a9",1000),Ev("foul",0,"h3",50),Ev("clearance",0,"h1",60),Ev("claim",0,"h0",70)};
            var lines=PlayerStats.FromMatch(Used(),events,0,5400f,0,2,GroupOf).ToDictionary(l=>l.id);
            Assert.AreEqual(1,lines["h5"].errors);Assert.AreEqual(0,lines["h6"].errors);Assert.AreEqual(1,lines["h6"].miscontrols);Assert.AreEqual(1,lines["h3"].fouls);Assert.AreEqual(1,lines["h1"].clearances);Assert.AreEqual(1,lines["h0"].claims);
            Assert.Less(lines["h5"].rating,lines["h6"].rating);
        }
        [Test] public void EstimatedRatingsAreCalibratedLikeFootballManager()
        {
            var ratings=new List<float>();var best=new List<float>();
            foreach(var club in new[]{"c0","c1","c2","c3"})for(int m=0;m<60;m++){
                var squad=db.players.Where(p=>p.team==club).ToList();int gf=(int)(Hash("g"+club+m)%4),ga=(int)(Hash("a"+club+m)%3);
                var lines=AiMatchStats.Estimate(squad,gf,ga,0,club+"/"+m,Hash);ratings.AddRange(lines.Select(l=>l.rating));best.Add(lines.Max(l=>l.rating));
            }
            float mean=ratings.Average();Assert.That(mean,Is.InRange(6.4f,7.0f));
            Assert.Less(ratings.Count(r=>r<5)/(float)ratings.Count,.03f);Assert.Greater(ratings.Count(r=>r>=8)/(float)ratings.Count,.03f);
            Assert.Greater(best.Count(r=>r>=8)/(float)best.Count,.35f);   // l'homme du match atteint souvent 8
        }
        [Test, Category("Slow"), Timeout(900000)] /* 12 matchs : depasse les 180 s par defaut d'Unity sur un runner CI */ public void EngineRatingsAreCalibratedLikeFootballManager()
        {
            var ratings=new List<float>();var best=new List<float>();
            // 12 matchs : sur 4, la moyenne varie de 6,84 a 7,34 pour un meme moteur selon les graines (7,02 et 7,12 sur 24), la mesure ne departageait rien.
            for(uint seed=21;seed<33;seed++){
                var career=new Career{club="c0"};career.lineup=Career.Select(db,"c0",career.tactic);var sim=MatchSimulation.Create(db,career,"c1",seed,2700);sim.State.professionalRules=true;sim.PlayToEnd();
                var lines=PlayerStats.FromMatch(sim.State.used,sim.State.events,0,sim.State.HalfDuration*2f,sim.State.score[0],sim.State.score[1],id=>PlayerStats.Group(db.Find(id)?.position));
                ratings.AddRange(lines.Select(l=>l.rating));best.Add(lines.Max(l=>l.rating));
            }
            Assert.That(ratings.Average(),Is.InRange(6.3f,7.3f));Assert.Less(ratings.Count(r=>r<5)/(float)ratings.Count,.06f);
        }

        [Test] public void CupMatchesAreAggregatedByCompetitionAndTheLeagueIsDerivedFromTheSeasonTotal()
        {
            c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1","c2","c3"}});
            var a=Fx("f1","fra.1","c1","c2",1,0);var cup=Fx("f2","cup-fra","c1","c3",2,0);var europe=Fx("f3","ucl","c1","c2",0,0);var friendly=Fx("f4","friendly","c1","c2",0,0);
            foreach(var f in new[]{a,cup,europe,friendly}){f.played=false;c.world.fixtures.Add(f);c.SimulateFixture(db,f);}
            var player=db.players.First(p=>p.team=="c1"&&c.SeasonStatLines(db).Any(l=>l.id==p.id&&l.apps>=3));
            var table=c.PlayerCompetitionTable(player.id);
            var league=table.Single(r=>r.comp==Career.LeagueComp);var cupRow=table.Single(r=>r.comp=="cup-fra");var ucl=table.Single(r=>r.comp=="ucl");
            Assert.AreEqual(3,league.apps+cupRow.apps+ucl.apps);Assert.AreEqual(1,cupRow.apps);Assert.AreEqual(1,ucl.apps);Assert.AreEqual(1,league.apps);   // l'amical n'est compté nulle part
            Assert.That(cupRow.Rating,Is.InRange(PlayerStats.MinRating,PlayerStats.MaxRating));
            Assert.IsFalse(c.world.aiDepth.noteRows.Any(r=>r.Contains("|"+Career.LeagueComp+"|")));   // le championnat n'est pas stocké en double
        }
        [Test] public void ManagedClubMatchesAreLoggedWithOpponentCompetitionAndAveragesPerCompetition()
        {
            var log=Private("NoteManagedMatch");c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1"}});
            log.Call(c,Fx("l1","fra.1","c0","c1",2,0,10),"c1",new[]{Line("p5",7.5f,1),Line("p6",6f)});
            log.Call(c,Fx("l2","fra.1","c1","c0",1,1,17),"c1",new[]{Line("p5",6.5f,0,1)});
            log.Call(c,Fx("l3","cup-fra","c0","c1",3,0,24),"c1",new[]{Line("p5",8.5f,2)});
            var notes=c.PlayerMatchNotes("p5");Assert.AreEqual(3,notes.Count);Assert.AreEqual(24,notes[0].day);Assert.AreEqual("cup-fra",notes[0].comp);Assert.AreEqual("c1",notes[0].opponent);Assert.AreEqual(8.5f,c.LastNote("p5").rating,.001f);
            var league=Career.NoteAverage(notes,"fra.1");Assert.AreEqual(2,league.apps);Assert.AreEqual(7f,league.average,.001f);Assert.AreEqual(7.5f,Career.NoteAverage(notes).average,.001f);
            Assert.AreEqual(1,c.PlayerMatchNotes("p6").Count);Assert.AreEqual(0,c.PlayerMatchNotes("p77").Count);
            Assert.AreEqual(1,c.world.aiDepth.noteRows.Count(r=>r.StartsWith("p5|cup-fra|")));
        }
        [Test] public void NationalMatchesStayOutsideTheClubSeason()
        {
            var nat=Private("NoteNationalMatch");c.playerStats.Add(new PlayerStatLine{id="p5",name="P5",club="c0",group="MF",season=c.world.year,apps=10,ratingSum=70,goals=2});
            nat.Call(c,db,new NationalFixture{id="n1",comp="FR",home="FRA",away="ESP",day=30},new[]{Line("p5",7.2f,1)});c.world.national.managed="FRA";
            var table=c.PlayerCompetitionTable("p5");Assert.AreEqual(10,table.Single(r=>r.comp==Career.LeagueComp).apps);Assert.AreEqual(1,table.Single(r=>r.comp==Career.NationalComp).apps);
            Assert.AreEqual(Career.NationalComp,c.LastNote("p5").comp);
        }
        [Test] public void SeasonEndArchivesAggregatesKeepsTheLastLogAndDropsTheOldOne()
        {
            var log=Private("NoteManagedMatch");c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1"}});
            int year=c.world.year;c.playerStats.Add(new PlayerStatLine{id="p5",name="P5",club="c0",group="MF",season=year,apps=3,ratingSum=21});
            log.Call(c,Fx("a1","cup-fra","c0","c1",1,0,5),"c1",new[]{Line("p5",7f,1)});
            c.AiSeasonEndForTests(db);
            Assert.AreEqual(0,c.world.aiDepth.noteRows.Count);Assert.AreEqual(1,c.world.aiDepth.noteArchive.Count);Assert.AreEqual(1,c.PlayerMatchNotes("p5").Count);   // journal conservé une saison de plus
            var row=c.PlayerCompetitionTable("p5").Single(r=>r.comp=="cup-fra");Assert.AreEqual(year,row.season);Assert.AreEqual(1,row.goals);Assert.AreEqual(7f,row.Rating,.1f);
            c.world.year++;c.AiSeasonEndForTests(db);c.world.year++;c.AiSeasonEndForTests(db);
            Assert.AreEqual(0,c.PlayerMatchNotes("p5").Count);Assert.AreEqual(1,c.PlayerCompetitionTable("p5").Count(r=>r.comp=="cup-fra"));   // l'agrégat reste (huit saisons)
        }
        [Test] public void NotesSurviveSaveAndReloadAndOldSavesLoadEmpty()
        {
            var log=Private("NoteManagedMatch");log.Call(c,Fx("s1","cup-fra","c0","c1",1,0,5),"c1",new[]{Line("p5",7f,1)});
            c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1"}});
            var json=JsonUtility.ToJson(c);var back=JsonUtility.FromJson<Career>(json);
            Assert.AreEqual(c.world.aiDepth.matchNotes,back.world.aiDepth.matchNotes);Assert.AreEqual(c.world.aiDepth.noteRows,back.world.aiDepth.noteRows);Assert.AreEqual(7f,back.LastNote("p5").rating,.001f);
            var file=new MemoryStream();SaveFile.Write(file,"{}",c.CaptureSaveSnapshot());var binary=SaveFile.Read(new MemoryStream(file.ToArray()),out _);
            CollectionAssert.AreEqual(c.world.aiDepth.matchNotes,binary.world.aiDepth.matchNotes);CollectionAssert.AreEqual(c.world.aiDepth.noteRows,binary.world.aiDepth.noteRows);
            var old=JsonUtility.FromJson<AiDepthState>("{\"statSeason\":2026}");Assert.IsNotNull(old.noteRows);Assert.IsNotNull(old.noteArchive);Assert.IsNotNull(old.matchNotes);Assert.AreEqual(0,old.matchNotes.Count);
        }
        [Test] public void NoteCodecRoundTripsAndRowsStayCompact()
        {
            var n=new MatchNote{id="p12345",season=2027,day=812,comp="cup-fra",opponent="c17",minutes=88,rating=7.46f,goals=1,assists=2};
            var back=MatchNoteCodec.ReadLog(MatchNoteCodec.WriteLog(n));Assert.AreEqual(7.5f,back.rating,.001f);Assert.AreEqual("cup-fra",back.comp);Assert.AreEqual(2,back.assists);Assert.Less(MatchNoteCodec.WriteLog(n).Length,45);
            var agg=new CompRow{comp="ucl",apps=4,minutes=330,goals=2,assists=1,ratingSum=28.3f};var read=MatchNoteCodec.Read(MatchNoteCodec.Write("p9","ucl",agg),2026,out var id);Assert.AreEqual("p9",id);Assert.AreEqual(28.3f,read.ratingSum,.01f);
            Assert.AreEqual(7.1f,MatchNoteCodec.ReadArchive(MatchNoteCodec.WriteArchive(2026,"p9",agg),out _).Rating,.1f);
        }
    }
}
