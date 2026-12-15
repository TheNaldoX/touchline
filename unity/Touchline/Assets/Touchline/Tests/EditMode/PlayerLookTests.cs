using System.Collections.Generic;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class PlayerLookTests
    {
        [Test] public void LookIsDeterministicPerPlayerAndVaried()
        {
            var a=PlayerLook.For("player-1",182,78);var b=PlayerLook.For("player-1",182,78);
            Assert.AreEqual(a.hairStyle,b.hairStyle);Assert.AreEqual(a.skinTone,b.skinTone);Assert.AreEqual(a.beard,b.beard);Assert.AreEqual(a.bootShade,b.bootShade);
            CollectionAssert.AreEqual(a.face,b.face);Assert.AreEqual(a.muscle,b.muscle);
            var styles=new HashSet<int>();var tones=new HashSet<int>();var beards=new HashSet<int>();var boots=new HashSet<int>();
            for(int i=0;i<400;i++){var look=PlayerLook.For("p"+i,180,76);styles.Add(look.hairStyle);tones.Add(look.skinTone);beards.Add(look.beard);boots.Add(look.bootShade);
                Assert.That(look.hairShade,Is.InRange(0,PlayerLook.HairShades-1));foreach(var f in look.face)Assert.That(f,Is.InRange(0f,PlayerLook.MaxFaceWeight));}
            Assert.AreEqual(PlayerLook.HairStyles,styles.Count,"les dix coiffures apparaissent");
            Assert.AreEqual(PlayerLook.SkinTones,tones.Count);Assert.AreEqual(PlayerLook.BeardStyles,beards.Count);Assert.GreaterOrEqual(boots.Count,8);
        }

        [Test] public void BuildFollowsHeightAndWeight()
        {
            var slim=PlayerLook.For("x",190,72);var heavy=PlayerLook.For("x",175,86);var typical=PlayerLook.For("x",180,75);
            Assert.Greater(slim.slim,.4f);Assert.AreEqual(0,slim.heavy);
            Assert.Greater(heavy.heavy,.4f);Assert.AreEqual(0,heavy.slim);
            Assert.AreEqual(0,typical.slim,.05f);Assert.AreEqual(0,typical.heavy);
            Assert.Greater(heavy.muscle,slim.muscle,"même graine : plus lourd, plus musclé");
            var unknown=PlayerLook.For("y",0,0);Assert.That(unknown.bmi,Is.InRange(PlayerLook.DefaultBmi-PlayerLook.UnknownBmiSpread,PlayerLook.DefaultBmi+PlayerLook.UnknownBmiSpread));
        }

        [Test] public void FallbackKitUsesClubColourAndIsStable()
        {
            ClubKitCatalogue.Source=null;
            var kits=ClubKitCatalogue.For("club-7","#c8102e");Assert.AreEqual("#C8102E",kits.home.primary);
            CollectionAssert.Contains(ClubKitCatalogue.Patterns,kits.home.pattern);
            Assert.AreEqual(kits.home.pattern,ClubKitCatalogue.For("club-7","#C8102E").home.pattern);
            Assert.GreaterOrEqual(ClubKitCatalogue.Contrast(ClubKitCatalogue.Rgb(kits.home.primary),ClubKitCatalogue.Rgb(kits.home.secondary)),ClubKitCatalogue.MinimumAccentContrast);
            Assert.GreaterOrEqual(ClubKitCatalogue.Separation(kits.home,kits.away),ClubKitCatalogue.ClashDistance,"tenue extérieure distincte");
            Assert.AreEqual("#336B91",ClubKitCatalogue.For("club-8","n/a").home.primary,"couleur illisible : repli");
        }

        [Test] public void CatalogueOverridesFallbackAndAwayChangesOnClash()
        {
            var red=new ClubKits{clubId="a",home=new KitSpec{primary="#D01020"},away=new KitSpec{primary="#FFFFFF"}};
            var alsoRed=new ClubKits{clubId="b",home=new KitSpec{primary="#C01828"},away=new KitSpec{primary="#F8F8F8"},third=new KitSpec{primary="#101830"}};
            try{
                ClubKitCatalogue.Source=id=>id=="a"?red:id=="b"?alsoRed:null;
                Assert.AreSame(red,ClubKitCatalogue.For("a","#00FF00"));
                Assert.AreEqual("#00FF00",ClubKitCatalogue.For("z","#00ff00").home.primary);
                var (home,away)=ClubKitCatalogue.Choose(red,alsoRed);Assert.AreSame(red.home,home);Assert.AreSame(alsoRed.away,away,"rouge contre rouge : tenue extérieure");
                var blue=new ClubKits{home=new KitSpec{primary="#1030C0"},away=new KitSpec{primary="#D01020"}};
                Assert.AreSame(blue.home,ClubKitCatalogue.Choose(red,blue).away,"pas de conflit : tenue domicile");
                var stripes=new ClubKits{home=new KitSpec{pattern="rayures",primary="#FFFFFF",secondary="#D01020"},away=new KitSpec{primary="#101830"}};
                Assert.AreSame(stripes.away,ClubKitCatalogue.Choose(red,stripes).away,"rayures rouges : conflit");
            }finally{ClubKitCatalogue.Source=null;}
        }
    }
}
