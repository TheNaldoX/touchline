using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Champ de nombre : formats français, analyse des raccourcis, pas selon l'ordre de grandeur, bornes, arrondis, valeurs invalides.
    public class NumberInputTests
    {
        const char N='\u00A0';
        static NumberSpec Euro(long min=0,long max=50000000)=>NumberSpec.Euro(min,max);

        [Test] public void EuroFormatUsesFrenchCompactUnits()
        {
            var s=Euro();
            Assert.AreEqual("1,01"+N+"M€",NumberFormatFr.Format(1005246,s));
            Assert.AreEqual("150,8"+N+"k€",NumberFormatFr.Format(150786,s));
            Assert.AreEqual("150"+N+"k€",NumberFormatFr.Format(150000,s));
            Assert.AreEqual("850"+N+"€",NumberFormatFr.Format(850,s));
            Assert.AreEqual("0"+N+"€",NumberFormatFr.Format(0,s));
            Assert.AreEqual("2"+N+"M€",NumberFormatFr.Format(2000000,s));
            Assert.AreEqual("10,33"+N+"M€",NumberFormatFr.Format(10330000,s));
            Assert.AreEqual("12,5"+N+"M€",NumberFormatFr.Format(12500000,s));
            Assert.AreEqual("-1,2"+N+"M€",NumberFormatFr.Format(-1200000,s));
            Assert.AreEqual("1"+N+"M€",NumberFormatFr.Format(999999,s));
        }
        [Test] public void ExactFormatGroupsThousandsWithNonBreakingSpaces()
        {
            Assert.AreEqual("1"+N+"005"+N+"246"+N+"€",NumberFormatFr.Exact(1005246,NumberUnit.Euro));
            Assert.AreEqual("12"+N+"345",NumberFormatFr.Group(12345));
            Assert.AreEqual("-1"+N+"000",NumberFormatFr.Group(-1000));
            Assert.AreEqual("0",NumberFormatFr.Group(0));
        }
        [Test] public void OtherUnitsFormat()
        {
            Assert.AreEqual("1"+N+"an",NumberFormatFr.Format(1,NumberSpec.Years(1,5)));
            Assert.AreEqual("3"+N+"ans",NumberFormatFr.Format(3,NumberSpec.Years(1,5)));
            Assert.AreEqual("35"+N+"%",NumberFormatFr.Format(35,NumberSpec.Percent(0,100)));
            Assert.AreEqual("28"+N+"jours",NumberFormatFr.Format(28,NumberSpec.Days(28,365)));
            Assert.AreEqual("1"+N+"jour",NumberFormatFr.Format(1,NumberSpec.Days(1,365)));
            Assert.AreEqual("27"+N+"ans",NumberFormatFr.Format(27,NumberSpec.Count(16,45,"ans")));
            Assert.AreEqual("4",NumberFormatFr.Format(4,NumberSpec.Count(1,4)));
        }
        [Test] public void ZeroTextReplacesZero()
        {
            var s=Euro().Zero("Aucune");
            Assert.AreEqual("Aucune",NumberFormatFr.Format(0,s));Assert.AreEqual("0"+N+"€",NumberFormatFr.FormatPlain(0,s));
            Assert.AreEqual("100"+N+"k€",NumberFormatFr.Format(100000,s));
        }

        [TestCase("1,2m",1200000L)] [TestCase("1.2M",1200000L)] [TestCase("1,2 M€",1200000L)] [TestCase("800k",800000L)] [TestCase("800 K€",800000L)]
        [TestCase("1 200 000",1200000L)] [TestCase("1\u00A0200\u00A0000 €",1200000L)] [TestCase("1200000",1200000L)] [TestCase("1.200.000",1200000L)] [TestCase("1,200,000",1200000L)]
        [TestCase("1.200,50",1201L)] [TestCase("2m",2000000L)] [TestCase("0,5m",500000L)] [TestCase("150,8k",150800L)] [TestCase("1.200",1200L)] [TestCase("45 000 euros",45000L)]
        [TestCase("  900  ",900L)] [TestCase("0",0L)] [TestCase("1,01 M€",1010000L)] [TestCase("3 millions",3000000L)]
        public void EuroShortcutsParse(string text,long expected)
        {
            long v;string error;
            Assert.IsTrue(NumberParseFr.TryParse(text,Euro(),out v,out error),text+" : "+error);
            Assert.AreEqual(expected,v,text);
        }
        [TestCase("")] [TestCase("   ")] [TestCase("abc")] [TestCase("12x")] [TestCase("1,2,3m")] [TestCase("--5")] [TestCase("1..2")] [TestCase("k")] [TestCase("1.2.3")] [TestCase("99999999999999999999999")] [TestCase("1,23,456")]
        public void InvalidEuroTextIsRefusedWithAFrenchMessage(string text)
        {
            long v;string error;
            Assert.IsFalse(NumberParseFr.TryParse(text,Euro(),out v,out error),text);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }
        [Test] public void NegativeIsRefusedWhenMinimumIsPositive()
        {
            long v;string error;
            Assert.IsFalse(NumberParseFr.TryParse("-5",Euro(),out v,out error));Assert.That(error,Does.Contain("négatif"));
            Assert.IsTrue(NumberParseFr.TryParse("-5",Euro(-100,100),out v,out error));Assert.AreEqual(-5,v);
        }
        [Test] public void IntegerUnitsParseAndRefuseDecimalsAndMultipliers()
        {
            long v;string error;var years=NumberSpec.Years(1,5);
            Assert.IsTrue(NumberParseFr.TryParse("3 ans",years,out v,out error));Assert.AreEqual(3,v);
            Assert.IsTrue(NumberParseFr.TryParse("1 an",years,out v,out error));Assert.AreEqual(1,v);
            Assert.IsFalse(NumberParseFr.TryParse("2,5",years,out v,out error));Assert.That(error,Does.Contain("entier"));
            Assert.IsFalse(NumberParseFr.TryParse("3k",years,out v,out error));
            Assert.IsTrue(NumberParseFr.TryParse("35 %",NumberSpec.Percent(0,100),out v,out error));Assert.AreEqual(35,v);
            Assert.IsTrue(NumberParseFr.TryParse("90 jours",NumberSpec.Days(28,365),out v,out error));Assert.AreEqual(90,v);
            Assert.IsFalse(NumberParseFr.TryParse("90 jours",years,out v,out error));
        }
        [Test] public void PercentOfBaseConvertsToEuros()
        {
            long v;string error;
            Assert.IsTrue(NumberParseFr.TryParse("15 %",Euro(),1000000,out v,out error),error);Assert.AreEqual(150000,v);
            Assert.IsFalse(NumberParseFr.TryParse("15 %",Euro(),0,out v,out error));
        }
        [Test] public void RangeCheckGivesFrenchMessages()
        {
            var s=Euro(1000,5000000);
            Assert.IsNull(NumberParseFr.CheckRange(1000,s));Assert.IsNull(NumberParseFr.CheckRange(5000000,s));
            Assert.That(NumberParseFr.CheckRange(999,s),Does.Contain("minimum 1"+N+"k€"));
            Assert.That(NumberParseFr.CheckRange(5000001,s),Does.Contain("maximum 5"+N+"M€"));
        }

        [Test] public void ProportionalStepFollowsMagnitude()
        {
            Assert.AreEqual(1,NumberStepping.ProportionalStep(5));
            Assert.AreEqual(1,NumberStepping.ProportionalStep(10));
            Assert.AreEqual(5,NumberStepping.ProportionalStep(50));
            Assert.AreEqual(100,NumberStepping.ProportionalStep(1000));
            Assert.AreEqual(10000,NumberStepping.ProportionalStep(150786));
            Assert.AreEqual(100000,NumberStepping.ProportionalStep(1200000));
            Assert.AreEqual(200000,NumberStepping.ProportionalStep(2000000));
            Assert.AreEqual(500000,NumberStepping.ProportionalStep(5000000));
            Assert.AreEqual(1000000,NumberStepping.ProportionalStep(10000000));
        }
        [Test] public void ArrowsLandOnRoundValuesAndStayInBounds()
        {
            var s=Euro(0,5000000);
            Assert.AreEqual(1100000,NumberStepping.Advance(1005246,true,s));
            Assert.AreEqual(1000000,NumberStepping.Advance(1005246,false,s));
            Assert.AreEqual(950000,NumberStepping.Advance(1000000,false,s));
            Assert.AreEqual(1100000,NumberStepping.Advance(1000000,true,s));
            Assert.AreEqual(5000000,NumberStepping.Advance(4900000,true,s));
            Assert.AreEqual(5000000,NumberStepping.Advance(5000000,true,s));
            Assert.AreEqual(0,NumberStepping.Advance(0,false,s));
            Assert.AreEqual(2,NumberStepping.Advance(3,false,s));
            Assert.AreEqual(5000000,NumberStepping.Advance(9000000,true,s));
            Assert.AreEqual(5000000,NumberStepping.Advance(9000000,false,s));
            Assert.AreEqual(0,NumberStepping.Advance(-50,true,s));
        }
        [Test] public void FixedStepsFollowTheUnit()
        {
            var years=NumberSpec.Years(1,5);var days=NumberSpec.Days(28,365);var pct=NumberSpec.Percent(0,100);var small=NumberSpec.Percent(0,20);
            Assert.AreEqual(4,NumberStepping.Advance(3,true,years));Assert.AreEqual(5,NumberStepping.Advance(5,true,years));Assert.AreEqual(1,NumberStepping.Advance(1,false,years));
            Assert.AreEqual(35,NumberStepping.Advance(28,true,days));Assert.AreEqual(28,NumberStepping.Advance(35,false,days));Assert.AreEqual(28,NumberStepping.Advance(30,false,days));
            Assert.AreEqual(55,NumberStepping.Advance(50,true,pct));Assert.AreEqual(5,NumberStepping.Advance(8,false,pct));
            Assert.AreEqual(9,NumberStepping.Advance(8,true,small));
            Assert.AreEqual(31,NumberStepping.Advance(30,true,NumberSpec.Euro(5,250).WithStep(1)));
        }
        [Test] public void LongPressAcceleratesByRepeatingSteps()
        {
            var s=Euro(0,50000000);
            Assert.AreEqual(1,NumberStepping.RepeatMultiplier(0));Assert.AreEqual(1,NumberStepping.RepeatMultiplier(4));Assert.AreEqual(2,NumberStepping.RepeatMultiplier(5));Assert.AreEqual(10,NumberStepping.RepeatMultiplier(500));
            long one=NumberStepping.Advance(1000000,true,s,1),ten=NumberStepping.Advance(1000000,true,s,10);
            Assert.Greater(ten,one);Assert.AreEqual(2000000,ten);
        }
        [Test] public void SnapRoundsToTheNearestRoundValueAndMagnetsTheRecommendation()
        {
            var s=Euro(0,5000000);
            Assert.AreEqual(1000000,NumberStepping.Snap(1013000,s));
            Assert.AreEqual(0,NumberStepping.Snap(-4,s));
            Assert.AreEqual(5000000,NumberStepping.Snap(9999999,s));
            var r=Euro(0,5000000).Recommend(1005246);
            Assert.AreEqual(1005246,NumberStepping.Snap(1013000,r));
            Assert.AreEqual(1100000,NumberStepping.Snap(1090000,r));
            Assert.AreEqual(30,NumberStepping.Snap(30,NumberSpec.Euro(5,250).WithStep(1)));
        }
        [Test] public void SliderScaleIsMonotonicAndInvertible()
        {
            foreach(var s in new[]{Euro(0,5000000),Euro(0,100000000).Recommend(3000000),NumberSpec.Years(1,5),NumberSpec.Days(28,365)})
            {
                long last=long.MinValue;
                for(int i=0;i<=20;i++){long v=NumberStepping.ToValue(i/20.0,s);Assert.GreaterOrEqual(v,last);Assert.GreaterOrEqual(v,s.min);Assert.LessOrEqual(v,s.max);last=v;
                    double back=NumberStepping.ToPosition(v,s);Assert.Less(System.Math.Abs(back-i/20.0),System.Math.Max(.01,.5/s.Span+.001));}
                Assert.AreEqual(s.min,NumberStepping.ToValue(0,s));Assert.AreEqual(s.max,NumberStepping.ToValue(1,s));
                Assert.AreEqual(s.min,NumberStepping.ToValue(-3,s));Assert.AreEqual(s.max,NumberStepping.ToValue(7,s));
            }
            Assert.AreEqual(0,NumberStepping.ToPosition(5,NumberSpec.Euro(5,5)));
        }
        [Test] public void WideEuroRangesUseACurve()
        {
            Assert.AreEqual(1,NumberStepping.Curve(NumberSpec.Years(1,5)));
            Assert.AreEqual(1,NumberStepping.Curve(Euro(0,5000000).Recommend(4000000)));
            Assert.Greater(NumberStepping.Curve(Euro(0,100000000).Recommend(1000000)),1);
            Assert.Less(NumberStepping.ToValue(.5,Euro(0,100000000).Recommend(1000000)),50000000);
        }
        [Test] public void PresetsFollowTheContext()
        {
            var s=Euro(0,5000000).Recommend(1005246);
            var p=NumberStepping.Presets(s,1005246);
            Assert.AreEqual("Proposition",p[0].label);Assert.AreEqual(1005246,p[0].value);
            Assert.AreEqual("-10 %",p[1].label);Assert.AreEqual(900000,p[1].value);
            Assert.AreEqual("+10 %",p[2].label);Assert.AreEqual(1100000,p[2].value);
            Assert.AreEqual("Max",p.Last().label);Assert.AreEqual(5000000,p.Last().value);
            Assert.AreEqual(p.Count,p.Select(x=>x.value).Distinct().Count());
            var bonus=NumberStepping.Presets(Euro(0,1000000).Zero("Aucune"),0);
            Assert.AreEqual("Aucune",bonus[0].label);Assert.IsFalse(bonus.Any(x=>x.label=="-10 %"));
            var years=NumberStepping.Presets(NumberSpec.Years(1,5),3);Assert.AreEqual(0,years.Count);
            var days=NumberStepping.Presets(NumberSpec.Days(28,365).Preset("3 mois",91).Preset("1 an",365),60);Assert.AreEqual(2,days.Count);
            var capped=NumberStepping.Presets(Euro(0,500000).Recommend(480000),480000);Assert.IsTrue(capped.All(x=>x.value<=500000));
        }
        [Test] public void NiceCeilingGivesRoundSliderCaps()
        {
            Assert.AreEqual(1,NumberStepping.NiceCeiling(0));Assert.AreEqual(1,NumberStepping.NiceCeiling(1));Assert.AreEqual(2,NumberStepping.NiceCeiling(2));Assert.AreEqual(5,NumberStepping.NiceCeiling(3));
            Assert.AreEqual(1000000,NumberStepping.NiceCeiling(1000000));Assert.AreEqual(2000000,NumberStepping.NiceCeiling(1000001));Assert.AreEqual(5000000,NumberStepping.NiceCeiling(3015738));
            Assert.AreEqual(10000000,NumberStepping.NiceCeiling(5000001));Assert.GreaterOrEqual(NumberStepping.NiceCeiling(long.MaxValue/3),long.MaxValue/3);
        }
        [Test] public void NamedScaleAndProportionalCounts()
        {
            var mentality=NumberSpec.Count(0,4).WithLabels("Très défensive","Défensive","Équilibrée","Offensive","Très offensive");
            Assert.AreEqual("Équilibrée",NumberFormatFr.Format(2,mentality));Assert.AreEqual("Très offensive",NumberFormatFr.Format(4,mentality));Assert.AreEqual("7",NumberFormatFr.Format(7,mentality));
            var seats=NumberSpec.Count(0,120000,"places").Proportional();
            Assert.AreEqual("15"+N+"000"+N+"places",NumberFormatFr.Format(15000,seats));
            Assert.AreEqual(16000,NumberStepping.Advance(15000,true,seats));Assert.AreEqual(14000,NumberStepping.Advance(15000,false,seats));
            Assert.AreEqual(15000,NumberStepping.Snap(15020,seats));
        }
        [Test] public void SpecRejectsInvertedBounds()
        {
            Assert.Throws<System.ArgumentException>(()=>NumberSpec.Euro(10,5));
            Assert.AreEqual(10,NumberSpec.Euro(0,10).Clamp(50));Assert.AreEqual(0,NumberSpec.Euro(0,10).Clamp(-5));Assert.IsTrue(NumberSpec.Euro(0,10).InRange(10));
        }
        [Test] public void RoundTripFormatThenParseKeepsRoundValues()
        {
            var s=Euro(0,50000000);
            foreach(long v in new long[]{0,850,5000,150000,1200000,2500000,10000000})
            {
                long back;string error;string text=NumberFormatFr.Format(v,s);
                Assert.IsTrue(NumberParseFr.TryParse(text,s,out back,out error),text+" "+error);Assert.AreEqual(v,back,text);
            }
        }
    }
}
