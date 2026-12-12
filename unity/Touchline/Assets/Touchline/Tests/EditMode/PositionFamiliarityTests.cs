using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class PositionFamiliarityTests
    {
        static PlayerData Build(string eaMain,string alts,string tm,string foot,string forced=null)
        {
            PositionFamiliarity.Assign(eaMain,alts.Split(new[]{' '},System.StringSplitOptions.RemoveEmptyEntries),tm,foot,forced,out var pos,out var lev);
            return new PlayerData{position=pos[0]=="LW"||pos[0]=="RW"||pos[0]=="ST"||pos[0]=="CF"?"ATT":"MIL",positions=pos,positionLevels=lev};
        }
        [Test] public void TransfermarktWingerOverridesEaWideMidfielder()
        {
            var p=Build("LM","LW CAM","Attack - Left Winger","Right");
            Assert.AreEqual("LW",p.positions[0]);Assert.AreEqual('N',p.Familiarity("LW"));
            Assert.AreEqual('A',p.Familiarity("LM"),"le poste principal EA devient alternatif accompli");
            Assert.AreEqual('A',p.Familiarity("CAM"));
        }
        [Test] public void EaMainIsUsedWhenTransfermarktHasOnlyTheLine()
        {
            var p=Build("CM","CDM","Midfield","Left");
            Assert.AreEqual("CM",p.positions[0]);Assert.AreEqual('A',p.Familiarity("CDM"));Assert.AreEqual('C',p.Familiarity("CAM"),"voisin direct de CM");
        }
        [Test] public void NeighboursAreCompetentAndNeverReplaceBetterLevels()
        {
            var p=Build("RB","RWB","Defender - Right-Back","Right");
            Assert.AreEqual('A',p.Familiarity("RWB"));Assert.AreEqual(p.positions.Length,p.positionLevels.Length);
            var q=Build("RB","","Defender - Right-Back","Right");Assert.AreEqual('C',q.Familiarity("RWB"));
        }
        [Test] public void FootChoosesTheFullBackSideOfACentreBack()
        {
            Assert.AreEqual('C',Build("CB","","Defender - Centre-Back","Left").Familiarity("LB"));
            Assert.AreEqual('\0',Build("CB","","Defender - Centre-Back","Left").Familiarity("RB"));
            Assert.AreEqual('C',Build("CB","","Defender - Centre-Back","Right").Familiarity("RB"));
        }
        [Test] public void GoalkeeperHasNoNeighbours()=>Assert.AreEqual(1,Build("GK","","Goalkeeper","Right").positions.Length);
        [Test] public void FitDecreasesWithFamiliarityAndStaysAboveSameLineFallback()
        {
            var p=Build("CM","CDM","Midfield","Right");
            Assert.AreEqual(PositionFamiliarity.FitNatural,p.Fit("CM"));Assert.AreEqual(PositionFamiliarity.FitAccomplished,p.Fit("DM"));Assert.AreEqual(PositionFamiliarity.FitCompetent,p.Fit("AM"));
            Assert.Greater(PositionFamiliarity.FitNatural,PositionFamiliarity.FitAccomplished);Assert.Greater(PositionFamiliarity.FitAccomplished,PositionFamiliarity.FitCompetent);
            Assert.Greater(PositionFamiliarity.FitCompetent,p.Fit("ST")+0.2f,"hors repertoire reste nettement pire");
            Assert.Greater(p.Fit("CM"),p.Fit("LM"));
        }
        [Test] public void LegacyPlayersWithoutLevelsKeepNaturalMainAndAccomplishedOthers()
        {
            var p=new PlayerData{position="MIL",positions=new[]{"CM","CDM"}};
            Assert.AreEqual('N',p.Familiarity("CM"));Assert.AreEqual('A',p.Familiarity("CDM"));Assert.AreEqual('\0',p.Familiarity("ST"));
        }
        [Test] public void CopyKeepsLevelsAndTheyRoundTripThroughJson()
        {
            var p=Build("LM","LW","Attack - Left Winger","Left");p.id="x";
            Assert.AreEqual(p.positionLevels,p.Copy().positionLevels);
            var back=UnityEngine.JsonUtility.FromJson<PlayerData>(UnityEngine.JsonUtility.ToJson(p));
            Assert.AreEqual(p.positionLevels,back.positionLevels);
        }
        [TestCase("Attack - Right Winger","RW")][TestCase("Defender - Left-Back","LB")][TestCase("Midfield - Defensive Midfield","CDM")][TestCase("Attack - Second Striker","CF")][TestCase("Goalkeeper","GK")][TestCase("Midfield","")][TestCase("","")]
        public void TransfermarktPositionMapping(string detailed,string code)=>Assert.AreEqual(code,PositionFamiliarity.FromTransfermarkt(detailed));
        [Test] public void AutomaticSelectionPrefersNaturalOverEquallyRatedSecondaryPosition()
        {
            var natural=new PlayerData{id="a",rating=80,fitness=100,position="DEF",positions=new[]{"RB"},positionLevels="N"};
            var versatile=new PlayerData{id="b",rating=80,fitness=100,position="MIL",positions=new[]{"CM","RB"},positionLevels="NA"};
            Assert.Greater(natural.rating*natural.Fit("RB"),versatile.rating*versatile.Fit("RB"));
            Assert.Greater(versatile.Fit("RB"),new PlayerData{position="MIL",positions=new[]{"CM"},positionLevels="N"}.Fit("RB"));
        }
    }
}
