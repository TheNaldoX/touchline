using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Statistiques avancées de la recherche de remplaçant, tous joueurs de tous les championnats simulés.
    // Match joué par le moteur : mesurées (tirs, xG, xA, dribbles, passes). Match des autres clubs : estimées à partir
    // du score, du poste, du temps de jeu et des attributs, sans le générateur de carrière (résultats et notes inchangés).
    // Une ligne par joueur et par saison (saison en cours et précédente seulement). xG et xA hors penalty, en millièmes.
    [Serializable] public class ScoutLine:ISaveCopy
    {
        public object SaveCopy()=>MemberwiseClone();
        public string id;
        public int apps,minutes,goals,assists,keyPasses,tackles,saves,conceded,cleanSheets,shots,xg,xa,dribbles,progressive,passes,estimatedMinutes;
        public void Add(PlayerMatchLine m)
        {
            var s=m.scout;if(s==null)return;
            apps++;minutes+=m.minutes;goals+=m.goals;assists+=m.assists;keyPasses+=m.keyPasses;tackles+=m.tackles;saves+=m.saves;
            conceded+=m.conceded;if(m.cleanSheet)cleanSheets++;
            shots+=s.shots;xg+=s.xg;xa+=s.xa;dribbles+=s.dribbles;progressive+=s.progressive;passes+=s.passes;estimatedMinutes+=s.estimatedMinutes;
        }
    }

    public static class ScoutModel
    {
        public const float PenaltyXg=.76f,PenaltyWindowSeconds=90f;    // valeur xG d'un penalty dans le moteur et délai maximal entre son annonce et la frappe
        public const int OtherShotsBase=4,OtherShotsSpread=5;          // tirs d'une équipe hors buts et tirs servis par une passe clé : 4 à 8
        public const float GoalXgFloor=.08f,GoalXgSpread=.45f;         // xG d'un tir qui finit au fond (moyenne ~0,26)

        // Lignes d'un match joué par le moteur : complète `lines` du côté `side` avec les valeurs mesurées.
        public static void Measure(MatchState m,int side,List<PlayerMatchLine> lines)
        {
            if(m?.data==null||lines==null)return;
            var by=new Dictionary<string,PlayerMatchLine>(StringComparer.Ordinal);
            foreach(var l in lines){l.scout=new ScoutLine();by[l.id]=l;}
            foreach(var h in m.data.heat)if(h.side==side&&by.TryGetValue(h.id,out var l)){l.scout.passes=h.passes;l.scout.progressive=h.progressive;l.scout.dribbles=h.dribbles;}
            foreach(var e in m.events){
                if(e.kind!="shot"||e.side!=side||IsPenalty(m,e))continue;
                int xg=(int)Math.Round(e.xg*1000);
                if(e.player!=null&&by.TryGetValue(e.player,out var shooter)){shooter.scout.shots++;shooter.scout.xg+=xg;}
                if(!string.IsNullOrEmpty(e.keyPass)&&by.TryGetValue(e.keyPass,out var passer))passer.scout.xa+=xg;
            }
        }
        static bool IsPenalty(MatchState m,MatchEvent e)=>Math.Abs(e.xg-PenaltyXg)<1e-4f&&m.data.marks.Any(k=>k.kind=="penalty"&&k.side==e.side&&e.time>=k.time&&e.time-k.time<=PenaltyWindowSeconds);

        static string Role(PlayerData p,string group)
        {
            var r=FootballPositions.Canonical(p.positions!=null&&p.positions.Length>0?p.positions[0]:p.position);
            switch(r){
                case "CB":case "LB":case "RB":case "LWB":case "RWB":case "DM":case "CM":case "AM":case "LM":case "RM":case "LW":case "RW":case "ST":case "CF":case "SS":return r;
                default:return group=="GK"?"GK":group=="DF"?"CB":group=="MF"?"CM":"ST";
            }
        }
        // Repères par 90 minutes, calés sur les moyennes du moteur pour que mesuré et estimé restent comparables.
        // shot : poids dans le partage des tirs ; xg : qualité moyenne d'un tir ; passes réussies, passes progressives, dribbles.
        static (float shot,float xg,float passes,float progressive,float dribbles) Profile(string role)
        {
            switch(role){
                case "GK":return (0f,0f,7f,4f,0f);
                case "CB":return (.4f,.08f,15f,10f,.15f);
                case "LB":case "RB":case "LWB":case "RWB":return (.45f,.05f,15f,11f,.55f);
                case "DM":return (.6f,.05f,30f,13.5f,.7f);
                case "CM":return (1.1f,.055f,29f,13f,1.2f);
                case "AM":case "SS":return (2f,.07f,27f,11f,2f);
                case "LM":case "RM":return (1.5f,.065f,26f,10f,2f);
                case "LW":case "RW":return (2.6f,.07f,25f,7.5f,2.6f);
                default:return (3.6f,.10f,25f,4.3f,1.7f);
            }
        }

        // Match résolu par un score : répartit tirs, xG et xA de façon cohérente avec les buteurs et passeurs déjà tirés.
        // `goals` : (buteur, passeur ou null) de chaque but ; `extraPassers` : auteurs des passes clés non décisives.
        public static void Estimate(IList<(PlayerData p,string group,PlayerMatchLine line)> team,IList<(string scorer,string passer)> goals,IList<string> extraPassers,string key,Func<string,uint> hash)
        {
            int n=team.Count;if(n==0)return;
            float Unit(string k)=>(hash(k)%10000)/10000f;
            var profile=new (float shot,float xg,float passes,float progressive,float dribbles)[n];var weight=new float[n];var quality=new float[n];float total=0;
            var index=new Dictionary<string,int>(StringComparer.Ordinal);
            for(int i=0;i<n;i++){
                var (p,group,line)=team[i];index[line.id]=i;profile[i]=Profile(Role(p,group));
                float share=line.minutes/(float)AiMatchStats.MatchMinutes,positioning=Math.Max(20,p.Attribute("positioning")),finishing=Math.Max(20,p.Attribute("finishing"));
                weight[i]=profile[i].shot*share*(float)Math.Pow((positioning+finishing)/130f,2);total+=weight[i];
                quality[i]=profile[i].xg*(.6f+.6f*positioning/100f);
                var s=new ScoutLine{estimatedMinutes=line.minutes};line.scout=s;
                // Volume de jeu : repère du poste, pondéré par l'attribut concerné et la forme du jour.
                float Volume(float per90,float attribute,float exponent,string tag)
                {
                    float expected=per90*share*(float)Math.Pow(Math.Max(20,attribute)/65f,exponent)*(.6f+.8f*Unit("sc/"+tag+"/"+key+"/"+line.id));
                    return (float)Math.Floor(expected+Unit("sr/"+tag+"/"+key+"/"+line.id));
                }
                s.passes=(int)Volume(profile[i].passes,p.Attribute("shortPassing"),1.5f,"pa");
                s.progressive=Math.Min(s.passes,(int)Volume(profile[i].progressive,(p.Attribute("vision")+p.Attribute("longPassing"))/2f,1.5f,"pr"));
                if(profile[i].dribbles>0)s.dribbles=(int)Volume(profile[i].dribbles,p.Attribute("dribbling"),3f,"dr");
            }
            // Un tireur au hasard pondéré, différent du passeur.
            int Shooter(int not,uint draw)
            {
                float sum=not>=0?total-weight[not]:total;if(sum<=0)return -1;
                float target=draw%100000/100000f*sum,acc=0;int last=-1;
                for(int i=0;i<n;i++){if(i==not||weight[i]<=0)continue;acc+=weight[i];last=i;if(target<acc)return i;}
                return last;
            }
            void Shot(int shooter,int passer,float xg)
            {
                int milli=(int)Math.Round(xg*1000);
                if(shooter>=0){team[shooter].line.scout.shots++;team[shooter].line.scout.xg+=milli;}
                if(passer>=0)team[passer].line.scout.xa+=milli;
            }
            float ChanceXg(int i,string tag)
            {
                if(i<0)return 0;
                return Mathx.Clamp(quality[i]*(.25f-.75f*(float)Math.Log(1.0-Unit(tag))),.02f,.6f);
            }
            for(int g=0;g<goals.Count;g++){
                int scorer=index.TryGetValue(goals[g].scorer,out var si)?si:-1,passer=goals[g].passer!=null&&index.TryGetValue(goals[g].passer,out var pi)?pi:-1;
                float u=Unit("sg/"+key+"/"+g);Shot(scorer,passer,GoalXgFloor+GoalXgSpread*u*(float)Math.Sqrt(u));
            }
            for(int k=0;k<extraPassers.Count;k++){
                int passer=index.TryGetValue(extraPassers[k],out var pi)?pi:-1;int shooter=Shooter(passer,hash("sks/"+key+"/"+k));
                if(shooter>=0)Shot(shooter,passer,ChanceXg(shooter,"skx/"+key+"/"+k));
            }
            int others=OtherShotsBase+(int)(hash("so/"+key)%OtherShotsSpread);
            for(int k=0;k<others;k++){int shooter=Shooter(-1,hash("sos/"+key+"/"+k));Shot(shooter,-1,ChanceXg(shooter,"sox/"+key+"/"+k));}
        }
    }

    public partial class Career
    {
        [NonSerialized] Dictionary<string,ScoutLine> scoutIndex;[NonSerialized] List<ScoutLine> scoutIndexOf;
        void AddScoutLine(PlayerMatchLine m)
        {
            if(world==null||m?.scout==null)return;var d=AiDepth();
            if(d.scoutSeason!=world.year)RollScoutSeason(world.year);
            if(scoutIndex==null||!ReferenceEquals(scoutIndexOf,d.scout)){
                scoutIndexOf=d.scout;scoutIndex=new Dictionary<string,ScoutLine>(StringComparer.Ordinal);foreach(var l in d.scout)scoutIndex[l.id]=l;}
            if(!scoutIndex.TryGetValue(m.id,out var line)){line=new ScoutLine{id=m.id};d.scout.Add(line);scoutIndex[m.id]=line;}
            line.Add(m);
        }
        // Nouvelle saison : la saison qui s'achève devient la « précédente » ; une saison plus ancienne est abandonnée.
        void RollScoutSeason(int season)
        {
            var d=AiDepth();if(d.scoutSeason==season)return;
            d.scoutPrevious=d.scoutSeason==season-1?d.scout:new List<ScoutLine>();d.scout=new List<ScoutLine>();d.scoutSeason=season;
        }
        public IReadOnlyList<ScoutLine> ScoutLines(bool previous)
        {
            var d=world?.aiDepth;if(d==null)return new List<ScoutLine>();
            // Sauvegarde dont la saison suivie est dépassée (aucun match depuis la reprise).
            if(d.scoutSeason!=world.year)return previous&&d.scoutSeason==world.year-1?d.scout:new List<ScoutLine>();
            return previous?d.scoutPrevious:d.scout;
        }
    }
}
