using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Affiche d'un grand match : raisons tirées de l'état de la carrière, confrontations réellement jouées.
    public class BigMatchTests
    {
        Database db;Career c;string rival;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);rival=db.clubs.First(x=>x.id!=c.club).id;}
        Fixture Next(bool home=true)=>new Fixture{id="next",league="fra.1",home=home?c.club:rival,away=home?rival:c.club,day=c.life.day+3};
        Fixture Past(string id,int day,int gf,int ga,bool home=true)=>new Fixture{id=id,league="fra.1",home=home?c.club:rival,away=home?rival:c.club,hg=home?gf:ga,ag=home?ga:gf,day=day,played=true};

        [Test] public void OrdinaryMatchHasNoDossier()
        {
            Assert.AreEqual(0,BigMatch.Reasons(c,db,Next()).Count);Assert.IsNull(BigMatch.Dossier(c,db,Next()));
            var friendly=Next();friendly.league="friendly";friendly.knockout=friendly.neutral=true;Assert.IsNull(BigMatch.Dossier(c,db,friendly));
        }
        [Test] public void FinalIsABigMatchEvenWithoutHistory()
        {
            var f=Next();f.knockout=true;f.neutral=true;var show=BigMatch.Dossier(c,db,f);Assert.IsNotNull(show);
            Assert.AreEqual("La finale.",show.slides[0].title);Assert.AreEqual("Une première.",show.slides[1].title);Assert.AreEqual(0,show.slides[1].figures.Count);
        }
        [Test] public void RivalryBornInTheCareerTellsItsRealRecord()
        {
            c.EnsureStories().rivalries.Add(new RivalryRecord{rival=rival,origin="revanche",heat=70,since=10,wins=1,losses=2,stance="fire"});
            c.world.history.Add(Past("a",20,0,5));c.world.history.Add(Past("b",120,2,1,false));c.world.fixtures.Add(Past("c",200,1,1));
            var f=Next();c.world.fixtures.Add(f);var show=BigMatch.Dossier(c,db,f);Assert.IsNotNull(show);
            var past=show.slides[1];Assert.AreEqual("1",past.figures[0].value);Assert.AreEqual("1",past.figures[1].value);Assert.AreEqual("1",past.figures[2].value);Assert.AreEqual("3 - 7",past.figures[3].value);
            Assert.AreEqual(3,past.lines.Count);StringAssert.Contains("1-1",past.lines[0],"la plus récente d’abord");StringAssert.Contains("0-5",past.text,"plus large écart cité");
            var feud=show.slides.Single(s=>s.eyebrow=="LA RIVALITÉ");Assert.AreEqual("70 / 100",feud.figures[0].value);Assert.AreEqual("2",feud.figures[2].value);StringAssert.Contains("chauffé",feud.text);
        }
        [Test] public void CoolRivalryAloneIsNotEnough()
        {
            c.EnsureStories().rivalries.Add(new RivalryRecord{rival=rival,origin="transfert",heat=StoryRules.StoryHeat-1,since=10});
            Assert.IsNull(BigMatch.Dossier(c,db,Next()));
        }
        [Test] public void SummitNeedsBothClubsOnThePodiumAfterEnoughMatches()
        {
            c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=db.clubs.Take(4).Select(x=>x.id).ToList()});c.world.fixtures.Clear();
            string third=db.clubs.Take(4).First(x=>x.id!=c.club&&x.id!=rival).id,last=db.clubs.Take(4).Last(x=>x.id!=c.club&&x.id!=rival&&x.id!=third).id;
            for(int i=0;i<BigMatch.SummitMinPlayed;i++){
                c.world.fixtures.Add(new Fixture{id="w"+i,league="fra.1",home=c.club,away=last,hg=2,ag=0,day=i,played=true});
                c.world.fixtures.Add(new Fixture{id="r"+i,league="fra.1",home=rival,away=third,hg=1,ag=0,day=i,played=true});
            }
            var f=Next();c.world.fixtures.Add(f);var reasons=BigMatch.Reasons(c,db,f);Assert.AreEqual(1,reasons.Count);StringAssert.StartsWith("Choc du haut de tableau : 1er contre 2e",reasons[0]);
            var low=new Fixture{id="low",league="fra.1",home=c.club,away=last,day=c.life.day+4};c.world.fixtures.Add(low);Assert.AreEqual(0,BigMatch.Reasons(c,db,low).Count);
        }
        [Test] public void ShootoutDecidesTheWinnerOfADrawnTie()
        {
            var cup=Past("k",50,1,1);cup.league="cup-fra";cup.knockout=true;cup.penHome=3;cup.penAway=4;c.world.history.Add(cup);
            var f=Next();f.knockout=true;f.neutral=true;var past=BigMatch.Dossier(c,db,f).slides[1];
            Assert.AreEqual("0",past.figures[0].value);Assert.AreEqual("0",past.figures[1].value);Assert.AreEqual("1",past.figures[2].value);StringAssert.Contains("tab 3-4",past.lines[0]);
        }
    }
}
