using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Un match sauvegardé puis restauré pendant un corner doit rester identique : le plan du corner (tiré au sort)
    // et les zones des défenseurs font partie de l'état sauvegardé, sinon le tirage est refait et la graine diverge.
    public class MatchSaveRestoreCornerTests
    {
        [Test, Category("Slow")] public void RestoringDuringACornerKeepsTheSameMatch()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);var clubs=db.clubs.Where(c=>c.playable).Take(2).ToArray();
            var career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);
            // Le tirage exact dépend de la trajectoire du moteur : on prend la première graine à partir de 751 qui amène un corner en première période.
            MatchSimulation sim=null;for(uint seed=751;seed<771;seed++){sim=MatchSimulation.Create(db,career,clubs[1].id,seed);while(!(sim.State.phase=="corner"&&!string.IsNullOrEmpty(sim.State.cornerPlan))&&!sim.State.halfTime)sim.Advance(.1);if(sim.State.phase=="corner")break;}
            // Restauration une fois le plan tiré (le premier pas de corner le tire), avant que le corner soit joué.
            Assert.AreEqual("corner",sim.State.phase,"Une des graines 751 à 770 doit amener un corner « mixte » en première période");
            var restored=new MatchSimulation(db,JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(sim.State)));
            for(int i=0;i<150;i++){sim.Advance(.1);restored.Advance(.1);}
            Assert.AreEqual(JsonUtility.ToJson(sim.State),JsonUtility.ToJson(restored.State));
        }
    }
}
