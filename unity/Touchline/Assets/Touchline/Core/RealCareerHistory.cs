using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Touchline.Core
{
    // Historique reel (Transfermarkt, jeu de donnees salimt/football-datasets) : transferts et saisons par club.
    // Lecture seule, hors simulation : ne modifie ni statistiques de carriere, ni contrats, ni valeur.
    // Format texte (une ligne par fait, tabulations), gzip dans Resources/Data/career-history.bytes :
    //   P<tab>tmId  /  T<tab>date<tab>de<tab>vers<tab>frais<tab>type  /  S<tab>saison<tab>club<tab>matchs<tab>buts<tab>passes<tab>minutes
    [Serializable] public sealed class RealTransfer { public string date,from,to,type; public long fee; }
    [Serializable] public sealed class RealSeason { public string season,club; public int apps,goals,assists,minutes; }
    public sealed class RealCareer { public readonly List<RealTransfer> transfers=new List<RealTransfer>();public readonly List<RealSeason> seasons=new List<RealSeason>(); }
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
        public RealCareer Find(string tmId)
        {
            if(string.IsNullOrEmpty(tmId)||!index.TryGetValue(tmId,out var pos))return null;
            var c=new RealCareer();
            while(pos<text.Length)
            {
                int end=text.IndexOf('\n',pos);if(end<0)end=text.Length;
                var f=text.Substring(pos,end-pos).TrimEnd('\r').Split('\t');pos=end+1;
                if(f[0]=="P")break;
                if(f[0]=="T"&&f.Length>=6)c.transfers.Add(new RealTransfer{date=f[1],from=f[2],to=f[3],fee=Num(f[4]),type=f[5]});
                else if(f[0]=="S"&&f.Length>=7)c.seasons.Add(new RealSeason{season=f[1],club=f[2],apps=(int)Num(f[3]),goals=(int)Num(f[4]),assists=(int)Num(f[5]),minutes=(int)Num(f[6])});
            }
            return c;
        }
        static long Num(string s)=>long.TryParse(s,NumberStyles.Integer,CultureInfo.InvariantCulture,out var v)?v:0;
        public static string Encode(string tmId,IEnumerable<RealTransfer> transfers,IEnumerable<RealSeason> seasons)
        {
            var sb=new StringBuilder("P\t"+tmId+"\n");
            foreach(var t in transfers)sb.Append("T\t").Append(Clean(t.date)).Append('\t').Append(Clean(t.from)).Append('\t').Append(Clean(t.to)).Append('\t').Append(t.fee.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(Clean(t.type)).Append('\n');
            foreach(var s in seasons)sb.Append("S\t").Append(Clean(s.season)).Append('\t').Append(Clean(s.club)).Append('\t').Append(s.apps).Append('\t').Append(s.goals).Append('\t').Append(s.assists).Append('\t').Append(s.minutes).Append('\n');
            return sb.ToString();
        }
        static string Clean(string s)=>(s??"").Replace('\t',' ').Replace('\n',' ').Replace('\r',' ');
    }
}
