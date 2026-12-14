using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Choix des effets météo de la scène 3D selon MatchWeather (Core/Original/MatchWeatherLook).
    public sealed class MatchWeatherLookTests
    {
        static MatchWeather W(string kind,string pitch="sec",float wind=3)=>new MatchWeather{kind=kind,pitch=pitch,wind=wind};

        [Test] public void ClearOrMissingOrDisabledWeatherKeepsUsualLook()
        {
            Assert.IsTrue(MatchWeatherLook.For(W("clear")).IsNeutral);
            Assert.IsTrue(MatchWeatherLook.For(null).IsNeutral);
            Assert.IsTrue(MatchWeatherLook.For(W("storm","lourd",12),enabled:false).IsNeutral);
        }
        [Test] public void RainFallsOnlyWhenItRainsAndStormIsDenser()
        {
            foreach(var kind in new[]{"clear","cloudy","wind","heat","cold"})Assert.AreEqual(0f,MatchWeatherLook.For(W(kind)).rain,kind);
            var rain=MatchWeatherLook.For(W("rain","humide"));var storm=MatchWeatherLook.For(W("storm","lourd",9));
            Assert.Greater(rain.rain,0f);Assert.Greater(storm.rain,rain.rain);Assert.Greater(storm.overcast,rain.overcast-1e-4f);
            Assert.Greater(rain.wetness,0f);Assert.Greater(storm.wetness,rain.wetness);
        }
        [Test] public void CloudsPitchAndWindDriveTheirOwnEffects()
        {
            Assert.Greater(MatchWeatherLook.For(W("cloudy")).overcast,MatchWeatherLook.For(W("wind")).overcast);
            Assert.AreEqual(0f,MatchWeatherLook.For(W("cloudy")).wetness);
            Assert.AreEqual(1f,MatchWeatherLook.For(W("cold","gelé")).frost);Assert.Greater(MatchWeatherLook.For(W("cold")).haze,0f);
            Assert.AreEqual(0f,MatchWeatherLook.For(W("rain","humide",2)).slant);
            Assert.Greater(MatchWeatherLook.For(W("rain","humide",8)).slant,0f);
            Assert.LessOrEqual(MatchWeatherLook.For(W("storm","lourd",40)).slant,MatchWeatherLook.MaxSlant);
        }
        [Test] public void EveryGeneratedForecastGivesBoundedEffects()
        {
            foreach(var c in new[]{"Angleterre","Espagne","Russie","Qatar"})for(uint s=1;s<=80;s++)
            {
                var look=MatchWeatherLook.For(MatchWeather.For(c,new System.DateTime(2026,1,1).AddDays(s*4),s));
                foreach(var v in new[]{look.overcast,look.rain,look.wetness,look.frost,look.haze})Assert.That(v,Is.InRange(0f,1f));
            }
        }
    }
}
