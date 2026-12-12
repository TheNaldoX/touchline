using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Note derivee de la valeur de marche, de l'age et du niveau du championnat, pour les clubs sans note EA (clubs bresiliens et japonais, docs/open-data.md).
    //   note = c0 + c1*ln(valeur) + c2*max(0, age-30) + c3*max(0, 24-age) + c4*[autre D1] + c5*[D2 ou moins]
    // Les coefficients par defaut (Default) sont ajustes par moindres carres sur les joueurs EA ayant une cotation Transfermarkt
    // (tools/DbImport recalcule l'ajustement et l'ecrit dans le rapport : ecart-type des residus ~3 points, 11 196 joueurs).
    public sealed class ValueRatingModel
    {
        public const int ModelVersion=1,Terms=6;
        public const float MinRating=35f,MaxRating=88f;   // bornes : une cotation seule ne fait ni un joueur de 30 ni une superstar de 90+
        public readonly double[] coef;
        public ValueRatingModel(double[] coefficients){if(coefficients==null||coefficients.Length!=Terms)throw new ArgumentException("6 coefficients attendus");coef=(double[])coefficients.Clone();}
        // Calibrage sur les joueurs EA apparies a Transfermarkt (rapport tools/DbImport/Reports/ea-tm-report.md).
        public static readonly ValueRatingModel Default=new ValueRatingModel(new[]{30.099,2.896,.753,-.594,-2.366,-1.838});
        // 0 : cinq grands championnats ; 1 : autres premieres divisions ; 2 : deuxieme division et en dessous.
        public static int LeagueGroup(string league,int tier)
        {
            if(league=="eng.1"||league=="esp.1"||league=="ger.1"||league=="ita.1"||league=="fra.1")return 0;
            return tier<=1?1:2;
        }
        public static double[] Features(long value,int age,int group)=>new[]{1.0,Math.Log(Math.Max(1000,value)),Math.Max(0,age-30),Math.Max(0,24-age),group==1?1.0:0.0,group==2?1.0:0.0};
        public float Rate(long value,int age,string league,int tier)
        {
            var x=Features(value,age,LeagueGroup(league,tier));double r=0;for(int i=0;i<Terms;i++)r+=coef[i]*x[i];
            return (float)Math.Round(Math.Max(MinRating,Math.Min(MaxRating,r)));
        }
        // Moindres carres (equations normales, pivot de Gauss) sur (valeur, age, groupe, note EA). Moins de 50 lignes ou matrice singuliere : coefficients par defaut.
        public static ValueRatingModel Fit(IEnumerable<(long value,int age,int group,float rating)> rows)
        {
            var list=rows.ToList();if(list.Count<50)return Default;
            const int n=Terms;var A=new double[n,n+1];
            foreach(var r in list){var x=Features(r.value,r.age,r.group);for(int i=0;i<n;i++){for(int j=0;j<n;j++)A[i,j]+=x[i]*x[j];A[i,n]+=x[i]*r.rating;}}
            for(int i=0;i<n;i++)
            {
                int piv=i;for(int r=i+1;r<n;r++)if(Math.Abs(A[r,i])>Math.Abs(A[piv,i]))piv=r;
                if(Math.Abs(A[piv,i])<1e-9)return Default;
                for(int c=0;c<=n;c++){var t=A[i,c];A[i,c]=A[piv,c];A[piv,c]=t;}
                for(int r=0;r<n;r++)if(r!=i){double f=A[r,i]/A[i,i];for(int c=i;c<=n;c++)A[r,c]-=f*A[i,c];}
            }
            return new ValueRatingModel(Enumerable.Range(0,n).Select(i=>A[i,n]/A[i,i]).ToArray());
        }
        // Ecart-type des residus (points de note) sur un jeu de lignes.
        public double ResidualSd(IEnumerable<(long value,int age,int group,float rating)> rows)
        {
            var res=rows.Select(r=>{var x=Features(r.value,r.age,r.group);double p=0;for(int i=0;i<Terms;i++)p+=coef[i]*x[i];return r.rating-p;}).ToList();
            return res.Count==0?0:Math.Sqrt(res.Sum(e=>e*e)/res.Count);
        }
    }
}
