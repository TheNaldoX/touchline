using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Habillage TV : identité par compétition (Core/Original/BroadcastIdentity), pack de logos avec repli (LogoPack),
    // chiffres d'avant-match (BroadcastFacts).
    public sealed class BroadcastIdentityTests
    {
        [Test] public void MajorLeaguesGetTheirOwnLookAndVerifiedBroadcaster()
        {
            var l1=BroadcastIdentities.For("fra.1","Ligue 1");var pl=BroadcastIdentities.For("eng.1","Premier League");
            Assert.AreEqual("Ligue 1+",l1.broadcaster);Assert.AreEqual("Canal+",pl.broadcaster);
            Assert.AreEqual("beIN Sports",BroadcastIdentities.For("ger.1","Bundesliga").broadcaster);
            Assert.AreEqual("DAZN",BroadcastIdentities.For("ita.1","Serie A").broadcaster);
            Assert.AreNotEqual(l1.primary,pl.primary);Assert.AreNotEqual(l1.band,pl.band);
            foreach(var id in new[]{"fra.1","fra.2","eng.1","esp.1","ita.1","ger.1","ucl","uel","uecl","cup-fra"}){
                var i=BroadcastIdentities.For(id,id);Assert.IsTrue(i.HasBroadcaster,id);Assert.IsFalse(string.IsNullOrEmpty(i.broadcasterSource),id);
                Assert.IsTrue(LogoPack.IsHexColor(i.primary)&&LogoPack.IsHexColor(i.accent)&&LogoPack.IsHexColor(i.ink),id);
            }
        }
        [Test] public void IdentityAlwaysComesFromTheRealCompetitionOfTheMatch()
        {
            // Marseille-Strasbourg : deux clubs de fra.1, avec ou sans calendrier -> Ligue 1 / Ligue 1+.
            System.Func<string,string> name=id=>id=="fra.1"?"Ligue 1":id;
            foreach(var fixtureLeague in new[]{"fra.1",null,""}){
                var i=BroadcastIdentities.ForMatch(fixtureLeague,"fra.1","fra.1",name);
                Assert.AreEqual("fra.1",i.competitionId);Assert.AreEqual("Ligue 1",i.competitionName);Assert.AreEqual("Ligue 1+",i.broadcaster);
            }
            Assert.AreEqual("Canal+",BroadcastIdentities.ForMatch(null,"eng.1","eng.1",null).broadcaster);
            Assert.AreEqual("ucl",BroadcastIdentities.ForMatch("ucl","fra.1","eng.1",null).competitionId);
            Assert.AreEqual("cup-fra",BroadcastIdentities.ForMatch("cup-fra","fra.1","fra.2",null).competitionId);
            Assert.AreEqual(BroadcastIdentities.Friendly,BroadcastIdentities.CompetitionOf(null,"fra.1","eng.1"));
        }
        [Test] public void BroadcasterBrandColoursAreShared()
        {
            Assert.AreEqual("#085FFF",BroadcastIdentities.For("fra.1","Ligue 1").secondary);
            Assert.AreEqual(BroadcastIdentities.For("eng.1","PL").primary,BroadcastIdentities.For("ucl","LDC").primary);
            Assert.AreEqual(BroadcastIdentities.For("ita.1","SA").accent,BroadcastIdentities.For("esp.1","LL").accent);
            Assert.AreEqual("#E3001B",BroadcastIdentities.ForNational("France","Brésil").accent);
        }
        [Test] public void EuropeanAndNationalMatchesHaveDistinctIdentities()
        {
            var ucl=BroadcastIdentities.For("ucl","Ligue des champions");var l1=BroadcastIdentities.For("fra.1","Ligue 1");
            Assert.IsTrue(ucl.european);Assert.IsFalse(l1.european);Assert.AreNotEqual(ucl.primary,l1.primary);
            var bleus=BroadcastIdentities.ForNational("France","Brésil");var other=BroadcastIdentities.ForNational("Italie","Brésil");
            Assert.IsTrue(bleus.national);Assert.AreEqual("TF1",bleus.broadcaster);Assert.IsFalse(other.HasBroadcaster);
            Assert.AreNotEqual(bleus.primary,ucl.primary);StringAssert.Contains("Touchline TV",other.Credit);
        }
        [Test] public void UnknownCompetitionFallsBackToAStableGenericLook()
        {
            var a=BroadcastIdentities.For("por.1","Liga Portugal");var b=BroadcastIdentities.For("por.1","Liga Portugal");
            Assert.IsFalse(a.HasBroadcaster);Assert.AreEqual(a.primary,b.primary);Assert.AreEqual(a.band,b.band);Assert.AreEqual("LP",a.shortCode);
            Assert.AreEqual("TV",BroadcastIdentities.ShortCode(""));Assert.IsNotNull(BroadcastIdentities.For(null,null).primary);
        }
        [Test] public void FileStemsAreSafeAndPredictable()
        {
            Assert.AreEqual("canal-plus",LogoPack.FileStem("Canal+"));Assert.AreEqual("ligue-1-plus",LogoPack.FileStem("Ligue 1+"));
            Assert.AreEqual("bein-sports",LogoPack.FileStem("beIN Sports"));Assert.AreEqual("fra.1",LogoPack.FileStem("fra.1"));
            Assert.AreEqual("dazn-disney-plus",LogoPack.FileStem("DAZN / Disney+"));Assert.AreEqual("",LogoPack.FileStem(null));
            Assert.AreEqual("team-172",LogoPack.ClubAlias("media/team-172.png"));Assert.IsNull(LogoPack.ClubAlias(""));
        }
        [Test] public void PackResolvesUserImagesThenAliasAndOtherwiseFallsBack()
        {
            var files=new HashSet<string>{"/data/logos/clubs/team-172.png","/data/logos/ligues/fra.1.jpg","/data/logos/diffuseurs/canal-plus.png"};
            Assert.AreEqual("/data/logos/ligues/fra.1.jpg",LogoPack.Resolve("/data/","ligues","fra.1",files.Contains));
            Assert.AreEqual("/data/logos/diffuseurs/canal-plus.png",LogoPack.Resolve("/data","diffuseurs","Canal+",files.Contains));
            Assert.AreEqual("/data/logos/clubs/team-172.png",LogoPack.Resolve("/data","clubs","172",files.Contains,LogoPack.ClubAlias("media/team-172.png")));
            Assert.AreEqual("/data/logos/sponsors/cma-cgm.png",LogoPack.Resolve("/data",LogoPack.Sponsors,"CMA CGM",new HashSet<string>{"/data/logos/sponsors/cma-cgm.png"}.Contains));
            Assert.IsNull(LogoPack.Resolve("/data",LogoPack.Sponsors,"Puma",files.Contains));CollectionAssert.Contains(LogoPack.Kinds,LogoPack.Sponsors);
            Assert.IsNull(LogoPack.Resolve("/data","clubs","174",files.Contains));Assert.IsNull(LogoPack.Resolve(null,"clubs","172",files.Contains));
            Assert.AreEqual(2,LogoPack.CountImages(new[]{"a.png","b.JPG","notes.txt"}));Assert.AreEqual(0,LogoPack.CountImages(null));
        }
        [Test] public void GeneratedBadgeUsesInitialsAndClubColour()
        {
            Assert.AreEqual("OM",LogoPack.Initials("Olympique de Marseille"));Assert.AreEqual("LEN",LogoPack.Initials("Lens"));
            Assert.AreEqual("PSG",LogoPack.Initials("Paris Saint-Germain"));Assert.AreEqual("?",LogoPack.Initials(""));
            Assert.AreEqual("#E91514",LogoPack.BadgeColor("#E91514","AS Monaco"));
            var generated=LogoPack.BadgeColor("rouge","Club sans couleur");Assert.IsTrue(LogoPack.IsHexColor(generated));Assert.AreEqual(generated,LogoPack.BadgeColor(null,"Club sans couleur"));
        }
        [Test] public void PlayerToWatchPrefersSeasonDecisivenessThenRating()
        {
            var a=new PlayerData{id="a",name="Alain Alpha",rating=80};var b=new PlayerData{id="b",name="Bruno Beta",rating=70};
            var stats=new List<PlayerStatLine>{new PlayerStatLine{id="b",season=2026,goals=6,apps=8,ratingSum=56},new PlayerStatLine{id="a",season=2025,goals=20,apps=30}};
            Assert.AreSame(b,BroadcastFacts.PlayerToWatch(new[]{a,b},stats,2026,out var why));StringAssert.Contains("6 buts",why);
            Assert.AreSame(a,BroadcastFacts.PlayerToWatch(new[]{a,b},null,2026,out _));Assert.IsNull(BroadcastFacts.PlayerToWatch(new PlayerData[0],stats,2026,out _));
            var bench=BroadcastFacts.Bench(new[]{a,b,new PlayerData{id="c",rating=90,unavailableDays=5},new PlayerData{id="d",rating=60}},new[]{"a"});
            CollectionAssert.AreEqual(new[]{"b","d"},bench.Select(p=>p.id).ToArray());
            Assert.AreEqual(45100,BroadcastFacts.ExpectedAttendance(49000));Assert.AreEqual(0,BroadcastFacts.ExpectedAttendance(0));
            Assert.AreEqual("BETA",BroadcastFacts.Surname(b));
        }
        [Test] public void HeadToHeadCountsPlayedMeetingsOnceFromEachSide()
        {
            var games=new[]{new Fixture{id="1",home="x",away="y",hg=2,ag=0,played=true},new Fixture{id="2",home="y",away="x",hg=1,ag=1,played=true},
                new Fixture{id="2",home="y",away="x",hg=1,ag=1,played=true},new Fixture{id="3",home="y",away="x",hg=3,ag=1,played=true},
                new Fixture{id="4",home="x",away="y",played=false},new Fixture{id="5",home="x",away="z",hg=5,ag=0,played=true}};
            Assert.AreEqual((1,1,1),BroadcastFacts.HeadToHead(games,"x","y"));Assert.AreEqual((1,0,1),BroadcastFacts.HeadToHead(games,"x","y","2"));
            Assert.AreEqual((0,0,0),BroadcastFacts.HeadToHead(null,"x","y"));
        }
    }
}
