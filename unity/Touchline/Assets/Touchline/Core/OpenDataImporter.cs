using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Touchline.Core
{
    [Serializable] public class OpenPhoto { public string file,title,license,author,url; }
    [Serializable] public class OpenPlayer
    {
        public string qid,name,birth;
        public string[] clubs,positions,nats;
        public int heightCm,caps,topClubs,careerClubs;
        public OpenPhoto photo;
    }
    [Serializable] public class OpenDataFile { public string source,generatedAt; public OpenPlayer[] players; }
    public class OpenImportReport
    {
        public int matched,added,rated,photos,duplicatesRemoved;
        public Dictionary<string,float> LeagueAverage=new Dictionary<string,float>();
    }
    // Fusion des joueurs Wikidata dans la base du jeu, puis notation par le modele ouvert.
    public static class OpenDataImporter
    {
        // Date de reference des ages (observation des effectifs ESPN du jeu).
        public const string ReferenceDate="2026-10-10";
        const int MinSquadBeforeAdding=26,MaxSquad=34;
        public static string Norm(string s)
        {
            if(string.IsNullOrEmpty(s))return "";
            var d=s.Normalize(NormalizationForm.FormD);var sb=new StringBuilder();
            foreach(char c in d){var cat=CharUnicodeInfo.GetUnicodeCategory(c);if(cat==UnicodeCategory.NonSpacingMark)continue;sb.Append(char.IsLetterOrDigit(c)?char.ToLowerInvariant(c):' ');}
            return string.Join(" ",sb.ToString().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries));
        }
        static bool SameName(string a,string b)
        {
            if(a==b)return true;
            var ta=a.Split(' ');var tb=b.Split(' ');
            return ta.Length>1&&tb.Length>1&&ta[ta.Length-1]==tb[tb.Length-1]&&ta[0][0]==tb[0][0];
        }
        static int Year(string d)=>d!=null&&d.Length>=4&&int.TryParse(d.Substring(0,4),out var y)?y:0;
        public static int AgeAt(string birth,string reference)
        {
            if(!DateTime.TryParse(birth,CultureInfo.InvariantCulture,DateTimeStyles.None,out var b)||!DateTime.TryParse(reference,CultureInfo.InvariantCulture,DateTimeStyles.None,out var r))return 0;
            int a=r.Year-b.Year;if(b.Date>r.AddYears(-a).Date)a--;return a;
        }
        // Poste Wikidata (libelle anglais) -> code canonique, ou null.
        public static string MapPosition(IEnumerable<string> labels)
        {
            foreach(var raw in labels??Enumerable.Empty<string>())
            {
                var l=(raw??"").ToLowerInvariant();
                if(l.Contains("goalkeeper"))return "GK";
                if(l.Contains("centre-back")||l.Contains("center-back")||l.Contains("centre back"))return "CB";
                if(l.Contains("left back")||l.Contains("left-back"))return "LB";
                if(l.Contains("right back")||l.Contains("right-back"))return "RB";
                if(l.Contains("wing-back")||l.Contains("wing back"))return l.Contains("left")?"LWB":"RWB";
                if(l.Contains("defensive midfielder"))return "DM";
                if(l.Contains("attacking midfielder"))return "AM";
                if(l.Contains("winger")||l.Contains("wide"))return l.Contains("left")?"LW":"RW";
                if(l.Contains("striker")||l.Contains("centre-forward")||l.Contains("center forward")||l.Contains("second striker"))return "ST";
                if(l.Contains("midfielder"))return "CM";
                if(l.Contains("forward"))return "ST";
                if(l.Contains("defender"))return "CB";
            }
            return null;
        }
        public static string Group(string canonical)
        {
            switch(canonical){case "GK":return "GB";case "CB":case "LB":case "RB":case "LWB":case "RWB":return "DEF";case "DM":case "CM":case "AM":case "LM":case "RM":return "MIL";default:return "ATT";}
        }
        public static OpenImportReport Merge(Database db,OpenDataFile open,IDictionary<string,string> clubQids=null)
        {
            var rep=new OpenImportReport();
            var byClub=db.players.GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.ToList());
            var career=new Dictionary<string,OpenCareer>();var photoOf=new Dictionary<string,OpenPhoto>();
            var added=new List<PlayerData>();
            var usedQids=new HashSet<string>();
            foreach(var op in open?.players??new OpenPlayer[0])
            {
                if(op?.clubs==null||op.clubs.Length==0||string.IsNullOrEmpty(op.name)||!usedQids.Add(op.qid))continue;
                string n=Norm(op.name);int by=Year(op.birth);
                string club=op.clubs[0];List<PlayerData> squad=null;PlayerData hit=null;
                foreach(var cid in op.clubs)
                {
                    if(!byClub.TryGetValue(cid,out var sq))continue;
                    var h=sq.FirstOrDefault(p=>SameName(Norm(p.name),n)&&(by==0||Year(p.evidence?.birthDate??p.birthDate)==0||Math.Abs(Year(p.evidence?.birthDate??p.birthDate)-by)<=1));
                    if(h!=null){club=cid;squad=sq;hit=h;break;}
                    if(squad==null){club=cid;squad=sq;}
                }
                if(squad==null)continue;
                string pos=MapPosition(op.positions);
                if(hit!=null)
                {
                    rep.matched++;
                    if(!string.IsNullOrEmpty(op.birth)&&string.IsNullOrEmpty(hit.birthDate)){hit.birthDate=op.birth;hit.evidence=hit.evidence??new PlayerIdentityEvidence();if(string.IsNullOrEmpty(hit.evidence.birthDate))hit.evidence.birthDate=op.birth;}
                    if(op.heightCm>=150&&op.heightCm<=215){hit.heightCm=op.heightCm;hit.physiqueSource="https://www.wikidata.org/wiki/"+op.qid;}
                    if(pos!=null&&hit.position==Group(pos)&&(hit.positions==null||hit.positions.Length==0||hit.positions.Length>2))hit.positions=new[]{pos};
                    if(string.IsNullOrEmpty(hit.nationality)&&op.nats?.Length>0)hit.nationality=op.nats[0];
                    career[hit.id]=new OpenCareer{caps=op.caps,topClubs=op.topClubs,careerClubs=op.careerClubs};
                    if(op.photo?.file!=null&&!(op.photo.license??"").StartsWith("Attribution"))photoOf[hit.id]=op.photo;
                }
                else if(squad.Count+added.Count(a=>a.team==club)<MinSquadBeforeAdding&&by>=1975&&pos!=null)
                {
                    var np=new PlayerData{id="wd-"+op.qid,name=op.name,team=club,position=Group(pos),positions=new[]{pos},nationality=op.nats?.Length>0?op.nats[0]:"",
                        birthDate=op.birth,evidence=new PlayerIdentityEvidence{birthDate=op.birth},age=AgeAt(op.birth,ReferenceDate),heightCm=op.heightCm>=150&&op.heightCm<=215?op.heightCm:0,
                        source="https://www.wikidata.org/wiki/"+op.qid,fitness=100,morale=75,number=FreeNumber(squad,added,club)};
                    if(np.age<15||np.age>42)continue;
                    squad.Add(np);added.Add(np);rep.added++;
                    career[np.id]=new OpenCareer{caps=op.caps,topClubs=op.topClubs,careerClubs=op.careerClubs};
                    if(op.photo?.file!=null&&!(op.photo.license??"").StartsWith("Attribution"))photoOf[np.id]=op.photo;
                }
            }
            db.players=db.players.Concat(added).ToArray();
            rep.photos=photoOf.Count;
            RateAdded(db,added,career,rep);
            foreach(var p in db.players)p.photo="";
            Photos=photoOf;
            return rep;
        }
        // Photos retenues apres le dernier Merge (id joueur -> metadonnees Commons).
        public static Dictionary<string,OpenPhoto> Photos=new Dictionary<string,OpenPhoto>();
        static int FreeNumber(List<PlayerData> squad,List<PlayerData> added,string club)
        {
            var used=new HashSet<int>(squad.Select(p=>p.number));for(int n=2;n<100;n++)if(!used.Contains(n))return n;return 99;
        }
        // Seuls les joueurs ajoutes (et ceux sans note) sont notes par le modele ouvert ; les autres gardent leur note.
        public static void RateAdded(Database db,List<PlayerData> added,Dictionary<string,OpenCareer> career,OpenImportReport rep=null)
        {
            var todo=db.players.Where(p=>added.Contains(p)||p.attributes==null||p.attributes.Length==0||p.rating<=0).ToList();
            foreach(var g in todo.GroupBy(p=>p.team))
            {
                var rated=db.players.Where(p=>p.team==g.Key&&!todo.Contains(p)).Select(p=>p.rating).ToList();
                float mean=rated.Count>0?rated.Average():60f;
                OpenDataRatings.RateSquad(g.ToList(),mean-OpenDataRatings.AgeMixCompensationValue,.5f,career);
                if(rep!=null)rep.rated+=g.Count();
            }
            if(rep!=null)foreach(var g in db.players.Join(db.clubs,p=>p.team,c=>c.id,(p,c)=>new{c.league,p.rating}).GroupBy(x=>x.league))rep.LeagueAverage[g.Key??""]=g.Average(x=>x.rating);
        }
        // Notation de tous les joueurs de la base (remplace toute note heritee).
        public static void Rate(Database db,Dictionary<string,OpenCareer> career,OpenImportReport rep=null)
        {
            var tier=db.leagues.ToDictionary(l=>l.id,l=>l.tier);
            var clubsByLeague=db.clubs.GroupBy(c=>c.league??"").ToDictionary(g=>g.Key,g=>g.OrderBy(c=>c.annualRevenue).ThenBy(c=>c.id,StringComparer.Ordinal).ToList());
            var squads=db.players.GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.ToList());
            foreach(var c in db.clubs)
            {
                if(!squads.TryGetValue(c.id,out var squad))continue;
                var order=clubsByLeague[c.league??""];float pct=order.Count<2?.5f:order.IndexOf(c)/(float)(order.Count-1);
                OpenDataRatings.RateSquad(squad,OpenDataRatings.LeagueMean(c.league,tier.TryGetValue(c.league??"",out var t)?t:2),pct,career);
                if(rep!=null)rep.rated+=squad.Count;
            }
            if(rep!=null)foreach(var g in db.players.Join(db.clubs,p=>p.team,c=>c.id,(p,c)=>new{c.league,p.rating}).GroupBy(x=>x.league))rep.LeagueAverage[g.Key??""]=g.Average(x=>x.rating);
        }
        // Controles : doublons, effectifs, gardiens, postes. Retourne les problemes trouves.
        public static List<string> Validate(Database db,int minSquad=18,int maxSquad=40)
        {
            var issues=new List<string>();
            var ids=new HashSet<string>();
            foreach(var p in db.players)if(!ids.Add(p.id))issues.Add("id duplique "+p.id);
            foreach(var g in db.players.GroupBy(p=>p.team+"|"+Norm(p.name)+"|"+Year(p.evidence?.birthDate??p.birthDate)).Where(g=>g.Count()>1))issues.Add("doublon "+g.Key);
            foreach(var g in db.players.GroupBy(p=>p.team))
            {
                if(g.Count()>maxSquad)issues.Add("effectif trop grand "+g.Key+" "+g.Count());
                if(!g.Any(p=>p.Goalkeeper)&&db.clubs?.FirstOrDefault(c=>c.id==g.Key)?.playable!=false)issues.Add("sans gardien "+g.Key);   // un club de recrutement uniquement (non jouable) peut avoir un effectif EA sans gardien
                foreach(var grp in new[]{"DEF","MIL","ATT"})if(g.Count()>=minSquad&&!g.Any(p=>p.position==grp))issues.Add("sans "+grp+" "+g.Key);
            }
            return issues;
        }
    }
}
