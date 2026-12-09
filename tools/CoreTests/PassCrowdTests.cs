using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class PassCrowdTests
    {
        static Actor Opp(float x,float z)=>new Actor{side=1,slot=5,position=new Point(x,z)};
        [Test] public void ReceiverAloneOrWithOneMarkerCostsNothing()
        {
            var mate=new Actor{side=0,slot=8,position=new Point(10,0)};
            Assert.AreEqual(0,MatchSimulation.CrowdedReceiverCost(mate,new[]{mate,Opp(11,0)}));
        }
        [Test] public void EachExtraDefenderNearTheReceiverAddsThePenalty()
        {
            var mate=new Actor{side=0,slot=8,position=new Point(10,0)};
            var far=Opp(30,0);
            Assert.AreEqual(MatchSimulation.PassCrowdPenalty,MatchSimulation.CrowdedReceiverCost(mate,new[]{mate,Opp(11,0),Opp(9,1),far}),.001f);
            Assert.AreEqual(2*MatchSimulation.PassCrowdPenalty,MatchSimulation.CrowdedReceiverCost(mate,new[]{mate,Opp(11,0),Opp(9,1),Opp(10,2),far}),.001f);
        }
    }
}
