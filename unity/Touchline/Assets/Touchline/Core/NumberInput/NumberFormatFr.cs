using System;
using System.Text;

namespace Touchline.Core
{
    // Formats français des nombres saisis. Indépendant de la culture du système (séparateur de milliers : espace insécable).
    public static class NumberFormatFr
    {
        public const char Nbsp='\u00A0';

        // « 1,01 M€ », « 150 k€ », « 850 € », « 3 ans », « 35 % », « 28 jours ». Un texte à zéro (« Aucune ») remplace 0 s'il est défini.
        public static string Format(long value,NumberSpec spec)
        {
            if(value==0&&!string.IsNullOrEmpty(spec.zeroText))return spec.zeroText;
            if(spec.labels!=null&&value>=spec.min&&value-spec.min<spec.labels.Length)return spec.labels[(int)(value-spec.min)];
            return FormatPlain(value,spec);
        }

        // Comme Format, sans le texte à zéro (messages de bornes).
        public static string FormatPlain(long value,NumberSpec spec)=>Format(value,spec.unit,spec.suffix);

        public static string Format(long value,NumberUnit unit,string suffix=null)
        {
            switch(unit)
            {
                case NumberUnit.Euro:return Euros(value);
                case NumberUnit.Years:return Group(value)+Nbsp+(Math.Abs(value)==1?"an":"ans");
                case NumberUnit.Days:return Group(value)+Nbsp+(Math.Abs(value)==1?"jour":"jours");
                case NumberUnit.Percent:return Group(value)+Nbsp+"%";
                default:return string.IsNullOrEmpty(suffix)?Group(value):Group(value)+Nbsp+suffix;
            }
        }

        // Valeur exacte avec séparateurs de milliers (« 1 005 246 € »), affichée dans le champ de saisie directe.
        public static string Exact(long value,NumberUnit unit,string suffix=null)
        {
            if(unit==NumberUnit.Euro)return Group(value)+Nbsp+"€";
            return Format(value,unit,suffix);
        }

        // Entier seul, sans unité, tel qu'on le tape (« 1 005 246 »).
        public static string Group(long value)
        {
            bool negative=value<0;ulong magnitude=negative?(ulong)(-(value+1))+1UL:(ulong)value;
            string digits=magnitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var sb=new StringBuilder();
            for(int i=0;i<digits.Length;i++){if(i>0&&(digits.Length-i)%3==0)sb.Append(Nbsp);sb.Append(digits[i]);}
            return (negative?"-":"")+sb;
        }

        // Décimal français (virgule), zéros finaux retirés : 1.5 -> « 1,5 », 2.0 -> « 2 ».
        public static string Decimal(double value,int decimals)
        {
            string text=Math.Round(value,decimals,MidpointRounding.AwayFromZero).ToString("F"+decimals,System.Globalization.CultureInfo.InvariantCulture);
            if(text.IndexOf('.')>=0)text=text.TrimEnd('0').TrimEnd('.');
            return text.Replace('.',',');
        }

        static string Euros(long value)
        {
            bool negative=value<0;long a=negative?-value:value;string sign=negative?"-":"";
            if(a<1000)return sign+a.ToString(System.Globalization.CultureInfo.InvariantCulture)+Nbsp+"€";
            if(a<1000000)
            {
                double k=Math.Round(a/1000.0,a%1000==0?0:1,MidpointRounding.AwayFromZero);
                if(k<1000)return sign+Decimal(k,1)+Nbsp+"k€";
            }
            double m=a/1000000.0;int decimals=a<100000000L?2:1;
            return sign+Decimal(m,decimals)+Nbsp+"M€";
        }
    }
}
