using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Touchline.Core
{
    // Affinage du potentiel par la trajectoire de la valeur de marche (Transfermarkt, player_market_value : valeur au fil du temps).
    // Un jeune dont la valeur monte plus vite que celle d'un joueur typique de son age voit son potentiel monter ; une valeur qui stagne ou baisse le fait baisser.
    //   croissance = ln(valeur finale / valeur ~18 mois plus tot) / annees (annualisee)
    //   ecart = croissance - ExpectedGrowth(age) ; delta = clamp(Gain * ecart, -MaxDrop, +MaxRise) * poids d'age
    public static class PotentialTrend
    {
        public const int ModelVersion=1;
        public const double ReferenceDays=548,MaxReferenceGapDays=270,MinSpanYears=.5;  // jours : ~18 mois, tolerance sur le point de reference, ecart minimal
        public const float Gain=3f,MaxRise=5f,MaxDrop=4f;                                 // points de potentiel par unite d'ecart de ln(valeur) par an
        public const double RiseFloor=.5;                                                 // une valeur qui monte de plus de ~65 % par an ne baisse jamais le potentiel, meme sous la mediane des pairs
        public const int MaxAge=25;                                                       // au-dela, la trajectoire ne dit plus rien du potentiel
        // Croissance annualisee MOYENNE de ln(valeur) par age (les 7 a 25 ans : 17 a 25 ans), sur les joueurs Transfermarkt nes apres 1995 avec une trajectoire (valeur finale contre ~18 mois plus tot),
        // recalculee par tools/DbImport. La moyenne (et non la mediane, nulle des 19 ans) centre la variation de potentiel sur 0 : le potentiel moyen de la base ne gonfle pas.
        static readonly double[] Mean={0.75,0.59,0.30,0.26,0.20,0.15,0.13,0.08,0.05};      // 17 a 25 ans
        public static double ExpectedGrowth(int age)=>age<17?Mean[0]:age>25?0.0:Mean[age-17];
        // Poids d'age : plein jusqu'a 21 ans, nul a 26 ans.
        public static float AgeWeight(int age)=>age<=21?1f:age>=26?0f:1f-(age-21)/5f;
        // points : (date AAAA-MM-JJ, valeur) dans n'importe quel ordre. Retourne la croissance annualisee, ou NaN sans trajectoire exploitable.
        public static double Growth(IList<(string date,long value)> points)
        {
            var l=points.Where(p=>p.value>0&&Parse(p.date,out _)).Select(p=>{Parse(p.date,out var d);return (d,p.value);}).OrderBy(p=>p.d).ToList();
            if(l.Count<2)return double.NaN;
            var last=l[l.Count-1];var target=last.d.AddDays(-ReferenceDays);
            (DateTime d,long value) best=default;double bestGap=double.MaxValue;
            for(int i=0;i<l.Count-1;i++){double gap=Math.Abs((l[i].d-target).TotalDays);if(gap<bestGap){bestGap=gap;best=l[i];}}
            if(bestGap>MaxReferenceGapDays)return double.NaN;
            double years=(last.d-best.d).TotalDays/365.25;if(years<MinSpanYears)return double.NaN;
            return Math.Log((double)last.value/best.value)/years;
        }
        // expected : croissance attendue a cet age (par defaut ExpectedGrowth ; l'import la remplace par la moyenne des joueurs du jeu du meme age, pour que la variation moyenne soit nulle).
        public static float Delta(int age,double growth,Func<int,double> expected=null)
        {
            if(double.IsNaN(growth)||age>MaxAge)return 0f;
            double excess=growth-(expected==null?ExpectedGrowth(age):expected(age));
            if(growth>=RiseFloor&&excess<0)excess=0;
            return (float)(Math.Max(-MaxDrop,Math.Min(MaxRise,Gain*excess))*AgeWeight(age));
        }
        // Age a la date de la derniere cotation (la trajectoire date de la saison passee : un joueur de 20 ans aujourd'hui avait 19 ans a la derniere cotation).
        public static int AgeAt(string birth,string date){return Parse(birth,out var b)&&Parse(date,out var d)?(int)Math.Floor((d-b).TotalDays/365.25):-1;}
        // Potentiel affine : jamais sous la note, plafonne comme PotentialModel.
        public static float Apply(float rating,float potential,int age,float delta)
        {
            if(age>=30)return potential;
            return Math.Max(rating,Math.Min(Math.Min(PotentialModel.MaxPotential,rating+PotentialModel.MaxRoom),(float)Math.Round(potential+delta)));
        }
        static bool Parse(string s,out DateTime d)=>DateTime.TryParseExact(s,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d);
    }
}
