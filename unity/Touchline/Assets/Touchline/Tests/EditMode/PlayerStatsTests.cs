using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class PlayerStatsTests
    {
        [Test] public void OwnGoalIsNotCreditedAsAGoalToTheCulprit()
        {
            // Contre son camp : le fautif (h1) est dans le camp 0, mais le but est marqué par le camp 1 (e.side).
            var events=new List<MatchEvent>{
                new MatchEvent{kind="goal",side=1,player="h1",text="BUT ! Le ballon est dévié dans son propre but."},
                new MatchEvent{kind="goal",side=1,player="a9",assist=null,text="BUT ! Le ballon a entièrement franchi la ligne."}};
            var lines=MatchContributions.Count(events);
            Assert.IsFalse(lines.ContainsKey("h1"),"le fautif n'est pas crédité d'un but");
            Assert.AreEqual(1,lines["a9"].goals);
        }
        static List<string> Used()=>Enumerable.Range(0,22).Select(i=>(i<11?"h":"a")+i).Concat(new[]{"hsub"}).ToList();
        static string GroupOf(string id)=>id=="h0"?"GK":id=="h1"||id=="h2"?"DF":id=="h9"||id=="hsub"?"FW":"MF";
        static MatchEvent Ev(string kind,int side,string player,float time,string receiver=null,string text=null,string assist=null)=>new MatchEvent{kind=kind,side=side,player=player,receiver=receiver,time=time,text=text,assist=assist};

        [Test] public void RatingRewardsGoalsAssistsAndPenalisesCardsAndGoalsConceded()
        {
            float neutral=PlayerStats.Rating(new PlayerMatchLine{minutes=90},"MF");
            Assert.AreEqual(PlayerStats.BaseRating+PlayerStats.PresenceBonus,neutral,.001f);   // base 6 + présence d'un match complet
            Assert.Greater(PlayerStats.Rating(new PlayerMatchLine{minutes=90,goals=1,result=1},"FW"),neutral+1f);
            Assert.Greater(PlayerStats.Rating(new PlayerMatchLine{minutes=90,assists=1},"MF"),neutral);
            Assert.Less(PlayerStats.Rating(new PlayerMatchLine{minutes=90,reds=1,result=-1},"MF"),neutral-1.5f);
            var keeper=new PlayerMatchLine{minutes=90,saves=6,cleanSheet=true};var leaky=new PlayerMatchLine{minutes=90,saves=1,conceded=4,result=-1};
            Assert.Greater(PlayerStats.Rating(keeper,"GK"),7.5f);Assert.Less(PlayerStats.Rating(leaky,"GK"),neutral);
            Assert.AreEqual(PlayerStats.MaxRating,PlayerStats.Rating(new PlayerMatchLine{minutes=90,goals=9,assists=9},"FW"));
            Assert.Greater(PlayerStats.Rating(new PlayerMatchLine{minutes=15,goals=1},"FW"),neutral);                       // court temps de jeu : bonus réduit, pas nul
            Assert.Less(PlayerStats.Rating(new PlayerMatchLine{minutes=15,goals=1},"FW"),PlayerStats.Rating(new PlayerMatchLine{minutes=90,goals=1},"FW"));
        }
        [Test] public void MatchLinesCountMinutesGoalsAssistsCardsAndCleanSheets()
        {
            var events=new List<MatchEvent>{
                Ev("goal",0,"h9",600,assist:"h5"),Ev("yellow",0,"h3",1000),Ev("save",0,"h0",1200),Ev("red",0,"h4",2000),
                Ev("substitution",0,"hsub",2700,"h9"),Ev("goal",0,"hsub",3000,assist:"h5"),
                Ev("goal",1,"a3",500,text:"BUT ! Le ballon est dévié dans son propre but."),Ev("goal",1,"h2",3200,text:"propre but"),
                Ev("goal",0,"a2",3300,text:"propre but")};
            // h2 marque contre son camp (e.side=1 = camp qui marque) ; a2 (côté 1) marque contre son camp au bénéfice du côté 0.
            var lines=PlayerStats.FromMatch(Used(),events,0,5400f,3,0,GroupOf).ToDictionary(l=>l.id);
            Assert.AreEqual(90,lines["h0"].minutes);Assert.AreEqual(1,lines["h0"].saves);Assert.IsTrue(lines["h0"].cleanSheet);
            Assert.AreEqual(1,lines["h9"].goals);Assert.AreEqual(45,lines["h9"].minutes);Assert.AreEqual(1,lines["hsub"].goals);Assert.AreEqual(45,lines["hsub"].minutes);
            Assert.AreEqual(2,lines["h5"].assists);Assert.AreEqual(1,lines["h3"].yellows);
            Assert.AreEqual(1,lines["h4"].reds);Assert.AreEqual(33,lines["h4"].minutes);Assert.AreEqual(1,lines["h2"].ownGoals);
            Assert.IsFalse(lines.ContainsKey("a2"));Assert.IsFalse(lines["h4"].cleanSheet);
        }
        [Test] public void StatsAccumulatePerSeasonAndFormACareerHistory()
        {
            var all=new List<PlayerStatLine>();
            foreach(int season in new[]{2026,2027})for(int m=0;m<4;m++)PlayerStats.Add(all,new PlayerMatchLine{id="x",minutes=90,goals=m%2,assists=1,rating=7f+season-2026,cleanSheet=true},"X","c0","DF",season);
            Assert.AreEqual(2,all.Count);var history=PlayerStats.History(all,"x");Assert.AreEqual(2026,history[0].season);Assert.AreEqual(4,history[0].apps);Assert.AreEqual(7f,history[0].Rating,.001f);Assert.AreEqual(8f,history[1].Rating,.001f);
            var total=PlayerStats.Total(history);Assert.AreEqual(8,total.apps);Assert.AreEqual(720,total.minutes);Assert.AreEqual(4,total.goals);Assert.AreEqual(8,total.assists);Assert.AreEqual(8,total.cleanSheets);Assert.AreEqual(7.5f,total.Rating,.001f);
        }
        [Test] public void CleanSheetsCountOnlyForKeepersAndDefenders()
        {
            var all=new List<PlayerStatLine>();var m=new PlayerMatchLine{id="a",minutes=90,cleanSheet=true,rating=6};
            PlayerStats.Add(all,m,"A","c0","MF",2026);PlayerStats.Add(all,m,"A","c0","GK",2027);Assert.AreEqual(0,all[0].cleanSheets);Assert.AreEqual(1,all[1].cleanSheets);
        }
        [Test] public void LeaderboardsRankByGoalsAssistsAndRatingWithAMinimumOfMatches()
        {
            var all=new List<PlayerStatLine>();
            void Seed(string id,int apps,int goals,int assists,float rating,string club="c0",int season=2026){for(int i=0;i<apps;i++)PlayerStats.Add(all,new PlayerMatchLine{id=id,minutes=90,goals=i<goals?1:0,assists=i<assists?1:0,rating=rating},id,club,"FW",season);}
            Seed("a",10,5,1,6.5f);Seed("b",8,5,4,7.2f);Seed("c",2,2,0,9.5f);Seed("d",10,0,6,7.0f);Seed("e",10,9,9,8f,"c1");Seed("f",10,9,9,8f,"c0",2025);
            Assert.AreEqual(new[]{"b","a","c"},PlayerStats.TopScorers(all,"c0",2026,5).Select(l=>l.id).ToArray());   // 5 buts chacun : moins de matchs d'abord
            Assert.AreEqual("d",PlayerStats.TopAssisters(all,"c0",2026,1)[0].id);
            Assert.AreEqual(new[]{"b","d","a"},PlayerStats.BestRatings(all,"c0",2026,5).Select(l=>l.id).ToArray());   // "c" n'a que 2 matchs
        }
        [Test] public void LegendsUseAssistsAndRating()
        {
            var all=new List<LegendRecord>();
            for(int i=0;i<30;i++){FrontOfficeLegends.Appearance(all,"plain","Plain","MF",2026,0,0,false);FrontOfficeLegends.Appearance(all,"star","Star","MF",2026,0,1,false,8f);}
            var plain=all.First(r=>r.id=="plain");var star=all.First(r=>r.id=="star");
            Assert.AreEqual(0,FrontOfficeLegends.RatingBonus(plain));Assert.AreEqual(60,FrontOfficeLegends.RatingBonus(star));   // (8-6) x 30
            Assert.AreEqual(30*FrontOfficeLegends.AssistValue+60,FrontOfficeLegends.Score(star)-FrontOfficeLegends.Score(plain));
            Assert.AreEqual("star",FrontOfficeLegends.AllTimeXI(all).First(r=>r.group=="MF").id);
        }
        static MatchEvent Shot(int side,string player,string keyPass,float xg=.1f)=>new MatchEvent{kind="shot",side=side,player=player,keyPass=keyPass,xg=xg};
        [Test] public void KeyPassesAreCountedForThePasserOfEachShotAndPaidModestlyInTheRating()
        {
            var events=new List<MatchEvent>{Shot(0,"h9","h5"),Shot(0,"h9","h5"),Shot(0,"h8","h5"),Shot(0,"h9",null),Shot(1,"a9","h4"),
                Ev("goal",0,"h9",900,assist:"h5")};
            var lines=PlayerStats.FromMatch(Used(),events,0,5400f,1,0,GroupOf).ToDictionary(l=>l.id);
            Assert.AreEqual(3,lines["h5"].keyPasses);Assert.AreEqual(1,lines["h5"].assists);Assert.AreEqual(0,lines["h9"].keyPasses);Assert.AreEqual(0,lines["h4"].keyPasses);   // le tir adverse n'est pas compté
            var plain=new PlayerMatchLine{minutes=90,assists=1};var creator=new PlayerMatchLine{minutes=90,assists=1,keyPasses=3};
            Assert.AreEqual(PlayerStats.KeyPassBonus*2,PlayerStats.Rating(creator,"MF")-PlayerStats.Rating(plain,"MF"),.001f);          // la passe décisive ne compte pas deux fois
            Assert.AreEqual(PlayerStats.Rating(plain,"MF"),PlayerStats.Rating(new PlayerMatchLine{minutes=90,assists=1,keyPasses=1},"MF"),.001f);
            Assert.LessOrEqual(PlayerStats.Rating(new PlayerMatchLine{minutes=90,keyPasses=50},"MF")-PlayerStats.BaseRating-PlayerStats.PresenceBonus,PlayerStats.KeyPassCap+.001f);
            var all=new List<PlayerStatLine>();PlayerStats.Add(all,lines["h5"],"H5","c0","MF",2026);PlayerStats.Add(all,lines["h5"],"H5","c0","MF",2027);
            Assert.AreEqual(3,all[0].keyPasses);Assert.AreEqual(6,PlayerStats.Total(all).keyPasses);
        }
        [Test] public void OldSavesWithoutKeyPassesLoadWithZero()
        {
            var line=JsonUtility.FromJson<PlayerStatLine>("{\"id\":\"a\",\"apps\":4,\"goals\":2,\"assists\":1}");Assert.AreEqual(0,line.keyPasses);Assert.AreEqual(1,line.assists);
            var e=JsonUtility.FromJson<MatchEvent>("{\"kind\":\"shot\",\"player\":\"h9\"}");Assert.IsTrue(string.IsNullOrEmpty(e.keyPass));
            var lines=PlayerStats.FromMatch(Used(),new List<MatchEvent>{new MatchEvent{kind="shot",side=0,player="h9"}},0,5400f,0,0,GroupOf);Assert.AreEqual(0,lines.Sum(l=>l.keyPasses));
        }
        [Test, Category("Slow")] public void SimulatedMatchRecordsTheTeammateWhoPassedBeforeAShot()
        {
            var db=new Database{players=Enumerable.Range(0,40).Select(i=>new PlayerData{id="kp"+i,name="K"+i,team=i<20?"a":"b",position=i%20==0?"GB":i%20<5?"DEF":i%20<9?"MIL":"ATT",rating=75}).ToArray()};
            int shots=0,keyed=0;
            foreach(uint seed in new uint[]{11,12})
            {
                var career=new Career{club="a"};career.lineup=Career.Select(db,"a",career.tactic);var sim=MatchSimulation.Create(db,career,"b",seed,2700);sim.State.professionalRules=true;
                while(!sim.State.halfTime&&!sim.State.finished)sim.Advance(.1);sim.ResumeHalf();while(!sim.State.halfTime&&!sim.State.finished)sim.Advance(.1);
                foreach(var e in sim.State.events.Where(e=>e.kind=="shot")){shots++;if(string.IsNullOrEmpty(e.keyPass))continue;keyed++;
                    Assert.AreNotEqual(e.player,e.keyPass);Assert.AreEqual(e.side==0,db.Find(e.keyPass).team=="a");Assert.AreEqual(e.side==0,db.Find(e.player).team=="a");}
                foreach(var g in sim.State.events.Where(e=>e.kind=="goal"&&!string.IsNullOrEmpty(e.assist)))Assert.AreEqual(g.side==0,db.Find(g.assist).team=="a");
            }
            Assert.Greater(shots,0);Assert.Greater(keyed,0);Assert.Less(keyed,shots);   // une partie des tirs seulement suit une passe
        }
        [Test] public void OldSavesWithoutStatsStillLoad()
        {
            var old=JsonUtility.FromJson<Career>("{\"club\":\"c0\"}");
            Assert.AreEqual(0,old.PlayerStatHistory("x").Count);
            var record=JsonUtility.FromJson<LegendRecord>("{\"id\":\"a\",\"apps\":4,\"goals\":2}");Assert.AreEqual(0,FrontOfficeLegends.RatingBonus(record));
        }
    }
}
