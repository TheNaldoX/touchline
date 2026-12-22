using NUnit.Framework;

namespace Touchline.Tests
{
    public class PhoneShortcutsTests
    {
        // Densité du Galaxy Z Fold : pixels physiques par dp.
        const float FoldPixelsPerDp=2.625f;

        [TestCase(1080,2520,.97f,1.08f)] // écran plié
        [TestCase(2184,1968,.9f,1.08f)]  // écran déplié
        public void FoldUnitsStayCloseToRealDp(int width,int height,float minDp,float maxDp)
        {
            float dpPerUnit=InterfaceViewport.Scale(width,height)/FoldPixelsPerDp;
            Assert.That(dpPerUnit,Is.InRange(minDp,maxDp));
            // Une cible de 48 unités (feuille de style) fait au moins ~44 dp au doigt.
            Assert.That(48*dpPerUnit,Is.GreaterThanOrEqualTo(43.5f));
        }

        [TestCase(1080,2520)][TestCase(2184,1968)]
        public void StyleSheetMinimumsAreRealSizesOnBothFoldScreens(int width,int height)
        {
            // 48 unités = 48 dp (cible tactile) et 12 unités = 12 sp (plus petit texte), plié comme déplié.
            float dpPerUnit=InterfaceViewport.Scale(width,height)/FoldPixelsPerDp;
            Assert.That(48*dpPerUnit,Is.GreaterThanOrEqualTo(47.9f));Assert.That(12*dpPerUnit,Is.GreaterThanOrEqualTo(11.95f));
        }

        [Test] public void UnfoldedKeepsSideMenuAndFoldedUsesCompactLayout()
        {
            float unfolded=InterfaceViewport.Scale(2184,1968),folded=InterfaceViewport.Scale(1080,2520);
            Assert.That(InterfaceViewport.WideLayout(2184/unfolded,1968/unfolded),Is.True);
            Assert.That(InterfaceViewport.WideLayout(1080/folded,2520/folded),Is.False);
        }

        // Taille réelle des captures du Fold déplié : menu latéral aux tailles d'interface petite et normale ; pas en téléphone paysage.
        [Test] public void RealUnfoldedScreenKeepsSideMenu()
        {
            foreach(var (w,h) in new[]{(2448,1848),(2212,1670)})foreach(int size in new[]{0,1}){float scale=InterfaceViewport.Scale(w,h,size);Assert.That(InterfaceViewport.WideLayout(w/scale,h/scale),Is.True,w+"x"+h+" taille "+size);}
            float phone=InterfaceViewport.Scale(2400,1080);Assert.That(InterfaceViewport.WideLayout(2400/phone,1080/phone),Is.False);
        }

        [Test] public void MentalityShortcutMatchesNearestLevel()
        {
            Assert.That(PhoneShortcuts.MentalityLevels.Length,Is.EqualTo(PhoneShortcuts.MentalityLabels.Length));
            Assert.That(PhoneShortcuts.NearestMentality(.5f),Is.EqualTo(1));
            Assert.That(PhoneShortcuts.NearestMentality(.15f),Is.EqualTo(0));
            Assert.That(PhoneShortcuts.NearestMentality(.9f),Is.EqualTo(2));
            for(int i=0;i<PhoneShortcuts.MentalityLevels.Length;i++)Assert.That(PhoneShortcuts.NearestMentality(PhoneShortcuts.MentalityLevels[i]),Is.EqualTo(i));
        }

        [Test] public void AdvanceToMatchStopsOnMatchDayAndHasSafetyLimit()
        {
            Assert.That(PhoneShortcuts.KeepAdvancing(10,17,0),Is.True);
            Assert.That(PhoneShortcuts.KeepAdvancing(17,17,7),Is.False);
            Assert.That(PhoneShortcuts.KeepAdvancing(0,int.MaxValue,PhoneShortcuts.MaxAdvanceDays),Is.False);
        }
    }
}
