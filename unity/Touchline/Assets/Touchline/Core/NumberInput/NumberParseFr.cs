using System;
using System.Text;

namespace Touchline.Core
{
    // Analyse tolérante d'un nombre tapé au clavier : « 1,2m », « 1.2M », « 800k », « 1 200 000 », « 150 k€ », « 35 % », « 3 ans ».
    // Ne lève jamais d'exception : renvoie false avec un message français.
    public static class NumberParseFr
    {
        public const string Examples="Exemples : 1,2m, 800k, 1 200 000.";

        // percentBase > 0 : « 15 % » dans un champ en euros se lit comme 15 % de cette base (primes en pourcentage du montant annuel).
        public static bool TryParse(string text,NumberSpec spec,long percentBase,out long value,out string error)
        {
            value=0;error=null;
            if(spec==null){error="Champ non configuré.";return false;}
            if(string.IsNullOrWhiteSpace(text)){error="Saisissez un nombre. "+ExamplesFor(spec);return false;}
            string tail;string number;
            if(!Split(text,out number,out tail)){error="Valeur non reconnue. "+ExamplesFor(spec);return false;}
            tail=tail.ToLowerInvariant();
            decimal factor=1m;bool percent=false;
            switch(tail)
            {
                case "":break;
                case "k":case "mille":factor=1000m;break;
                case "m":case "mn":case "mio":case "million":case "millions":factor=1000000m;break;
                case "%":case "pc":case "pourcent":case "pourcents":percent=true;break;
                case "an":case "ans":case "a":if(spec.unit!=NumberUnit.Years&&spec.unit!=NumberUnit.Count){error="Unité non reconnue : « "+tail+" ». "+ExamplesFor(spec);return false;}break;
                case "j":case "jour":case "jours":if(spec.unit!=NumberUnit.Days){error="Unité non reconnue : « "+tail+" ». "+ExamplesFor(spec);return false;}break;
                default:error="Valeur non reconnue. "+ExamplesFor(spec);return false;
            }
            bool hasMultiplier=factor!=1m;
            decimal parsed;
            if(!ParseDecimal(number,hasMultiplier||percent,out parsed)){error="Valeur non reconnue. "+ExamplesFor(spec);return false;}
            decimal result;
            try
            {
                if(percent)
                {
                    if(spec.unit==NumberUnit.Percent)result=parsed;
                    else if(spec.unit==NumberUnit.Euro&&percentBase>0)result=percentBase*parsed/100m;
                    else{error="Le pourcentage n'est pas utilisable ici.";return false;}
                }
                else result=parsed*factor;
                if(spec.unit!=NumberUnit.Euro&&(hasMultiplier)){error="Cette unité ne se saisit pas avec k ou m.";return false;}
            }
            catch(OverflowException){error="Nombre trop grand.";return false;}
            if(spec.unit!=NumberUnit.Euro&&result!=Math.Round(result)){error="Nombre entier attendu. "+ExamplesFor(spec);return false;}
            result=Math.Round(result,0,MidpointRounding.AwayFromZero);
            if(result>9000000000000m||result<-9000000000000m){error="Nombre trop grand.";return false;}
            if(result<0&&spec.min>=0){error="Un nombre négatif n'est pas possible ici.";return false;}
            value=(long)result;return true;
        }

        public static bool TryParse(string text,NumberSpec spec,out long value,out string error)=>TryParse(text,spec,0,out value,out error);

        // Contrôle de bornes : null si la valeur est acceptée, sinon une phrase française.
        public static string CheckRange(long value,NumberSpec spec)
        {
            if(value<spec.min)return "Trop bas : minimum "+NumberFormatFr.FormatPlain(spec.min,spec)+".";
            if(value>spec.max)return "Trop haut : maximum "+NumberFormatFr.FormatPlain(spec.max,spec)+".";
            return null;
        }

