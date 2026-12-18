using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Cérémonies de fin de saison, Ballon d'Or, bilan de mi-saison, promotion du centre, histoire du club (salle des trophées, légendes).
    public class SeasonStoryTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);}
        Fixture Fx(string id,string home,string away)=>new Fixture{id=id,league="fra.1",home=home,away=away,day=1};
        void PlaySeason()
        {
            c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1","c2","c3"}});c.world.fixtures.Clear();
            int n=0;var clubs=new[]{"c0","c1","c2","c3"};foreach(var h in clubs)foreach(var a in clubs)if(h!=a)for(int r=0;r<4;r++){var f=Fx("s"+n++,h,a);c.world.fixtures.Add(f);c.SimulateFixture(db,f);}
        }

        [Test] public void CeremonyNamesAWinnerTeamOfTheSeasonAndMailsIt()
        {
            PlaySeason();int mail=c.life.messages.Count;int year=c.world.year;c.RecordSeasonStoryForTests(db);
            var cer=c.CeremonyOf(year);Assert.IsNotNull(cer);Assert.IsNotNull(cer.ballon);Assert.IsNotNull(cer.best);Assert.IsNotNull(cer.scorer);
            Assert.LessOrEqual(cer.xi.Count,11);Assert.AreEqual(cer.xi.Count,cer.xi.Distinct().Count());Assert.AreEqual(1,cer.xi.Count(id=>db.Find(id).Goalkeeper));
            for(int i=1;i<cer.ballonTop.Count;i++)Assert.GreaterOrEqual(cer.ballonTop[i-1].value,cer.ballonTop[i].value);
            Assert.IsTrue(c.life.messages.Skip(mail).Any(m=>m.subject.StartsWith("Cérémonie")));
            var archive=c.Story.archive.Single(a=>a.league=="fra.1");Assert.IsNotNull(archive.champion);Assert.Greater(archive.scorerGoals,0);
        }
        [Test] public void BallonDorIsDeterministicAndIdempotent()
        {
            PlaySeason();c.RecordSeasonStoryForTests(db);string first=c.CeremonyOf(c.world.year).ballon.player;
            c.RecordSeasonStoryForTests(db);Assert.AreEqual(1,c.Story.ceremonies.Count(x=>x.year==c.world.year));Assert.AreEqual(first,c.CeremonyOf(c.world.year).ballon.player);
        }
        [Test] public void MidSeasonReviewComesOnceInJanuary()
        {
            PlaySeason();var table=c.Table("fra.1");Assert.Greater(table.First(t=>t.club==c.club).played,0);
            c.life.day=(int)(new System.DateTime(c.world.year+1,1,1)-Career.Epoch).TotalDays-1;c.StoryDayForTests(db);Assert.AreEqual(-1,c.Story.midSeasonYear);
            c.life.day++;int mail=c.life.messages.Count;c.StoryDayForTests(db);c.StoryDayForTests(db);
            Assert.AreEqual(c.world.year,c.Story.midSeasonYear);Assert.AreEqual(1,c.life.messages.Skip(mail).Count(m=>m.subject=="Bilan de mi-saison"));
        }
        [Test] public void LegendsAndTrophyRoomFollowTheRecords()
        {
            var me=db.players.First(p=>p.team==c.club);
            for(int i=0;i<40;i++)c.RecordClubMatch(db,new Fixture{id="m"+i,league="fra.1",home=c.club,away="c1",hg=1,ag=0,played=true},new List<PlayerMatchLine>{new PlayerMatchLine{id=me.id,goals=1,minutes=90}});
            var legend=c.ClubLegends(c.club,3).Single();Assert.AreEqual(me.id,legend.player);Assert.AreEqual(c.world.year,legend.firstYear);Assert.AreEqual(me.id,c.MostAppearances(c.club).player);
            c.world.honours.Add(new Honour{year=2026,club=c.club,competition="fra.1"});c.world.honours.Add(new Honour{year=2027,club=c.club,competition="fra.1"});c.world.honours.Add(new Honour{year=2027,club="c1",competition="fra.1"});
            var room=c.TrophyRoom(c.club);Assert.AreEqual(1,room.Count);CollectionAssert.AreEqual(new[]{2027,2026},room[0].years);
        }
        [Test] public void YouthIntakeIsRecordedAndPresented()
        {
            c.youthGenerationFromYear=0;c.world.year++;c.CreateIntakeForTests(db);
            var r=c.Story.intakes.Single(i=>i.year==c.world.year);Assert.Greater(r.players.Count,0);Assert.LessOrEqual(c.IntakeHighlights(db,r,3).Count,3);
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Promotion "+c.world.year)));
        }
        [Test] public void StorySurvivesSaveAndReload()
        {
            PlaySeason();c.RecordSeasonStoryForTests(db);c.RecordManagerHonour("fra.1");
            var back=UnityEngine.JsonUtility.FromJson<Career>(UnityEngine.JsonUtility.ToJson(c));
            Assert.AreEqual(c.CeremonyOf(c.world.year).ballon.player,back.CeremonyOf(back.world.year).ballon.player);Assert.AreEqual(1,back.Story.managerHonours.Count);Assert.AreEqual(c.Story.archive.Count,back.Story.archive.Count);
            Assert.IsNotNull(new CareerWorld().story);   // anciennes sauvegardes : instance vide
        }
    }
}
