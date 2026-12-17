using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Touchline.Core
{
    // Bureau du coach : appels (agent, président, journaliste), une du journal local, agenda, rachat du club et
    // banderoles, sondage des supporters, vie des joueurs (naissance, mariage, mal du pays, capitaine porte-parole)
    // et pronostics des consultants. Les décisions passent par la boîte de réception (StoryEvent, action "story").
    // Aucun tirage du générateur de la carrière ni du match : tout vient d'un hachage stable (graine de gestion,
    // club, jour), donc rejouable et SeasonSim inchangé. Noms de personnes, groupes et médias : fictifs.
    [Serializable] public class PhoneCall { public int day;public string caller,role,subject,choice,kind;public bool expired; }
    [Serializable] public class FanSurvey { public int day;public float coach,ambition,atmosphere,owner=-1;public string[] groupNames;public float[] groupMoods; }
    [Serializable] public class ConsultantPick { public string fixture,consultant;public int own,other;public bool resolved; }
    [Serializable] public class ConsultantTally { public string consultant;public int right,exact,total; }
    [Serializable] public class LifeLogEntry { public string player,kind;public int day; }
    [Serializable] public class OfficeState
    {
        public int ownerStage,rumorDay=-1,ownerSince=-1,lastOwnerEvent=-1000,lastProtest=-1000,lastSurvey=-1000,lastCaptain=-1000,lastCall=-1000;
        public string ownerName;public int ownerAmbition;               // 0 prudent, 1 ambitieux, 2 démesuré
        public List<PhoneCall> calls=new List<PhoneCall>();
        public List<FanSurvey> surveys=new List<FanSurvey>();
        public List<ConsultantPick> picks=new List<ConsultantPick>();
        public List<ConsultantTally> tally=new List<ConsultantTally>();
        public List<LifeLogEntry> lifeLog=new List<LifeLogEntry>();
    }
    public sealed class FrontPage { public string paper,headline,kicker,body,tone; }
    public sealed class AgendaItem { public int day;public string label,kind; }
    public sealed class Consultant { public string name,outlet;public float bias,drawBand,contrarian; }

    public static class OfficeRules
    {
        public const string CallPress="call-press",CallAgent="call-agent",CallPraise="call-praise",CallWorry="call-worry",OwnerRumor="owner-rumor",OwnerNew="owner-new",Protest="protest",
            LifeBirth="life-birth",LifeWedding="life-wedding",LifeHomesick="life-homesick",LifeCaptain="life-captain";
        public const string PaperName="Le Courrier du Stade";
        // Appels
        public const int CallCooldownDays=6,CallDueDays=4,PressHeavyMargin=3,AgentContractDays=240,AgentMinMatches=4;
        public const float PraiseBoardTrust=72,PraisePpg=2f,WorryBoardTrust=45,WorryPpg=.9f,PressTensionCohesion=50;
        public const float AgentExtendMorale=3,AgentExtendTrust=3,AgentListenTrust=1.5f,AgentFirmMorale=-1,AgentFirmTrust=-2.5f;
        public const float PraiseBoardGain=1,PraiseAskBoardCost=-2,PraiseAskCashShare=.012f,PraiseAskMinTrust=76,WorryAssureBoard=1.5f,WorryExcuseBoard=-1.5f,WorryExcuseCohesion=-1;
        public const float PressHonestSupporters=1,PressHonestBoard=-1,PressWrongBoard=-2,PressWrongSupporters=-1,PressDenyBoard=1,PressDenyLieSupporters=-1.5f,PressTruthDenySupporters=1;
        // Rachat du club
        public const int OwnerFirstDay=120,OwnerCooldownDays=540,RumorDueDays=10,RumorToDealDays=21,OwnerHeadlineDays=14;
        public const float RumorWeeklyChance=.06f,DealChance=.7f,OwnerInjectionShare=.05f,OwnerGuaranteeShare=.025f,OwnerWelcomeBoard=3,OwnerGuaranteeBoard=1,OwnerGuaranteeSupporters=2,RumorReassureSupporters=2,RumorSilentSupporters=-1;
        public const float AmbitiousInjectionFactor=1.5f,RecklessInjectionFactor=2.2f;
        // Banderoles et sondage
        public const float ProtestTrust=35,ProtestPpg=1f,ProtestMeetSupporters=4,ProtestMeetBoard=-1,ProtestDefendSupporters=1,ProtestDefendMorale=2,ProtestIgnoreSupporters=-3,ProtestIgnoreBoard=-1;
        public const int ProtestCooldownDays=60,ProtestMinMatches=6,ProtestDueDays=5,SurveyEveryDays=60,SurveyFirstDay=30,MaxSurveys=4;
        // Vie des joueurs
        public const float LifeEventChance=.35f;
        public const int LifeMinMatches=1;   // pas d'événement de vie avant le premier match (été sans enjeu)
        public const int LifeCooldownDays=400,HomesickWindowDays=120,HomesickCooldownDays=90,HomesickMorale=75,CaptainCooldownDays=45,LifeDueDays=6,LeaveRestDays=2,MinFamilyAge=22,MaxFamilyAge=35,MinWeddingAge=24,MaxLifeLog=40,MaxCalls=20;
        public const float BirthLeaveMorale=5,BirthLeaveTrust=3,BirthWishesMorale=2,BirthWishesTrust=1,WeddingAttendMorale=4,WeddingAttendTrust=3,WeddingAttendCohesion=2,WeddingGiftMorale=2,WeddingGiftTrust=1,WeddingSnubMorale=-1;
        public const float HomeFamilyMorale=6,HomeBuddyMorale=4,HomeBuddyAloneMorale=1,HomeToughenMorale=-3,HomeToughenTrust=-2,CaptainTrustGood=60,CaptainSpeakGood=4,CaptainSpeakBad=-2,CaptainSpeakSupporters=2,CaptainSpeakBoard=-1,CaptainScriptBoard=1,CaptainScriptTrust=-2,CaptainSilenceCohesion=-1,CaptainSilenceTrust=-3,CaptainPpg=.8f,CaptainCohesion=45;
        // Pronostics
        public const int BigMatchLeadDays=2,BigMatchGap=2,MaxPicks=60;
        public const float DerbyHeatForBig=35,PickNoise=.3f,PickBand=.18f,UnderdogCheerSupporters=1.5f,UnderdogCheerReputation=.3f;

        static readonly Consultant[] Panel={
            new Consultant{name="Hugo Valcourt",outlet="Canal Tribune",bias=0,drawBand=.32f,contrarian=0},
            new Consultant{name="Mélanie Brandani",outlet="Radio Pelouse",bias=.22f,drawBand=.14f,contrarian=0},
            new Consultant{name="Yann Okello-Mercier",outlet="Le Vestiaire TV",bias=0,drawBand=.18f,contrarian=-.6f}};
        public static Consultant[] Consultants=>Panel;
        public static readonly string[] AgentFirst={"Marc","Ilyès","Sofia","Tomás","Nadège","Dario","Leïla","Anton"},AgentLast={"Brandel","Okonjo-Revel","Castellane","Vermeulen-Sar","Moretti-Dal","Haddouche","Lindqvist","Perrault-Nkosi"};
        public static readonly string[] Funds={"Valmorel Capital","Groupe Aurélian","Halden Sports Partners","Meridia Holding","Fondation Brisevent","Corvane Ventures"};
        public static readonly string[] BabyNames={"Léo","Inès","Noé","Maëlys","Gabin","Zélie","Tiago","Anaïs"};
        public static readonly string[] PressTopics={"une tension à l'entraînement cette semaine","un désaccord sur la composition d'équipe","un malaise dans le vestiaire après le dernier match"};

        public static bool Handles(string kind)=>kind==CallPress||kind==CallAgent||kind==CallPraise||kind==CallWorry||kind==OwnerRumor||kind==OwnerNew||kind==Protest||kind==LifeBirth||kind==LifeWedding||kind==LifeHomesick||kind==LifeCaptain;
        public static bool IsCall(string kind)=>kind==CallPress||kind==CallAgent||kind==CallPraise||kind==CallWorry;
        public static StoryOption[] Options(string kind)
        {
            StoryOption O(string k,string l)=>new StoryOption{key=k,label=l};
            switch(kind){
                case CallPress:return new[]{O("confirm","Confirmer en off"),O("deny","Démentir"),O("nocomment","Pas de commentaire")};
                case CallAgent:return new[]{O("extend","Ouvrir les discussions de prolongation"),O("listen","Écouter sans s'engager"),O("firm","Rester ferme")};
                case CallPraise:return new[]{O("thanks","Remercier et rester prudent"),O("ask","Demander un effort sur le mercato")};
                case CallWorry:return new[]{O("assure","Assurer que ça va changer"),O("excuse","Pointer les circonstances")};
                case OwnerRumor:return new[]{O("reassure","Rassurer les supporters"),O("silent","Ne rien dire")};
                case OwnerNew:return new[]{O("welcome","Accueillir le projet"),O("guarantees","Demander des garanties")};
                case Protest:return new[]{O("meet","Rencontrer les supporters"),O("defend","Défendre le groupe publiquement"),O("ignore","Ne pas réagir")};
                case LifeBirth:return new[]{O("leave","Accorder deux jours de congé"),O("wishes","Féliciter par message")};
                case LifeWedding:return new[]{O("attend","Assister à la cérémonie"),O("gift","Envoyer un cadeau")};
                case LifeHomesick:return new[]{O("family","Autoriser un voyage chez lui"),O("buddy","Le placer avec un compatriote"),O("toughen","Lui demander de s'endurcir")};
                default:return new[]{O("allow","Laisser le capitaine s'exprimer"),O("script","Cadrer son message"),O("silence","Demander le silence")};
            }
        }
        // Choix appliqué quand l'appel ou le dossier reste sans réponse.
        public static string ExpiryChoice(string kind)=>kind==CallPress?"nocomment":kind==CallAgent?"firm":kind==CallPraise?"thanks":kind==CallWorry?"excuse":kind==OwnerRumor?"silent":kind==OwnerNew?"welcome":kind==Protest?"ignore":kind==LifeBirth?"wishes":kind==LifeWedding?"gift":kind==LifeHomesick?"toughen":"silence";
        public static string CallRole(string kind)=>kind==CallAgent?"Agent":kind==CallPress?"Journaliste":"Président";
        public static uint StableHash(string s){unchecked{uint h=2166136261;foreach(var ch in s??"")h=(h^ch)*16777619u;return h;}}
        public static float Unit(uint seed,int a,int b){unchecked{uint h=seed^0x9E3779B9u;h=(h^(uint)a)*16777619u;h^=h>>13;h=(h^(uint)b)*16777619u;h^=h>>15;h*=0x85EBCA6Bu;h^=h>>13;return (h&0xFFFFFF)/16777216f;}}
        public static string AgentName(uint seed,int a)=>AgentFirst[(int)(Unit(seed,a,1)*AgentFirst.Length)%AgentFirst.Length]+" "+AgentLast[(int)(Unit(seed,a,2)*AgentLast.Length)%AgentLast.Length];
        public static string FundName(uint seed,int a)=>Funds[(int)(Unit(seed,a,3)*Funds.Length)%Funds.Length];
        public static string AmbitionLabel(int a)=>a>=2?"Démesurée":a==1?"Ambitieuse":"Prudente";
        // Pronostic d'un consultant du point de vue du club : (buts du club, buts adverses).
        public static (int own,int other) Predict(Consultant c,float ownRating,float oppRating,bool home,bool neutral,float noise)
        {
            var odds=MatchForecast.Odds(ownRating,oppRating,home,neutral);float s=odds.win-odds.loss;
            s=c.contrarian!=0?s*c.contrarian:s+c.bias*(home?1:.4f);s+=noise;
            if(s>c.drawBand)return s>.55f?(3,1):s>.3f?(2,1):(1,0);
            if(s<-c.drawBand)return s<-.55f?(1,3):s<-.3f?(1,2):(0,1);
            return s>=0?(1,1):(0,0);
        }
        public static int Outcome(int own,int other)=>own>other?1:own<other?-1:0;
    }

    public partial class Career
    {
        public OfficeState EnsureOffice()
        {
            var s=EnsureStories();s.office??=new OfficeState();var o=s.office;
            o.calls??=new List<PhoneCall>();o.surveys??=new List<FanSurvey>();o.picks??=new List<ConsultantPick>();o.tally??=new List<ConsultantTally>();o.lifeLog??=new List<LifeLogEntry>();return o;
        }
        uint OfficeSeed=>(management?.seed??0u)+OfficeRules.StableHash(club);
        float OfficeUnit(int a,int b)=>OfficeRules.Unit(OfficeSeed,a,b);
        string OfficeClubName(Database db,string id)=>db.clubs.FirstOrDefault(c=>c.id==id)?.name??id;
        float SquadRating(Database db,string teamId)
        {
            var top=db.Squad(teamId).OrderByDescending(p=>p.rating).Take(11).ToList();return top.Count==0?60:(float)top.Average(p=>p.rating);
        }
        public string TeamCaptain(Database db)=>life==null?null:DressingLeaders(db).FirstOrDefault();
        public string OwnerName=>management?.stories?.office?.ownerName;

        // ---- quotidien (appelé par StoriesDay, joueur en poste) ----
        public void OfficeDay(Database db,StoriesState s)
        {
            var o=EnsureOffice();
            ResolvePredictions(db,o);
            if(life.day%7==1)OwnerWeek(db,o);
            if(life.day%7==2&&life.day>=OfficeRules.SurveyFirstDay&&life.day-o.lastSurvey>=OfficeRules.SurveyEveryDays)RunSurvey(db,o);
            if(life.day%7==4)ProtestCheck(db,o);
            if(life.day%7==5)LifeWeek(db,o);
            CallCheck(db,o);
            PredictNextMatch(db,o);
        }
        bool OpenOffice(Func<StoryEvent,bool> match)=>management.stories.events.Any(e=>e.status=="open"&&OfficeRules.Handles(e.kind)&&match(e));
        StoryEvent OpenOfficeStory(string kind,string title,string text,int due,string caller,string player=null)
        {
            var e=OpenStory(kind,title,text,due,player,null,caller);e.rival=caller;return e;
        }

        // ---- appels ----
        void CallCheck(Database db,OfficeState o)
        {
            if(life.day-o.lastCall<OfficeRules.CallCooldownDays||OpenOffice(e=>OfficeRules.IsCall(e.kind)))return;
            var last=world.fixtures.Where(f=>f.played&&(f.home==club||f.away==club)&&life.day-f.day<=1).OrderByDescending(f=>f.day).FirstOrDefault();
            float ppg=RecentPointsPerGame();var s=management.stories;
            if(last!=null){
                int own=last.home==club?last.hg:last.ag,other=last.home==club?last.ag:last.hg;
                if(Math.Abs(own-other)>=OfficeRules.PressHeavyMargin||s.rivalries.Any(r=>r.rival==(last.home==club?last.away:last.home)&&r.heat>=OfficeRules.DerbyHeatForBig)&&own<other){OpenPressCall(db,o);return;}
            }
            if(life.matches>=OfficeRules.AgentMinMatches&&OpenAgentCall(db,o))return;
            if(life.matches>=OfficeRules.AgentMinMatches&&life.boardTrust>=OfficeRules.PraiseBoardTrust&&ppg>=OfficeRules.PraisePpg&&OfficeUnit(life.day,5)<.5f){OpenPresidentCall(o,true);return;}
            if(life.matches>=OfficeRules.AgentMinMatches&&life.boardTrust<OfficeRules.WorryBoardTrust&&ppg<OfficeRules.WorryPpg&&OfficeUnit(life.day,6)<.5f)OpenPresidentCall(o,false);
        }
        public void OpenPressCall(Database db,OfficeState o)
        {
            var j=Media()?.journalists.FirstOrDefault();string caller=j?.name??"Un journaliste local";string topic=OfficeRules.PressTopics[(int)(OfficeUnit(life.day,7)*OfficeRules.PressTopics.Length)%OfficeRules.PressTopics.Length];
            o.lastCall=life.day;
            OpenOfficeStory(OfficeRules.CallPress,caller+" au téléphone",caller+" a eu vent de "+topic+" et veut votre version avant de publier. Cohésion actuelle : "+DressingCohesion.ToString("0")+" / 100.",life.day+OfficeRules.CallDueDays,caller);
        }
        public bool OpenAgentCall(Database db,OfficeState o)
        {
            var median=life.players.Select(p=>db.Find(p.id)).Where(d=>d!=null&&d.team==club).Select(d=>d.rating).OrderBy(r=>r).ToList();if(median.Count==0)return false;float mid=median[median.Count/2];
            var contracts=world.contracts.Where(c=>c.club==club&&c.until>=life.day&&c.until-life.day<=OfficeRules.AgentContractDays&&db.Find(c.player)!=null&&db.Find(c.player).rating>=mid).OrderBy(c=>c.until).ThenBy(c=>c.player,StringComparer.Ordinal).ToList();
            var unhappy=life.players.Where(p=>db.Find(p.id)?.team==club&&p.morale<StoryRules.GrievanceMorale&&PlayingTimeConcern(p.id)).OrderBy(p=>p.morale).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault();
            string id=contracts.Count>0?contracts[(int)(OfficeUnit(life.day,8)*contracts.Count)%contracts.Count].player:unhappy?.id;if(id==null)return false;
            if(management.stories.events.Any(e=>e.kind==OfficeRules.CallAgent&&e.player==id&&life.day-e.day<StoryRules.GrievanceCooldown))return false;
            var d=db.Find(id);var c0=contracts.FirstOrDefault(c=>c.player==id);string agent=OfficeRules.AgentName(OfficeSeed,Math.Abs(id.GetHashCode()%997));
            o.lastCall=life.day;
            OpenOfficeStory(OfficeRules.CallAgent,"L'agent de "+d.name+" vous appelle",agent+", agent de "+d.name+", passe un coup de fil : "+(c0!=null?"le contrat se termine dans "+(c0.until-life.day)+" jours et son client veut savoir où il en est.":"son client ne comprend pas son temps de jeu et attend des signes.")+" Mieux vaut décider avant qu'il parle à la presse.",life.day+OfficeRules.CallDueDays,agent,id);
            return true;
        }
        public void OpenPresidentCall(OfficeState o,bool praise)
        {
            o.lastCall=life.day;string who=string.IsNullOrEmpty(o.ownerName)?"Le président":"Le président du groupe "+o.ownerName;
            if(praise)OpenOfficeStory(OfficeRules.CallPraise,"Le président vous félicite",who+" vous appelle : « Les résultats sont là ("+RecentPointsPerGame().ToString("0.0")+" pt/match), bravo. » Il laisse la porte ouverte à une demande.",life.day+OfficeRules.CallDueDays,"Président");
            else OpenOfficeStory(OfficeRules.CallWorry,"Le président s'inquiète",who+" vous appelle, la voix sérieuse : « Confiance à "+life.boardTrust.ToString("0")+" / 100, "+RecentPointsPerGame().ToString("0.0")+" pt/match. Qu'est-ce qu'on fait ? »",life.day+OfficeRules.CallDueDays,"Président");
        }

        // ---- rachat du club ----
        void OwnerWeek(Database db,OfficeState o)
        {
            if(o.ownerStage==0&&life.day>=OfficeRules.OwnerFirstDay&&life.day-o.lastOwnerEvent>=OfficeRules.OwnerCooldownDays&&OfficeUnit(life.day,11)<OfficeRules.RumorWeeklyChance)StartOwnerRumor(db,o);
            else if(o.ownerStage==1&&life.day-o.rumorDay>=OfficeRules.RumorToDealDays)
            {
                if(OfficeUnit(life.day,12)<OfficeRules.DealChance)OwnerArrives(db,o);
                else{o.ownerStage=0;o.lastOwnerEvent=life.day;Mail("Presse","Pas de rachat finalement","Les négociations ont échoué : le propriétaire actuel conserve le club. Les supporteurs soufflent.",null,null);}
            }
        }
        public void StartOwnerRumor(Database db,OfficeState o)
        {
            o.ownerStage=1;o.rumorDay=life.day;o.ownerName=OfficeRules.FundName(OfficeSeed,life.day);
            OpenOfficeStory(OfficeRules.OwnerRumor,"Rumeur de rachat du club","La presse locale évoque un rachat du club par "+o.ownerName+". Les supporteurs s'inquiètent : que leur dites-vous ?",life.day+OfficeRules.RumorDueDays,"Presse");
        }
        public void OwnerArrives(Database db,OfficeState o)
        {
            o.ownerStage=2;o.ownerSince=life.day;o.lastOwnerEvent=life.day;if(string.IsNullOrEmpty(o.ownerName))o.ownerName=OfficeRules.FundName(OfficeSeed,life.day);
            o.ownerAmbition=OfficeUnit(life.day,13)<.25f?2:OfficeUnit(life.day,13)<.65f?1:0;world.owner=o.ownerName;
            OpenOfficeStory(OfficeRules.OwnerNew,o.ownerName+" prend les commandes","Le rachat est officiel. Projet "+OfficeRules.AmbitionLabel(o.ownerAmbition).ToLowerInvariant()+" : le nouveau propriétaire attend de voir comment vous l'accueillez avant de mettre la main au portefeuille.",life.day+OfficeRules.CallDueDays+3,"Président");
        }
        long OwnerInjection(OfficeState o,float share)
        {
            float k=o.ownerAmbition>=2?OfficeRules.RecklessInjectionFactor:o.ownerAmbition==1?OfficeRules.AmbitiousInjectionFactor:1;return (long)(life.revenue*share*k);
        }

        // ---- banderoles ----
        void ProtestCheck(Database db,OfficeState o)
        {
            if(life.matches<OfficeRules.ProtestMinMatches||life.day-o.lastProtest<OfficeRules.ProtestCooldownDays||OpenOffice(e=>e.kind==OfficeRules.Protest))return;
            if(world.supporterTrust<OfficeRules.ProtestTrust&&RecentPointsPerGame()<OfficeRules.ProtestPpg)OpenProtest(db,o);
        }
        public void OpenProtest(Database db,OfficeState o)
        {
            o.lastProtest=life.day;string stadium=db.clubs.FirstOrDefault(c=>c.id==club)?.stadium;stadium=string.IsNullOrEmpty(stadium)?"au stade":"à "+stadium;
            string target=o.ownerStage==2&&!string.IsNullOrEmpty(o.ownerName)?"« "+o.ownerName+" dehors » et « Rendez-nous notre club »":"« Réveillez-vous » et « On mérite mieux »";
            OpenOfficeStory(OfficeRules.Protest,"Banderoles en tribune","Des banderoles ont été déployées "+stadium+" : "+target+". Confiance des supporteurs : "+world.supporterTrust.ToString("0")+" / 100. Une délégation attend une réponse.",life.day+OfficeRules.ProtestDueDays,"Supporteurs");
        }

        // ---- sondage des supporteurs ----
        public FanSurvey RunSurvey(Database db,OfficeState o)
        {
            o.lastSurvey=life.day;var fo=EnsureFrontOffice(db);float ppg=RecentPointsPerGame();
            var sv=new FanSurvey{day=life.day,coach=Mathx.Clamp(world.supporterTrust*.65f+ppg*10+(OfficeUnit(life.day,14)-.5f)*6,0,100),ambition=Mathx.Clamp(fo.fanMood*.5f+life.boardTrust*.3f+20*(OfficeUnit(life.day,15)),0,100),atmosphere=Mathx.Clamp(fo.fanMood*.8f+ppg*6,0,100)};
            if(o.ownerStage==2)sv.owner=Mathx.Clamp(world.supporterTrust*.55f+o.ownerAmbition*8+(OfficeUnit(life.day,16)-.5f)*8,0,100);
            var groups=fo.groups??new List<SupporterGroup>();sv.groupNames=groups.Select(g=>g.name).ToArray();sv.groupMoods=groups.Select(g=>g.mood).ToArray();
            o.surveys.Add(sv);while(o.surveys.Count>OfficeRules.MaxSurveys)o.surveys.RemoveAt(0);
            Mail("Supporteurs","Sondage des supporteurs","Confiance dans le coach : "+sv.coach.ToString("0")+" %. Ambition du projet : "+sv.ambition.ToString("0")+" %. Ambiance au stade : "+sv.atmosphere.ToString("0")+" %."+(sv.owner>=0?" Confiance dans "+o.ownerName+" : "+sv.owner.ToString("0")+" %.":""),null,null);
            return sv;
        }

        // ---- vie des joueurs ----
        void LifeWeek(Database db,OfficeState o)
        {
            if(life.matches<OfficeRules.LifeMinMatches||OpenOffice(e=>e.kind.StartsWith("life-",StringComparison.Ordinal)))return;
            if(life.matches>=OfficeRules.ProtestMinMatches&&life.day-o.lastCaptain>=OfficeRules.CaptainCooldownDays&&(DressingCohesion<OfficeRules.CaptainCohesion||RecentPointsPerGame()<OfficeRules.CaptainPpg)&&OpenCaptainVoice(db,o))return;
            if(OpenHomesick(db,o))return;
            if(OfficeUnit(life.day,21)<OfficeRules.LifeEventChance)OpenFamilyEvent(db,o);
        }
        public bool OpenCaptainVoice(Database db,OfficeState o)
        {
            var id=TeamCaptain(db);var d=id==null?null:db.Find(id);if(d==null)return false;o.lastCaptain=life.day;
            OpenOfficeStory(OfficeRules.LifeCaptain,d.name+" veut parler à la presse","Le capitaine est sollicité après la mauvaise période et veut s'exprimer au nom du vestiaire. Sa confiance en vous : "+Person(id).trust.ToString("0")+" / 100.",life.day+OfficeRules.LifeDueDays,d.name,id);
            return true;
        }
        public bool OpenHomesick(Database db,OfficeState o)
        {
            var squad=life.players.Where(p=>db.Find(p.id)?.team==club&&!string.IsNullOrEmpty(db.Find(p.id).nationality)).ToList();if(squad.Count==0)return false;
            string home=squad.GroupBy(p=>db.Find(p.id).nationality).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal).First().Key;
            var p0=squad.Where(p=>p.joinedDay>=0&&life.day-p.joinedDay<=OfficeRules.HomesickWindowDays&&db.Find(p.id).nationality!=home&&p.morale<OfficeRules.HomesickMorale&&!o.lifeLog.Any(l=>l.player==p.id&&l.kind=="homesick"&&life.day-l.day<OfficeRules.HomesickCooldownDays))
                .OrderBy(p=>p.morale).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault();if(p0==null)return false;
            var d=db.Find(p0.id);LogLife(o,p0.id,"homesick");
            OpenOfficeStory(OfficeRules.LifeHomesick,d.name+" a le mal du pays","Arrivé depuis peu de "+d.nationality+", "+d.name+" peine à s'adapter : famille loin, moral à "+p0.morale.ToString("0")+". Il n'ose pas en parler, mais cela se voit à l'entraînement.",life.day+OfficeRules.LifeDueDays,d.name,p0.id);return true;
        }
        public bool OpenFamilyEvent(Database db,OfficeState o)
        {
            var cands=life.players.Where(p=>{var d=db.Find(p.id);return d!=null&&d.team==club&&d.age>=OfficeRules.MinFamilyAge&&d.age<=OfficeRules.MaxFamilyAge&&!o.lifeLog.Any(l=>l.player==p.id&&(l.kind=="birth"||l.kind=="wedding")&&life.day-l.day<OfficeRules.LifeCooldownDays);}).OrderBy(p=>p.id,StringComparer.Ordinal).ToList();
            if(cands.Count==0)return false;var pick=cands[(int)(OfficeUnit(life.day,22)*cands.Count)%cands.Count];var pd=db.Find(pick.id);
            bool wedding=pd.age>=OfficeRules.MinWeddingAge&&OfficeUnit(life.day,23)<.45f;
            LogLife(o,pick.id,wedding?"wedding":"birth");
            if(wedding)OpenOfficeStory(OfficeRules.LifeWedding,pd.name+" se marie","Mariage de "+pd.name+" ce week-end, en petit comité. Le vestiaire est invité ; il serait touché de votre présence.",life.day+OfficeRules.LifeDueDays,pd.name,pick.id);
            else OpenOfficeStory(OfficeRules.LifeBirth,"Naissance chez "+pd.name,"Le petit "+OfficeRules.BabyNames[(int)(OfficeUnit(life.day,24)*OfficeRules.BabyNames.Length)%OfficeRules.BabyNames.Length]+" est arrivé cette nuit : "+pd.name+" a peu dormi et rayonne. Un geste du coach serait apprécié.",life.day+OfficeRules.LifeDueDays,pd.name,pick.id);
            return true;
        }
        void LogLife(OfficeState o,string player,string kind){o.lifeLog.Add(new LifeLogEntry{player=player,kind=kind,day=life.day});while(o.lifeLog.Count>OfficeRules.MaxLifeLog)o.lifeLog.RemoveAt(0);}

        // ---- pronostics des consultants ----
        public bool IsBigMatch(Database db,Fixture f)
        {
            string opp=f.home==club?f.away:f.home;
            return f.knockout||StoryRules.IsDerby(OfficeClubName(db,club),OfficeClubName(db,opp))||SquadRating(db,opp)>=SquadRating(db,club)+OfficeRules.BigMatchGap||management.stories.rivalries.Any(r=>r.rival==opp&&r.heat>=OfficeRules.DerbyHeatForBig);
        }
        void PredictNextMatch(Database db,OfficeState o)
        {
            var f=NextFixture();if(f==null||f.day-life.day>OfficeRules.BigMatchLeadDays||f.day<life.day||o.picks.Any(p=>p.fixture==f.id)||!IsBigMatch(db,f))return;
            PredictFixture(db,o,f);
        }
        public List<ConsultantPick> PredictFixture(Database db,OfficeState o,Fixture f)
        {
            string opp=f.home==club?f.away:f.home;float own=SquadRating(db,club),other=SquadRating(db,opp);var made=new List<ConsultantPick>();
            foreach(var c in OfficeRules.Consultants){
                float noise=(OfficeRules.Unit(OfficeSeed+OfficeRules.StableHash(c.name),f.day,(int)(OfficeRules.StableHash(f.id)&0xFFFF))-.5f)*2*OfficeRules.PickNoise;
                var r=OfficeRules.Predict(c,own,other,f.home==club,f.neutral,noise);made.Add(new ConsultantPick{fixture=f.id,consultant=c.name,own=r.own,other=r.other});
            }
            o.picks.AddRange(made);while(o.picks.Count>OfficeRules.MaxPicks)o.picks.RemoveAt(0);
            Mail("Presse","Pronostics avant "+OfficeClubName(db,opp),string.Join(" · ",made.Select(p=>p.consultant+" : "+p.own+"-"+p.other))+".",null,null);
            return made;
        }
        public List<ConsultantPick> PicksFor(string fixtureId)=>management?.stories?.office?.picks?.Where(p=>p.fixture==fixtureId).ToList()??new List<ConsultantPick>();
        void ResolvePredictions(Database db,OfficeState o)
        {
            foreach(var group in o.picks.Where(p=>!p.resolved).GroupBy(p=>p.fixture).ToList()){
                var f=world.fixtures.FirstOrDefault(x=>x.id==group.Key);if(f==null||!f.played)continue;
                int own=f.home==club?f.hg:f.ag,other=f.home==club?f.ag:f.hg;int right=0;var lines=new List<string>();
                foreach(var p in group){
                    p.resolved=true;var t=o.tally.FirstOrDefault(x=>x.consultant==p.consultant);if(t==null){t=new ConsultantTally{consultant=p.consultant};o.tally.Add(t);}
                    t.total++;bool ok=OfficeRules.Outcome(p.own,p.other)==OfficeRules.Outcome(own,other);if(ok){t.right++;right++;}if(p.own==own&&p.other==other)t.exact++;
                    lines.Add(p.consultant+" "+p.own+"-"+p.other+(ok?" ✔":" ✘"));
                }
                bool cheer=right==0&&own>other;if(cheer){world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.UnderdogCheerSupporters,0,100);life.reputation=Mathx.Clamp(life.reputation+OfficeRules.UnderdogCheerReputation,0,100);}
                Mail("Presse","Bilan des pronostics ("+own+"-"+other+")",string.Join(" · ",lines)+(cheer?" Personne n'y croyait : le groupe leur a donné tort."+"":""),null,null);
            }
        }

        // ---- décisions ----
        string ApplyOffice(Database db,StoriesState s,StoryEvent e,string choice,bool expired)
        {
            var o=EnsureOffice();string note;var p=e.player==null?null:life.players.FirstOrDefault(x=>x.id==e.player);var d=e.player==null?null:db.Find(e.player);
            o.calls.Add(new PhoneCall{day=life.day,kind=e.kind,caller=e.rival??"",role=OfficeRules.CallRole(e.kind),subject=e.title,choice=choice,expired=expired});while(o.calls.Count>OfficeRules.MaxCalls)o.calls.RemoveAt(0);
            switch(e.kind){
                case OfficeRules.CallPress:{
                    bool tension=DressingCohesion<OfficeRules.PressTensionCohesion;
                    if(choice=="confirm"){if(tension){s.cohesion=Mathx.Clamp(s.cohesion-1,0,100);world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.PressHonestSupporters,0,100);life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.PressHonestBoard,0,100);note="Vous confirmez : franc, mais le papier fera du bruit.";}
                        else{life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.PressWrongBoard,0,100);world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.PressWrongSupporters,0,100);note="Il n'y avait pas de crise : vous venez d'en créer une.";}}
                    else if(choice=="deny"){life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.PressDenyBoard,0,100);world.supporterTrust=Mathx.Clamp(world.supporterTrust+(tension?OfficeRules.PressDenyLieSupporters:OfficeRules.PressTruthDenySupporters),0,100);note=tension?"Vous démentez : le conseil respire, mais les supporteurs sentent le flou.":"Vous démentez à raison : l'affaire s'éteint.";}
                    else note="« Pas de commentaire » : l'article sortira sans votre version.";
                    break;}
                case OfficeRules.CallAgent:{
                    if(p==null||d==null||d.team!=club){e.status="void";return null;}
                    if(choice=="extend"){p.morale=Mathx.Clamp(p.morale+OfficeRules.AgentExtendMorale,10,100);p.trust=Mathx.Clamp(p.trust+OfficeRules.AgentExtendTrust,0,100);note="Vous ouvrez le dossier : "+d.name+" attend une offre dans Fins de contrat.";}
                    else if(choice=="listen"){p.trust=Mathx.Clamp(p.trust+OfficeRules.AgentListenTrust,0,100);note="Vous écoutez sans promettre : l'agent repart patient.";}
                    else{p.morale=Mathx.Clamp(p.morale+OfficeRules.AgentFirmMorale,10,100);p.trust=Mathx.Clamp(p.trust+OfficeRules.AgentFirmTrust,0,100);note=(expired?"Appel resté sans réponse. ":"")+"L'agent raccroche déçu : "+d.name+" le saura.";}
                    break;}
                case OfficeRules.CallPraise:
                    if(choice=="ask"){if(life.boardTrust>=OfficeRules.PraiseAskMinTrust){long cash=(long)(life.revenue*OfficeRules.PraiseAskCashShare);Account(cash,"Effort du président sur le mercato");note="Le président accepte : "+cash.ToString("N0",CultureInfo.InvariantCulture)+" de trésorerie en plus.";}
                        else{life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.PraiseAskBoardCost,0,100);note="Le président trouve la demande prématurée.";}}
                    else{life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.PraiseBoardGain,0,100);note="Vous remerciez sans rien demander : la direction apprécie.";}
                    break;
                case OfficeRules.CallWorry:
                    if(choice=="assure"){life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.WorryAssureBoard,0,100);note="Vous promettez une réaction : le conseil vous suit, pour l'instant.";}
                    else{life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.WorryExcuseBoard,0,100);s.cohesion=Mathx.Clamp(s.cohesion+OfficeRules.WorryExcuseCohesion,0,100);note="Vous invoquez les circonstances : le président n'est pas convaincu.";}
                    break;
                case OfficeRules.OwnerRumor:
                    if(choice=="reassure"){world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.RumorReassureSupporters,0,100);note="Vous rassurez la tribune : le club ne change pas d'âme.";}
                    else{world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.RumorSilentSupporters,0,100);note="Vous restez discret : la rumeur court sans vous.";}
                    break;
                case OfficeRules.OwnerNew:
                    if(choice=="welcome"){long cash=OwnerInjection(o,OfficeRules.OwnerInjectionShare);life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.OwnerWelcomeBoard,0,100);Account(cash,"Apport du nouveau propriétaire");note="Accueil chaleureux : "+o.ownerName+" injecte "+cash.ToString("N0",CultureInfo.InvariantCulture)+" dans le club.";}
                    else{long cash=OwnerInjection(o,OfficeRules.OwnerGuaranteeShare);life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.OwnerGuaranteeBoard,0,100);world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.OwnerGuaranteeSupporters,0,100);Account(cash,"Apport du nouveau propriétaire");note="Vous exigez des garanties pour le centre de formation et le stade : les supporteurs applaudissent, l'apport est plus modeste ("+cash.ToString("N0",CultureInfo.InvariantCulture)+").";}
                    break;
                case OfficeRules.Protest:
                    if(choice=="meet"){world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.ProtestMeetSupporters,0,100);life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.ProtestMeetBoard,0,100);note="Vous recevez la délégation : le ton redescend.";}
                    else if(choice=="defend"){world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.ProtestDefendSupporters,0,100);Shift(x=>true,OfficeRules.ProtestDefendMorale);note="Vous prenez la défense du groupe : les joueurs apprécient.";}
                    else{world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.ProtestIgnoreSupporters,0,100);life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.ProtestIgnoreBoard,0,100);note="Aucune réaction : les banderoles reviendront.";}
                    break;
                case OfficeRules.LifeBirth:
                case OfficeRules.LifeWedding:{
                    if(p==null||d==null||d.team!=club){e.status="void";return null;}
                    bool birth=e.kind==OfficeRules.LifeBirth;
                    if(choice=="leave"){p.restUntil=Math.Max(p.restUntil,life.day+OfficeRules.LeaveRestDays);p.morale=Mathx.Clamp(p.morale+OfficeRules.BirthLeaveMorale,10,100);p.trust=Mathx.Clamp(p.trust+OfficeRules.BirthLeaveTrust,0,100);note=d.name+" file à la maternité, reconnaissant.";}
                    else if(choice=="attend"){p.morale=Mathx.Clamp(p.morale+OfficeRules.WeddingAttendMorale,10,100);p.trust=Mathx.Clamp(p.trust+OfficeRules.WeddingAttendTrust,0,100);s.cohesion=Mathx.Clamp(s.cohesion+OfficeRules.WeddingAttendCohesion,0,100);note="Vous êtes à la cérémonie avec le groupe : belle image, vestiaire soudé.";}
                    else if(choice=="gift"){p.morale=Mathx.Clamp(p.morale+OfficeRules.WeddingGiftMorale,10,100);p.trust=Mathx.Clamp(p.trust+OfficeRules.WeddingGiftTrust,0,100);note="Votre cadeau fait plaisir.";}
                    else{p.morale=Mathx.Clamp(p.morale+(birth?OfficeRules.BirthWishesMorale:OfficeRules.WeddingSnubMorale),10,100);p.trust=Mathx.Clamp(p.trust+(birth?OfficeRules.BirthWishesTrust:0),0,100);note=birth?"Un message chaleureux : le geste est apprécié.":"Vous n'avez pas pu venir : "+d.name+" le comprend.";}
                    break;}
                case OfficeRules.LifeHomesick:{
                    if(p==null||d==null||d.team!=club){e.status="void";return null;}
                    if(choice=="family"){p.restUntil=Math.Max(p.restUntil,life.day+OfficeRules.LeaveRestDays);p.morale=Mathx.Clamp(p.morale+OfficeRules.HomeFamilyMorale,10,100);note=d.name+" retrouve les siens deux jours : il revient apaisé.";}
                    else if(choice=="buddy"){bool mate=life.players.Any(x=>x.id!=p.id&&db.Find(x.id)?.team==club&&db.Find(x.id).nationality==d.nationality);p.morale=Mathx.Clamp(p.morale+(mate?OfficeRules.HomeBuddyMorale:OfficeRules.HomeBuddyAloneMorale),10,100);note=mate?"Un compatriote le prend sous son aile.":"Aucun compatriote dans l'effectif : le geste aide à peine.";}
                    else{p.morale=Mathx.Clamp(p.morale+OfficeRules.HomeToughenMorale,10,100);p.trust=Mathx.Clamp(p.trust+OfficeRules.HomeToughenTrust,0,100);note=d.name+" encaisse sans rien dire.";}
                    break;}
                default:{
                    if(p==null||d==null||d.team!=club){e.status="void";return null;}
                    if(choice=="allow"){bool good=p.trust>=OfficeRules.CaptainTrustGood;s.cohesion=Mathx.Clamp(s.cohesion+(good?OfficeRules.CaptainSpeakGood:OfficeRules.CaptainSpeakBad),0,100);if(good){world.supporterTrust=Mathx.Clamp(world.supporterTrust+OfficeRules.CaptainSpeakSupporters,0,100);note=d.name+" parle juste et fort : le vestiaire se range derrière lui.";}else{life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.CaptainSpeakBoard,0,100);note=d.name+" laisse échapper des critiques : la presse s'en empare.";}}
                    else if(choice=="script"){life.boardTrust=Mathx.Clamp(life.boardTrust+OfficeRules.CaptainScriptBoard,0,100);p.trust=Mathx.Clamp(p.trust+OfficeRules.CaptainScriptTrust,0,100);note="Message cadré : propre, mais "+d.name+" se sent muselé.";}
                    else{s.cohesion=Mathx.Clamp(s.cohesion+OfficeRules.CaptainSilenceCohesion,0,100);p.trust=Mathx.Clamp(p.trust+OfficeRules.CaptainSilenceTrust,0,100);note="Silence demandé : le capitaine l'accepte mal.";}
                    break;}
            }
            return note;
        }

        // ---- une du journal local et agenda (lecture seule, déterministes) ----
        public FrontPage LocalFront(Database db)
        {
            var o=EnsureOffice();string club0=OfficeClubName(db,club);string V(int salt,params string[] v)=>v[(int)(OfficeUnit(life.day,salt)*v.Length)%v.Length];
            FrontPage F(string h,string k,string b,string tone)=>new FrontPage{paper=OfficeRules.PaperName,headline=h,kicker=k,body=b,tone=tone};
            if(OpenOffice(e=>e.kind==OfficeRules.Protest))return F("Colère en tribunes : les supporteurs réclament des réponses","BANDEROLES","Confiance des supporteurs : "+world.supporterTrust.ToString("0")+" / 100. Le coach est attendu.","red");
            if(o.ownerStage==2&&life.day-o.ownerSince<=OfficeRules.OwnerHeadlineDays)return F(o.ownerName+" prend les commandes du club","RACHAT","Projet "+OfficeRules.AmbitionLabel(o.ownerAmbition).ToLowerInvariant()+" annoncé. Les supporteurs attendent des actes.","lime");
            if(o.ownerStage==1)return F("Vente du club : le flou persiste","RUMEUR","Le nom de "+o.ownerName+" circule dans les couloirs du stade.","orange");
            var last=world.fixtures.Where(f=>f.played&&(f.home==club||f.away==club)&&life.day-f.day<=3).OrderByDescending(f=>f.day).ThenBy(f=>f.id,StringComparer.Ordinal).FirstOrDefault();
            if(last!=null){
                string opp=OfficeClubName(db,last.home==club?last.away:last.home);int own=last.home==club?last.hg:last.ag,other=last.home==club?last.ag:last.hg;string score=own+"–"+other;int diff=own-other;
                if(diff>=3)return F(V(31,club0+" étrille "+opp+" ("+score+")","Fête au stade : "+score+" contre "+opp,"Carton plein face à "+opp),"CARTON PLEIN","Une démonstration collective que la ville n'oubliera pas de sitôt.","lime");
                if(diff>0)return F(V(32,"Victoire précieuse contre "+opp+" ("+score+")",club0+" s'impose face à "+opp,"Trois points face à "+opp),"VICTOIRE","Le groupe a tenu bon. "+(RecentPointsPerGame()>=2?"La dynamique est lancée.":"Reste à confirmer."),"lime");
                if(diff==0)return F(V(33,"Partage des points avec "+opp+" ("+score+")","Match nul contre "+opp,"Un point, des regrets ?"),"NUL","Le coach devra expliquer ce point pris plutôt que deux perdus, ou l'inverse.","blue");
                if(diff<=-3)return F(V(34,"Naufrage contre "+opp+" ("+score+")","Humiliation face à "+opp,"Le "+score+" qui fait mal"),"DÉROUTE","La presse locale demande des comptes. Le coach parlera-t-il ?","red");
                return F(V(35,"Défaite contre "+opp+" ("+score+")",club0+" tombe face à "+opp,"Pas de points face à "+opp),"REVERS","Le vestiaire doit réagir avant la prochaine sortie.","orange");
            }
            int injured=life.players.Count(p=>Injury(p.id)!=null);
            if(injured>=3)return F("L'infirmerie déborde : "+injured+" joueurs blessés","SANTÉ","Le staff médical travaille à flux tendu.","orange");
            var next=NextFixture();
            if(next!=null&&next.day-life.day<=3){string opp=OfficeClubName(db,next.home==club?next.away:next.home);return F(V(36,"Cap sur "+opp,"Tout le stade pense à "+opp,opp+" : le rendez-vous de la semaine"),"À VENIR",(IsBigMatch(db,next)?"Un gros match : les consultants sortent leurs pronostics.":"Le groupe prépare la rencontre.")+" Coup d'envoi le "+Epoch.AddDays(next.day).ToString("dd MMMM",CultureInfo.GetCultureInfo("fr-FR"))+".","blue");}
            return F("Semaine calme au centre d'entraînement","LE CLUB","Peu de nouvelles : le groupe travaille.","neutral");
        }
        public List<AgendaItem> OfficeAgenda(Database db,int days)
        {
            var list=new List<AgendaItem>();int end=life.day+days;
            foreach(var f in world.fixtures.Where(f=>!f.played&&(f.home==club||f.away==club)&&f.day>=life.day&&f.day<=end))list.Add(new AgendaItem{day=f.day,kind="match",label=(f.home==club?"Match à domicile contre ":"Déplacement à ")+OfficeClubName(db,f.home==club?f.away:f.home)});
            foreach(var e in management.stories.events.Where(e=>e.status=="open"&&e.due>=life.day&&e.due<=end))list.Add(new AgendaItem{day=e.due,kind="dossier",label="Réponse attendue : "+e.title});
            foreach(var c in world.contracts.Where(c=>c.club==club&&c.until>=life.day&&c.until<=end)){var d=db.Find(c.player);if(d!=null&&d.team==club)list.Add(new AgendaItem{day=c.until,kind="contrat",label="Fin de contrat : "+d.name});}
            foreach(var p in life.players){
                var d=db.Find(p.id);DateTime b;if(d==null||d.team!=club||string.IsNullOrEmpty(d.birthDate)||!DateTime.TryParseExact(d.birthDate,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out b))continue;
                for(int day=life.day;day<=end;day++){var date=Epoch.AddDays(day);if(date.Month==b.Month&&date.Day==b.Day){list.Add(new AgendaItem{day=day,kind="anniversaire",label="Anniversaire de "+d.name+" ("+(date.Year-b.Year)+" ans)"});break;}}
            }
            return list.OrderBy(a=>a.day).ThenBy(a=>a.kind,StringComparer.Ordinal).ThenBy(a=>a.label,StringComparer.Ordinal).ToList();
        }
    }
}
