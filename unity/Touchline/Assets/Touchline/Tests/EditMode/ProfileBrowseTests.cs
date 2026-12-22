using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class ProfileBrowseTests
    {
        [Test] public void OldTabNamesOpenTheMergedTab()
        {
            Assert.AreEqual(ProfileBrowse.Overview,ProfileBrowse.Tab(null));
            Assert.AreEqual(ProfileBrowse.Overview,ProfileBrowse.Tab("Progression"));
            Assert.AreEqual(ProfileBrowse.Season,ProfileBrowse.Tab("Statistiques"));
            Assert.AreEqual(ProfileBrowse.Season,ProfileBrowse.Tab("Notes"));
            Assert.AreEqual(ProfileBrowse.Contract,ProfileBrowse.Tab("Relations"));
            Assert.AreEqual(ProfileBrowse.Sources,ProfileBrowse.Tab(ProfileBrowse.Sources));
        }
        [Test] public void NeighbourStopsAtBothEnds()
        {
            var ids=new[]{"a","b","c"};
            Assert.AreEqual("c",ProfileBrowse.Neighbour(ids,"b",1));
            Assert.AreEqual("a",ProfileBrowse.Neighbour(ids,"b",-1));
            Assert.IsNull(ProfileBrowse.Neighbour(ids,"a",-1));
            Assert.IsNull(ProfileBrowse.Neighbour(ids,"c",1));
            Assert.IsNull(ProfileBrowse.Neighbour(ids,"z",1));
            Assert.IsNull(ProfileBrowse.Neighbour(null,"a",1));
        }
    }
}
