using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Mises en scène des grands moments : tableaux tirés de l'état de la partie, sans donnée inventée.
    public class ShowcaseTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);}
        void PlaySeason()
        {
            c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1","c2","c3"}});c.world.fixtures.Clear();
            int n=0;var clubs=new[]{"c0","c1","c2","c3"};foreach(var h in clubs)foreach(var a in clubs)if(h!=a)for(int r=0;r<4;r++){var f=new Fixture{id="s"+n++,league="fra.1",home=h,away=a,day=1};c.world.fixtures.Add(f);c.SimulateFixture(db,f);}
        }

        [Test] public void GalaCountsDownToTheWinnerWithTheSeasonFigures()
        {
            PlaySeason();int year=c.world.year;c.RecordSeasonStoryForTests(db);var cer=c.CeremonyOf(year);
            var show=Showcases.Build(c,db,Showcases.GalaKey(year));Assert.IsNotNull(show);
            var ranked=show.slides.Where(s=>s.player!=null).ToList();Assert.AreEqual(cer.ballonTop.Count,ranked.Count);
            for(int i=0;i<ranked.Count;i++)Assert.AreEqual(cer.ballonTop[ranked.Count-1-i].player,ranked[i].player,"du dernier au lauréat");
            var winner=ranked.Last();Assert.IsTrue(winner.highlight);Assert.AreEqual(1,show.slides.Count(s=>s.highlight));
            var line=c.SeasonStatLines(db).First(l=>l.id==cer.ballon.player);
            Assert.AreEqual(line.goals.ToString(),winner.figures.First(f=>f.label=="Buts").value);Assert.AreEqual(line.apps.ToString(),winner.figures.First(f=>f.label=="Matchs").value);
            Assert.IsTrue(show.slides.Any(s=>s.lines.Count==cer.xi.Count&&cer.xi.Count>0),"équipe type");
        }
        [Test] public void GalaIsQueuedOnceAndMailedWithItsKey()
        {
            PlaySeason();int year=c.world.year;c.RecordSeasonStoryForTests(db);c.RecordSeasonStoryForTests(db);
            Assert.AreEqual(1,c.Story.pendingShows.Count(k=>k==Showcases.GalaKey(year)));
            Assert.IsTrue(c.life.messages.Any(m=>m.action=="show"&&m.reference==Showcases.GalaKey(year)));Assert.IsFalse(c.life.messages.Any(m=>m.action=="show"&&c.MessageNeedsDecision(m)));
            Assert.AreEqual(Showcases.GalaKey(year),c.TakeShow());Assert.IsNull(c.TakeShow());
        }
        [Test] public void OldCeremonyWithoutFiguresInventsNothing()
        {
            var p=db.players.First();c.Story.ceremonies.Add(new SeasonCeremony{year=2020,ballon=new StoryPick{player=p.id,club=p.team,value=8},ballonTop=new List<StoryPick>{new StoryPick{player=p.id,club=p.team,value=8}}});
            var show=Showcases.Build(c,db,Showcases.GalaKey(2020));Assert.IsNotNull(show);Assert.AreEqual(0,show.slides.Sum(s=>s.figures.Count));
            Assert.IsNull(Showcases.Build(c,db,Showcases.GalaKey(1999)));Assert.IsNull(Showcases.Build(c,db,"inconnu/1"));
        }
        [Test] public void RepeatWinnerIsRemembered()
        {
            var p=db.players.First();foreach(int y in new[]{2030,2031}){var pick=new StoryPick{player=p.id,club=p.team,value=8};c.Story.ceremonies.Add(new SeasonCeremony{year=y,ballon=pick,ballonTop=new List<StoryPick>{pick}});}
            StringAssert.Contains("conserve",Showcases.Build(c,db,Showcases.GalaKey(2031)).slides.First(s=>s.highlight).text);
            StringAssert.DoesNotContain("conserve",Showcases.Build(c,db,Showcases.GalaKey(2030)).slides.First(s=>s.highlight).text);
        }
        [Test] public void PendingShowsStayBounded()
        {
            for(int i=0;i<20;i++)c.QueueShow("gala/"+i);Assert.AreEqual(Career.PendingShowsKept,c.Story.pendingShows.Count);Assert.AreEqual("gala/19",c.Story.pendingShows.Last());
        }
    }
}
