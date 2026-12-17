using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class LocomotionSwingClearanceTests
    {
        [Test] public void PlantedOrSlowFootIsNotLifted()
        {
            Assert.That(LocomotionSwingClearance.Lift(0,.08f),Is.EqualTo(0));
            Assert.That(LocomotionSwingClearance.Lift(1.4f,.08f),Is.EqualTo(0));
        }
        [Test] public void FastLowSwingFootIsLiftedAndBounded()
        {
            float lift=LocomotionSwingClearance.Lift(6,.08f);
            Assert.That(lift,Is.EqualTo(LocomotionSwingClearance.MaxLiftMetres).Within(1e-6));
            Assert.That(LocomotionSwingClearance.Lift(3,.08f),Is.InRange(0.001f,LocomotionSwingClearance.MaxLiftMetres));
        }
        [Test] public void HighFootIsLeftAlone()
        {
            Assert.That(LocomotionSwingClearance.Lift(6,.25f),Is.EqualTo(0));
        }
        [Test] public void LiftIsContinuousInSpeedAndHeight()
        {
            float previous=0;for(float v=0;v<=7;v+=.05f){float l=LocomotionSwingClearance.Lift(v,.08f);Assert.That(l-previous,Is.LessThan(.004f));Assert.That(l,Is.GreaterThanOrEqualTo(previous));previous=l;}
            previous=LocomotionSwingClearance.Lift(6,.05f);for(float h=.05f;h<=.3f;h+=.01f){float l=LocomotionSwingClearance.Lift(6,h);Assert.That(l,Is.LessThanOrEqualTo(previous+1e-6f));previous=l;}
        }
    }
}
