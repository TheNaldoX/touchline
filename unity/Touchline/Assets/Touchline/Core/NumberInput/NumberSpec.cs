using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Nature du nombre saisi : décide du format français (« 1,01 M€ », « 3 ans », « 35 % »), du pas et des raccourcis acceptés.
    public enum NumberUnit { Euro, Years, Days, Percent, Count }

    public struct NumberPreset
    {
        public string label; public long value;
        public NumberPreset(string label,long value){this.label=label;this.value=value;}
    }

    // Description d'un champ de nombre : bornes, unité, repère recommandé, textes particuliers. Logique pure (aucune dépendance Unity).
    public sealed class NumberSpec
    {
        public NumberUnit unit;
        public long min,max;
        public long step;                       // 0 = automatique selon l'ordre de grandeur (euros) ou l'unité
        public string suffix;                   // unité libre pour Count (« ans », « matchs »)
        public string zeroText;                 // texte affiché à la place de 0 (« Aucune », « Sans plafond »)
        public bool hasRecommended;
        public long recommended;
        public string recommendedLabel="Proposition";
        public bool relativePresets=true;       // puces « -10 % » et « +10 % » autour du repère (euros seulement)
        public bool maxPreset=true;             // puce « Max » (euros seulement)
        public bool proportional;               // Count : pas proportionnel à l'ordre de grandeur comme les euros (capacité d'un stade)
        public string[] labels;                 // textes des valeurs min, min+1, ... (échelle nommée : mentalité)
        public readonly List<NumberPreset> extraPresets=new List<NumberPreset>();

        public NumberSpec(NumberUnit unit,long min,long max)
        {
            if(max<min)throw new ArgumentException("Bornes inversées.");
            this.unit=unit;this.min=min;this.max=max;
        }
        public static NumberSpec Euro(long min,long max)=>new NumberSpec(NumberUnit.Euro,min,max);
        public static NumberSpec Years(long min,long max)=>new NumberSpec(NumberUnit.Years,min,max);
        public static NumberSpec Days(long min,long max)=>new NumberSpec(NumberUnit.Days,min,max);
        public static NumberSpec Percent(long min,long max)=>new NumberSpec(NumberUnit.Percent,min,max);
        public static NumberSpec Count(long min,long max,string suffix=null){var s=new NumberSpec(NumberUnit.Count,min,max);s.suffix=suffix;return s;}

        public NumberSpec Recommend(long value,string label="Proposition"){hasRecommended=true;recommended=value;recommendedLabel=label;return this;}
        public NumberSpec WithStep(long value){step=Math.Max(0,value);return this;}
        public NumberSpec Zero(string text){zeroText=text;return this;}
        public NumberSpec Preset(string label,long value){extraPresets.Add(new NumberPreset(label,value));return this;}
        public NumberSpec NoRelative(){relativePresets=false;return this;}
        public NumberSpec NoMax(){maxPreset=false;return this;}
        public NumberSpec Proportional(){proportional=true;return this;}
        public NumberSpec WithLabels(params string[] names){labels=names;return this;}

        // Pas et valeurs rondes calculés sur une grille absolue (0, 100, 200...) plutôt que depuis le minimum.
        public bool AutoGrid=>step==0&&(unit==NumberUnit.Euro||proportional);

        public long Clamp(long value)=>value<min?min:value>max?max:value;
        public bool InRange(long value)=>value>=min&&value<=max;

        // Nombre d'entiers entre les bornes : sert à choisir entre curseur et boutons segmentés.
        public long Span=>max-min;
    }
}
