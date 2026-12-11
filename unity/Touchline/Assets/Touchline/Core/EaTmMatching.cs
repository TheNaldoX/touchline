using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Appariement de noms de joueurs et de clubs entre le jeu, EA et Transfermarkt (flou, deterministe).
    public static class NameMatch
    {
        public static string[] Tokens(string s)=>OpenDataImporter.Norm(s).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        // 0 : incompatible, 1 : meme nom de famille et initiale, 2 : un nom contient l'autre, 3 : identiques.
        public static int Compat(string a,string b)
        {
            var ta=Tokens(a);var tb=Tokens(b);if(ta.Length==0||tb.Length==0)return 0;
            if(string.Join(" ",ta)==string.Join(" ",tb))return 3;
            var sa=new HashSet<string>(ta);var sb=new HashSet<string>(tb);
            var (small,big)=sa.Count<=sb.Count?(sa,sb):(sb,sa);
            if(small.All(big.Contains)&&(small.Count>1||small.First().Length>=4))return 2;
            // Noms de famille composes : au moins deux jetons de plus de 2 lettres en commun.
            if(sa.Count(t=>t.Length>2&&sb.Contains(t))>=2)return 2;
            if(ta[ta.Length-1]==tb[tb.Length-1]&&ta[0][0]==tb[0][0])return 1;
            // Nom unique (ex : "Vinicius Junior" / "Vini Jr") : un jeton de 5 lettres ou plus commun et meme initiale.
            if(sa.Any(t=>t.Length>=5&&sb.Contains(t))&&ta[0][0]==tb[0][0])return 1;
            return 0;
        }
    }
    public static class ClubNameMatch
    {
        static readonly HashSet<string> Stop=new HashSet<string>{"fc","cf","sc","ac","as","afc","ca","cd","ud","sd","sv","fk","ssc","us","club","de","the","calcio","fsv","tsv","vfl","vfb","sk","if","bk","ik","ff","og","gd","cs","cr","rc","1","and","y","e","la","le","el","il","do","da","di","du","des","des"};
        static readonly (string from,string to)[] Alias=
        {
            ("man utd","manchester united"),("man city","manchester city"),("spurs","tottenham hotspur"),("psg","paris saint germain"),("paris sg","paris saint germain"),
            ("ol","lyon"),("om","marseille"),("utd","united"),("jrs","juniors"),("nott m","nottingham"),("n forest","nottingham forest"),("wolves","wolverhampton wanderers"),
            ("sheff","sheffield"),("brighton","brighton hove albion"),("bayern","bayern munchen"),("munchen","munchen"),("inter","internazionale"),("gladbach","monchengladbach"),
            ("mgladbach","monchengladbach"),("atl","atletico"),("dep","deportivo"),("sporting cp","sporting"),("al","al")
        };
        public static string[] Tokens(string name)
        {
            string s=" "+OpenDataImporter.Norm(name)+" ";
            foreach(var (f,t) in Alias)s=s.Replace(" "+f+" "," "+t+" ");
            var all=s.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            var kept=all.Where(t=>!Stop.Contains(t)).ToArray();
            return kept.Length>0?kept:all;
        }
        static bool Tok(string a,string b)=>a==b||(a.Length>=3&&b.StartsWith(a))||(b.Length>=3&&a.StartsWith(b));
        // 0..1 : part des jetons du plus petit nom retrouves dans l'autre (egalite ou prefixe), pondere par la taille relative.
        public static float Similarity(string a,string b)
        {
            var ta=Tokens(a);var tb=Tokens(b);if(ta.Length==0||tb.Length==0)return 0;
            var (small,big)=ta.Length<=tb.Length?(ta,tb):(tb,ta);
            int hit=small.Count(s=>big.Any(x=>Tok(s,x)));
            return .75f*hit/small.Length+.25f*hit/big.Length;
        }
    }
    // Donnees Transfermarkt (jeu de donnees salimt/football-datasets) utiles au jeu.
    [Serializable] public class TmProfile
    {
        public string id,name,birth,club,citizenship,contractExpires,position;
        public int heightCm,caps,capGoals;
        public long value;public string valueDate;
        public float injuryDaysPerYear=-1;   // -1 : aucune ligne de blessure
    }
    public class TmIndex
    {
        readonly Dictionary<string,List<TmProfile>> byBirth=new Dictionary<string,List<TmProfile>>();
        public int Count;
        public TmIndex(IEnumerable<TmProfile> all)
        {
            foreach(var p in all)
            {
                if(string.IsNullOrEmpty(p.birth))continue;
                if(!byBirth.TryGetValue(p.birth,out var l))byBirth[p.birth]=l=new List<TmProfile>();
                l.Add(p);Count++;
            }
        }
        // Date de naissance exacte obligatoire ; nom compatible, ou (club proche et nationalite identique).
        public TmProfile Find(string name,string birthIso,string club,string nationality)
        {
            if(string.IsNullOrEmpty(birthIso)||!byBirth.TryGetValue(birthIso,out var cands))return null;
            TmProfile best=null;float bestScore=0;
            foreach(var c in cands)
            {
                int nm=NameMatch.Compat(name,c.name);
                float cs=string.IsNullOrEmpty(club)||string.IsNullOrEmpty(c.club)?0f:ClubNameMatch.Similarity(club,c.club);
                bool nat=!string.IsNullOrEmpty(nationality)&&(c.citizenship??"").Split(',','/').Any(x=>x.Trim()==nationality);
                if(nm==0&&!(cs>=.6f&&nat))continue;
                float score=nm*10+cs*3+(nat?1:0)+(c.value>0?.5f:0);
                if(score>bestScore){bestScore=score;best=c;}
            }
            return best;
        }
    }
    public static class TmMerge
    {
        // Echeance de contrat : retenue seulement si posterieure a la saison de depart (sinon le contrat TM est un snapshot perime).
        public static string ContractUntil(string tmDate,int minYear)
        {
            if(string.IsNullOrEmpty(tmDate)||tmDate.Length<10)return "";
            return int.TryParse(tmDate.Substring(0,4),out var y)&&y>=minYear?tmDate.Substring(0,10):"";
        }
        // Propension aux blessures (multiplicateur 0,6-1,6) : jours manques par an sur les cinq dernieres saisons, 25 j/an = 1,0.
        public static float InjuryProneness(float daysPerYear)=>daysPerYear<0?0f:Math.Max(.6f,Math.Min(1.6f,.6f+daysPerYear/25f*.4f));
    }
}
