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
        [Test] public void LeagueTitleTellsTheRecordedSeason()
        {
            int year=c.world.year;string second=db.clubs.First(x=>x.id!=c.club).id;
            Assert.IsNull(Showcases.Build(c,db,Showcases.TitleKey("fra.1",year)),"pas de titre au palmarès : pas de sacre");
            c.world.honours.Add(new Honour{year=year,club=c.club,competition="fra.1"});
            c.RecordBook(c.club).seasons.Add(new ClubSeasonRecord{year=year,league="fra.1",rank=1,teams=4,points=80,won=25,draw=5,lost=4,gf=70,ga=30});
            c.Story.archive.Add(new SeasonArchive{year=year,league="fra.1",champion=c.club,second=second});
            c.world.history.Add(new Fixture{id="h1",league="fra.1",home=c.club,away=second,hg=4,ag=0,day=40,played=true});
            c.world.history.Add(new Fixture{id="h2",league="fra.1",home=second,away=c.club,hg=1,ag=0,day=200,played=true});
            c.world.history.Add(new Fixture{id="old",league="fra.1",home=c.club,away=second,hg=9,ag=0,day=40-365,played=true});
            var show=Showcases.Build(c,db,Showcases.TitleKey("fra.1",year));Assert.IsNotNull(show);Assert.IsTrue(show.slides[0].highlight);StringAssert.Contains("Premier sacre",show.slides[0].text);
            var figures=show.slides.Single(s=>s.eyebrow=="LA SAISON EN CHIFFRES");Assert.AreEqual("80 points.",figures.title);Assert.AreEqual("25",figures.figures[0].value);Assert.AreEqual("70 - 30",figures.figures[3].value);
            var key=show.slides.Single(s=>s.eyebrow=="LES MATCHS QUI ONT COMPTÉ");Assert.IsTrue(key.lines.Any(l=>l.StartsWith("Large victoire : 4-0")));
            Assert.AreEqual(2,key.lines.Count(l=>l.StartsWith("Face au dauphin")));Assert.IsFalse(key.lines.Any(l=>l.Contains("9-0")),"une autre saison ne compte pas");
            StringAssert.Contains("1 trophée",show.slides.Last().title);
        }
        [Test] public void CupWinShowsTheRouteAndCountsRepeatTitles()
        {
            int year=c.world.year;string other=db.clubs.First(x=>x.id!=c.club).id;
            c.world.honours.Add(new Honour{year=year-1,club=c.club,competition="cup-fra"});c.world.honours.Add(new Honour{year=year,club=c.club,competition="cup-fra"});
            c.world.fixtures.Add(new Fixture{id="q",league="cup-fra",home=other,away=c.club,hg=0,ag=2,round=2,day=100,played=true,knockout=true});
            c.world.fixtures.Add(new Fixture{id="f",league="cup-fra",home=c.club,away=other,hg=1,ag=1,penHome=5,penAway=4,round=3,day=300,played=true,knockout=true,neutral=true});
            var show=Showcases.Build(c,db,Showcases.TitleKey("cup-fra",year));Assert.IsNotNull(show);StringAssert.Contains("2e sacre",show.slides[0].text);
            var route=show.slides.Single(s=>s.eyebrow=="LE PARCOURS");Assert.AreEqual(2,route.lines.Count);StringAssert.StartsWith("Tour 3 · 2-0 chez",route.lines[0]);StringAssert.StartsWith("Finale · 1-1 contre",route.lines[1]);StringAssert.Contains("tab 5-4",route.lines[1]);
            Assert.AreEqual("3",route.figures[0].value);
        }
        [Test] public void ChampionIsQueuedBeforeTheGalaAtSeasonEnd()
        {
            PlaySeason();int year=c.world.year;bool champion=c.Table("fra.1")[0].club==c.club;c.RecordSeasonStoryForTests(db);
            Assert.AreEqual(champion,c.Story.pendingShows.Contains(Showcases.TitleKey("fra.1",year)));
            Assert.AreEqual(Showcases.GalaKey(year),c.Story.pendingShows.Last());
            var cer=c.CeremonyOf(year);Assert.AreEqual(cer.xi.Count,cer.xiClubs.Count);
        }
        PlayerData Sign(long fee,bool renewal=false,bool loan=false)
        {
            var p=db.players.First(x=>x.team!=c.club);string seller=p.team;p.team=c.club;
            c.world.offers.Add(new TransferOffer{player=p.id,seller=seller,status="signed",fee=fee,years=3,role="starter",renewal=renewal,loan=loan});return p;
        }
        [Test] public void RecordSigningIsPresentedWithTheSignedTerms()
        {
            c.world.offers.Add(new TransferOffer{player="ancien",seller="c1",status="signed",fee=1000000});
            var p=Sign(12500000);Assert.IsTrue(Showcases.IsMarqueeSigning(c,db,p.id));
            var show=Showcases.Build(c,db,Showcases.SigningKey(p.id));Assert.IsNotNull(show);var hello=show.slides[0];
            Assert.AreEqual(p.name,hello.title);Assert.AreEqual("RECRUE OFFICIELLE",hello.eyebrow);StringAssert.Contains("la plus chère",hello.text);
            StringAssert.Contains("12,5",hello.figures.First(f=>f.label=="Indemnité").value);
            StringAssert.Contains(PlayingTimeRoles.Label("starter"),show.slides.Last().title);
        }
        [Test] public void RenewalOrUnknownPlayerIsNeverPresented()
        {
            var p=Sign(50000000,renewal:true);Assert.IsFalse(Showcases.IsMarqueeSigning(c,db,p.id));Assert.IsNull(Showcases.Build(c,db,Showcases.SigningKey(p.id)));
            Assert.IsNull(Showcases.Build(c,db,Showcases.SigningKey("inconnu")));
        }
        [Test] public void ModestFreeSigningIsNotMarquee()
        {
            var p=Sign(0);p.rating=db.Squad(c.club).Where(x=>x.id!=p.id).Min(x=>x.rating)-5;
            Assert.IsFalse(Showcases.IsMarqueeSigning(c,db,p.id));
            p.rating=db.Squad(c.club).Max(x=>x.rating)+1;Assert.IsTrue(Showcases.IsMarqueeSigning(c,db,p.id));
            Assert.AreEqual("Aucune",Showcases.Build(c,db,Showcases.SigningKey(p.id)).slides[0].figures.First(f=>f.label=="Indemnité").value);
        }
        [Test] public void LoanSaysSoAndPastSeasonsComeFromRecordedLines()
        {
            var p=Sign(0,loan:true);p.rating=99;c.playerStats.Add(new PlayerStatLine{id=p.id,name=p.name,club="c1",group="FW",season=c.world.year-1,apps=20,goals=7,assists=3,ratingSum=140});
            var show=Showcases.Build(c,db,Showcases.SigningKey(p.id));Assert.AreEqual("PRÊT OFFICIEL",show.slides[0].eyebrow);Assert.AreEqual("Prêt",show.slides[0].figures.First(f=>f.label=="Indemnité").value);
            var path=show.slides.Single(s=>s.eyebrow=="SON PARCOURS");StringAssert.Contains("20 matchs, 7 buts, 3 passes déc., note 7,00",path.lines[0]);
        }
        [Test] public void PendingShowsStayBounded()
        {
            for(int i=0;i<20;i++)c.QueueShow("gala/"+i);Assert.AreEqual(Career.PendingShowsKept,c.Story.pendingShows.Count);Assert.AreEqual("gala/19",c.Story.pendingShows.Last());
        }
    }
}
