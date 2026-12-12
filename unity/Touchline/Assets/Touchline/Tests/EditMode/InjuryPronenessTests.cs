using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class InjuryPronenessTests
    {
        [Test] public void FactorIsNeutralWhenUnknownAndModestAtTheExtremes()
        {
            Assert.AreEqual(1f,InjuryProneness.Factor(0f));Assert.AreEqual(1f,InjuryProneness.Factor(-1f));Assert.AreEqual(1f,InjuryProneness.Factor((PlayerData)null));
            Assert.AreEqual(1f,InjuryProneness.Factor(1f),.0001f);                                            // 1,0 = moyenne Transfermarkt
            Assert.Greater(InjuryProneness.Factor(1.6f),1f);Assert.Less(InjuryProneness.Factor(.6f),1f);
            Assert.AreEqual(1f+InjuryProneness.Weight*.6f,InjuryProneness.Factor(1.6f),.0001f);
            Assert.LessOrEqual(InjuryProneness.Factor(1.6f),1.35f);Assert.GreaterOrEqual(InjuryProneness.Factor(.6f),.75f);   // effet modeste
            Assert.AreEqual(InjuryProneness.Factor(1.3f),InjuryProneness.Factor(new PlayerData{injuryProneness=1.3f}),.0001f);
        }
    }
}
