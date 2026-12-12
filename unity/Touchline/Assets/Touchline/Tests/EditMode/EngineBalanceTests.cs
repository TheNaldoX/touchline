using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Équilibre du moteur : qualité des têtes (centreur, duel aérien), placement selon la finition, jeu axial à largeur étroite, forme du jour.
    public sealed class EngineBalanceTests
    {
        [Test]
        public void HeaderQualityDropsWithPoorDeliveryAndNarrowDuel()
        {
            float clean=MatchSimulation.HeaderContactQuality(0,MatchSimulation.AerialFreeMargin);
            Assert.AreEqual(1f,clean,1e-4,"livraison parfaite, tête libre : aucune perte");
            float poorCrosser=MatchSimulation.HeaderContactQuality(6,MatchSimulation.AerialFreeMargin);
            float narrowDuel=MatchSimulation.HeaderContactQuality(0,0);
            Assert.Less(poorCrosser,clean,"un mauvais centre gêne la tête");
            Assert.Less(narrowDuel,clean,"un duel gagné de justesse gêne la tête");
            Assert.Less(MatchSimulation.HeaderContactQuality(6,0),System.Math.Min(poorCrosser,narrowDuel));
            Assert.Greater(MatchSimulation.HeaderContactQuality(6,0),.3f,"la tête reste possible");
        }

        [Test]
        public void BetterFinishersPlaceShotsTowardsTheCorners()
        {
            Assert.Greater(MatchSimulation.ShotSpreadExponentFor(40),MatchSimulation.ShotSpreadExponentFor(85));
            Assert.AreEqual(MatchSimulation.ShotSpreadExponentFor(35),MatchSimulation.ShotSpreadExponentPoor,1e-4);
            Assert.AreEqual(MatchSimulation.ShotSpreadExponentFor(99),MatchSimulation.ShotSpreadExponentElite,1e-4);
        }

        [Test]
        public void NarrowPlayRewardsCentralCombinationsOnly()
        {
            float narrow=MatchSimulation.CentralCombinationBonus(.2f,25,3);
            Assert.Greater(narrow,0);
            Assert.AreEqual(0,MatchSimulation.CentralCombinationBonus(.5f,25,3),1e-5,"neutre à largeur 0,5");
            Assert.AreEqual(0,MatchSimulation.CentralCombinationBonus(.8f,25,3),1e-5,"aucun bonus axial à largeur large");
            Assert.AreEqual(0,MatchSimulation.CentralCombinationBonus(.2f,25,18),1e-5,"un partenaire sur l'aile n'est pas une combinaison axiale");
            Assert.AreEqual(0,MatchSimulation.CentralCombinationBonus(.2f,2,3),1e-5,"seulement dans la moitié adverse");
            Assert.Greater(MatchSimulation.CentralCombinationBonus(0f,25,3),narrow);
        }

        [Test]
        public void MatchDayFormLeavesRoomForUpsets()
        {
            Assert.GreaterOrEqual(MatchSimulation.MatchFormSpread,.05f);
        }
    }
}
