using System.Reflection;
using NUnit.Framework;
using Touchline;

namespace Touchline.Tests
{
    // Sorties de geste : le suivi de frappe et la fin de célébration sont plus longs que la sortie ordinaire.
    public class ActionExitFadeTests
    {
        static float Const(string name)
        {
            var f=typeof(PlayerView).GetField(name,BindingFlags.NonPublic|BindingFlags.Static);
            Assert.NotNull(f,name);return (float)f.GetRawConstantValue();
        }
        [Test] public void StrikeFollowThroughOutlastsOrdinaryExit()=>Assert.Greater(Const("StrikeFadeOut"),Const("ActionFadeOut"));
        [Test] public void CelebrationFadeEndsWithinReactionWindow()=>Assert.LessOrEqual(Const("CelebrationFadeStart")+Const("CelebrationFadeLength"),3f+1e-4f);
    }
}
