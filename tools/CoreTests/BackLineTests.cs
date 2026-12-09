using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class BackLineTests
    {
        [Test] public void FreeDefendersHoldACommonLineBehindTheDeepestOne()
        {
            const float deepest=-30f; // m, repère de l'équipe : le défenseur le plus bas
            float lineCap=MatchSimulation.DefensiveDepthCap(deepest,25f);
            Assert.AreEqual(deepest+MatchSimulation.BackLineMaxSpread,lineCap,.001f);
            float midCap=MatchSimulation.DefensiveDepthCap(deepest,50f);
            Assert.AreEqual(deepest+MatchSimulation.DefensiveBlockMaxDepth,midCap,.001f);
            Assert.Greater(MatchSimulation.DefensiveDepthCap(deepest,80f),50f); // les attaquants ne sont pas bornés
            // La ligne suit le défenseur le plus bas quand il recule.
            Assert.Less(MatchSimulation.DefensiveDepthCap(-40f,25f),lineCap);
        }
    }
}
