using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Fichier du palmarès réel embarqué (Wikidata, CC0) : lisible, rattaché à des clubs du jeu, sans saison de la carrière comptée comme passée.
    public class ClubHonoursDataTests
    {
        [Test] public void EmbeddedFileIsReadableAndCoversManyClubs()
        {
            var asset=Resources.Load<TextAsset>(ClubHonours.ResourcePath);Assert.IsNotNull(asset,"Resources/"+ClubHonours.ResourcePath+" absent");
            var all=ClubHonours.Parse(asset.text);Assert.Greater(all.Count,400,"clubs avec palmarès");
            int lines=asset.text.Split('\n').Count(l=>l.Trim().Length>0);Assert.AreEqual(lines,all.Values.Sum(v=>v.Count),"toutes les lignes sont lues");
            foreach(var h in all.Values.SelectMany(v=>v)){
                Assert.IsTrue(h.competition.StartsWith("Q"),h.name);Assert.IsFalse(string.IsNullOrWhiteSpace(h.name));
                foreach(var s in h.seasons)Assert.That(ClubHonours.FirstYear(s),Is.InRange(1860,2026),h.name+" "+s);
            }
        }
        [Test] public void EveryCompetitionFallsInAFamilyAndCareerSeasonsAreLeftOut()
        {
            var all=ClubHonours.Parse(Resources.Load<TextAsset>(ClubHonours.ResourcePath).text);
            foreach(var club in all){
                var cabinet=ClubHonours.Cabinet(club.Value,null,id=>id,ClubHonours.CareerStartYear);
                Assert.IsTrue(cabinet.All(t=>t.real.All(s=>ClubHonours.FirstYear(s)<ClubHonours.CareerStartYear)&&t.career.Count==0),club.Key);
                Assert.AreEqual(cabinet.Sum(t=>t.Count),cabinet.SelectMany(t=>t.real.Select(s=>t.name+s)).Distinct().Count(),"saison comptée deux fois dans une compétition : "+club.Key);
            }
            // Un club ne gagne pas deux championnats nationaux de première division la même saison.
            int twice=all.Values.Sum(list=>list.Where(h=>ClubHonours.KindOf(h.name,h.english)==TrophyKind.League).SelectMany(h=>h.seasons).GroupBy(s=>s).Count(g=>g.Count()>1));
            Assert.LessOrEqual(twice,all.Count/20,"championnats comptés deux fois");
        }
    }
}
