using NUnit.Framework;
using Touchline.Analysis;

namespace Touchline.Tests
{
    public class StrengthBucketTests
    {
        [TestCase(0f,0)][TestCase(2.99f,0)][TestCase(3f,1)][TestCase(-5.9f,1)][TestCase(6f,2)][TestCase(-9.9f,2)][TestCase(10f,3)][TestCase(-25f,3)]
        public void GapFallsInExpectedBucket(float gap,int bucket)=>Assert.AreEqual(bucket,StrengthBuckets.Index(gap));
        [Test] public void FavouriteResultFollowsStrongerSide()
        {
            Assert.AreEqual(1,StrengthBuckets.FavouriteResult(4f,2,1));   // domicile favori, il gagne
            Assert.AreEqual(-1,StrengthBuckets.FavouriteResult(-4f,2,1)); // extérieur favori, il perd
            Assert.AreEqual(1,StrengthBuckets.FavouriteResult(-4f,0,3));
            Assert.AreEqual(0,StrengthBuckets.FavouriteResult(7f,1,1));
        }
    }
}
