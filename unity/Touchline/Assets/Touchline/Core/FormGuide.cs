using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Séquence de forme récente (V / N / D) du bureau du manager.
    public static class FormGuide
    {
        public const string Win="V",Draw="N",Loss="D";
        public static string Letter(bool home,int homeGoals,int awayGoals)
        {
            int own=home?homeGoals:awayGoals,other=home?awayGoals:homeGoals;
            return own>other?Win:own<other?Loss:Draw;
        }
        // Points sur la séquence (3/1/0).
        public static int Points(IEnumerable<string> letters)=>(letters??Enumerable.Empty<string>()).Sum(l=>l==Win?3:l==Draw?1:0);
        // Résumé court : « 3V 1N 1D ».
        public static string Summary(IEnumerable<string> letters)
        {
            var list=(letters??Enumerable.Empty<string>()).ToList();
            return list.Count(l=>l==Win)+"V "+list.Count(l=>l==Draw)+"N "+list.Count(l=>l==Loss)+"D";
        }
    }
}
