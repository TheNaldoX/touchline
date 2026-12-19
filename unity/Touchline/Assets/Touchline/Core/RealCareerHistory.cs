using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Touchline.Core
{
    // Historique reel (Transfermarkt, jeu de donnees salimt/football-datasets) : transferts et saisons par club.
    // Lecture seule, hors simulation : ne modifie ni statistiques de carriere, ni contrats, ni valeur.
    // Format texte (une ligne par fait, tabulations), gzip dans Resources/Data/career-history.bytes :
    //   P<tab>tmId  /  B<tab>lieu<tab>pays<tab>club de formation (vide = non documente)  /  T<tab>date<tab>de<tab>vers<tab>frais<tab>type  /  S<tab>saison<tab>club<tab>matchs<tab>buts<tab>passes<tab>minutes[<tab>jaunes<tab>rouges]
    [Serializable] public sealed class RealTransfer { public string date,from,to,type; public long fee; }
    [Serializable] public sealed class RealSeason { public string season,club; public int apps,goals,assists,minutes,yellows,reds; }
    public sealed class RealCareer { public string birthPlace="",birthCountry="",formationClub="";public readonly List<RealTransfer> transfers=new List<RealTransfer>();public readonly List<RealSeason> seasons=new List<RealSeason>(); }
    public sealed class RealCareerHistory
    {
        readonly string text;readonly Dictionary<string,int> index=new Dictionary<string,int>(StringComparer.Ordinal);
        public int Count=>index.Count;
        public RealCareerHistory(string text)
        {
            this.text=text??"";int pos=0;
            while(pos<this.text.Length)
            {
                int end=this.text.IndexOf('\n',pos);if(end<0)end=this.text.Length;
                if(end-pos>2&&this.text[pos]=='P'&&this.text[pos+1]=='\t')index[this.text.Substring(pos+2,end-pos-2).TrimEnd('\r')]=end+1;
                pos=end+1;
            }
        }
        public static RealCareerHistory FromGzip(byte[] bytes)
        {
            if(bytes==null||bytes.Length==0)return new RealCareerHistory("");
            using(var gz=new GZipStream(new MemoryStream(bytes),CompressionMode.Decompress))using(var r=new StreamReader(gz,Encoding.UTF8))return new RealCareerHistory(r.ReadToEnd());
        }
        // Clé d'un joueur dans le fichier : identifiant Transfermarkt, sinon « wd: » + identifiant du jeu (données Wikidata des joueurs sans tmId).
        public static string KeyOf(PlayerData p)=>p==null?null:!string.IsNullOrEmpty(p.tmId)?p.tmId:"wd:"+p.id;
        public RealCareer Find(string tmId)
        {
            if(string.IsNullOrEmpty(tmId)||!index.TryGetValue(tmId,out var pos))return null;
            var c=new RealCareer();
            while(pos<text.Length)
            {
                int end=text.IndexOf('\n',pos);if(end<0)end=text.Length;
                var f=text.Substring(pos,end-pos).TrimEnd('\r').Split('\t');pos=end+1;
                if(f[0]=="P")break;
                if(f[0]=="B"&&f.Length>=4){c.birthPlace=f[1];c.birthCountry=f[2];c.formationClub=f[3];}
                else if(f[0]=="T"&&f.Length>=6)c.transfers.Add(new RealTransfer{date=f[1],from=f[2],to=f[3],fee=Num(f[4]),type=f[5]});
                else if(f[0]=="S"&&f.Length>=7)c.seasons.Add(new RealSeason{season=f[1],club=f[2],apps=(int)Num(f[3]),goals=(int)Num(f[4]),assists=(int)Num(f[5]),minutes=(int)Num(f[6]),yellows=f.Length>=9?(int)Num(f[7]):0,reds=f.Length>=9?(int)Num(f[8]):0});
            }
            return c;
        }
        // Saisons reelles a afficher dans les statistiques de carriere : chronologiques (anciennes d'abord), une ligne par saison et club, uniquement avant la premiere saison jouee dans le jeu
        // (firstGameSeason = annee de debut, ex. 2026 pour 2026-27 ; 0 = toutes). Lecture seule, marquee « reel » par l'interface.
        public static List<RealSeason> SeasonRows(RealCareer career,int firstGameSeason)
        {
            if(career==null)return new List<RealSeason>();
            return career.seasons.Where(s=>s.apps>0||s.minutes>0).Where(s=>firstGameSeason<=0||StartYear(s.season)<firstGameSeason&&StartYear(s.season)>0)
                .GroupBy(s=>s.season+"|"+s.club).Select(g=>new RealSeason{season=g.First().season,club=g.First().club,apps=g.Sum(x=>x.apps),goals=g.Sum(x=>x.goals),assists=g.Sum(x=>x.assists),minutes=g.Sum(x=>x.minutes),yellows=g.Sum(x=>x.yellows),reds=g.Sum(x=>x.reds)})
                .OrderBy(s=>StartYear(s.season)).ThenBy(s=>s.club,StringComparer.Ordinal).ToList();
        }
        // « 24/25 » -> 2024 ; « 99/00 » -> 1999 ; autre format -> 0.
        public static int StartYear(string season)
        {
            if(string.IsNullOrEmpty(season)||season.Length<2||!int.TryParse(season.Substring(0,2),NumberStyles.Integer,CultureInfo.InvariantCulture,out var yy))return 0;
            return yy>=50?1900+yy:2000+yy;
        }
        static long Num(string s)=>long.TryParse(s,NumberStyles.Integer,CultureInfo.InvariantCulture,out var v)?v:0;
        public static string Encode(string tmId,IEnumerable<RealTransfer> transfers,IEnumerable<RealSeason> seasons,string birthPlace="",string birthCountry="",string formationClub="")
        {
            var sb=new StringBuilder("P\t"+tmId+"\n");
            if(!string.IsNullOrEmpty(birthPlace)||!string.IsNullOrEmpty(birthCountry)||!string.IsNullOrEmpty(formationClub))sb.Append("B\t").Append(Clean(birthPlace)).Append('\t').Append(Clean(birthCountry)).Append('\t').Append(Clean(formationClub)).Append('\n');
            foreach(var t in transfers)sb.Append("T\t").Append(Clean(t.date)).Append('\t').Append(Clean(t.from)).Append('\t').Append(Clean(t.to)).Append('\t').Append(t.fee.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(Clean(t.type)).Append('\n');
            foreach(var s in seasons)sb.Append("S\t").Append(Clean(s.season)).Append('\t').Append(Clean(s.club)).Append('\t').Append(s.apps).Append('\t').Append(s.goals).Append('\t').Append(s.assists).Append('\t').Append(s.minutes).Append('\t').Append(s.yellows).Append('\t').Append(s.reds).Append('\n');
            return sb.ToString();
        }
        static string Clean(string s)=>(s??"").Replace('\t',' ').Replace('\n',' ').Replace('\r',' ');
    }
}
