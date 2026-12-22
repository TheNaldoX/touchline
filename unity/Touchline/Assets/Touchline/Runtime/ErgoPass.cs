using System.Text.RegularExpressions;
using UnityEngine;

namespace Touchline
{
    // Libellés publics : jamais d’adresse web ni de libellé technique de source dans les écrans de jeu (docs/UI_REGLES.md).
    public sealed partial class TouchlineApp
    {
        // Source affichable : jamais d'adresse web ni de date technique (« https://en.wikipedia.org/... (consulté 2026-12-14) » devient « Wikipédia (consulté le 14/12/2026) »).
        public static string PublicSource(string raw)
        {
            if(string.IsNullOrEmpty(raw))return "";
            string text=Regex.Replace(raw,@"https?://([^/\s;)]+)[^\s;)]*",m=>{var host=m.Groups[1].Value.ToLowerInvariant();if(host.StartsWith("www."))host=host.Substring(4);return host.EndsWith("wikipedia.org")?"Wikipédia":host.EndsWith("wikidata.org")?"Wikidata":host;});
            return Regex.Replace(text,@"\(consulté (\d{4})-(\d{2})-(\d{2})\)",m=>"(consulté le "+m.Groups[3].Value+"/"+m.Groups[2].Value+"/"+m.Groups[1].Value+")");
        }
        // « 2026-27 French Ligue 1 » (libellé technique de la source) devient « saison 2026-27 ».
        public static string PublicSeason(string raw){var m=Regex.Match(raw??"",@"\d{4}([-/]\d{2,4})?");return m.Success?"saison "+m.Value:"";}
    }
}
