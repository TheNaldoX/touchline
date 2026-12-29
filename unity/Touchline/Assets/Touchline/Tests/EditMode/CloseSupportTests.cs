using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Soutien proche (MatchCloseSupport) : la destination d'un soutien se rapproche du porteur sans passer sous la distance de soutien.
    public class CloseSupportTests
    {
        [Test] public void FarTargetMovesTowardTheCarrierByAtMostThePull()
        {
            var carrier=new Point(0,0);var moved=MatchSimulation.CloseSupportTarget(carrier,new Point(20,0));
            Assert.AreEqual(20-MatchSimulation.CloseSupportPull,moved.x,.001f);Assert.AreEqual(0,moved.z,.001f);
        }
        [Test] public void TargetNeverComesCloserThanTheSupportRange()
        {
            var carrier=new Point(3,4);float just=MatchSimulation.CloseSupportRange+1;
            var moved=MatchSimulation.CloseSupportTarget(carrier,new Point(3,4+just));
            Assert.AreEqual(MatchSimulation.CloseSupportRange,Point.Distance(moved,carrier),.001f);
            var inside=new Point(3,4+MatchSimulation.CloseSupportRange-2);var same=MatchSimulation.CloseSupportTarget(carrier,inside);
            Assert.AreEqual(inside.x,same.x,.001f);Assert.AreEqual(inside.z,same.z,.001f);
        }
    }
}
