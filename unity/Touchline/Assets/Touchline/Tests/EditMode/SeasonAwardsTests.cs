using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public sealed class SeasonAwardsTests
    {
        static PlayerStatLine L(string id,string group,int apps,int goals,int assists,float rating,int cs=0,int saves=0,int minutes=0)
            =>new PlayerStatLine{id=id,name="J"+id,club="c",group=group,apps=apps,goals=goals,assists=assists,ratingSum=rating*apps,cleanSheets=cs,saves=saves,minutes=minutes==0?apps*80:minutes};
        static List<PlayerStatLine> Sample()=>new List<PlayerStatLine>{
            L("a","FW",30,22,4,7.1f),L("b","MF",32,6,15,7.4f),L("c","MF",25,3,2,7.9f),L("d","FW",12,5,1,7.8f),L("g1","GK",34,0,0,6.9f,cs:14,saves:90),L("g2","GK",34,0,0,7.2f,cs:9,saves:130),L("e","DF",5,0,0,9f)};
        [Test] public void EachAwardGoesToTheRightPlayer()
        {
            var awards=SeasonAwards.Compute(Sample(),id=>id=="d"?19:27);
            Assert.That(awards.First(a=>a.kind==AwardKind.TopScorer).playerId,Is.EqualTo("a"));
            Assert.That(awards.First(a=>a.kind==AwardKind.TopAssister).playerId,Is.EqualTo("b"));
            Assert.That(awards.First(a=>a.kind==AwardKind.PlayerOfTheSeason).playerId,Is.EqualTo("c"),"la note de 9 sur 5 matchs est inéligible");
            Assert.That(awards.First(a=>a.kind==AwardKind.YoungPlayer).playerId,Is.EqualTo("d"));
            Assert.That(awards.First(a=>a.kind==AwardKind.BestKeeper).playerId,Is.EqualTo("g1"));
        }
        [Test] public void NoYoungPlayerWithoutKnownAgesAndEmptyInputIsEmpty()
        {
            Assert.IsFalse(SeasonAwards.Compute(Sample(),null).Any(a=>a.kind==AwardKind.YoungPlayer));
            Assert.IsEmpty(SeasonAwards.Compute(null,null));Assert.IsEmpty(SeasonAwards.Compute(new List<PlayerStatLine>(),id=>20));
        }
        [Test] public void TiesFavourFewerMinutesThenIdentifier()
        {
            var tie=new List<PlayerStatLine>{L("z","FW",20,10,0,7f,minutes:1800),L("y","FW",20,10,0,7f,minutes:1500),L("x","FW",20,10,0,7f,minutes:1500)};
            Assert.That(SeasonAwards.Compute(tie,null).First(a=>a.kind==AwardKind.TopScorer).playerId,Is.EqualTo("x"));
        }
        [Test] public void TitlesAreGenericFrenchLabels()
        {
            foreach(AwardKind k in System.Enum.GetValues(typeof(AwardKind)))Assert.That(SeasonAwards.Title(k),Is.Not.Empty.And.Not.EqualTo(k.ToString()));
        }
    }
}
