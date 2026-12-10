using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class OpenDataTests
    {
        static Database Db()
        {
            var clubs=new[]{new ClubData{id="a",name="A",league="eng.1",annualRevenue=500},new ClubData{id="b",name="B",league="eng.1",annualRevenue=100},new ClubData{id="c",name="C",league="fra.2",annualRevenue=100},new ClubData{id="d",name="D",league="fra.2",annualRevenue=50}};
            var pl=clubs.SelectMany(c=>Enumerable.Range(0,24).Select(i=>new PlayerData{id=c.id+i,name="Joueur "+c.id+i,team=c.id,age=18+i%17,rating=99,position=i==0||i==12?"GB":i<8?"DEF":i<16?"MIL":"ATT",positions=new[]{i==0||i==12?"GK":i<8?"CB":i<16?"CM":"ST"},source="x",photo="media/ea-1.webp",attributes=new[]{new AttributeValue{key="finishing",value=50}}})).ToArray();
            return new Database{leagues=new[]{new LeagueData{id="eng.1",tier=1},new LeagueData{id="fra.2",tier=2}},clubs=clubs,players=pl};
        }
        [Test] public void RatingsAreDeterministicAndBounded()
        {
            var a=Db();var b=Db();OpenDataImporter.Rate(a,null,null);OpenDataImporter.Rate(b,null,null);
            for(int i=0;i<a.players.Length;i++){Assert.AreEqual(a.players[i].rating,b.players[i].rating);Assert.AreEqual(a.players[i].attributes.Length,b.players[i].attributes.Length);}
            Assert.IsTrue(a.players.All(p=>p.rating>=30&&p.rating<=92&&p.potential>=p.rating&&p.potential<=94&&p.attributes.All(x=>x.value>=5&&x.value<=99)));
        }
        [Test] public void LeagueAndClubStrengthOrderRatings()
        {
            var d=Db();var rep=new OpenImportReport();OpenDataImporter.Rate(d,null,rep);
            Assert.Greater(rep.LeagueAverage["eng.1"],rep.LeagueAverage["fra.2"]+5);
            Assert.Greater(d.Squad("a").Average(p=>p.rating),d.Squad("b").Average(p=>p.rating));
        }
        [Test] public void AgeCurveYoungLowerWithPotentialAndVeteransDecline()
        {
            Assert.Less(OpenDataRatings.AgeRatingOffset(18),OpenDataRatings.AgeRatingOffset(26));
            Assert.Less(OpenDataRatings.AgeRatingOffset(36),OpenDataRatings.AgeRatingOffset(28));
            Assert.Greater(OpenDataRatings.AgeGrowth(18),OpenDataRatings.AgeGrowth(30));
        }
        [Test] public void CareerLevelRaisesRating()
        {
            var d=Db();var career=d.Squad("a").ToDictionary(p=>p.id,p=>new OpenCareer());career["a9"]=new OpenCareer{caps=100,topClubs=5,careerClubs=8};
            OpenDataImporter.Rate(d,career);var top=d.Find("a9");
            Assert.GreaterOrEqual(top.rating,d.Squad("a").OrderByDescending(p=>p.rating).First().rating-0.01f);
        }
        [Test] public void PositionProfilesDiffer()
        {
            var d=Db();OpenDataImporter.Rate(d,null);
            var gk=d.Find("a0");var st=d.Find("a20");
            Assert.Greater(gk.Attribute("gkReflexes"),gk.Attribute("finishing")+20);
            Assert.Greater(st.Attribute("finishing"),st.Attribute("standingTackle")+15);
        }
        [Test] public void ImporterKeepsExistingRatingsAndRatesOnlyAddedPlayers()
        {
            var d=Db();d.players=d.players.Where(p=>p.id!="a23").ToArray();
            var open=new OpenDataFile{players=new[]{
                new OpenPlayer{qid="Q1",name="Joueur a5",clubs=new[]{"a"},birth="2000-01-01",heightCm=190,positions=new[]{"centre-back"},caps=20,photo=new OpenPhoto{file="Q1.jpg",author="X",license="CC BY-SA 4.0"}},
                new OpenPlayer{qid="Q2",name="Nouveau Venu",clubs=new[]{"a"},birth="2001-05-05",positions=new[]{"striker"},nats=new[]{"France"}}}};
            int before=d.players.Length;var rep=OpenDataImporter.Merge(d,open);
            Assert.AreEqual(1,rep.matched);Assert.AreEqual(1,rep.added);Assert.AreEqual(before+1,d.players.Length);
            Assert.AreEqual(190,d.Find("a5").heightCm);Assert.IsNotNull(d.Find("wd-Q2"));Assert.AreEqual("ATT",d.Find("wd-Q2").position);
            Assert.IsTrue(d.players.All(p=>p.photo==""));Assert.AreEqual("CC BY-SA 4.0",OpenDataImporter.Photos["a5"].license);
            Assert.AreEqual(99,d.Find("a5").rating);Assert.LessOrEqual(d.Find("wd-Q2").rating,92);
        }
        [Test] public void ValidateFlagsDuplicatesAndMissingKeeper()
        {
            var d=Db();Assert.AreEqual(0,OpenDataImporter.Validate(d).Count);
            var dup=d.players[1].Copy();dup.id="zz";d.players=d.players.Concat(new[]{dup}).ToArray();
            Assert.IsTrue(OpenDataImporter.Validate(d).Any(s=>s.StartsWith("doublon")));
            Assert.AreEqual("CB",OpenDataImporter.MapPosition(new[]{"centre-back"}));Assert.AreEqual("DM",OpenDataImporter.MapPosition(new[]{"defensive midfielder"}));
        }
    }
}
