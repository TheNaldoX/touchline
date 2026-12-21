using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Pas des boutons − / +, arrondi du curseur, échelle du curseur et puces de préréglage. Logique pure, testée hors Unity.
    public static class NumberStepping
    {
        // Pas adapté à l'ordre de grandeur (euros) : 1, 2 ou 5 fois la dizaine inférieure, soit 5 à 10 % de la valeur.
        // 1 000 -> 100 ; 150 000 -> 10 000 ; 1 200 000 -> 100 000 ; 5 000 000 -> 500 000. Minimum 1.
        public static long ProportionalStep(long reference)
        {
            long a=Math.Abs(reference);if(a<10)return 1;
            long unit=1;while(unit<=a/10)unit*=10;      // plus grande puissance de 10 <= a
            long step=unit/10;if(step<1)step=1;
            long mantissa=a/unit;                          // 1 à 9
            return mantissa>=5?step*5:mantissa>=2?step*2:step;
        }

        // Pas pour une valeur de référence : pas fixé par le champ, sinon proportionnel (euros) ou propre à l'unité.
        public static long StepSize(long reference,NumberSpec spec)
        {
            if(spec.step>0)return spec.step;
            switch(spec.unit)
            {
                case NumberUnit.Euro:return ProportionalStep(reference);
                case NumberUnit.Days:return 7;
                case NumberUnit.Count:return spec.proportional?ProportionalStep(reference):1;
                case NumberUnit.Percent:return spec.Span>30?5:1;
                default:return 1;
            }
        }

        // Valeur suivante (ou précédente) sur la grille des valeurs rondes, bornée. Répété « times » fois (appui long).
        public static long Advance(long value,bool up,NumberSpec spec,int times=1)
        {
            long v=value;
            for(int i=0;i<Math.Max(1,times);i++){long next=AdvanceOnce(v,up,spec);if(next==v)break;v=next;}
            return v;
        }

        static long AdvanceOnce(long value,bool up,NumberSpec spec)
        {
            if(value<spec.min)return spec.min;
            if(value>spec.max)return spec.max;
            if(up&&value==spec.max)return value;
            if(!up&&value==spec.min)return value;
            long step=StepSize(up?value:value-1,spec);long origin=spec.AutoGrid?0:spec.min;
            long offset=value-origin;long next;
            if(up)next=origin+(FloorDiv(offset,step)+1)*step;
            else{long q=FloorDiv(offset,step);next=origin+(offset%step==0?q-1:q)*step;}
            return spec.Clamp(next);
        }

        static long FloorDiv(long a,long b){long q=a/b;if((a%b!=0)&&((a<0)!=(b<0)))q--;return q;}

        // Valeur ronde la plus proche (curseur, saisie directe facultative), bornée ; accroche le repère recommandé s'il est à moins d'un demi-pas.
        public static long Snap(long value,NumberSpec spec)
        {
            long v=spec.Clamp(value);
            long step=StepSize(v,spec);long origin=spec.AutoGrid?0:spec.min;
            long snapped=origin+(long)Math.Round((v-origin)/(double)step,MidpointRounding.AwayFromZero)*step;
            snapped=spec.Clamp(snapped);
            if(spec.hasRecommended&&spec.InRange(spec.recommended)&&Math.Abs(v-spec.recommended)*2<=StepSize(spec.recommended,spec))return spec.recommended;
            return snapped;
        }

        // Appui long : un pas, puis davantage de pas par tick (1 pour les 5 premiers, puis jusqu'à 10).
        public static int RepeatMultiplier(int repeatIndex)=>Math.Min(10,1+Math.Max(0,repeatIndex)/5);

        // Échelle du curseur : linéaire pour une étendue modeste, courbe (carré, cube) pour qu'une large plage en euros reste maniable.
        public static int Curve(NumberSpec spec)
        {
            if(spec.unit!=NumberUnit.Euro&&!spec.proportional)return 1;
            long span=spec.Span;
            int curve=span>300000000L?3:span>20000000L?2:1;
            if(curve==1&&spec.hasRecommended&&spec.recommended>0&&span/(double)spec.recommended>=20)curve=2;
            return curve;
        }

        // Position 0..1 -> valeur brute (non arrondie).
        public static long ToValue(double position,NumberSpec spec)
        {
            double t=Math.Max(0,Math.Min(1,position));int curve=Curve(spec);
            double shaped=curve==1?t:Math.Pow(t,curve);
            return spec.min+(long)Math.Round(shaped*spec.Span);
        }

        // Valeur -> position 0..1 (inverse de ToValue).
        public static double ToPosition(long value,NumberSpec spec)
        {
            if(spec.Span<=0)return 0;
            double t=(spec.Clamp(value)-spec.min)/(double)spec.Span;int curve=Curve(spec);
            return curve==1?t:Math.Pow(t,1.0/curve);
        }

        // Plus petite valeur 1, 2 ou 5 fois une puissance de dix supérieure ou égale à la valeur : plafond rond d'un curseur.
        public static long NiceCeiling(long value)
        {
            if(value<=1)return 1;
            long unit=1;
            while(true)
            {
                foreach(long m in new long[]{1,2,5})if(unit*m>=value)return unit*m;
                if(unit>long.MaxValue/10/5)return value;
                unit*=10;
            }
        }

        // Puces de préréglage : repère recommandé, ±10 % autour de ce repère (ou de la valeur courante), Max, « Aucune », puces propres au champ.
        // Valeurs bornées, arrondies, sans doublon.
        public static List<NumberPreset> Presets(NumberSpec spec,long current)
        {
            var list=new List<NumberPreset>();var seen=new HashSet<long>();
            void Add(string label,long value){value=spec.Clamp(value);if(seen.Add(value))list.Add(new NumberPreset(label,value));}
            if(spec.hasRecommended&&spec.InRange(spec.recommended))Add(spec.recommendedLabel,spec.recommended);
            long reference=spec.hasRecommended?spec.recommended:current;
            if(spec.unit==NumberUnit.Euro&&spec.relativePresets&&reference>0)
            {
                long down=RoundTo(reference-reference/10,spec),up=RoundTo(reference+reference/10,spec);
                if(down>=spec.min&&down<reference)Add("-10 %",down);
                if(up<=spec.max&&up>reference)Add("+10 %",up);
            }
            if(!string.IsNullOrEmpty(spec.zeroText)&&spec.min<=0)Add(spec.zeroText,0);
            foreach(var extra in spec.extraPresets)Add(extra.label,extra.value);
            if(spec.unit==NumberUnit.Euro&&spec.maxPreset&&spec.max>spec.min)Add("Max",spec.max);
            return list;
        }

        // Arrondi à la valeur ronde la plus proche sans accrocher le repère (sinon -10 % retomberait sur la proposition).
        static long RoundTo(long value,NumberSpec spec)
        {
            long v=spec.Clamp(value);long step=StepSize(v,spec);long origin=spec.AutoGrid?0:spec.min;
            return spec.Clamp(origin+(long)Math.Round((v-origin)/(double)step,MidpointRounding.AwayFromZero)*step);
        }
    }
}
