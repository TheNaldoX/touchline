using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class BoxMarkingTests
    {
        [Test] public void EachAttackerInTheBoxGetsADistinctDefender()
        {
            // Both defenders are close to the first attacker: the farther one must still take the second attacker, not double-mark. The defender must still take the second attacker.
            var defenders=new[]{new Point(48,0),new Point(47,1)};
            var attackers=new[]{new Point(44,0),new Point(38,6)};
            var marks=MatchSimulation.PairMarkers(defenders,attackers,MatchSimulation.BoxMarkMaxPairDistance);
            Assert.AreEqual(1,marks[0]);
            Assert.AreEqual(0,marks[1]);
        }
        [Test] public void NoDefenderIsPairedBeyondTheMaximumDistance()
        {
            var marks=MatchSimulation.PairMarkers(new[]{new Point(50,0)},new[]{new Point(20,0)},MatchSimulation.BoxMarkMaxPairDistance);
            Assert.AreEqual(-1,marks[0]);
        }
    }
}