        static string ExamplesFor(NumberSpec spec)
        {
            switch(spec.unit)
            {
                case NumberUnit.Euro:return Examples;
                case NumberUnit.Percent:return "Exemple : 35 ou 35 %.";
                case NumberUnit.Years:return "Exemple : 3 ou 3 ans.";
                case NumberUnit.Days:return "Exemple : 90 ou 90 jours.";
                default:return "Saisissez un nombre entier.";
            }
        }

        // Sépare la partie numérique (chiffres, séparateurs, signe) de la fin (k, m, €, %, ans...). Espaces et apostrophes ignorés.
        static bool Split(string text,out string number,out string tail)
        {
            var num=new StringBuilder();var rest=new StringBuilder();bool inTail=false;
            foreach(char raw in text.Trim())
            {
                char c=raw;
                if(c==' '||c=='\u00A0'||c=='\u202F'||c=='\u2009'||c=='\''||c=='\u2019')continue;
                if(c=='\u2212'||c=='\u2013')c='-';
                bool numeric=(c>='0'&&c<='9')||c==','||c=='.'||(c=='-'&&num.Length==0&&!inTail);
                if(!inTail&&numeric)num.Append(c);else{inTail=true;rest.Append(c);}
            }
            number=num.ToString();
            string t=rest.ToString().Replace("\u20AC","").ToLowerInvariant();
            foreach(var word in new[]{"euros","euro","eur"})t=t.Replace(word,"");
            tail=t.Trim();
            bool digit=false;foreach(char c in number)if(c>='0'&&c<='9')digit=true;
            return digit;
        }

        // Règles : si « , » et « . » sont présents, le dernier est la virgule décimale ; un séparateur répété sépare les milliers ;
        // un séparateur unique suivi de trois chiffres sans multiplicateur est un séparateur de milliers (« 1.200 » = 1 200).
        static bool ParseDecimal(string number,bool separatorIsDecimal,out decimal value)
        {
            value=0;bool negative=number.StartsWith("-");if(negative)number=number.Substring(1);
            if(number.Length==0||number.IndexOf('-')>=0)return false;
            int commas=0,dots=0;foreach(char c in number){if(c==',')commas++;else if(c=='.')dots++;}
            string normalized;
            if(commas>0&&dots>0)
            {
                int lastComma=number.LastIndexOf(','),lastDot=number.LastIndexOf('.');
                char decimalChar=lastComma>lastDot?',':'.';char thousands=decimalChar==','?'.':',';
                if((decimalChar==','?commas:dots)!=1)return false;
                if(!GroupsOfThree(number.Substring(0,Math.Max(lastComma,lastDot)),thousands))return false;
                normalized=number.Replace(thousands.ToString(),"").Replace(decimalChar,'.');
            }
            else if(commas+dots==0)normalized=number;
            else
            {
                char sep=commas>0?',':'.';int count=commas+dots;
                if(count>1){if(!GroupsOfThree(number,sep))return false;normalized=number.Replace(sep.ToString(),"");}
                else
                {
                    int at=number.IndexOf(sep);string before=number.Substring(0,at),after=number.Substring(at+1);
                    bool thousandsLike=!separatorIsDecimal&&after.Length==3&&before.Length>=1&&before.Length<=3&&before[0]!='0';
                    if(thousandsLike)normalized=before+after;
                    else{if(before.Length==0)before="0";normalized=before+"."+after;}
                }
            }
            if(normalized.EndsWith("."))normalized=normalized.TrimEnd('.');
            if(!decimal.TryParse(normalized,System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out value))return false;
            if(negative)value=-value;return true;
        }

        // « 1.200.000 » : un à trois chiffres, puis des groupes de trois exactement.
        static bool GroupsOfThree(string text,char sep)
        {
            var parts=text.Split(sep);if(parts.Length<2)return false;
            if(parts[0].Length<1||parts[0].Length>3)return false;
            for(int i=1;i<parts.Length;i++)if(parts[i].Length!=3)return false;
            return true;
        }
    }
}
