using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Menu complet : les pages de la barre de navigation n'y sont pas répétées, aucune autre page ne disparaît.
    public class MenuTrimTests
    {
        [Test] public void NavigationTabsAreNotRepeatedInTheFullMenu()
        {
            foreach(var tabs in new[]{MenuCatalog.BottomTabs,MenuCatalog.RailTabs}){
                var shown=MenuCatalog.MenuGroups(tabs).SelectMany(g=>g.items).ToList();
                Assert.IsFalse(shown.Intersect(tabs).Any());
                CollectionAssert.AreEquivalent(MenuCatalog.AllPages.Except(tabs).ToList(),shown,"toute page hors barre reste dans le menu");
                Assert.AreEqual(MenuCatalog.AllPages.Count()-(tabs.Length-1),shown.Count);
                Assert.IsTrue(MenuCatalog.MenuGroups(tabs).All(g=>g.items.Length>0&&!string.IsNullOrEmpty(g.title)));
            }
        }
        [Test] public void GroupOrderIsKeptAndTheCatalogIsUntouched()
        {
            int before=MenuCatalog.AllPages.Count();var groups=MenuCatalog.MenuGroups(MenuCatalog.RailTabs);
            CollectionAssert.AreEqual(MenuCatalog.Groups.Select(g=>g.title).Where(t=>groups.Any(g=>g.title==t)).ToList(),groups.Select(g=>g.title).ToList());
            Assert.AreEqual(before,MenuCatalog.AllPages.Count());Assert.AreEqual(MenuCatalog.AllPages.Count(),MenuCatalog.MenuGroups(new string[0]).Sum(g=>g.items.Length));
        }
    }
}
