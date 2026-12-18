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
            var sim=MatchSimulation.Create(db,career,clubs[1].id,751);
            // Restauration une fois le plan tiré (le premier pas de corner le tire), avant que le corner soit joué.
            while(!(sim.State.phase=="corner"&&!string.IsNullOrEmpty(sim.State.cornerPlan))&&!sim.State.halfTime)sim.Advance(.1);
            Assert.AreEqual("corner",sim.State.phase,"La graine 751 doit amener un corner « mixte » en première période");
            var restored=new MatchSimulation(db,JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(sim.State)));
            for(int i=0;i<150;i++){sim.Advance(.1);restored.Advance(.1);}
            Assert.AreEqual(JsonUtility.ToJson(sim.State),JsonUtility.ToJson(restored.State));
        }
    }
}
