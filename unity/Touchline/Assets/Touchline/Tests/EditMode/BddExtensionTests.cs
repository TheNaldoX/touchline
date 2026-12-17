using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // feat/bdd-extension : championnats ajoutés (Wikipédia 2026/27 + Transfermarkt), voir docs/open-data.md.
    public sealed class BddExtensionTests
    {
        static readonly string[] Added={"fra.3","sui.2","uae.1","tha.1","qat.1","gre.1","cze.1","cro.1","srb.1","ukr.1","isr.1","cyp.1","hun.1","mar.1","alg.1","tun.1","egy.1","par.1","bol.1","ven.1","ita.3a","ita.3b","ita.3c","esp.3a","esp.3b"};
        [Test] public void OnlyFirstDivisionsQualifyForEurope()
        {
            Assert.IsTrue(Career.IsTopDivision("fra.1"));Assert.IsFalse(Career.IsTopDivision("ita.3a"));Assert.IsFalse(Career.IsTopDivision("eng.4"));Assert.IsFalse(Career.IsTopDivision("sui.2"));
        }
        [Test] public void AddedLeaguesArePlayableWithCompleteSquadsAndProvenance()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var prov=JsonUtility.FromJson<DataProvenance>(Resources.Load<TextAsset>("Data/data-provenance").text);
            var provIds=prov.players.Select(p=>p.id).ToHashSet();
            foreach(var id in Added)
            {
                var league=db.leagues.Single(l=>l.id==id);Assert.IsFalse(league.scoutingOnly,id);
                var clubs=db.clubs.Where(c=>c.league==id).ToArray();Assert.GreaterOrEqual(clubs.Length,8,id);
                foreach(var c in clubs)
                {
                    var squad=db.Squad(c.id);Assert.GreaterOrEqual(squad.Count,c.id.StartsWith("wp-")?16:11,c.name);   // clubs EA existants : effectif EA conservé tel quelAssert.IsTrue(squad.Any(p=>p.Goalkeeper),c.name+" sans gardien");
                    Assert.IsTrue(squad.All(p=>provIds.Contains(p.id)),"provenance manquante : "+c.name);
                }
            }
            // Clubs créés : source Wikipédia ou Transfermarkt déclarée (aucun effectif inventé).
            foreach(var c in db.clubs.Where(c=>c.id.StartsWith("wp-")))StringAssert.Contains("Wikipédia",c.rosterSource,c.name);
        }
    }
}
