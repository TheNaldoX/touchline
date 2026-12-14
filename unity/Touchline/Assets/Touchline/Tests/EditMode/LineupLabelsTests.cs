using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Noms de la composition du générique TV : aucun chevauchement (Core/Original/LineupLabels).
    public sealed class LineupLabelsTests
    {
        // Terrain du générique (px d'interface) : plié (colonne) et déplié (à côté de l'en-tête) ; pastille et police.
        static readonly (string screen,float w,float h,float token,float font)[] Screens={("plié",392,520,32,11),("déplié",365,600,40,13)};
        // Noms longs, pires cas des défenses à 4 ou 5.
        static readonly string[] Names={"DOUKOURÉ","HØGSBERG","KONDOGBIA","EMERSON","AGUERD","MEDINA","WEAH","PANICHELLI","DOUKOURE-HØGSBERG","ABDALLAH","JØRGENSEN"};

        [TestCase("4-4-2")][TestCase("4-3-3")][TestCase("3-5-2")][TestCase("5-3-2")]
        public void NamesNeverOverlapFoldedOrUnfolded(string formation)
        {
            var tactic=new Tactic();tactic.SetFormation(formation);Assert.AreEqual(11,tactic.withoutBall.Length,formation);
            foreach(var s in Screens){
                var centers=tactic.withoutBall.Select(slot=>(x:Lerp(10,90,slot.x/100)/100*s.w,y:(100-Lerp(10,90,slot.y/100))/100*s.h)).ToList();
                var labels=LineupLabels.Layout(centers,Names,s.w,s.token,s.font);
                for(int i=0;i<labels.Length;i++){
                    Assert.IsNotEmpty(labels[i].text,formation+" "+s.screen);
                    Assert.LessOrEqual(labels[i].width,2*System.Math.Min(centers[i].x,s.w-centers[i].x)+.01f,formation+" "+s.screen+" "+labels[i].text+" sort du terrain");
                    for(int j=i+1;j<labels.Length;j++)Assert.IsFalse(LineupLabels.Overlap(labels[i],labels[j]),formation+" "+s.screen+" : "+labels[i].text+" / "+labels[j].text);
                }
            }
        }
        [Test] public void FitShrinksThenTruncatesThenUsesInitial()
        {
            Assert.AreEqual(("WEAH",13f),LineupLabels.Fit("WEAH",200));
            var shrunk=LineupLabels.Fit("DOUKOURÉ",LineupLabels.TextWidth("DOUKOURÉ",10));Assert.AreEqual("DOUKOURÉ",shrunk.text);Assert.AreEqual(10f,shrunk.font);
            Assert.AreEqual("DOUKOU.",LineupLabels.Fit("DOUKOURÉ",LineupLabels.TextWidth("DOUKOU.",LineupLabels.MinFont)).text);
            Assert.AreEqual("D.",LineupLabels.Fit("DOUKOURÉ",5).text);Assert.AreEqual("",LineupLabels.Fit(null,50).text);
        }
        static float Lerp(float a,float b,float t)=>a+(b-a)*t;
    }
}
