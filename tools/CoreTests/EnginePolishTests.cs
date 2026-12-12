using System;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class EnginePolishTests
    {
        [Test] public void ThirdManRunsIntoSpaceAheadOfAPressedReceiver()
        {
            var passer=new Point(10,0);var receiver=new Point(25,0);var runner=new Point(24,12);
            var o=MatchSimulation.ThirdManTarget(passer,receiver,runner,"support",80f,3f,8f,40f);
            Assert.IsTrue(o.HasValue);
            Assert.Greater(o.Value.x,receiver.x,"la course dépasse le receveur");
            Assert.Greater(o.Value.z,receiver.z,"du côté du coureur");
            Assert.LessOrEqual(o.Value.x,40f-.9f+.001f,"jamais au-delà de la ligne de hors-jeu");
        }
        [Test] public void ThirdManNeedsAPressedReceiverRoomAndAFreshRunner()
        {
            var passer=new Point(10,0);var receiver=new Point(25,0);var runner=new Point(24,12);
            Assert.IsFalse(MatchSimulation.ThirdManTarget(passer,receiver,runner,"support",80f,8f,8f,40f).HasValue,"receveur libre : pas de remise");
            Assert.IsFalse(MatchSimulation.ThirdManTarget(passer,receiver,runner,"support",80f,3f,2f,40f).HasValue,"cible occupée");
            Assert.IsFalse(MatchSimulation.ThirdManTarget(passer,receiver,runner,"defend",80f,3f,8f,40f).HasValue,"défenseur");
            Assert.IsFalse(MatchSimulation.ThirdManTarget(passer,receiver,runner,"support",30f,3f,8f,40f).HasValue,"épuisé");
            Assert.IsFalse(MatchSimulation.ThirdManTarget(passer,receiver,new Point(15,6),"support",80f,3f,8f,40f).HasValue,"coureur trop loin derrière");
            Assert.IsFalse(MatchSimulation.ThirdManTarget(passer,new Point(5,0),runner,"support",80f,3f,8f,40f).HasValue,"receveur trop bas");
        }
        [Test] public void StandingDuelBrakesHardOnlyWhileTheTackleRuns()
        {
            var tackler=new Actor{action="tackle",actionKind=MatchSimulation.StandingDuel,actionTime=MatchSimulation.TackleRecovery-.1f};
            Assert.AreEqual(MatchSimulation.StandingDuelRecoverBrake,MatchSimulation.StandingDuelAcceleration(tackler,6f),.001f);
            tackler.actionTime=MatchSimulation.TackleRecovery+.1f;
            Assert.AreEqual(Math.Max(6f,MatchSimulation.StandingDuelPrepareBrake),MatchSimulation.StandingDuelAcceleration(tackler,6f),.001f,"préparation : le contact garde la vitesse d'approche");
            tackler.actionTime=0;
            Assert.AreEqual(6f,MatchSimulation.StandingDuelAcceleration(tackler,6f),.001f,"action terminée : accélération normale");
            var poke=new Actor{action="tackle",actionKind=MatchSimulation.CarrierPressurePoke,actionTime=.3f};
            Assert.AreEqual(MatchSimulation.StandingDuelRecoverBrake,MatchSimulation.StandingDuelAcceleration(poke,6f),.001f,"chipé sous la pression : même freinage");
            var runner=new Actor{action="run",actionTime=.5f};
            Assert.AreEqual(6f,MatchSimulation.StandingDuelAcceleration(runner,6f),.001f);
            // Un sprinteur (8 m/s) s'arrête avant la fin de la préparation et du retrait du tacle.
            Assert.Less(8f/MatchSimulation.StandingDuelRecoverBrake,MatchSimulation.TackleRecovery);
        }
        [Test] public void ComposureOnlyMattersUnderPressureForShotAccuracy()
        {
            Assert.AreEqual(0f,MatchSimulation.ShotComposureAccuracyBonus(95f,8f),.0001f,"sans adversaire proche : aucun effet");
            Assert.AreEqual(0f,MatchSimulation.ShotComposureAccuracyBonus(MatchSimulation.ShotComposureReference,1f),.0001f);
            Assert.Greater(MatchSimulation.ShotComposureAccuracyBonus(80f,1.5f),MatchSimulation.ShotComposureAccuracyBonus(60f,1.5f));
            Assert.Greater(MatchSimulation.ShotComposureAccuracyBonus(80f,1f),MatchSimulation.ShotComposureAccuracyBonus(80f,3f),"plus la pression est forte, plus la lucidité compte");
            Assert.Less(MatchSimulation.ShotComposureAccuracyBonus(20f,1.5f),0f);
        }
        [Test] public void FreeKickModelFollowsTakerAccuracyAndKeeper()
        {
            Assert.Greater(MatchSimulation.FreeKickAccuracy(.4f,85f),MatchSimulation.FreeKickAccuracy(.4f,40f),"un bon tireur contourne mieux le mur");
            Assert.AreEqual(.4f,MatchSimulation.FreeKickAccuracy(.4f,90f),.0001f,"tireur d'élite : pas de mur qui gêne");
            Assert.Greater(MatchSimulation.FreeKickPlacement(80f,30f),MatchSimulation.FreeKickPlacement(80f,90f),"un grand gardien réduit la zone visée");
            Assert.Greater(MatchSimulation.FreeKickPlacement(85f,60f),MatchSimulation.FreeKickPlacement(45f,60f));
        }
    }
}
