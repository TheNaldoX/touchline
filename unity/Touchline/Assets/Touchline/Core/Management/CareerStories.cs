using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Histoires de carrière pilotées par des événements de la boîte de réception (action "story", « À traiter ») :
    // rivalités qui naissent, joueur mécontent, vos propos qui reviennent, vestiaire divisé, ultimatum du conseil.
    // S'appuie sur l'existant (humeur, promesses, entretiens, presse, objectifs) sans le dupliquer. Aucun tirage
    // du générateur principal : tout est déduit de l'état et d'empreintes stables (rejouable, SeasonSim inchangé).
    [Serializable] public class StoryEvent
    {
        public int id,day,due,resolved=-1;
        public string kind,status="open",player,rival,title,text,choice;
        public string[] options;
    }
    [Serializable] public class RivalryRecord
    {
        public string rival,origin,stance;   // origin : derby, revanche, transfert ; stance : fire, calm, ""
        public float heat;                   // 0..100
        public int since,lastMatch=-1,wins,losses;
    }
    [Serializable] public class PressQuote { public int day,result;public string tone,phase,fixture; }
    [Serializable] public class StoriesState
    {
        public List<StoryEvent> events=new List<StoryEvent>();
        public List<RivalryRecord> rivalries=new List<RivalryRecord>();
        public List<PressQuote> quotes=new List<PressQuote>();
        public List<string> seen=new List<string>();     // rencontres déjà lues par l'observateur
        public List<string> squad=new List<string>();   // effectif de la dernière semaine, pour repérer les transferts
        public int serial,lastScan=-1,lastBoardWarn=-1000,lastDivision=-1000,ultimatumStart=-1,ultimatumDue=-1,resignedDay=-1;
        public float cohesion=StoryRules.StartCohesion;
        public OfficeState office;   // bureau du coach (null dans une ancienne sauvegarde, EnsureOffice le crée)
    }
    public sealed class StoryOption { public string key,label; }

    public static class StoryRules
    {
        public const string Grievance="grievance",Rivalry="rivalry",Echo="echo",Division="division",Ultimatum="ultimatum";
        public const float StartCohesion=60,CohesionStep=.25f,CohesionModifierMax=.012f;           // 0–100 ; part du chemin parcourue chaque semaine ; effet maximal sur la forme
        public const float DivisionBelow=35,UnitedAbove=70;                                         // cohésion
        public const float GrievanceMorale=55;                                                      // moral sous lequel un joueur sans temps de jeu se plaint
        public const int SeenDays=14,GrievanceDays=7,GrievanceCooldown=28,DivisionDays=10,DivisionCooldown=45,RivalryLeadDays=3,MaxKept=60,MaxQuotes=12,MaxSeen=80,MaxRivalries=8,LeadersCount=3,MinGroup=3;
        public const float DerbyHeat=60,RevengeHeat=40,RevengeMargin=4,TransferHeat=20,MatchHeat=4,HeatDecayPerWeek=.6f,DerbyFloor=40,StoryHeat=35,HeatMax=100;
        public const float RivalWinSupporters=3,RivalLossSupporters=-3,RivalWinBoard=2,RivalLossBoard=-2,RivalReputation=.4f;   // à heat 100
        public const float BoardWarnBelow=40,UltimatumPpg=1.3f,UltimatumWinBoard=6,UltimatumFailBoard=-10;
        public const int BoardWarnCooldown=28,UltimatumDays=21,UltimatumMinMatches=2;
        public const float ResignReputationCost=2f,EchoBoard=-1.5f,EchoSupporters=-1.5f;

        static readonly string[][] DerbyTokens={
            new[]{"Real Madrid","Atl"},new[]{"Barcelona","Espanyol"},new[]{"AC Milan","Inter"},new[]{"Roma","Lazio"},new[]{"Juventus","Torino"},
            new[]{"Arsenal","Tottenham"},new[]{"Liverpool","Everton"},new[]{"Manchester United","Manchester City"},new[]{"Chelsea","Fulham"},
            new[]{"Marseille","Paris"},new[]{"Lyon","tienne"},new[]{"Dortmund","Schalke"},new[]{"Bayern","1860"},new[]{"Sevilla","Betis"}};
        public static bool IsDerby(string a,string b)
        {
            if(string.IsNullOrEmpty(a)||string.IsNullOrEmpty(b))return false;
            bool Has(string name,string token)=>name.IndexOf(token,StringComparison.OrdinalIgnoreCase)>=0;
            foreach(var p in DerbyTokens)if(Has(a,p[0])&&Has(b,p[1])||Has(a,p[1])&&Has(b,p[0]))return true;
            return false;
        }
        // Profil de vestiaire dérivé de la personnalité (Ambitieux, Collectif, Réservé, Exigeant) et de l'âge.
        public static string Archetype(string personality,int age)=>personality=="Ambitieux"?"Râleur":personality=="Réservé"?"Sensible":age>=28?"Leader":"Pro";
        public static string ArchetypeLabel(string archetype)=>archetype;
        public static StoryOption[] Options(string kind)
        {
            if(OfficeRules.Handles(kind))return OfficeRules.Options(kind);
            if(DemandRules.Handles(kind))return DemandRules.Options(kind);
            StoryOption O(string k,string l)=>new StoryOption{key=k,label=l};
            switch(kind){
                case Grievance:return new[]{O("reassure","Le rassurer"),O("promise","Promettre du temps de jeu"),O("ignore","Ne rien faire")};
                case Rivalry:return new[]{O("fire","Chauffer le vestiaire"),O("calm","Garder la tête froide")};
                case Echo:return new[]{O("own","Assumer mes propos"),O("soften","Nuancer en interne")};
                case Division:return new[]{O("meeting","Réunion de groupe"),O("leaders","S'appuyer sur les leaders"),O("ignore","Laisser couler")};
                default:return new[]{O("commit","S'engager devant le conseil"),O("defend","Défendre le projet")};
            }
        }
        // Effet d'un choix face à un joueur mécontent selon son profil : (moral, confiance, contagion au groupe).
        public static (float morale,float trust,float group) GrievanceEffect(string archetype,string choice)
        {
            switch(choice){
                case "reassure":return archetype=="Râleur"?(.5f,.5f,0):archetype=="Sensible"?(3f,3f,0):archetype=="Leader"?(2f,2f,0):(2.5f,2f,0);
                case "promise":return archetype=="Râleur"?(4f,3f,0):archetype=="Sensible"?(3f,2f,0):(3f,3f,0);
                default:return archetype=="Râleur"?(-4f,-5f,-1f):archetype=="Sensible"?(-3f,-4f,0):archetype=="Leader"?(-2f,-3f,-1f):(-1f,-2f,0);
            }
        }
        // Gros titre qui reprend la réponse donnée (null si le ton ne se prête pas à une reprise).
        public static string QuoteHeadline(string tone,string phase,int result)
        {
            bool loss=phase=="after"&&result<0,win=phase=="after"&&result>0;
            switch(tone){
                case "ambition":return loss?"« On vise haut » : le manager rattrapé par ses mots":win?"« On vise haut » : le manager tient parole":"« On vise haut » : un pari assumé";
                case PressDepth.Blame:return loss?"L'arbitrage, l'excuse du manager ?":"Le manager monte au créneau contre l'arbitrage";
                case PressDepth.Praise:return loss?"Trop de respect pour l'adversaire ? Le manager s'explique":"Le manager rend hommage à l'adversaire";
                case "protect":return loss?"Le manager protège son groupe malgré la défaite":null;
                default:return null;
            }
        }
        public const float ModifierDeadZone=10;   // une cohésion entre 40 et 60 n'a aucun effet
        public static float ModifierFor(float cohesion){float d=cohesion-50;float excess=Math.Max(0,Math.Abs(d)-ModifierDeadZone)/(50-ModifierDeadZone);return Math.Sign(d)*Math.Min(1,excess)*CohesionModifierMax;}
    }

    public partial class Career
    {
        public StoriesState EnsureStories()
        {
            var m=EnsureManagement();m.stories??=new StoriesState();var s=m.stories;
            s.events??=new List<StoryEvent>();s.rivalries??=new List<RivalryRecord>();s.quotes??=new List<PressQuote>();s.squad??=new List<string>();s.seen??=new List<string>();return s;
        }
        public string PlayerArchetype(Database db,string id)=>StoryRules.Archetype(CareerPersonality(id),db.Find(id)?.age??25);
        public StoryEvent StoryFor(ClubMessage m)
        {
            if(m==null||m.action!="story"||world?.managerStatus!="employed"||management?.stories?.events==null)return null;
            return management.stories.events.FirstOrDefault(e=>e.status=="open"&&m.reference=="story/"+e.id);
        }
        public IEnumerable<StoryEvent> OpenStories()=>world?.managerStatus=="employed"&&management?.stories?.events!=null?management.stories.events.Where(e=>e.status=="open"):Enumerable.Empty<StoryEvent>();
        public IEnumerable<RivalryRecord> Rivalries()=>(management?.stories?.rivalries??new List<RivalryRecord>()).OrderByDescending(r=>r.heat);
        public RivalryRecord RivalryWith(string rival)=>management?.stories?.rivalries?.FirstOrDefault(r=>r.rival==rival);
        string StoryClubName(Database db,string id)=>db.clubs.FirstOrDefault(c=>c.id==id)?.name??id;
        StoryEvent OpenStory(string kind,string title,string text,int due,string player=null,string rival=null,string sender="Adjoint")
        {
            var s=EnsureStories();var e=new StoryEvent{id=++s.serial,day=life.day,due=due,kind=kind,title=title,text=text,player=player,rival=rival,options=StoryRules.Options(kind).Select(o=>o.key).ToArray()};
            s.events.Add(e);
            while(s.events.Count>StoryRules.MaxKept){int i=s.events.FindIndex(x=>x.status!="open");if(i<0)break;s.events.RemoveAt(i);}
            Mail(sender,title,text,player,"story","story/"+e.id);return e;
        }
        void Shift(Func<PlayerLife,bool> pick,float morale,float trust=0)
        {
            foreach(var p in life.players.Where(pick)){p.morale=Mathx.Clamp(p.morale+morale,10,100);p.trust=Mathx.Clamp(p.trust+trust,0,100);}
        }

        // ---- vestiaire : leaders, groupes, cohésion ----
        public float LeaderScore(Database db,string id)
        {
            var d=db.Find(id);var p=life.players.FirstOrDefault(x=>x.id==id);if(d==null||p==null)return 0;
            return Math.Max(0,Math.Min(d.age,34)-22)+p.trust*.2f+p.appearances/(float)Math.Max(1,life.matches)*10+(PlayerArchetype(db,id)=="Leader"?8:0);
        }
        public List<string> DressingLeaders(Database db)=>life.players.Where(p=>db.Find(p.id)?.team==club).OrderByDescending(p=>LeaderScore(db,p.id)).ThenBy(p=>p.id,StringComparer.Ordinal).Take(StoryRules.LeadersCount).Select(p=>p.id).ToList();
        // Groupes de nationalité d'au moins trois joueurs : (nationalité, ids).
        public List<KeyValuePair<string,List<string>>> DressingGroups(Database db)=>life.players.Where(p=>db.Find(p.id)?.team==club&&!string.IsNullOrEmpty(db.Find(p.id).nationality))
            .GroupBy(p=>db.Find(p.id).nationality).Where(g=>g.Count()>=StoryRules.MinGroup).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal)
            .Select(g=>new KeyValuePair<string,List<string>>(g.Key,g.Select(p=>p.id).ToList())).ToList();
        public float DressingCohesion=>management?.stories?.cohesion??StoryRules.StartCohesion;
        public static string CohesionLabel(float c)=>c>=StoryRules.UnitedAbove?"Groupe soudé":c>=50?"Ambiance correcte":c>=StoryRules.DivisionBelow?"Tensions":"Vestiaire divisé";
        // Cible de cohésion : confiance des leaders, moral moyen, résultats, promesses rompues et plaintes en cours.
        public float CohesionTarget(Database db)
        {
            var squad=life.players.Where(p=>db.Find(p.id)?.team==club).ToList();if(squad.Count==0)return StoryRules.StartCohesion;
            var leaders=DressingLeaders(db).Select(id=>life.players.First(p=>p.id==id)).ToList();
            float leaderTrust=leaders.Count==0?60:leaders.Average(p=>p.trust);
            float broken=management?.promises?.Count(r=>r.status=="broken"&&life.day-r.resolved<=MoodModel.PromiseMemoryDays)??0;
            float open=management?.stories?.events?.Count(e=>e.status=="open"&&e.kind==StoryRules.Grievance)??0;
            float target=.4f*leaderTrust+.35f*(float)squad.Average(p=>p.morale)+(RecentPointsPerGame()-1.4f)*6f-broken*5f-open*3f+StoryRules.StartCohesion*.25f-10;
            return Mathx.Clamp(target,0,100);
        }
        public float DressingRoomModifier()=>management?.stories==null?0:StoryRules.ModifierFor(management.stories.cohesion);

        // ---- quotidien ----
        void StoriesDay(Database db)
        {
            if(world?.managerStatus!="employed"||life==null)return;
            var s=EnsureStories();
            foreach(var e in s.events.Where(e=>e.status=="open"&&e.due<life.day).ToList())ExpireStory(db,e);
            ScanFixtures(db,s);
            if(life.day%7==3)StoriesWeek(db,s);
            UpcomingRivalry(db,s);
            CheckUltimatum(db,s);
            OfficeDay(db,s);
        }
        void StoriesWeek(Database db,StoriesState s)
        {
            s.cohesion=Mathx.Clamp(s.cohesion+(CohesionTarget(db)-s.cohesion)*StoryRules.CohesionStep,0,100);
            foreach(var r in s.rivalries)r.heat=Math.Max(r.origin=="derby"?StoryRules.DerbyFloor:0,r.heat-StoryRules.HeatDecayPerWeek);
            s.rivalries.RemoveAll(r=>r.heat<=0);if(s.rivalries.Count>StoryRules.MaxRivalries)s.rivalries.RemoveRange(StoryRules.MaxRivalries,s.rivalries.Count-StoryRules.MaxRivalries);
            ScanTransfers(db,s);
            // Joueurs mécontents : temps de jeu insuffisant et moral bas, un dossier à la fois par joueur.
            if(life.matches>=MoodModel.MinMatchesForPlaytime)
                foreach(var p in life.players.Where(p=>db.Find(p.id)?.team==club&&p.morale<StoryRules.GrievanceMorale&&Available(p.id)).OrderBy(p=>p.morale).ThenBy(p=>p.id,StringComparer.Ordinal).Take(2))
                {
                    if(!PlayingTimeConcern(p.id)||s.events.Any(e=>e.kind==StoryRules.Grievance&&e.player==p.id&&(e.status=="open"||life.day-e.day<StoryRules.GrievanceCooldown)))continue;
                    var d=db.Find(p.id);string a=PlayerArchetype(db,p.id);
                    string text=d.name+" ("+a.ToLowerInvariant()+") vient vous voir : "+(a=="Râleur"?"« Je mérite de jouer, et tout le monde le voit. »":a=="Sensible"?"« Je me sens mis de côté… j'ai besoin que vous me disiez où j'en suis. »":a=="Leader"?"« Mon rôle ne correspond plus à ce qu'on s'était dit. Je préfère vous le dire en face. »":"« Je travaille dur mais je ne joue pas. Quel est le plan pour moi ? »");
                    OpenStory(StoryRules.Grievance,d.name+" veut des explications",text,life.day+StoryRules.GrievanceDays,p.id);
                }
            // Vestiaire divisé.
            if(s.cohesion<StoryRules.DivisionBelow&&life.day-s.lastDivision>=StoryRules.DivisionCooldown&&!s.events.Any(e=>e.status=="open"&&e.kind==StoryRules.Division))
            {
                s.lastDivision=life.day;var groups=DressingGroups(db);string who=groups.Count>0?" Le clan "+groups[0].Key+" ("+groups[0].Value.Count+" joueurs) fait bande à part.":"";
                OpenStory(StoryRules.Division,"Le vestiaire se divise","Cohésion "+s.cohesion.ToString("0")+" / 100 : promesses non tenues, joueurs écartés et résultats pèsent sur le groupe."+who,life.day+StoryRules.DivisionDays);
            }
            DemandWeek(db,s);
            BoardPressure(db,s);
        }
        void ScanFixtures(Database db,StoriesState s)
        {
            bool first=s.lastScan<0;s.lastScan=life.day;   // première passe : on n'invente pas d'histoire pour le passé
            foreach(var f in world.fixtures.Where(f=>f.played&&(f.home==club||f.away==club)&&!s.seen.Contains(f.id)).OrderBy(f=>f.day).ThenBy(f=>f.id,StringComparer.Ordinal).ToList())
            {
                s.seen.Add(f.id);if(first||f.day<life.day-StoryRules.SeenDays)continue;
                string rival=f.home==club?f.away:f.home;int own=f.home==club?f.hg:f.ag,other=f.home==club?f.ag:f.hg;
                var r=s.rivalries.FirstOrDefault(x=>x.rival==rival);string name=StoryClubName(db,rival);
                if(r==null){
                    string origin=StoryRules.IsDerby(StoryClubName(db,club),name)?"derby":other-own>=StoryRules.RevengeMargin?"revanche":null;
                    if(origin!=null){
                        r=new RivalryRecord{rival=rival,origin=origin,since=life.day,heat=origin=="derby"?StoryRules.DerbyHeat:StoryRules.RevengeHeat};s.rivalries.Add(r);
                        Mail("Presse","Une rivalité naît avec "+name,origin=="derby"?"Le derby contre "+name+" est entré dans l'histoire du club : supporteurs et presse l'attendront désormais.":"Le "+other+"–"+own+" encaissé face à "+name+" laisse des traces. Les supporteurs réclament une revanche.",null,"calendar");
                    }
                }
                if(r!=null){
                    r.lastMatch=life.day;r.heat=Math.Min(StoryRules.HeatMax,r.heat+StoryRules.MatchHeat);float k=r.heat/StoryRules.HeatMax;
                    if(own>other){r.wins++;world.supporterTrust=Mathx.Clamp(world.supporterTrust+StoryRules.RivalWinSupporters*k,0,100);life.boardTrust=Mathx.Clamp(life.boardTrust+StoryRules.RivalWinBoard*k,0,100);life.reputation=Mathx.Clamp(life.reputation+StoryRules.RivalReputation*k,0,100);
                        if(r.stance=="fire")Shift(p=>true,2);}
                    else if(own<other){r.losses++;world.supporterTrust=Mathx.Clamp(world.supporterTrust+StoryRules.RivalLossSupporters*k,0,100);life.boardTrust=Mathx.Clamp(life.boardTrust+StoryRules.RivalLossBoard*k,0,100);life.reputation=Mathx.Clamp(life.reputation-StoryRules.RivalReputation*k,0,100);
                        if(r.stance=="fire")r.heat=Math.Min(StoryRules.HeatMax,r.heat+8);}
                    r.stance=null;
                }
                var q=s.quotes.FirstOrDefault(x=>x.fixture==f.id&&x.phase=="before");
                if(q!=null&&own<other&&(q.tone=="ambition"||q.tone==PressDepth.Blame)&&!s.events.Any(e=>e.kind==StoryRules.Echo&&e.rival==f.id))
                    OpenStory(StoryRules.Echo,"Vos mots reviennent",q.tone=="ambition"?"Après la défaite, la presse reprend votre « on vise haut » d'avant-match. Le conseil et les supporteurs l'ont lu.":"Après la défaite, on vous reproche d'avoir critiqué l'arbitrage avant le match. Le vestiaire attend votre réaction.",life.day+3,null,f.id,"Presse");
            }
            if(s.seen.Count>StoryRules.MaxSeen)s.seen.RemoveRange(0,s.seen.Count-StoryRules.MaxSeen);
        }
        void UpcomingRivalry(Database db,StoriesState s)
        {
            var next=NextFixture();if(next==null||next.day-life.day>StoryRules.RivalryLeadDays||next.day<life.day)return;
            string rival=next.home==club?next.away:next.home;var r=s.rivalries.FirstOrDefault(x=>x.rival==rival);
            if(r==null||r.heat<StoryRules.StoryHeat||s.events.Any(e=>e.kind==StoryRules.Rivalry&&e.rival==rival&&life.day-e.day<StoryRules.RivalryLeadDays*2))return;
            string name=StoryClubName(db,rival);
            OpenStory(StoryRules.Rivalry,(r.origin=="derby"?"Derby : ":"Revanche : ")+name,"La rivalité avec "+name+" est à "+r.heat.ToString("0")+" / 100. "+(r.origin=="revanche"?"Il y a eu un "+r.losses+" revers récent. ":"")+"Comment préparez-vous les joueurs ?",next.day,null,rival,"Adjoint");
        }
        void ScanTransfers(Database db,StoriesState s)
        {
            if(s.squad.Count>0)
            {
                var now=new HashSet<string>(life.players.Where(p=>db.Find(p.id)?.team==club).Select(p=>p.id));
                foreach(var id in s.squad.Where(id=>!now.Contains(id)))
                {
                    var d=db.Find(id);if(d==null||d.team==club||string.IsNullOrEmpty(d.team)||d.team=="free"||d.team=="retired")continue;
                    var other=db.clubs.FirstOrDefault(c=>c.id==d.team);if(other==null||!other.playable)continue;
                    var r=s.rivalries.FirstOrDefault(x=>x.rival==other.id);
                    if(r==null&&!StoryRules.IsDerby(StoryClubName(db,club),other.name))continue;
                    if(r==null){r=new RivalryRecord{rival=other.id,origin="transfert",since=life.day,heat=StoryRules.StoryHeat};s.rivalries.Add(r);}
                    r.heat=Math.Min(StoryRules.HeatMax,r.heat+StoryRules.TransferHeat);world.supporterTrust=Mathx.Clamp(world.supporterTrust-2,0,100);
                    Mail("Presse",d.name+" rejoint "+other.name,"Un rival direct récupère votre ancien joueur. Les supporteurs le vivent mal ; la rivalité avec "+other.name+" monte à "+r.heat.ToString("0")+" / 100.",null,"transfer");
                }
            }
            s.squad=life.players.Where(p=>db.Find(p.id)?.team==club).Select(p=>p.id).ToList();
        }
        // ---- conseil : pression et ultimatum ----
        void BoardPressure(Database db,StoriesState s)
        {
            if(life.boardTrust>=StoryRules.BoardWarnBelow||s.ultimatumDue>=0||life.day-s.lastBoardWarn<StoryRules.BoardWarnCooldown)return;
            s.lastBoardWarn=life.day;var j=Media()?.journalists.FirstOrDefault();if(j!=null)Publish("press",j,j.name+" · « Le manager sur la sellette »",null,null,-1);
            OpenStory(StoryRules.Ultimatum,"Le conseil perd patience","La confiance du conseil est tombée à "+life.boardTrust.ToString("0")+" / 100. Il attend une réaction : au moins "+StoryRules.UltimatumPpg.ToString("0.0")+" point par match sur les "+StoryRules.UltimatumDays+" prochains jours.",life.day+StoryRules.GrievanceDays,null,null,"Présidence");
        }
        void CheckUltimatum(Database db,StoriesState s)
        {
            if(s.ultimatumDue<0||life.day<s.ultimatumDue)return;
            var played=world.fixtures.Where(f=>f.played&&(f.home==club||f.away==club)&&f.day>s.ultimatumStart&&f.day<=s.ultimatumDue).ToList();
            float ppg=played.Count==0?0:played.Sum(f=>{int own=f.home==club?f.hg:f.ag,other=f.home==club?f.ag:f.hg;return own>other?3:own==other?1:0;})/(float)played.Count;
            bool kept=played.Count>=StoryRules.UltimatumMinMatches&&ppg>=StoryRules.UltimatumPpg||played.Count<StoryRules.UltimatumMinMatches&&life.boardTrust>=StoryRules.BoardWarnBelow;
            s.ultimatumStart=s.ultimatumDue=-1;
            life.boardTrust=Mathx.Clamp(life.boardTrust+(kept?StoryRules.UltimatumWinBoard:StoryRules.UltimatumFailBoard),0,100);
            Mail("Présidence",kept?"Le conseil vous renouvelle sa confiance":"Le conseil constate l'échec",kept?"Vos résultats ("+ppg.ToString("0.0")+" pt/match) répondent à l'engagement pris.":"L'engagement n'est pas tenu ("+ppg.ToString("0.0")+" pt/match sur "+played.Count+" match(s)). Votre poste est menacé.",null,"jobs");
        }

        // ---- résolution des histoires ----
        public void ResolveStory(Database db,int id,string choice)
        {
            OffPitch();var s=EnsureStories();var e=s.events.FirstOrDefault(x=>x.id==id);
            if(e==null||e.status!="open")throw new InvalidOperationException("Ce dossier n'est plus ouvert.");
            if(Array.IndexOf(e.options,choice)<0)throw new ArgumentException("Choix inconnu.");
            ApplyStory(db,s,e,choice,false);
        }
        void ExpireStory(Database db,StoryEvent e)
        {
            var s=EnsureStories();
            ApplyStory(db,s,e,OfficeRules.Handles(e.kind)?OfficeRules.ExpiryChoice(e.kind):DemandRules.Handles(e.kind)?DemandRules.Refuse:e.kind==StoryRules.Grievance||e.kind==StoryRules.Division?"ignore":e.kind==StoryRules.Rivalry?"calm":e.kind==StoryRules.Echo?"soften":"defend",true);
        }
        void ApplyStory(Database db,StoriesState s,StoryEvent e,string choice,bool expired)
        {
            e.status=expired?"expired":"resolved";e.choice=choice;e.resolved=life.day;string note=null;
            if(OfficeRules.Handles(e.kind)){note=ApplyOffice(db,s,e,choice,expired);if(e.status=="void")return;Mail("Vous",e.title,(expired?"Sans réponse. ":"")+note,e.player,null);return;}
            if(DemandRules.Handles(e.kind)){note=ApplyDemand(db,s,e,choice,expired);if(e.status=="void")return;Mail("Vous",e.title,(expired?"Sans réponse. ":"")+note,e.player,"talk");return;}
            switch(e.kind){
                case StoryRules.Grievance:{
                    var p=life.players.FirstOrDefault(x=>x.id==e.player);var d=db.Find(e.player);if(p==null||d==null||d.team!=club){e.status="void";return;}
                    string a=PlayerArchetype(db,e.player);string eff=choice;
                    if(choice=="promise"){try{MakePromise(db,e.player,PromiseKinds.Starts,2);note="Promesse enregistrée : 2 apparitions.";}catch(InvalidOperationException){eff="reassure";note="Promesse impossible pour l'instant : vous l'avez rassuré.";}}
                    var r=StoryRules.GrievanceEffect(a,eff);p.morale=Mathx.Clamp(p.morale+r.morale,10,100);p.trust=Mathx.Clamp(p.trust+r.trust,0,100);
                    if(r.group!=0){var nat=d.nationality;Shift(x=>x.id!=e.player&&db.Find(x.id)?.nationality==nat,r.group);}
                    if(DressingLeaders(db).Contains(e.player)&&eff=="ignore")s.cohesion=Mathx.Clamp(s.cohesion-3,0,100);
                    note=(note==null?"":note+" ")+(eff=="ignore"?"Sans réponse, "+d.name+" garde sa rancœur.":d.name+" prend note.");p.lastTalk=life.day;break;}
                case StoryRules.Rivalry:{
                    var r=s.rivalries.FirstOrDefault(x=>x.rival==e.rival);if(r!=null)r.stance=choice;
                    if(choice=="fire"){foreach(var p in life.players){string pers=CareerPersonality(p.id);p.morale=Mathx.Clamp(p.morale+(pers=="Ambitieux"||pers=="Exigeant"?3f:-1f),10,100);}note="Le vestiaire est chauffé : les ambitieux adorent, les plus fragiles moins.";}
                    else{Shift(p=>CareerPersonality(p.id)=="Réservé",1.5f);note="Vous calmez le jeu : moins de tension, moins de feu.";}
                    break;}
                case StoryRules.Echo:
                    if(choice=="own"){world.supporterTrust=Mathx.Clamp(world.supporterTrust+StoryRules.EchoSupporters*-1,0,100);life.boardTrust=Mathx.Clamp(life.boardTrust+StoryRules.EchoBoard,0,100);note="Vous assumez publiquement : les supporteurs apprécient, le conseil moins.";}
                    else{life.boardTrust=Mathx.Clamp(life.boardTrust+.5f,0,100);world.supporterTrust=Mathx.Clamp(world.supporterTrust+StoryRules.EchoSupporters*.4f,0,100);note="Vous nuancez en interne : le conseil est rassuré, la rue un peu moins.";}
                    break;
                case StoryRules.Division:{
                    var leaders=DressingLeaders(db);
                    if(choice=="meeting"){s.cohesion=Mathx.Clamp(s.cohesion+10,0,100);Shift(p=>true,1.5f);note="Réunion de groupe : chacun s'exprime, l'ambiance remonte.";}
                    else if(choice=="leaders"){s.cohesion=Mathx.Clamp(s.cohesion+6,0,100);Shift(p=>leaders.Contains(p.id),0,3);Shift(p=>!leaders.Contains(p.id),-.5f);note="Vous vous appuyez sur vos leaders : ils reprennent le groupe en main.";}
                    else{s.cohesion=Mathx.Clamp(s.cohesion-5,0,100);Shift(p=>true,-1);note="Rien n'est dit : les clans se durcissent.";}
                    break;}
                default:
                    if(choice=="commit"){life.boardTrust=Mathx.Clamp(life.boardTrust+3,0,100);s.ultimatumStart=life.day;s.ultimatumDue=life.day+StoryRules.UltimatumDays;note="Engagement pris : "+StoryRules.UltimatumPpg.ToString("0.0")+" pt/match d'ici le "+Epoch.AddDays(s.ultimatumDue).ToString("dd/MM")+".";}
                    else{life.boardTrust=Mathx.Clamp(life.boardTrust-1,0,100);note="Vous défendez le projet sans engagement chiffré.";}
                    break;
            }
            Mail("Vous",e.title,(expired?"Sans réponse. ":"")+note,e.player,e.kind==StoryRules.Grievance?"talk":null);
        }

        // Un leader critiqué à tort ou un groupe qui voit un favori ménagé pèsent sur la cohésion.
        public const float LeaderUnfairCohesion=-3,LeaderPraiseCohesion=1;
        void DressingRoomReaction(Database db,string id,string kind,ChatOutcome o)
        {
            var s=EnsureStories();bool leader=DressingLeaders(db).Contains(id);if(!leader)return;
            if(kind==PrivateChats.Criticize&&!o.deserved){s.cohesion=Mathx.Clamp(s.cohesion+LeaderUnfairCohesion,0,100);var nat=db.Find(id)?.nationality;Shift(x=>x.id!=id&&!string.IsNullOrEmpty(nat)&&db.Find(x.id)?.nationality==nat,-1);}
            else if(kind==PrivateChats.Praise&&o.deserved)s.cohesion=Mathx.Clamp(s.cohesion+LeaderPraiseCohesion,0,100);
        }

        // ---- presse : réponses reprises dans les titres ----
        void RecordQuote(PressContext context,string[] answers)
        {
            if(context?.fixture==null||answers==null||answers.Length==0)return;var s=EnsureStories();
            s.quotes.Add(new PressQuote{day=life.day,tone=answers[0],phase=context.phase,fixture=context.fixture.id,result=context.result});
            if(s.quotes.Count>StoryRules.MaxQuotes)s.quotes.RemoveRange(0,s.quotes.Count-StoryRules.MaxQuotes);
        }
        string QuoteHeadlineFor(Journalist j,PressContext context,string[] answers)
        {
            var t=answers==null||answers.Length==0?null:StoryRules.QuoteHeadline(answers[0],context.phase,context.result);return t==null?null:j.name+" · "+t;
        }

        // ---- carrière : réputation et démission ----
        public static string ReputationTier(float reputation)=>reputation>=85?"Entraîneur de légende":reputation>=70?"Entraîneur reconnu":reputation>=50?"Entraîneur confirmé":reputation>=30?"Entraîneur en vue":"Entraîneur inconnu";
        public bool CanResign=>world?.managerStatus=="employed"&&(match==null||match.finished);
        // Démission : le poste est libéré, la réputation en souffre un peu (moins qu'un licenciement), les postes restent consultables.
        public void ResignManager(Database db)
        {
            OffPitch();var s=EnsureStories();
            foreach(var e in s.events.Where(e=>e.status=="open"))e.status="void";
            s.ultimatumStart=s.ultimatumDue=-1;s.resignedDay=life.day;
            life.reputation=Mathx.Clamp(life.reputation-StoryRules.ResignReputationCost,0,100);
            world.managerStatus="dismissed";world.jobDay=life.day;
            Mail("Présidence","Démission acceptée","Le club prend acte de votre départ. Vous pouvez consulter les postes disponibles dans Carrière.",null,"jobs");
        }
    }
}
