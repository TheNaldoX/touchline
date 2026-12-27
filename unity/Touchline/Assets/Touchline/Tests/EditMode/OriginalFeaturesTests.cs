using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public sealed class OriginalFeaturesTests
    {
        static MatchState Match()
        {
            var m=new MatchState{home="a",away="b",seed=7,periodSeconds=2700,venueSide=0};
            void Add(string kind,int side,string player,float minute,float x=30,float z=5,float xg=0,string text="")=>m.events.Add(new MatchEvent{kind=kind,side=side,player=player,time=minute*60f,position=new Point(x,z),xg=xg,text=text});
            Add("kickoff",0,null,0,0,0);
            Add("shot",1,"b9",12,-38,4,.3f);Add("save",0,"a1",12.05f,-50,0);
            Add("shot",0,"a9",20,40,-2,.45f);Add("goal",0,"a9",20.05f,52,0);
            Add("shot",0,"a8",33,22,10,.04f);
            Add("shot",1,"b9",50,38,0,.2f);Add("woodwork",1,"b9",50.05f,52,2);
            Add("foul",1,"b4",61,10,-12);
            Add("shot",1,"b7",88,40,0,.5f);Add("goal",1,"b7",88.05f,52,0);
            Add("fulltime",0,null,90,0,0);
            return m;
        }
        static string Name(string id)=>id==null?"":"Joueur "+id;

        [Test] public void CommentaryIsDeterministicAndContextual()
        {
            var m=Match();var a=MatchCommentary.Feed(m,Name,"Marseille","Lyon");var b=MatchCommentary.Feed(m,Name,"Marseille","Lyon");
            CollectionAssert.AreEqual(a.Select(l=>l.text).ToArray(),b.Select(l=>l.text).ToArray());
            Assert.IsTrue(a.Any(l=>l.kind=="goal"&&l.text.Contains("ouvre le score")),"first goal");
            Assert.IsTrue(a.Any(l=>l.kind=="goal"&&l.text.Contains("1-1")),"equaliser mentions the score");
            Assert.IsTrue(a.Any(l=>l.kind=="goal"&&(l.text.Contains("ÉGALISATION")||l.text.Contains("égalisation"))),"late equaliser");
            Assert.IsTrue(a.Any(l=>l.kind=="mood"));
            foreach(var l in a){Assert.IsFalse(string.IsNullOrWhiteSpace(l.text));Assert.IsFalse(l.text.Contains("—"),l.text);}
        }

        static MatchState Script(params (string kind,int side,string player,float minute,float xg,string assist)[] events)
        {
            var m=Match();m.events.Clear();
            foreach(var x in events)m.events.Add(new MatchEvent{kind=x.kind,side=x.side,player=x.player,time=x.minute*m.SecondsPerMinute,xg=x.xg,assist=x.assist,position=new Point(x.side==0?45:-45,0)});
            return m;
        }
        [Test] public void CommentaryRemembersBracesAssistsAndComebacks()
        {
            var m=Script(("goal",1,"b9",10,0,null),("goal",1,"b9",13,0,"b7"),("goal",0,"a9",40,0,"a8"),("red",0,"a4",50,0,null),("goal",0,"a9",70,0,null),("goal",0,"a9",85,0,null),("fulltime",0,null,90,0,null));
            var goals=MatchCommentary.Feed(m,Name,"Marseille","Lyon").Where(l=>l.kind=="goal").Select(l=>l.text).ToList();Assert.AreEqual(5,goals.Count);
            Assert.IsFalse(goals[0].Contains("Passe")||goals[0].Contains("servi")||goals[0].Contains("dernière passe"),"pas de passeur inventé");
            Assert.IsTrue(goals[1].Contains("Doublé")||goals[1].Contains("Et de deux"),goals[1]);StringAssert.Contains("Joueur b7",goals[1]);StringAssert.Contains("Deux buts en 3 minutes, Marseille est sonné",goals[1]);
            StringAssert.Contains("Joueur a8",goals[2]);StringAssert.Contains("Quelle remontée : Marseille était mené de 2 buts",goals[3]);StringAssert.Contains("En infériorité numérique",goals[3]);
            Assert.IsTrue(goals[4].Contains("Triplé")||goals[4].Contains("coup du chapeau"),goals[4]);StringAssert.Contains("Le match est renversé",goals[4]);
            Assert.IsFalse(goals.Any(g=>g.Contains("de la saison")),"sans contexte, aucun total de saison");
        }
        [Test] public void CommentaryUsesSeasonTotalsAndStakesOnlyWhenKnown()
        {
            var m=Script(("kickoff",0,null,0,0,null),("goal",0,"a9",20,0,null),("goal",1,"b9",30,0,null),("goal",0,"a9",60,0,null),("fulltime",0,null,90,0,null));
            var ctx=new CommentaryContext{stake="le derby",seasonGoals=id=>id=="a9"?11:-1};
            var feed=MatchCommentary.Feed(m,Name,"Marseille","Lyon",false,ctx);var goals=feed.Where(l=>l.kind=="goal").Select(l=>l.text).ToList();
            StringAssert.Contains("Son 12e but de la saison",goals[0]);Assert.IsFalse(goals[1].Contains("de la saison"),"total inconnu : rien");StringAssert.Contains("Son 13e but de la saison",goals[2]);
            StringAssert.Contains("le derby",feed.First(l=>l.kind=="kickoff").text);StringAssert.Contains("Le derby est pour Marseille",feed.Last(l=>l.kind=="fulltime").text);
            var first=new CommentaryContext{seasonGoals=id=>0};StringAssert.Contains("Son premier but de la saison",MatchCommentary.Feed(m,Name,"Marseille","Lyon",false,first).First(l=>l.kind=="goal").text);
        }
        [Test] public void CommentaryNotesBigSavesAndWastefulSides()
        {
            var list=new System.Collections.Generic.List<(string,int,string,float,float,string)>();for(int i=0;i<MatchCommentary.DroughtShots;i++)list.Add(("shot",0,"a9",5+i*3,.05f,null));
            list.Add(("shot",1,"b9",60,.5f,null));list.Add(("save",0,"a1",60.1f,0,null));list.Add(("shot",1,"b9",70,.05f,null));list.Add(("save",0,"a1",70.1f,0,null));
            var feed=MatchCommentary.Feed(Script(list.ToArray()),Name,"Marseille","Lyon");var shots=feed.Where(l=>l.kind=="shot"&&l.side==0).ToList();
            StringAssert.Contains("Déjà "+MatchCommentary.DroughtShots+" tirs pour Marseille, toujours sans marquer",shots.Last().text);Assert.AreEqual(1,shots.Count(l=>l.text.Contains("toujours sans marquer")));
            var saves=feed.Where(l=>l.kind=="save").ToList();Assert.IsTrue(saves[0].text.Contains("Parade décisive")||saves[0].text.Contains("Quel arrêt")||saves[0].text.Contains("sauve les siens"),saves[0].text);
            Assert.IsFalse(saves[1].text.Contains("Parade décisive")||saves[1].text.Contains("Quel arrêt")||saves[1].text.Contains("sauve les siens"),"arrêt ordinaire");
        }
        [Test] public void CommentaryVariesBetweenSeeds()
        {
            var texts=Enumerable.Range(1,40).Select(s=>{var m=Match();m.seed=(uint)s;return MatchCommentary.Feed(m,Name,"A","B").First(l=>l.kind=="goal").text;}).Distinct().Count();
            Assert.GreaterOrEqual(texts,3);
        }

        [Test] public void ShotMapReadsOutcomesAndMirrorsSides()
        {
            var shots=MatchMaps.Shots(Match());
            Assert.AreEqual(5,shots.Count);
            Assert.AreEqual("arrêt",shots[0].outcome);Assert.AreEqual("but",shots[1].outcome);Assert.AreEqual("non cadré",shots[2].outcome);Assert.AreEqual("poteau",shots[3].outcome);Assert.AreEqual("but",shots[4].outcome);
            // Les tirs des deux camps visent la droite de la carte (u proche de 1).
            Assert.IsTrue(shots.All(s=>s.u>.5f),"all shots in the attacking half");
            Assert.IsTrue(shots.All(s=>s.u>=0&&s.u<=1&&s.v>=0&&s.v<=1));
        }

        [Test] public void HeatGridCountsOnlyGameActions()
        {
            var m=Match();var g=MatchMaps.Heat(m,0,6,4);int total=0;foreach(var c in g)total+=c;
            Assert.AreEqual(m.events.Count(e=>e.side==0&&e.kind!="kickoff"&&e.kind!="fulltime"),total);
            Assert.Greater(MatchMaps.Peak(g),0);
            var player=MatchMaps.Heat(m,0,6,4,"a9");int n=0;foreach(var c in player)n+=c;Assert.AreEqual(2,n);
            Assert.Greater(MatchMaps.FinalThirdShare(m,0),0f);
        }

        [Test] public void WeatherIsDeterministicSeasonalAndModest()
        {
            var summer=new DateTime(2026,7,20);var winter=new DateTime(2027,1,20);
            var a=MatchWeather.For("Espagne",summer,5);var b=MatchWeather.For("Espagne",summer,5);
            Assert.AreEqual(a.Summary,b.Summary);
            float sumS=0,sumW=0;for(uint s=1;s<=60;s++){sumS+=MatchWeather.For("Espagne",summer,s).temperature;sumW+=MatchWeather.For("Espagne",winter,s).temperature;}
            Assert.Greater(sumS/60,sumW/60+10,"Spanish summer is warmer than winter");
            float south=0,north=0;for(uint s=1;s<=60;s++){south+=MatchWeather.For("Brésil",new DateTime(2026,12,20),s).temperature;north+=MatchWeather.For("Angleterre",new DateTime(2026,12,20),s).temperature;}
            Assert.Greater(south,north);
            for(uint s=1;s<=300;s++)foreach(var c in new[]{"France","Angleterre","Qatar","Suède","inconnu",null})
            {var w=MatchWeather.For(c,summer.AddDays(s),s);Assert.That(w.RollFactor,Is.InRange(.9f,1.25f));Assert.That(w.PassErrorFactor,Is.InRange(1f,1.15f));Assert.That(w.FatigueFactor,Is.InRange(1f,1.15f));Assert.IsFalse(string.IsNullOrEmpty(w.Summary));}
            Assert.AreEqual(1f,new MatchWeather().RollFactor);Assert.AreEqual("",new MatchWeather().Effect);
        }
        [Test] public void WeatherCoversVariedConditions()
        {
            var kinds=Enumerable.Range(1,400).Select(s=>MatchWeather.For("Angleterre",new DateTime(2026,10,1).AddDays(s),(uint)s).kind).Distinct().ToList();
            Assert.GreaterOrEqual(kinds.Count,4,string.Join(",",kinds));
        }
    }
}
