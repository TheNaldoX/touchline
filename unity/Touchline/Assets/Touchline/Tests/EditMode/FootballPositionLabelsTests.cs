using NUnit.Framework;
using Touchline.Core;
namespace Touchline.Tests
{
 public class FootballPositionLabelsTests
 {
  static readonly string[] EnglishCodes={"CB","LB","RB","LWB","RWB","CDM","CM","LM","RM","CAM","LW","RW","ST","CF","GK","DM","AM","SS"};
  [Test] public void EveryKnownCodeMapsToFrenchShortAndLabel()
  {
   foreach(var code in FootballPositions.KnownCodes)
   {
    var s=FootballPositions.Short(code);var l=FootballPositions.Label(code);
    CollectionAssert.DoesNotContain(EnglishCodes,s,code+" -> "+s);CollectionAssert.DoesNotContain(EnglishCodes,l,code+" label "+l);
    Assert.AreEqual(s,FootballPositions.Short(s),"short idempotent "+code);Assert.AreEqual(l,FootballPositions.Label(s),"label of short "+code);
   }
  }
  [Test] public void ListsNeverExposeEnglishCodes()
  {
   var all=string.Join(" ",FootballPositions.CompactList(FootballPositions.KnownCodes)+" "+FootballPositions.List(FootballPositions.KnownCodes)).Split(' ','/');
   foreach(var t in all)CollectionAssert.DoesNotContain(EnglishCodes,t.Trim());
  }
 }
}
