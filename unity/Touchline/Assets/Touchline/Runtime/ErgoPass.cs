using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Retouches communes appliquées après la construction de chaque page (règles de docs/UI_REGLES.md) : pas de titre en double
    // entre l'en-tête de l'application et le contenu, libellé court de la boîte de réception quand l'en-tête manque de place.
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
        static string NormTitle(string s)=>(s??"").Trim().ToLowerInvariant();
        void ErgoPostBuild()
        {
            if(content==null||root==null)return;
            // Écran bas : la recherche rejoint la ligne des filtres (une ligne de moins au-dessus de la liste).
            if(root.ClassListContains("short-wide")){var squadSearch=content.Q("squad-search");var squadFilters=content.Q(className:"squad-filters");if(squadSearch!=null&&squadFilters!=null&&squadSearch.parent!=squadFilters)squadFilters.Insert(0,squadSearch);}
            var title=root.Q<Label>("page-title");
            if(title!=null){string t=NormTitle(title.text);
                foreach(var h in content.Query<Label>(className:"heading").ToList().Take(2)){string x=NormTitle(h.text);if(x.Length>2&&(t==x||t.StartsWith(x)||x.StartsWith(t))){h.style.display=DisplayStyle.None;break;}}}
            var inbox=root.Q<Button>("header-inbox");
            if(inbox!=null&&document!=null&&viewportWidth/Mathf.Max(.1f,document.panelSettings.scale)<1100f&&inbox.text.StartsWith("Boîte de réception"))inbox.text="Messages"+inbox.text.Substring("Boîte de réception".Length);
        }
    }
}
