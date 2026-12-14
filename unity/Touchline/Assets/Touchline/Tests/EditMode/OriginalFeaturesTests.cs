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
            Add("shot",1,"b9",50,38,0,.2f);Add("woodwork",1,"b9",50.05f,-52,2);
            Add("foul",1,"b4",61,10,-12);
            Add("shot",1,"b7",88,-40,0,.5f);Add("goal",1,"b7",88.05f,-52,0);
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
