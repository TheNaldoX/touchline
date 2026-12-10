using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class TacticEffectTests
    {
        [Test] public void PressingCostsStaminaAndRestingBlockSavesIt()
        {
            Assert.AreEqual(1f,MatchSimulation.PressingFatigueFactor(.5f),1e-6f);
            Assert.Greater(MatchSimulation.PressingFatigueFactor(.8f),1.2f);
            Assert.Less(MatchSimulation.PressingFatigueFactor(.2f),.8f);
        }
        [Test] public void PressingTriggerKeepsNeutralDefaultAndRisesWithPressing()
        {
            Assert.AreEqual(-.5f,MatchSimulation.PressTriggerX(.5f),1e-4f);
            Assert.Greater(MatchSimulation.PressTriggerX(.8f),MatchSimulation.PressTriggerX(.2f));
        }
        [Test] public void RunsBehindFavourPaceAndHighLines()
        {
            Assert.AreEqual(1f,MatchSimulation.RunBehindRateFactor(70f,18.5f),1e-4f); // référence : effet moyen inchangé
            Assert.Greater(MatchSimulation.RunBehindRateFactor(90f,18.5f),MatchSimulation.RunBehindRateFactor(50f,18.5f));
            Assert.Greater(MatchSimulation.RunBehindRateFactor(70f,0f),MatchSimulation.RunBehindRateFactor(70f,35f)); // ligne haute : plus d'espace dans le dos
        }
        [Test] public void LineSettingMovesTheBackLineByTheNamedRange()
        {
            var low=new Tactic{line=.2f};var high=new Tactic{line=.8f};
            const int centreBack=2;
            float shift=high.Position(centreBack,false,0).x-low.Position(centreBack,false,0).x;
            Assert.AreEqual(.6f*Tactic.LineHeightRange,shift,.01f);
        }
        [Test] public void MentalityMovesTheBlockForwardWithTheBallByTheNamedRange()
        {
            var cautious=new Tactic{mentality=.2f};var bold=new Tactic{mentality=.8f};
            const int striker=6;
            float shift=bold.Position(striker,true,20).x-cautious.Position(striker,true,20).x;
            Assert.AreEqual(.6f*Tactic.MentalityDepthShift,shift,.01f);
            Assert.AreEqual(0f,bold.Position(striker,false,0).x-cautious.Position(striker,false,0).x,.01f); // sans ballon : la mentalité ne bouge pas le bloc
        }
        [Test] public void DirectnessAndTempoKeepTheirNeutralValuesAtDefault()
        {
            Assert.AreEqual(.24f,MatchSimulation.ForwardWeightBase+.5f*MatchSimulation.ForwardWeightPerDirectness,.005f);
            Assert.AreEqual(19.5f,MatchSimulation.PassSpeedBase+.5f*MatchSimulation.PassSpeedPerTempo,.01f);
        }
    }
}
