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
        public void OverhitCrossClearsTheCrossbar()
        {
            const float crossbar=2.44f; // m
            Assert.Greater(MatchSimulation.CrossEndHeight(true,false,true),crossbar,"un centre trop long passe au-dessus du but au lieu d'y entrer sans tir");
            Assert.Less(MatchSimulation.CrossEndHeight(true,false,false),crossbar,"un centre aérien normal reste jouable de la tête");
            Assert.AreEqual(MatchSimulation.GroundPassEndHeight,MatchSimulation.CrossEndHeight(true,true,true),1e-5,"centre à ras de terre");
            Assert.AreEqual(MatchSimulation.GroundPassEndHeight,MatchSimulation.CrossEndHeight(false,false,false),1e-5);
        }

        [Test]
        public void OverhitCrossEndsBehindTheGoalLine()
        {
            const float goalExit=52.5f+.11f; // m : ligne de but + rayon du ballon (BallPhysics.GoalExit)
            Assert.Greater(MatchSimulation.CrossEndLine,goalExit,"arrêté devant la ligne, il retombait dans le but en poursuivant sa course latérale");
            Assert.LessOrEqual(MatchSimulation.CrossEndLine+MatchSimulation.CrossOverhitDepth,54f,"dans la limite de fin de passe");
        }

        [Test]
        public void KeeperQualityGapOnlyPartlyChangesSaves()
        {
            Assert.AreEqual(MatchSimulation.KeeperSavePivot,MatchSimulation.KeeperSaveSkill(MatchSimulation.KeeperSavePivot),1e-4);
            float gap=MatchSimulation.KeeperSaveSkill(88)-MatchSimulation.KeeperSaveSkill(58);
            Assert.Greater(gap,0,"le meilleur gardien garde un avantage");Assert.AreEqual(30*MatchSimulation.KeeperSaveSensitivity,gap,1e-3);
            Assert.Greater(MatchSimulation.KeeperReactionTime(MatchSimulation.KeeperSaveSkill(58))-MatchSimulation.KeeperReactionTime(MatchSimulation.KeeperSaveSkill(88)),0);
        }

        [Test]
        public void FinishingGapOnlyPartlyChangesShotExecution()
        {
            Assert.AreEqual(MatchSimulation.ShotExecutionPivot,MatchSimulation.ShotExecutionSkill(MatchSimulation.ShotExecutionPivot),1e-4);
            float gap=MatchSimulation.ShotExecutionSkill(90)-MatchSimulation.ShotExecutionSkill(50);
            Assert.Greater(gap,0,"le meilleur finisseur garde un avantage");
            Assert.AreEqual(40*MatchSimulation.ShotExecutionSensitivity,gap,1e-3);Assert.Less(gap,20,"l'écart de 40 points est au moins divisé par deux");
        }

        [Test]
        public void PlayersInTheShotCorridorDelayTheKeeper()
        {
            var from=new Point(30,0);var end=new Point(53.4f,1);var keeper=new Point(51,0);
            Assert.AreEqual(0,MatchSimulation.KeeperScreenDelay(from,end,keeper,new Point[0]),1e-5);
            Assert.AreEqual(0,MatchSimulation.KeeperScreenDelay(from,end,keeper,new[]{new Point(40,8),new Point(30.5f,0),new Point(52.5f,.9f)}),1e-5,"hors couloir, collé au tireur ou derrière le gardien");
            Assert.AreEqual(2*MatchSimulation.ScreenDelayPerPlayer,MatchSimulation.KeeperScreenDelay(from,end,keeper,new[]{new Point(38,.5f),new Point(45,.2f),new Point(40,8)}),1e-5);
            var crowd=new[]{new Point(35,0),new Point(38,.3f),new Point(41,.4f),new Point(44,.5f),new Point(47,.6f)};
            Assert.AreEqual(MatchSimulation.ScreenMaxPlayers*MatchSimulation.ScreenDelayPerPlayer,MatchSimulation.KeeperScreenDelay(from,end,keeper,crowd),1e-5,"plafond");
        }

        [Test]
        public void DistantShotsAreStruckHarder()
        {
            Assert.AreEqual(1f,MatchSimulation.DistantShotSpeedFactor(8),1e-5);Assert.AreEqual(1f,MatchSimulation.DistantShotSpeedFactor(MatchSimulation.DistantShotNear),1e-5);
            Assert.Greater(MatchSimulation.DistantShotSpeedFactor(22),MatchSimulation.DistantShotSpeedFactor(18));
            Assert.AreEqual(1+MatchSimulation.DistantShotSpeedGain,MatchSimulation.DistantShotSpeedFactor(32),1e-5);
            Assert.AreEqual(0,MatchSimulation.DistantShotReadDelayFor(10),1e-5,"de près, le gardien lit la frappe normalement");
            Assert.Greater(MatchSimulation.DistantShotReadDelayFor(24),MatchSimulation.DistantShotReadDelayFor(18));Assert.AreEqual(MatchSimulation.DistantShotReadDelay,MatchSimulation.DistantShotReadDelayFor(30),1e-5);
        }

        [Test]
        public void KeeperReactionFollowsReflexesAboveItsFloor()
        {
            Assert.AreEqual(MatchSimulation.KeeperReactionReference,MatchSimulation.KeeperReactionTime(MatchSimulation.KeeperReactionReferenceReflexes),1e-5);
            Assert.Greater(MatchSimulation.KeeperReactionTime(55),MatchSimulation.KeeperReactionTime(85));
            Assert.AreEqual(.14f+(100-60)*.002f,MatchSimulation.KeeperReactionTime(60),1e-5,"même valeur que la formule précédente");
            Assert.GreaterOrEqual(MatchSimulation.KeeperReactionTime(99),MatchSimulation.KeeperReactionFloor);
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
