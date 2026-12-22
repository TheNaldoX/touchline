using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // « Pack de logos » à la Football Manager : le dépôt ne contient aucun logo ; le joueur dépose ses propres
    // images dans <dossier de l'application>/logos/{ligues,diffuseurs,clubs,sponsors}/<id>.png (format : docs/LOGO_PACK.md).
    // Sans image, l'habillage affiche un insigne généré (initiales + couleurs). Logique pure : le système de
    // fichiers est passé en fonction pour être testable sans Unity.
    public static class LogoPack
    {
        public const string Folder="logos";
        public const string Leagues="ligues",Broadcasters="diffuseurs",Clubs="clubs",Sponsors="sponsors"; // sponsors/<FileStem(nom de la marque)>
        public static readonly string[] Kinds={Leagues,Broadcasters,Clubs,Sponsors};
        public static readonly string[] Extensions={".png",".jpg",".jpeg"};
        public const int MaxInitials=3;            // lettres d'un insigne généré
        public const string NeutralColor="#33475B"; // fond d'insigne sans couleur de club connue

        // Nom de fichier sans extension : minuscules, '+' -> « plus », autres signes -> '-'.
        // « Canal+ » -> « canal-plus », « beIN Sports » -> « bein-sports », « fra.1 » -> « fra.1 ».
        public static string FileStem(string id)
        {
            var s=new System.Text.StringBuilder();
            foreach(char raw in (id??"").Trim().ToLowerInvariant()){
                char c=raw;
                if(c=='+'){if(s.Length>0&&s[s.Length-1]!='-')s.Append('-');s.Append("plus");continue;}
                if((c>='a'&&c<='z')||(c>='0'&&c<='9')||c=='.'||c=='_')s.Append(c);
                else if(s.Length>0&&s[s.Length-1]!='-')s.Append('-');
            }
            return s.ToString().Trim('-');
        }
        public static string KindFolder(string root,string kind)=>Combine(Combine(root,Folder),kind);

        // Chemin de la première image trouvée pour cet id (puis pour l'alias, ex. « team-172 » tiré de
        // ClubData.logo), ou null : l'appelant affiche alors l'insigne généré.
        public static string Resolve(string root,string kind,string id,Func<string,bool> exists,string alias=null)
        {
            if(string.IsNullOrEmpty(root)||exists==null)return null;
            foreach(var stem in new[]{FileStem(id),FileStem(alias)}.Where(s=>s.Length>0).Distinct())
                foreach(var ext in Extensions){var path=Combine(KindFolder(root,kind),stem+ext);if(exists(path))return path;}
            return null;
        }
        // Alias d'un club : nom de fichier de ClubData.logo sans dossier ni extension (« media/team-172.png » -> « team-172 »).
        // Nom de ressource livrée (Resources/Logos) pour un club ou une ligue ; null si ce type n'en a pas.
        public static string ResourceName(string kind,string id)
        {
            string stem=FileStem(id);if(stem.Length==0)return null;
            // Les fichiers livrés portent l'identifiant brut (certains contiennent « ß ») : pas de FileStem ici.
            if(kind==Clubs)return "Logos/club-"+id.Trim();
            if(kind==Leagues)return "Logos/"+stem;
            return null;
        }
        public static string ClubAlias(string logo)
        {
            if(string.IsNullOrWhiteSpace(logo))return null;
            string name=logo.Replace('\\','/');name=name.Substring(name.LastIndexOf('/')+1);int dot=name.LastIndexOf('.');
            return dot>0?name.Substring(0,dot):name;
        }
        public static bool IsImage(string file)=>Extensions.Any(e=>(file??"").EndsWith(e,StringComparison.OrdinalIgnoreCase));
        public static int CountImages(IEnumerable<string> files)=>files?.Count(IsImage)??0;

        // Insigne de repli : initiales significatives (« Olympique de Marseille » -> « OM »).
        static readonly HashSet<string> Minor=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"de","du","des","la","le","les","d","l","of","the","and","et","y","del","di"};
        public static string Initials(string name)
        {
            var words=(name??"").Split(new[]{' ','-','\'','’','.'},StringSplitOptions.RemoveEmptyEntries).Where(w=>!Minor.Contains(w)).ToArray();
            if(words.Length==0)return "?";
            if(words.Length==1)return words[0].Substring(0,Math.Min(MaxInitials,words[0].Length)).ToUpperInvariant();
            return string.Concat(words.Take(MaxInitials).Select(w=>char.ToUpperInvariant(w[0])));
        }
        // Couleur de fond : couleur du club si valide (#RGB ou #RRGGBB), sinon teinte stable tirée du nom.
        public static string BadgeColor(string color,string name)
        {
            if(IsHexColor(color))return color;
            uint h=BroadcastIdentities.StableHash(name);
            return h==0?NeutralColor:"#"+(0x30+(h&0x5F)).ToString("X2")+(0x30+((h>>8)&0x5F)).ToString("X2")+(0x30+((h>>16)&0x5F)).ToString("X2");
        }
        public static bool IsHexColor(string s)=>!string.IsNullOrEmpty(s)&&s[0]=='#'&&(s.Length==4||s.Length==7)&&s.Skip(1).All(Uri.IsHexDigit);
        static string Combine(string a,string b)=>string.IsNullOrEmpty(a)?b:a.TrimEnd('/','\\')+"/"+b;
    }
}
