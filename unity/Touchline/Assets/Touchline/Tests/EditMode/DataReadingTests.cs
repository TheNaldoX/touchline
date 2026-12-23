using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public sealed class DataReadingTests
    {
        [Test] public void TrendCountsMatchesWithMoreDanger()=>
            Assert.AreEqual("Plus de danger créé que concédé dans 2 sur 3 matchs (moyenne +0,50 xG par match).",DataReading.Trend(new[]{1f,1f,-.5f}));
        [Test] public void RatingsCompareRecentFormToAverage()
        {
            StringAssert.StartsWith("Note moyenne 6,5 sur 2 matchs",DataReading.Ratings(new[]{6f,7f}));
            StringAssert.StartsWith("Forme en hausse",DataReading.Ratings(new[]{5f,5f,5f,7f,7f,7f,7f,7f}));
            StringAssert.StartsWith("Forme en baisse",DataReading.Ratings(new[]{8f,8f,8f,6f,6f,6f,6f,6f}));
        }
        [Test] public void CurveAndPointsStayNeutralOnSmallGaps()
        {
            StringAssert.EndsWith("équilibrées.",DataReading.Curve(1.1f,1f));
            StringAssert.EndsWith("vous avez eu les meilleures occasions.",DataReading.Curve(2f,.5f));
            StringAssert.EndsWith("reflète le jeu.",DataReading.Points(7,6.4f));
            StringAssert.EndsWith("méritait.",DataReading.Points(3,7f));
        }
        [Test] public void XgTotalReadsTheRecentSlope()=>
            Assert.AreEqual("Écart cumulé +2,0 xG, en hausse sur les 2 matchs les plus récents.",DataReading.XgTotal(new[]{0f,1f,2f}));
        [Test] public void TraitsNameWhoIsAhead()=>
            Assert.AreEqual("L’adversaire est devant : vitesse. Vous êtes devant : discipline.",
                DataReading.Traits(new[]{("Vitesse",70f,60f),("Discipline",50f,70f),("Jeu aérien",60f,62f)}));
    }
}
