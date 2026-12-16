using NUnit.Framework;
using System.Linq;
using Touchline.Core;

namespace Touchline.Tests
{
    public class StadiumPlanTests
    {
        [TestCase(0,0L,0)][TestCase(9000,0L,0)][TestCase(20000,1000000L,1)][TestCase(40000,1000000L,2)][TestCase(80000,1000000L,3)]
        [TestCase(0,500000000L,3)][TestCase(0,30000000L,2)][TestCase(0,2000000L,0)]
        public void TierFollowsCapacityThenRevenue(int capacity,long revenue,int tier)=>Assert.AreEqual(tier,StadiumPlan.Tier(capacity,revenue));
        [Test] public void ReputationLiftsOneTierAtMostAndNeverLowers()
        {
            Assert.AreEqual(1,StadiumPlan.Tier(10000,900000000L));  // petite enceinte, tres gros club : +1 seulement
            Assert.AreEqual(3,StadiumPlan.Tier(80000,1000000L));    // grande enceinte, petit club : la capacite garde son palier
        }
        [Test] public void BowlVariantGrowsWithTier()
        {
            Assert.AreEqual("petit",StadiumPlan.BowlVariant(0));Assert.AreEqual("petit",StadiumPlan.BowlVariant(1));
            Assert.AreEqual("moyen",StadiumPlan.BowlVariant(2));Assert.AreEqual("grand",StadiumPlan.BowlVariant(3));
            Assert.AreEqual("grand",StadiumPlan.BowlVariant(9));Assert.AreEqual("petit",StadiumPlan.BowlVariant(-1)); // hors bornes : variante extrême
        }
        [Test] public void BiggerTiersNeverRemoveModules()
        {
            for(int t=1;t<StadiumPlan.TierCount;t++){var lower=StadiumPlan.Placements(t-1).Select(p=>p.module).Distinct();var upper=StadiumPlan.Placements(t).Select(p=>p.module).Distinct();
                Assert.IsTrue(lower.All(m=>upper.Contains(m)||(m=="RoofOpen"&&upper.Contains("RoofCantilever"))),"tier "+t);
                Assert.Greater(StadiumPlan.Placements(t).Count,StadiumPlan.Placements(t-1).Count);}
        }
        [Test] public void OutwardDirectionsAreUnitAndPointAwayFromThePitch()
        {
            foreach(var p in StadiumPlan.Placements(3)){
                Assert.AreEqual(1f,p.outX*p.outX+p.outZ*p.outZ,1e-4f,p.module);
                Assert.GreaterOrEqual(p.x*p.outX+p.z*p.outZ,-1e-3f,p.module+" doit regarder vers le terrain");
            }
        }
    }
}
