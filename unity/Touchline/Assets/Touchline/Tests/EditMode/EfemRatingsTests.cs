using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class EfemRatingsTests
    {
        static AttributeValue[] Attrs(float level,float gk=0)
        {
            var keys=new[]{"acceleration","pace","agility","jumpingReach","stamina","strength","aggression","balance","firstTouch","technique","composure","crossing","freekicks","dribbling","finishing",
                "heading","anticipation","positioning","marking","concentration","passing","vision","longshots","penalties","offTheBall","tackling","bravery","reflexes","oneVsOne","handling","kicking","throwing","commandOfArea"};
            return keys.Select(k=>new AttributeValue{key=k,value=(k=="finishing"||k=="longshots")?level+15:(k=="tackling"||k=="marking")?level-15:(k=="reflexes"||k=="handling")&&gk>0?gk:level}).ToArray();
        }
        [Test] public void RatingScaleIsMonotonicAndBounded()
        {
            Assert.Less(EfemRatings.ToRating(50),EfemRatings.ToRating(70));
            Assert.LessOrEqual(EfemRatings.ToRating(200),94);Assert.GreaterOrEqual(EfemRatings.ToRating(0),30);
            Assert.AreEqual(EfemRatings.RatingMean,EfemRatings.ToRating(EfemRatings.CaMean),1f);
        }
        [Test] public void MapsAttributesRelativeToAbility()
        {
            var p=new PlayerData{id="x",rating=50,position="ATT",age=25};
            Assert.IsTrue(EfemRatings.Apply(p,new EfemPlayer{id="x",ca=80,pa=85,left=5,right=18,attrs=Attrs(80)}));
            Assert.AreEqual(EfemRatings.ToRating(80),p.rating);Assert.GreaterOrEqual(p.potential,p.rating);
            Assert.Greater(p.Attribute("finishing"),p.Attribute("standingTackle")+20);
            Assert.AreEqual("Droit",p.preferredFoot);
            foreach(var k in new[]{"pac","sho","pas","dri","def","phy","gkReflexes","longPassing"})Assert.IsTrue(p.attributes.Any(a=>a.key==k),k);
            Assert.IsTrue(p.attributes.All(a=>a.value>=5&&a.value<=99));
        }
        [Test] public void GoalkeeperAttributesComeFromKeeperFields()
        {
            var p=new PlayerData{id="g",rating=50,position="GB",age=28};
            EfemRatings.Apply(p,new EfemPlayer{id="g",ca=75,pa=75,attrs=Attrs(40,gk:80)});
            Assert.Greater(p.Attribute("gkReflexes"),p.Attribute("finishing")-5+0);
            Assert.Greater(p.Attribute("gkHandling"),EfemRatings.ToRating(75)-1);
        }
        [Test] public void RejectsMissingOrSparseEfemData()
        {
            var p=new PlayerData{id="z",rating=61,position="DEF"};
            Assert.IsFalse(EfemRatings.Apply(p,new EfemPlayer{id="z",ca=0,attrs=Attrs(60)}));
            Assert.IsFalse(EfemRatings.Apply(p,new EfemPlayer{id="z",ca=70,attrs=new[]{new AttributeValue{key="pace",value=70}}}));
            Assert.AreEqual(61,p.rating);
        }
    }
}
