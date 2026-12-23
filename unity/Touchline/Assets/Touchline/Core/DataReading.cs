using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Touchline.Core
{
    // Phrase de lecture placée sous chaque graphique du Centre des données : elle dit ce que montrent les chiffres affichés,
    // rien de plus. Les seuils sous lesquels un écart est « proche de zéro » sont nommés ici.
    public static class DataReading
    {
        public const float XgEven=.3f,PointsEven=1.5f,RatingEven=.2f,TraitEven=5f;public const int RecentMatches=5;
        static string N(float v,string format="0.0")=>v.ToString(format,CultureInfo.InvariantCulture).Replace('.',',');
        static string Signed(float v,string format="0.0")=>(v>=0?"+":"")+N(v,format);
        static string Matches(int n)=>n+(n>1?" matchs":" match");

        // Différence xG pour moins xG contre, match par match.
        public static string Trend(IList<float> diffs)
        {
            if(diffs==null||diffs.Count==0)return "Aucun match à lire.";
            int better=diffs.Count(d=>d>0);
            return "Plus de danger créé que concédé dans "+better+" sur "+Matches(diffs.Count)+" (moyenne "+Signed(diffs.Average(),"0.00")+" xG par match).";
        }
        public static string Ratings(IList<float> ratings)
        {
            if(ratings==null||ratings.Count==0)return "Aucune note à lire.";
            float all=ratings.Average();
            if(ratings.Count<=RecentMatches)return "Note moyenne "+N(all)+" sur "+Matches(ratings.Count)+".";
            float recent=ratings.Skip(ratings.Count-RecentMatches).Average();
            string way=recent>all+RatingEven?"en hausse":recent<all-RatingEven?"en baisse":"stable";
            return "Forme "+way+" : "+N(recent)+" sur les "+RecentMatches+" derniers matchs, "+N(all)+" sur "+Matches(ratings.Count)+".";
        }
        public static string Curve(float us,float them)
        {
            string score=N(us)+" xG contre "+N(them)+" : ";
            if(Math.Abs(us-them)<XgEven)return score+"les occasions se sont équilibrées.";
            return score+(us>them?"vous avez eu les meilleures occasions.":"l’adversaire a eu les meilleures occasions.");
        }
        public static string Points(float real,float expected)
        {
            float gap=real-expected;string head=N(real,"0")+" points pour "+N(expected)+" attendus : ";
            if(Math.Abs(gap)<PointsEven)return head+"le classement reflète le jeu.";
            return head+(gap>0?"de la réussite, le rythme pourrait baisser.":"moins de points que le jeu n’en méritait.");
        }
        public static string XgTotal(IList<float> cumulated)
        {
            if(cumulated==null||cumulated.Count<2)return "Aucun match à lire.";
            float total=cumulated[cumulated.Count-1];
            int from=Math.Max(0,cumulated.Count-1-RecentMatches);float recent=total-cumulated[from];
            string way=recent>XgEven?"en hausse":recent<-XgEven?"en baisse":"stable";
            return "Écart cumulé "+Signed(total)+" xG, "+way+" sur les "+Matches(cumulated.Count-1-from)+" les plus récents.";
        }
        // Qualités comparées (échelle 0-100) : où l'adversaire est devant.
        public static string Traits(IEnumerable<(string label,float they,float us)> traits)
        {
            var list=traits.ToList();
            var theirs=list.Where(t=>t.they>t.us+TraitEven).Select(t=>t.label.ToLowerInvariant()).ToList();
            var ours=list.Where(t=>t.us>t.they+TraitEven).Select(t=>t.label.ToLowerInvariant()).ToList();
            if(theirs.Count==0&&ours.Count==0)return "Les deux équipes sont proches sur ces qualités.";
            string a=theirs.Count==0?"":"L’adversaire est devant : "+string.Join(", ",theirs)+".";
            string b=ours.Count==0?"":"Vous êtes devant : "+string.Join(", ",ours)+".";
            return (a+" "+b).Trim();
        }
    }
}
