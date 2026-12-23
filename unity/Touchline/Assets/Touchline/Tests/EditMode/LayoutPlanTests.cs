using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class LayoutPlanTests
    {
        // Tailles en unités d'interface : Fold déplié 2448×1848 (normal, petit, grand), plié 1080×2520, paysage 2520×1080.
        [TestCase(832,628,true,true)] [TestCase(924,698,true,true)] [TestCase(743,561,true,true)]
        [TestCase(412,961,false,false)] [TestCase(1280,548,true,true)]
        public void EachFormatGetsItsShell(float width,float height,bool rail,bool twoPane)
        {
            var plan=LayoutPlan.For(width,height);Assert.AreEqual(rail,plan.rail);Assert.AreEqual(twoPane,plan.twoPane);
            Assert.LessOrEqual(plan.ChromeShare(height),LayoutPlan.MaxHeaderShare);
        }
        [Test] public void LandscapeShellKeepsFortyEightDpTargets()
        {
            // Paysage : 1280 unités pour au plus 2520 px à 2,625 px par dp, soit 0,69 à 0,75 dp par unité.
            var plan=LayoutPlan.For(1280,499);Assert.AreEqual(LayoutPlan.ShortHeaderHeight,plan.Header);
            Assert.GreaterOrEqual(LayoutPlan.ShortTouch*(2316f/1280)/2.625f,48f);
            Assert.LessOrEqual(MenuCatalog.RailTabs.Length*LayoutPlan.ShortTouch,499f,"le rail tient sans défiler");
            Assert.LessOrEqual(plan.ChromeShare(499),LayoutPlan.MaxHeaderShare);
        }
        [Test] public void ManagerStatusIsShownInFrench()
        {
            Assert.AreEqual("En poste",ManagerStatusText.French("employed"));Assert.AreEqual("Démis de ses fonctions",ManagerStatusText.French("dismissed"));Assert.AreEqual("Sans club",ManagerStatusText.French("unemployed"));
        }
        [Test] public void TitleShownByTheShellIsNotRepeated()
        {
            Assert.IsTrue(PageTitles.Repeats("Finances & partenaires","Finances"));Assert.IsTrue(PageTitles.Repeats("Effectif","Votre effectif"));Assert.IsTrue(PageTitles.Repeats(MenuCatalog.Label("Messages"),"Messagerie")&&PageTitles.Repeats(MenuCatalog.Label("Recrutement"),"Recrutement"));
            Assert.IsFalse(PageTitles.Repeats("Formation","La relève"));Assert.IsFalse(PageTitles.Repeats("Calendrier","Calendrier de la préparation d’été"));Assert.IsFalse(PageTitles.Repeats("Santé",""));
        }
        [Test] public void UrgentTasksAreAlwaysShownFirst()
        {
            var tasks=new[]{("a",false),("b",true),("c",false),("d",true),("e",false)};
            var (shown,hidden)=TodayPlan.Pick(tasks,t=>t.Item2,1,false);
            CollectionAssert.AreEqual(new[]{"b","d"},shown.Select(t=>t.Item1).ToArray());Assert.AreEqual(3,hidden);
            var (all,none)=TodayPlan.Pick(tasks,t=>t.Item2,1,true);
            CollectionAssert.AreEqual(new[]{"b","d","a","c","e"},all.Select(t=>t.Item1).ToArray());Assert.AreEqual(0,none);
        }
        [Test] public void RailTabsLeadToRealPagesAndHighlightTheOpenOne()
        {
            Assert.IsTrue(MenuCatalog.RailTabs.Where(t=>t!=MenuCatalog.More).All(t=>MenuCatalog.AllPages.Contains(t)));
            Assert.AreEqual("Tactique",MenuCatalog.ActiveTab("Tactique",MenuCatalog.RailTabs));Assert.AreEqual(MenuCatalog.More,MenuCatalog.ActiveTab("Finances",MenuCatalog.RailTabs));
            foreach(var id in MenuCatalog.RailTabs.Where(t=>t!=MenuCatalog.More))Assert.AreEqual(MenuCatalog.TabLabel(id),MenuCatalog.Label(id),"un même écran porte un seul nom");
        }
    }
}
