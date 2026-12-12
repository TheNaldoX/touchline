using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Rangée d'accès rapide du téléphone plié : pages récentes d'abord, puis les sections fréquentes.
    public static class QuickAccess
    {
        public static readonly string[] Defaults={"Match","Recrutement","Calendrier","Finances","Statistiques","Direction","Formation","Santé"};
        // Sections proposées (hors barre du bas et hors pages sans sens de raccourci).
        public static readonly string[] Allowed={"Match","Recrutement","Calendrier","Finances","Statistiques","Direction","Formation","Santé","Infrastructures","Staff et délégation","Presse","Carrière","Vestiaire"};
        public static List<string> Pick(IEnumerable<string> recent,IEnumerable<string> pinnedElsewhere,string current,int max)
        {
            var skip=new HashSet<string>(pinnedElsewhere??Enumerable.Empty<string>());if(current!=null)skip.Add(current);
            var result=new List<string>();
            foreach(var id in (recent??Enumerable.Empty<string>()).Concat(Defaults))
                if(result.Count<max&&Allowed.Contains(id)&&!skip.Contains(id)&&!result.Contains(id))result.Add(id);
            return result;
        }
    }
}
