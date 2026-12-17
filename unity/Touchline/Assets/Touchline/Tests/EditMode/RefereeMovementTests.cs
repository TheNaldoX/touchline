using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public sealed class RefereeMovementTests
    {
        [Test] public void StaysInsideTheLinesAndBelowTopSpeed()
        {
            var r=new RefereeMovement();float maxSpeed=0;var ball=new Point(0,0);
            for(int i=0;i<3000;i++){float t=i/30f;ball=new Point(60*(float)System.Math.Sin(t*.4f),40*(float)System.Math.Sin(t*.9f));r.Step(ball,new Point(1,0),1f/30);
                Assert.That(System.Math.Abs(r.position.x),Is.LessThanOrEqualTo(RefereeMovement.HalfLength+.5f));Assert.That(System.Math.Abs(r.position.z),Is.LessThanOrEqualTo(RefereeMovement.HalfWidth+.5f));
                maxSpeed=System.Math.Max(maxSpeed,r.velocity.Length);}
            Assert.That(maxSpeed,Is.LessThanOrEqualTo(RefereeMovement.MaxSpeed+.05f));
        }
        [Test] public void AccelerationIsBounded()
        {
            var r=new RefereeMovement();r.Step(new Point(0,0),new Point(),1f/30);var before=r.velocity;r.Step(new Point(40,20),new Point(),1f/30);
            Assert.That((r.velocity-before).Length,Is.LessThanOrEqualTo(RefereeMovement.Acceleration/30+1e-4f));
        }
        [Test] public void FacesTheBallAndStaysClearOfIt()
        {
            var r=new RefereeMovement();var ball=new Point(10,5);for(int i=0;i<600;i++)r.Step(ball,new Point(),1f/30);
            Assert.That(Point.Distance(r.position,ball),Is.GreaterThan(6));
            var look=ball-r.position;Assert.That(System.Math.Abs(r.angle-(float)System.Math.Atan2(look.x,look.z)),Is.LessThan(.05f));
        }
    }
}
