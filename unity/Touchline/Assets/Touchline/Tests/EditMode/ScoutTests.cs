using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Recherche de remplaçant : statistiques avancées (mesurées et estimées), titre, rangs et pistes.
    public class ScoutTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);}

        void Simulate(int rounds=4)
        {
            int id=0;foreach(var home in new[]{"c1","c2","c3"})foreach(var away in new[]{"c1","c2","c3"})if(home!=away)for(int r=0;r<rounds;r++){
                var f=new Fixture{id="sc"+id++,league="fra.1",home=home,away=away,day=1};c.world.fixtures.Add(f);c.SimulateFixture(db,f);}
        }

        [Test] public void EstimatedMatchesProduceCoherentStats()
        {
            Simulate();var lines=c.ScoutLines(false);
            Assert.Greater(lines.Count,0);
            foreach(var l in lines){
                Assert.AreEqual(l.minutes,l.estimatedMinutes,l.id);
                Assert.GreaterOrEqual(l.shots,l.goals,"un buteur a tiré : "+l.id);
                Assert.LessOrEqual(l.progressive,l.passes);
                if(l.shots==0)Assert.AreEqual(0,l.xg);
            }
            var season=c.SeasonStatLines(db);
            Assert.AreEqual(season.Sum(x=>x.goals),lines.Sum(x=>x.goals));
            Assert.AreEqual(season.Sum(x=>x.minutes),lines.Sum(x=>x.minutes));
            // Chaque xA correspond à un tir d'un partenaire : la somme ne dépasse pas les xG.
            Assert.LessOrEqual(lines.Sum(x=>x.xa),lines.Sum(x=>x.xg));
            float teamMatches=36f;
            Assert.That(lines.Sum(x=>x.shots)/teamMatches,Is.InRange(9f,19f));
            Assert.That(lines.Sum(x=>x.xg)/1000f/teamMatches,Is.InRange(.8f,2.4f));
        }

        [Test] public void EstimationIsDeterministic()
        {
            Simulate(1);var first=c.ScoutLines(false).Select(l=>l.id+":"+l.xg+":"+l.passes).ToArray();
            Setup();Simulate(1);
            CollectionAssert.AreEqual(first,c.ScoutLines(false).Select(l=>l.id+":"+l.xg+":"+l.passes).ToArray());
        }

        [Test] public void StatsSurviveBinarySaveAndRollToPreviousSeason()
        {
            Simulate(1);var state=c.world.aiDepth;int count=state.scout.Count;long xg=state.scout.Sum(l=>(long)l.xg);
            var back=SaveFile.Decode<AiDepthState>(SaveFile.Encode(state));
            Assert.AreEqual(count,back.scout.Count);Assert.AreEqual(xg,back.scout.Sum(l=>(long)l.xg));Assert.AreEqual(state.scoutSeason,back.scoutSeason);
            c.world.year++;
            Assert.AreEqual(0,c.ScoutLines(false).Count);Assert.AreEqual(count,c.ScoutLines(true).Count);
            Simulate(1);
            Assert.Greater(c.ScoutLines(false).Count,0);Assert.AreEqual(count,c.ScoutLines(true).Count);
        }

        static ScoutPlayer P(string id,int shots,int xg,int xa,int minutes=900,int age=25,long value=10000000,string group="FW")=>
            new ScoutPlayer{id=id,name=id,club="c",group=group,age=age,value=value,line=new ScoutLine{id=id,apps=10,minutes=minutes,shots=shots,xg=xg,xa=xa,passes=200,keyPasses=10}};

        [Test] public void TitleOnlyClaimsWhatTheNumbersShow()
        {
            var me=P("Amine",30,6000,1000);var q=new ScoutQuery{maxValue=50000000,minMinutes=600};
            var weak=P("b",10,2000,500);var equal=P("c",30,6000,900);var better=P("d",40,8000,900);var rich=P("e",40,9000,900,value:90000000);
            var alone=ScoutFinder.Build(new[]{me,weak,rich},me,q);
            Assert.AreEqual("À 50 M€ maximum, personne n’égale le xG d’Amine",alone.title);
            Assert.AreEqual("À 50 M€ maximum, seul c égale ou dépasse le xG d’Amine",ScoutFinder.Build(new[]{me,weak,equal},me,q).title);
            StringAssert.Contains("2 attaquants égalent ou dépassent",ScoutFinder.Build(new[]{me,equal,better},me,q).title);
            Assert.AreEqual("Aucun attaquant ne passe ces filtres",ScoutFinder.Build(new[]{me,rich},me,q).title);
            var rookie=P("Zed",2,500,0,minutes:90);
            var none=ScoutFinder.Build(new[]{rookie,weak},rookie,q);
            Assert.IsFalse(none.comparable);Assert.AreEqual(0,none.picks.Count);
        }

        [Test] public void FiltersRanksAndPicks()
        {
            var me=P("ref",30,6000,1000);
            var players=new List<ScoutPlayer>{me,P("near",29,5900,1000),P("far",5,500,100),P("old",30,6000,1000,age:36),P("short",30,6000,1000,minutes:100),P("keeper",0,0,0,group:"GK")};
            var r=ScoutFinder.Build(players,me,new ScoutQuery{maxAge=30,minMinutes=300});
            CollectionAssert.AreEquivalent(new[]{"near","far"},r.candidates.Select(p=>p.id));
            Assert.AreEqual("near",r.picks[0].player.id);Assert.AreEqual(8,r.axes.Length);
            foreach(var v in r.referenceRanks.Concat(r.picks.SelectMany(p=>p.ranks)))Assert.That(v,Is.InRange(0f,100f));
            Assert.AreEqual("near",r.top[0].id);
            Assert.AreEqual(100f,ScoutFinder.Build(new[]{P("top",50,20000,0),me,P("far",5,500,100)},P("top",50,20000,0),new ScoutQuery()).referenceRanks[0]);
        }

        [Test] public void SentenceReflectsRankGaps()
        {
            var axes=ScoutFinder.Axes("FW");var zero=Enumerable.Repeat(50f,axes.Length).ToArray();
            Assert.AreEqual("Profil très proche du sien dans chaque domaine.",ScoutFinder.Sentence(axes,zero,zero));
            var mixed=axes.Select(a=>a.family=="create"?80f:a.family=="finish"?20f:50f).ToArray();
            Assert.AreEqual("Crée plus que lui, mais conclut moins.",ScoutFinder.Sentence(axes,mixed,zero));
        }

        [Test] public void EngineMeasureExcludesPenaltiesAndCreditsPasser()
        {
            var m=new MatchState{data=new MatchDataCapture()};
            m.data.marks.Add(new SetPieceMark{kind="penalty",side=0,time=100});
            m.events.Add(new MatchEvent{kind="shot",side=0,player="a",xg=ScoutModel.PenaltyXg,time=130});
            m.events.Add(new MatchEvent{kind="shot",side=0,player="a",keyPass="b",xg=.2f,time=400});
            var lines=new List<PlayerMatchLine>{new PlayerMatchLine{id="a",minutes=90},new PlayerMatchLine{id="b",minutes=90}};
            ScoutModel.Measure(m,0,lines);
            Assert.AreEqual(1,lines[0].scout.shots);Assert.AreEqual(200,lines[0].scout.xg);Assert.AreEqual(200,lines[1].scout.xa);Assert.AreEqual(0,lines[1].scout.estimatedMinutes);
        }
    }
}
