using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    public sealed class LocomotionTurnLeanTests
    {
        static float Run(int fps,float speed,float yawRateRad,float seconds)
        {
            var lean=new LocomotionTurnLean();float angle=0,clock=0;lean.Sample(angle,speed,1f/fps,true,clock,true);float value=0;
            for(int i=0;i<(int)(seconds*fps);i++){angle+=yawRateRad/fps;clock+=1f/fps;value=lean.Sample(angle,speed,1f/fps,true,clock);}
            return value;
        }
        [Test] public void LeansTowardTheInsideOfTheTurnAndIsBounded()
        {
            float right=Run(60,6,2,1.5f),left=Run(60,6,-2,1.5f);
            Assert.That(right,Is.GreaterThan(5));Assert.That(left,Is.EqualTo(-right).Within(1e-3));
            Assert.That(Run(60,9,6,1.5f),Is.EqualTo(LocomotionTurnLean.MaxLeanDegrees).Within(1e-3));
        }
        [Test] public void StraightRunAndSlowPivotDoNotLean()
        {
            Assert.That(Run(60,6,0,1),Is.EqualTo(0).Within(1e-4));
            Assert.That(Run(60,.5f,4,1),Is.EqualTo(0).Within(1e-4));
        }
        [Test] public void ResponseIsIndependentOfRefreshRate([Values(30,120)] int fps)
        {
            Assert.That(Run(fps,6,2,1.5f),Is.EqualTo(Run(60,6,2,1.5f)).Within(.35f));
        }
        [Test] public void WrapAroundOfTheHeadingIsNotAJump()
        {
            var lean=new LocomotionTurnLean();lean.Sample(3.1f,6,1f/60,true,0,true);
            float v=lean.Sample(-3.1f,6,1f/60,true,1f/60);Assert.That(Mathf.Abs(v),Is.LessThan(LocomotionTurnLean.MaxLeanDegrees));
        }
        [Test] public void CelebrationVariantsAreAllReachable()
        {
            Assert.That(PlayerView.CelebrationVariants,Is.EqualTo(5));
        }
    }
}
