using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public sealed class RecruitmentViewsTests
    {
        [Test] public void EveryViewBelongsToOneOfFiveTabs()
        {
            Assert.AreEqual(5,RecruitmentViews.Groups.Length);Assert.AreEqual("Listes",RecruitmentViews.Group("Listes"));Assert.AreEqual("Listes",RecruitmentViews.Open("Listes","Rapports"));
            Assert.AreEqual("Marché",RecruitmentViews.Group("Marché"));
            Assert.AreEqual("Suivis",RecruitmentViews.Group("Suivis"));
            foreach(var view in new[]{"Missions","Rapports","Détection","Synthèse","Analyse","Observation"})Assert.AreEqual("Observation",RecruitmentViews.Group(view),view);
            Assert.AreEqual("Dossiers",RecruitmentViews.Group("Négociations et prêts"));
        }
        [Test] public void ObservationReopensItsLastView()
        {
            Assert.AreEqual("Rapports",RecruitmentViews.Open("Observation","Rapports"));
            Assert.AreEqual("Missions",RecruitmentViews.Open("Observation",null));
            Assert.AreEqual("Négociations et prêts",RecruitmentViews.Open("Dossiers","Rapports"));
            Assert.AreEqual("Marché",RecruitmentViews.Open("Marché","Rapports"));
            Assert.IsTrue(RecruitmentViews.IsFold("Synthèse"));Assert.IsFalse(RecruitmentViews.IsFold("Rapports"));
        }
        [Test] public void FilterCountIgnoresDefaults()
        {
            Assert.AreEqual(0,RecruitmentViews.ActiveFilters("Tous","Tous","Tous","Tous","Tous",16,45,0,0));
            Assert.AreEqual(3,RecruitmentViews.ActiveFilters("CB","Libres","Tous","Tous","Tous",16,23,0,0));
            Assert.AreEqual(9,RecruitmentViews.ActiveFilters("CB","Libres","France","France","Ligue 1",17,44,1,1));
        }
    }
}
