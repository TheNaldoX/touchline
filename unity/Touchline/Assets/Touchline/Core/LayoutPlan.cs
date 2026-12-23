using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Mise en page de la coquille selon la place disponible (unités d'interface, 1 unité ≈ 1 dp). Voir docs/UI_REFONTE.md.
    // Fold déplié et téléphone en paysage : rail à gauche, toute la hauteur pour le contenu. Fold plié et téléphone : barre en bas.
    public readonly struct LayoutPlan : IEquatable<LayoutPlan>
    {
        public const float RailMinWidth=720,ShortHeight=600,TwoPaneMinContent=620,MaxHeaderShare=.25f;
        public const float RailWidth=84,HeaderHeight=60,ShortHeaderHeight=72,BottomBarHeight=62;
        // Écrans bas (paysage) : une unité y vaut moins d'un dp, les boutons de la coquille font donc 70 unités pour 48 dp (Kit.uss).
        public const float ShortTouch=70;
        public readonly bool rail,twoPane,shortHeight;
        LayoutPlan(bool rail,bool twoPane,bool shortHeight){this.rail=rail;this.twoPane=twoPane;this.shortHeight=shortHeight;}
        public static LayoutPlan For(float width,float height)
        {
            bool rail=width>=RailMinWidth&&width>height;
            float content=rail?width-RailWidth:width;
            return new LayoutPlan(rail,content>=TwoPaneMinContent,height<ShortHeight);
        }
        public float Header=>shortHeight?ShortHeaderHeight:HeaderHeight;
        // Hauteur fixe de la coquille (en-tête et barre du bas) rapportée à l'écran.
        public float ChromeShare(float height)=>(Header+(rail?0:BottomBarHeight))/height;
        public bool Equals(LayoutPlan o)=>rail==o.rail&&twoPane==o.twoPane&&shortHeight==o.shortHeight;
        public override bool Equals(object o)=>o is LayoutPlan p&&Equals(p);
        public override int GetHashCode()=>(rail?4:0)+(twoPane?2:0)+(shortHeight?1:0);
        public override string ToString()=>(rail?"rail":"barre")+(twoPane?" deux volets":" un volet")+(shortHeight?" bas":"");
    }

    // Titre d'écran : la coquille l'affiche déjà, le titre identique en tête de contenu est retiré.
    public static class PageTitles
    {
        const int ExtraLetters=8; // « Votre effectif » répète « Effectif » ; un titre bien plus long apporte autre chose
        public static bool Repeats(string page,string heading)
        {
            string a=(page??"").Trim().ToLowerInvariant(),b=(heading??"").Trim().ToLowerInvariant();if(a.Length==0||b.Length==0)return false;
            if(a=="messages"&&b=="messagerie"||a=="mercato"&&b=="recrutement")return true;
            return a.Contains(b)||b.Contains(a)&&b.Length<=a.Length+ExtraLetters;
        }
    }

    // « À faire aujourd'hui » : ce qui bloque ou expire d'abord, puis le reste dans l'ordre d'arrivée.
    public static class TodayPlan
    {
        public static (List<T> shown,int hidden) Pick<T>(IEnumerable<T> tasks,Func<T,bool> urgent,int limit,bool all)
        {
            var ordered=tasks.OrderByDescending(urgent).ToList();
            int count=all?ordered.Count:Math.Min(ordered.Count,Math.Max(limit,ordered.Count(urgent)));
            return (ordered.Take(count).ToList(),ordered.Count-count);
        }
    }
}
