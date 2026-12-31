using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Vitrine des trophées : palmarès réel du club avant la carrière (Wikidata, CC0, collecté par la CI :
    // tools/OpenData/fetch_club_honours.py, fichier Resources/Data/club-honours.txt) et titres gagnés en carrière
    // (world.honours), réunis par compétition. Rien n'est inventé : un club ou une saison absents du fichier restent absents.
    public enum TrophyKind { League, Cup, SuperCup, Continental, World, LowerLeague }
    public sealed class RealHonour { public string club,competition,name,english;public string[] seasons; }
    public sealed class CabinetTrophy
    {
        public string name;public TrophyKind kind;
        public List<string> real=new List<string>();     // saisons d'avant la carrière, « 1998-99 » ou « 1998 », de la plus récente à la plus ancienne
        public List<int> career=new List<int>();          // années de début de saison gagnées en carrière, de la plus récente à la plus ancienne
        public int Count=>real.Count+career.Count;
        public int LastYear=>career.Count>0?career[0]:real.Count>0?ClubHonours.FirstYear(real[0]):0;
    }
    public static class ClubHonours
    {
        public const string ResourcePath="Data/club-honours";
        public const int CareerStartYear=2026;   // première saison jouée (valeur initiale de WorldState.year) : le palmarès réel s'arrête avant
        // Lignes : club <TAB> QID du club <TAB> QID de la compétition <TAB> nom français <TAB> nom anglais <TAB> saisons séparées par des virgules.
        public static Dictionary<string,List<RealHonour>> Parse(string text)
        {
            var result=new Dictionary<string,List<RealHonour>>();if(string.IsNullOrEmpty(text))return result;
            foreach(var raw in text.Split('\n')){
                var cells=raw.TrimEnd('\r').Split('\t');if(cells.Length<6||cells[0].Length==0||cells[3].Length==0)continue;
                var seasons=cells[5].Split(',').Select(s=>s.Trim()).Where(s=>FirstYear(s)>0).Distinct().OrderByDescending(FirstYear).ToArray();if(seasons.Length==0)continue;
                if(!result.TryGetValue(cells[0],out var list))result[cells[0]]=list=new List<RealHonour>();
                list.Add(new RealHonour{club=cells[0],competition=cells[2],name=cells[3],english=cells[4],seasons=seasons});
            }
            return result;
        }
        public static int FirstYear(string season)=>season!=null&&season.Length>=4&&int.TryParse(season.Substring(0,4),out int y)?y:0;
        // « 2026-27 » pour une saison à cheval, comme dans le fichier.
        public static string SeasonLabel(int year)=>year+"-"+((year+1)%100).ToString("00");

        static readonly string[] Dropped={"de football","football","de l uefa","uefa","de la fifa","fifa"};
        static readonly (string from,string to)[] Same={("ligue europa conference","conference league"),("europa conference league","conference league"),("ligue europa","europa league"),("champions league","ligue des champions")};
        // Clé de rapprochement d'un nom de compétition : sans accents, sans « de football », sans espaces.
        public static string Key(string name)
        {
            string s=" "+OpenDataImporter.Norm(name)+" ";
            foreach(var d in Dropped)s=s.Replace(" "+d+" "," ");
            s=s.Trim();foreach(var (from,to) in Same)if(s==from)s=to;
            return s.Replace(" ","");
        }
        // Nom affiché : majuscule initiale, sans « de football » (toutes les compétitions du jeu en sont).
        public static string Display(string name)
        {
            if(string.IsNullOrEmpty(name))return "";string s=name.Trim();
            foreach(var tail in new[]{" de football"," de soccer"})if(s.EndsWith(tail,StringComparison.OrdinalIgnoreCase))s=s.Substring(0,s.Length-tail.Length);
            s=s.Replace(" de football de "," de ");
            return char.ToUpperInvariant(s[0])+s.Substring(1);
        }
        static bool Has(string s,params string[] words)=>words.Any(w=>(" "+s+" ").Contains(" "+w+" "));
        // Famille du trophée, pour le dessin : déduite du nom (français ou anglais), jamais d'un logo.
        public static TrophyKind KindOf(string name,string english=null)
        {
            string s=OpenDataImporter.Norm(name)+" "+OpenDataImporter.Norm(english);
            if(Has(s,"intercontinentale","intercontinental","mondial","mondiale","world","monde"))return TrophyKind.World;
            if(Has(s,"supercoupe","supercup","supercopa","supercoppa","supertaca","superpokal","superpuchar","trophee","shield","super")&&!Has(s,"superliga","superligaen","superettan","superleague","lig","league","liga","ligue"))return TrophyKind.SuperCup;
            if(Has(s,"champions","uefa","europa","conference","libertadores","sudamericana","concacaf","afc","caf","ofc","coupes","europe","europeens","european","intertoto","foires","fairs","latine","latin","mitropa","mercosur","merconorte","conmebol","recopa","interamericana"))return TrophyKind.Continental;
            if(Has(s,"coupe","cup","copa","coppa","pokal","taca","beker","puchar","kupa","kupasi","cupa","pohar","kup","trophy","challenge"))return TrophyKind.Cup;
            if(Has(s,"deuxieme","troisieme","quatrieme","cinquieme","second","third","fourth","segunda","eerste")||s.Contains("ligue 2")||s.Contains("serie b")||s.Contains("serie c")||s.Contains("serie d")
                ||s.Contains("2 bundesliga")||s.Contains("league one")||s.Contains("league two")||s.Contains("efl championship"))return TrophyKind.LowerLeague;
            return TrophyKind.League;
        }
        public static TrophyKind KindOfCompetitionId(string id)=>id=="ucl"||id=="uel"||id=="uecl"?TrophyKind.Continental:id!=null&&id.StartsWith("cup-",StringComparison.Ordinal)?TrophyKind.Cup:TrophyKind.League;

        // Vitrine d'un club : un trophée par compétition. Un titre de carrière rejoint la ligne réelle de même nom (français ou anglais) ;
        // sinon il ouvre sa propre ligne. Une saison réelle qui recouvre une saison de carrière (base plus récente que la sauvegarde) est ignorée.
        public static List<CabinetTrophy> Cabinet(IEnumerable<RealHonour> real,IEnumerable<TrophyLine> career,Func<string,string> competitionName,int careerStartYear,Func<string,TrophyKind> kindOfCompetition=null)
        {
            var byKey=new Dictionary<string,CabinetTrophy>();var list=new List<CabinetTrophy>();
            foreach(var h in real??Enumerable.Empty<RealHonour>()){
                var seasons=h.seasons.Where(s=>FirstYear(s)<careerStartYear).ToList();if(seasons.Count==0)continue;
                string key=Key(h.name);
                if(!byKey.TryGetValue(key,out var t)){t=new CabinetTrophy{name=Display(h.name),kind=KindOf(h.name,h.english)};list.Add(t);byKey[key]=t;string other=Key(h.english);if(other.Length>0&&!byKey.ContainsKey(other))byKey[other]=t;}
                foreach(var s in seasons)if(!t.real.Contains(s))t.real.Add(s);
            }
            foreach(var line in career??Enumerable.Empty<TrophyLine>()){
                if(line.years.Count==0)continue;string name=competitionName(line.competition);string key=Key(name);
                if(!byKey.TryGetValue(key,out var t)){t=new CabinetTrophy{name=name,kind=kindOfCompetition!=null?kindOfCompetition(line.competition):KindOfCompetitionId(line.competition)};list.Add(t);byKey[key]=t;}
                foreach(int y in line.years)if(!t.career.Contains(y))t.career.Add(y);
            }
            foreach(var t in list){t.real=t.real.OrderByDescending(FirstYear).ToList();t.career.Sort((a,b)=>b.CompareTo(a));}
            return list.OrderBy(t=>KindRank(t.kind)).ThenByDescending(t=>t.Count).ThenByDescending(t=>t.LastYear).ThenBy(t=>t.name,StringComparer.Ordinal).ToList();
        }
        // Ordre des étagères : championnats, coupes nationales, supercoupes, coupes continentales, titres mondiaux, divisions inférieures.
        public static int KindRank(TrophyKind kind)=>kind==TrophyKind.League?0:kind==TrophyKind.Cup?1:kind==TrophyKind.SuperCup?2:kind==TrophyKind.Continental?3:kind==TrophyKind.World?4:5;
        public static string KindLabel(TrophyKind kind)=>kind==TrophyKind.League?"Championnats":kind==TrophyKind.Cup?"Coupes nationales":kind==TrophyKind.SuperCup?"Supercoupes":kind==TrophyKind.Continental?"Coupes continentales":kind==TrophyKind.World?"Titres mondiaux":"Divisions inférieures";
        // Résumé d'une ligne : dernières saisons d'abord, celles de la carrière en tête.
        public static string SeasonsText(CabinetTrophy t,int max)
        {
            var all=t.career.Select(SeasonLabel).Concat(t.real).ToList();
            return string.Join(" · ",all.Take(max))+(all.Count>max?" · +"+(all.Count-max):"");
        }
    }
}
