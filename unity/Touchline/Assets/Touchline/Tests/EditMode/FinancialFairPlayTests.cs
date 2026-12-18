using System.Collections.Generic;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public sealed class FinancialFairPlayTests
    {
        static FairPlaySeason S(int y,long revenue,long cost,long result)=>new FairPlaySeason{year=y,revenue=revenue,squadCost=cost,result=result};
        [Test] public void HealthyClubIsCompliantWithAFreeSpendingCap()
        {
            var v=FinancialFairPlay.Evaluate(new List<FairPlaySeason>{S(1,100000000,55000000,4000000),S(2,100000000,56000000,2000000)});
            Assert.That(v.level,Is.EqualTo(FairPlayLevel.Compliant));Assert.That(v.transferNetSpendCap,Is.GreaterThan(0));Assert.That(v.pointsDeduction,Is.EqualTo(0));
        }
        [Test] public void HighSquadCostRatioWarnsThenRestrictsPurchases()
        {
            var warn=FinancialFairPlay.Evaluate(new List<FairPlaySeason>{S(1,100000000,75000000,0)});
            Assert.That(warn.level,Is.EqualTo(FairPlayLevel.Warning));
            var restricted=FinancialFairPlay.Evaluate(new List<FairPlaySeason>{S(1,100000000,90000000,0)});
            Assert.That(restricted.level,Is.EqualTo(FairPlayLevel.Restricted));Assert.That(restricted.transferNetSpendCap,Is.EqualTo(0));
        }
        [Test] public void LargeCumulativeLossRestrictsAndBothBreachesDeductPoints()
        {
            var losses=FinancialFairPlay.Evaluate(new List<FairPlaySeason>{S(1,100000000,60000000,-20000000),S(2,100000000,60000000,-20000000),S(3,100000000,60000000,-15000000)});
            Assert.That(losses.level,Is.EqualTo(FairPlayLevel.Restricted));
            var both=FinancialFairPlay.Evaluate(new List<FairPlaySeason>{S(1,100000000,90000000,-30000000),S(2,100000000,90000000,-30000000)});
            Assert.That(both.level,Is.EqualTo(FairPlayLevel.Sanctioned));Assert.That(both.pointsDeduction,Is.InRange(3,FinancialFairPlay.MaxPointsDeduction));
        }
        [Test] public void OnlyTheLastThreeSeasonsCount()
        {
            var v=FinancialFairPlay.Evaluate(new List<FairPlaySeason>{S(1,100000000,60000000,-90000000),S(2,100000000,55000000,5000000),S(3,100000000,55000000,5000000),S(4,100000000,55000000,5000000)});
            Assert.That(v.cumulativeLoss,Is.EqualTo(0));Assert.That(v.level,Is.EqualTo(FairPlayLevel.Compliant));
        }
        [Test] public void SpendingRespectsTheCapAndSalesAlwaysPass()
        {
            var v=FinancialFairPlay.Evaluate(new List<FairPlaySeason>{S(1,100000000,55000000,0)});
            Assert.IsTrue(FinancialFairPlay.AllowsSpend(v,0,v.transferNetSpendCap));Assert.IsFalse(FinancialFairPlay.AllowsSpend(v,0,v.transferNetSpendCap+1));
            Assert.IsTrue(FinancialFairPlay.AllowsSpend(v,v.transferNetSpendCap,-5000000));
        }
        [Test] public void EmptyHistoryAndZeroRevenueAreHandled()
        {
            Assert.That(FinancialFairPlay.Evaluate(null).level,Is.EqualTo(FairPlayLevel.Compliant));
            Assert.That(FinancialFairPlay.Evaluate(new List<FairPlaySeason>{S(1,0,1000,0)}).level,Is.EqualTo(FairPlayLevel.Restricted));
        }
    }
}
