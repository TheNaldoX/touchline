using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    // Économie de batterie automatique et budgets des effets de rendu ajoutés (triangles, appels).
    public class BatteryAndEffectBudgetTests
    {
        [Test] public void LowBatteryOnBatterySwitchesToEconomyAndRemembersTheSetting()
        {
            int q=BatterySaver.Decide(2,-1,.10f,false,true,out var saving,out var restore);
            Assert.AreEqual(BatterySaver.EconomyQuality,q);Assert.IsTrue(saving);Assert.IsFalse(restore);
        }
        [Test] public void ChargingOrRecoveredBatteryRestoresTheSavedQualityWithHysteresis()
        {
            Assert.AreEqual(BatterySaver.EconomyQuality,BatterySaver.Decide(0,2,.20f,false,true,out var saving,out var restore),"Entre les deux seuils : on reste en économie");Assert.IsTrue(saving);Assert.IsFalse(restore);
            Assert.AreEqual(2,BatterySaver.Decide(0,2,.35f,false,true,out saving,out restore));Assert.IsTrue(restore);Assert.IsFalse(saving);
            Assert.AreEqual(2,BatterySaver.Decide(0,2,.10f,true,true,out saving,out restore),"En charge : réglage rétabli");Assert.IsTrue(restore);
        }
        [Test] public void SaverStaysOutOfTheWayWhenDisabledUnknownOrAlreadyEconomy()
        {
            Assert.AreEqual(2,BatterySaver.Decide(2,-1,.05f,false,false,out _,out _),"Désactivé");
            Assert.AreEqual(2,BatterySaver.Decide(2,-1,-1f,false,true,out _,out _),"Niveau inconnu (éditeur)");
            Assert.AreEqual(0,BatterySaver.Decide(0,-1,.05f,false,true,out var saving,out _));Assert.IsFalse(saving,"Déjà en économie : rien à mémoriser");
            Assert.AreEqual(1,BatterySaver.Decide(2,1,.5f,false,false,out saving,out var restore));Assert.IsTrue(restore,"Option coupée pendant l'économie : réglage rétabli");
        }
        [Test] public void FloodlightShaftsAndCloudDomeStayWithinTriangleBudget()
        {
            var dome=StadiumSky.Dome();try{Assert.Less(dome.triangles.Length/3,4000,"Dôme de nuages (un appel de rendu)");}finally{Object.DestroyImmediate(dome);}
            Assert.LessOrEqual(4*NightLightShafts.Sides*2,100,"Rayons : 4 cônes, moins de 100 triangles");
            Assert.LessOrEqual(NightFlashes.Count*2,128,"Flashs : un quadrilatère par appareil, moins de 128 triangles");
        }
    }
}
