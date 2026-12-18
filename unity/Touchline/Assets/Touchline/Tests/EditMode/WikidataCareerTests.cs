using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public sealed class WikidataCareerTests
    {
        [Test] public void PlayersWithoutTmIdUseTheWikidataKey()
        {
            Assert.AreEqual("77",RealCareerHistory.KeyOf(new PlayerData{id="a1",tmId="77"}));
            Assert.AreEqual("wd:a1",RealCareerHistory.KeyOf(new PlayerData{id="a1"}));
            Assert.IsNull(RealCareerHistory.KeyOf(null));
        }
        [Test] public void WikidataBlocksProvideBirthPlaceAndTransfers()
        {
            var h=new RealCareerHistory("P\t77\nB\tParis\tFrance\tPSG\nP\twd:a1\nB\tLyon\tFrance\t\nT\t2014-07-01\tOlympique Lyonnais\tAS Monaco\t0\tTransfer\n");
            var c=h.Find(RealCareerHistory.KeyOf(new PlayerData{id="a1"}));
            Assert.AreEqual("Lyon",c.birthPlace);Assert.AreEqual("France",c.birthCountry);Assert.AreEqual(1,c.transfers.Count);Assert.AreEqual("AS Monaco",c.transfers[0].to);
            Assert.AreEqual("Paris",h.Find(RealCareerHistory.KeyOf(new PlayerData{id="x",tmId="77"})).birthPlace);
            Assert.IsNull(h.Find(RealCareerHistory.KeyOf(new PlayerData{id="zz"})));
        }
    }
}
