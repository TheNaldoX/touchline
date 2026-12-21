using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Refonte de l'interface : aucune page perdue dans les menus, pronostic d'avant-match cohérent.
    public class InterfaceRedesignTests
    {
        // Pages servies par TouchlineApp.Build (la page par défaut « Club » est l'accueil).
        static readonly string[] Pages={"Club","Staff et délégation","Calendrier","Recrutement","Formation","Équipes","Vie du match","Fins de contrat","Finances","Direction","Vestiaire","Statistiques","Données","Presse","Carrière","Sélection","Histoire du club","Réglages","Effectif","Tactique","Match","Messages","Santé","Infrastructures","Coulisses","Changer de club","Réseaux","Succès"};

        [Test] public void EveryPageAppearsExactlyOnceInTheSideMenu()
        {
            var all=MenuCatalog.AllPages.ToList();
            CollectionAssert.AreEquivalent(Pages,all);
            Assert.AreEqual(all.Count,all.Distinct().Count());
        }

        [Test] public void BottomBarFollowsTheValidatedMockup()
        {
            CollectionAssert.AreEqual(new[]{"Accueil","Effectif","Match","Mercato","Plus"},MenuCatalog.BottomTabs.Select(MenuCatalog.TabLabel));
            Assert.AreEqual("Plus",MenuCatalog.ActiveTab("Finances"));
            Assert.AreEqual("Recrutement",MenuCatalog.ActiveTab("Fins de contrat"));
            Assert.AreEqual("Effectif",MenuCatalog.ActiveTab("Effectif"));
            Assert.IsTrue(MenuCatalog.BottomTabs.Where(t=>t!=MenuCatalog.More).All(t=>Pages.Contains(t)));
        }

        [Test] public void ForecastSumsToOneAndFavoursTheStrongerSide()
        {
            var even=MatchForecast.Odds(70,70,home:false,neutral:true);
            Assert.AreEqual(1f,even.win+even.draw+even.loss,1e-4f);
            Assert.AreEqual(even.win,even.loss,1e-4f);
            var home=MatchForecast.Odds(70,70,home:true);
            Assert.Greater(home.win,home.loss);
            var strong=MatchForecast.Odds(80,65,home:false);
            Assert.Greater(strong.win,.6f);Assert.Less(strong.draw,even.draw);
            Assert.GreaterOrEqual(MatchForecast.Odds(40,95,home:false).win,MatchForecast.MinimumOutcome*.9f);
            var pct=MatchForecast.Percentages(strong);
            Assert.AreEqual(100,pct.win+pct.draw+pct.loss);
        }
    }
}
