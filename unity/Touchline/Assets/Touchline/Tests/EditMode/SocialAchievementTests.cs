using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Reseaux sociaux, succes, simulation jusqu'a l'evenement important, defi europeen.
    public class SocialAchievementTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);}
        static SocialMatchContext Ctx(int gf,int ga,float gap)=>new SocialMatchContext{club="Club 0",opponent="Club 1",gf=gf,ga=ga,strengthGap=gap,scorer="Joueur 3"};

        [Test] public void ToneFollowsResultAndExpectation()
        {
            Assert.AreEqual("triomphe",SocialFeed.MatchTone(Ctx(2,0,0)));Assert.AreEqual("exploit",SocialFeed.MatchTone(Ctx(1,0,-10)));
            Assert.AreEqual("nul",SocialFeed.MatchTone(Ctx(1,1,0)));Assert.AreEqual("colere",SocialFeed.MatchTone(Ctx(0,1,10)));
            Assert.AreEqual("colere",SocialFeed.MatchTone(Ctx(0,4,0)));Assert.AreEqual("deception",SocialFeed.MatchTone(Ctx(0,1,0)));
        }
        [Test] public void PostsAreSeededAndFictional()
        {
            var a=SocialFeed.AfterMatch(Ctx(3,1,0),100);var b=SocialFeed.AfterMatch(Ctx(3,1,0),100);
            CollectionAssert.AreEqual(a.Select(p=>p.text),b.Select(p=>p.text));CollectionAssert.AreEqual(a.Select(p=>p.likes),b.Select(p=>p.likes));
            Assert.That(a.Count,Is.InRange(3,SocialFeed.MaxPostsPerEvent));Assert.IsTrue(a.All(p=>p.handle.StartsWith("@")&&!p.text.Contains("{")));
            StringAssert.Contains("3–1",a.First(p=>p.kind=="journalist").text);
            Assert.IsTrue(SocialFeed.AfterMatch(Ctx(0,4,0),100).Any(p=>p.tone=="colere"));
        }
        [Test] public void FeedIsCappedAndNumberedAndSurvivesSave()
        {
            for(int i=0;i<60;i++)c.SocialAdd(SocialFeed.AfterMatch(Ctx(i%4,1,0),i));
            Assert.AreEqual(SocialFeed.MaxPosts,c.social.posts.Count);var ids=c.social.posts.Select(p=>p.id).ToList();CollectionAssert.AreEqual(ids.OrderBy(x=>x).ToList(),ids);
            var back=JsonUtility.FromJson<Career>(JsonUtility.ToJson(c));Assert.AreEqual(c.social.posts.Count,back.social.posts.Count);Assert.AreEqual(c.social.serial,back.social.serial);
            Assert.AreEqual(c.social.posts.Last().text,back.social.posts.Last().text);
        }
        [Test] public void OldSavesLoadWithEmptySocialAndAchievements()
        {
            var old=JsonUtility.FromJson<Career>("{\"club\":\"c0\"}");Assert.AreEqual(0,old.SocialFeedPosts().Count);Assert.AreEqual(0,old.AchievementsUnlocked);
            Assert.AreEqual(0,old.AchievementOf(Achievements.FirstWin).value);
        }
        [Test] public void MoodMapsToCrowdEnergy()
        {
            Assert.AreEqual(.5f,SocialFeed.CrowdEnergy(FrontOfficeFans.NeutralMood),.001f);Assert.Greater(SocialFeed.CrowdEnergy(95),SocialFeed.CrowdEnergy(30));
            Assert.AreEqual(1f,SocialFeed.CrowdEnergy(300));StringAssert.Contains("inquiètes",SocialFeed.MoodLabel(20));
        }
        [Test] public void SigningAndTribuneAddPostsWithoutTouchingCareerRng()
        {
            int n=c.SocialFeedPosts().Count;c.Mail("Secrétariat","Contrat signé","Joueur 30 rejoint votre projet.");   // joueur d'un autre club : une arrivée (un joueur déjà au club prolonge, voir SocialReactionsTests)
            Assert.AreEqual(n+3,c.SocialFeedPosts().Count);Assert.AreEqual(1,c.AchievementOf(Achievements.Signings).value);
            Assert.IsTrue(c.SocialFeedPosts().Any(p=>p.topic=="transfert"&&p.text.Contains("Joueur 30")));
        }
        [Test] public void MatchesUnlockAchievementsAndNotify()
        {
            var f=new Fixture{id="x",league="fra.1",home="c0",away="c1",day=c.life.day,hg=6,ag=0,played=true};
            for(int i=0;i<5;i++)c.AchievementsAfterMatchForTests(f);
            Assert.IsTrue(c.AchievementOf(Achievements.FirstWin).Unlocked);Assert.IsTrue(c.AchievementOf(Achievements.Streak5).Unlocked);Assert.IsTrue(c.AchievementOf(Achievements.Thrashing).Unlocked);
            Assert.IsFalse(c.AchievementOf(Achievements.Streak10).Unlocked);Assert.AreEqual(5,c.AchievementOf(Achievements.CleanSheets).value);
            Assert.IsTrue(c.life.messages.Any(m=>m.sender=="Succès"&&m.subject.Contains("Série de cinq")));
            int unlocked=c.AchievementsUnlocked;c.AchievementsAfterMatchForTests(f);Assert.AreEqual(unlocked,c.AchievementsUnlocked,"un succès ne se débloque qu’une fois");
            var loss=new Fixture{id="y",league="fra.1",home="c0",away="c1",day=c.life.day,hg=0,ag=2,played=true};c.AchievementsAfterMatchForTests(loss);Assert.AreEqual(0,c.achievements.streak);
            var back=JsonUtility.FromJson<Career>(JsonUtility.ToJson(c));Assert.IsTrue(back.AchievementOf(Achievements.Streak5).Unlocked);
        }
        [Test] public void TitleAndEuropeAreDetectedFromHonours()
        {
            var div=c.world.divisions.First(d=>d.clubs.Contains("c0"));c.world.honours.Add(new Honour{year=2026,club="c0",competition=div.id});c.world.honours.Add(new Honour{year=2026,club="c0",competition="ucl"});
            c.AchievementsDayForTests(db);Assert.IsTrue(c.AchievementOf(Achievements.Title).Unlocked);Assert.IsTrue(c.AchievementOf(Achievements.Europe).Unlocked);
        }
        [Test] public void SimulationStopsOnMatchAndSummarises()
        {
            var s=c.SimulateUntilImportant(db);
            Assert.Greater(s.days,0);Assert.AreEqual(c.life.day,s.endDay);Assert.IsNotNull(s.stopReason);Assert.Greater(s.Lines(db).Count,2);
            if(s.stopReason.Contains("match"))Assert.GreaterOrEqual(c.life.day,c.life.nextFixture);
            var none=c.SimulateUntilImportant(db,0);Assert.AreEqual(0,none.days);
            c.life.day=c.world.fixtures.Where(f=>!f.played).Min(f=>f.day)-20;var capped=c.SimulateUntilImportant(db,3);Assert.LessOrEqual(capped.days,3);
        }
        [Test] public void EuropeChallengeIsWonByTheChampionsLeague()
        {
            Assert.AreEqual(5,Challenges.All.Length);var p=Challenges.Find(Challenges.Europe);Assert.IsNotNull(p);Assert.AreEqual(Challenges.EuropeSeasons,p.seasons);
            Assert.IsNotNull(Challenges.PickClub(db,Challenges.Europe,"fra.1"));
            c.challenge=null;c.StartChallenge(db,Challenges.Europe);Assert.IsTrue(c.ChallengeActive);
            c.world.honours.Add(new Honour{year=c.world.year,club="c0",competition="ucl"});c.ChallengeDayForTests(db);Assert.AreEqual("won",c.challenge.status);
        }
    }
}
