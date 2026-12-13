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
 [Test] public void RowListShowsMainPlusTwoAndSkipsCompetentPositions()
 {
  var p=new PlayerData{position="MIL",positions=new[]{"CAM","LM","CM","LW","CDM","CF","RM"},positionLevels="NAACCCC"};
  Assert.AreEqual("MOC / MG / MC",FootballPositions.RowList(p));
  p.positionLevels="NACCCCC";Assert.AreEqual("MOC / MG",FootballPositions.RowList(p));
  Assert.AreEqual(7,FootballPositions.CompactList(p.positions).Split('/').Length);
 }
 [Test] public void RowListNeverUsesEnglishCodes()
 {
  var p=new PlayerData{position="DEF",positions=new[]{"CB","LB","RB"}};
  Assert.AreEqual("DC / DG / DD",FootballPositions.RowList(p).Replace("/ ","/ "));
 }
 }
}
