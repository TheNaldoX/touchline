using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Suspensions par cumul de jaunes : 5 = 1 match, 10 = 2 matchs, championnat seulement, remise a zero.
    public class YellowAccumulationTests
    {
        Database db;Career c;string pid;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);pid=c.life.players[0].id;
            if(!c.world.divisions.Any(d=>d.id=="fra.1"))c.world.divisions.Add(new Division{id="fra.1"});
            c.world.fixtures.RemoveAll(x=>true);for(int i=1;i<=3;i++)c.world.fixtures.Add(new Fixture{id="n"+i,league="fra.1",home="c0",away="c1",day=c.life.day+10*i});}
        void Yellow(string league,int n){var f=new Fixture{id="x"+league+n,league=league,home="c0",away="c1",played=true,day=c.life.day};
            c.ApplyYellowCards(db,f,Enumerable.Range(0,n).Select(i=>new MatchEvent{kind="yellow",side=0,player=pid}).ToList());}
        [Test] public void FifthYellowBansOneMatchAndTenthBansTwo()
        {
            Yellow("fra.1",4);Assert.LessOrEqual(c.Person(pid).banUntil,c.life.day);
            Yellow("fra.1",1);Assert.AreEqual(c.life.day+11,c.Person(pid).banUntil);Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Suspension : cumul")));
            Yellow("fra.1",5);Assert.AreEqual(c.life.day+21,c.Person(pid).banUntil);
        }
        [Test] public void CupYellowsDoNotCount(){Yellow("cup-fra",9);Assert.AreEqual(0,c.Person(pid).yellows);Assert.LessOrEqual(c.Person(pid).banUntil,c.life.day);}
        [Test] public void CounterResetsAtNewSeasonAndMidSeason()
        {
            Yellow("fra.1",3);c.world.year++;Yellow("fra.1",3);Assert.AreEqual(3,c.Person(pid).yellows);
            for(int i=0;i<Career.YellowResetRound;i++)c.world.fixtures.Add(new Fixture{id="p"+i,league="fra.1",home="c0",away="c1",played=true});
            Yellow("fra.1",1);Assert.AreEqual(0,c.Person(pid).yellows);
        }
    }
}
