using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Fil d'actualite façon reseau social. Tous les comptes, pseudos et personnes sont INVENTES : aucun vrai compte ni vraie personne.
    // Les publications sont tirees avec un generateur a graine (club + jour + sujet) : le meme match donne le meme fil, et le tirage
    // n'utilise jamais le generateur de la carriere (aucun effet sur les simulations existantes).
    [Serializable] public class SocialPost { public int id,day,likes,shares;public string kind,handle,name,text,tone,topic; }
    [Serializable] public class SocialState
    {
        public int serial,lastTribuneDay=-100;public List<SocialPost> posts=new List<SocialPost>();
        // Réactions (SocialReactions) : effectif de la veille pour repérer les départs, dernier dossier de rivalité commenté. Absents des anciennes sauvegardes : vides, rien n'est commenté le premier jour.
        public List<string> squad=new List<string>(),squadNames=new List<string>();public string squadClub,clubName;public int storySeen;
        // Marché et parole du manager (Core/MarketBoard.cs, Core/Management/PlayerDemands.cs) : dernier jour de marché commenté, dernier jour de promesses résolues commenté, dernier palier de la parole. -1 : rien encore relevé.
        public int marketDay=-1,promiseSeen=-1;public string wordLabel;
    }
    public sealed class SocialMatchContext { public string club,opponent,scorer;public int gf,ga;public float strengthGap;public bool home;public float mood=70; }

    public static class SocialFeed
    {
        public const int MaxPosts=120,MaxPostsPerEvent=5,TribuneIntervalDays=7;
        public const float FavouriteGap=6f;          // ecart de force (0-100) a partir duquel un camp est favori
        public const float HighMood=75f,LowMood=45f; // humeur des tribunes (0-100)
        public const int BigMargin=3;                // ecart de buts qui rend un resultat « historique »
        public const float BaseLikes=40f,LikesPerMoodPoint=4f,MaxViralRoll=900f;
        public static readonly string[] Kinds={"fan","journalist","pundit","club"};
        public static string KindLabel(string kind)=>kind=="fan"?"Supporter":kind=="journalist"?"Journaliste":kind=="pundit"?"Consultant":kind==SocialReactions.Rival?"Tribune adverse":"Club";

        // Comptes inventes (aucune ressemblance voulue avec une personne ou un compte reel).
        static readonly string[][] Fans={
            new[]{"@virage_des_oublies","Les Oubliés du Virage"},new[]{"@mathis_au_kop","Mathis du Kop"},new[]{"@la_vieille_tribune","La Vieille Tribune"},
            new[]{"@ines_abonnee_12","Inès · abonnée n°12"},new[]{"@un_fan_qui_crie","Un fan qui crie"},new[]{"@derniere_minute_fc","Dernière Minute FC"}};
        static readonly string[][] Journalists={
            new[]{"@claire_ligne9","Claire Aubrac · Radio Ligne 9"},new[]{"@lucien_gazette","Lucien Maury · La Gazette du Ballon"},new[]{"@sofia_terrain","Sofia Delmar · Terrain Libre"}};
        static readonly string[][] Pundits={
            new[]{"@le_tacticien_anonyme","Le Tacticien Anonyme"},new[]{"@prof_du_milieu","Professeur du Milieu"},new[]{"@bruno_au_micro","Bruno Castel · ancien capitaine (fictif)"}};
        const string ClubHandle="@officiel_du_club",ClubName="Compte officiel du club";

        // ---- generateur a graine (SplitMix32) ----
        public struct Rng
        {
            uint s;public Rng(uint seed){s=seed==0?0x9E3779B9u:seed;}
            public uint Next(){s+=0x9E3779B9u;uint z=s;z=(z^(z>>16))*0x85EBCA6Bu;z=(z^(z>>13))*0xC2B2AE35u;return z^(z>>16);}
            public float Float()=>(Next()&0xFFFFFF)/16777216f;
            public int Range(int n)=>n<=1?0:(int)(Next()%(uint)n);
            public T Pick<T>(IList<T> list)=>list[Range(list.Count)];
        }
        public static uint Hash(string text){uint h=2166136261u;foreach(char c in text??"")h=(h^c)*16777619u;return h;}
        public static uint Seed(string club,int day,string topic)=>Hash(club)^(uint)day*2654435761u^Hash(topic);

        // Ton du match : triomphe, exploit (victoire d'un outsider), nul, colere (defaite d'un favori ou lourde), deception.
        public static string MatchTone(SocialMatchContext c)
        {
            int d=c.gf-c.ga;
            if(d>0)return c.strengthGap<=-FavouriteGap?"exploit":"triomphe";
            if(d==0)return "nul";
            return c.strengthGap>=FavouriteGap||-d>=BigMargin?"colere":"deception";
        }

        static readonly Dictionary<string,string[]> FanText=new Dictionary<string,string[]>{
            {"triomphe",new[]{"{score} contre {opp} ! On y croit, on y croit ! 🔥","{club} 💪 Quelle soirée au stade, on rentre en chantant.","{scorer} est en feu, vraiment. {score}, trois points, on respire."}},
            {"exploit",new[]{"On a battu {opp} {score} ??? Pincez-moi, je ne dors pas.","L’outsider a mordu : {score} ! Ce match restera dans les mémoires.","Personne ne nous donnait une chance contre {opp}. {score}. Personne."}},
            {"nul",new[]{"{score} contre {opp}… un point, ni plus ni moins. Il manquait un peu de folie.","Match nul. On ne va pas se plaindre, mais on voulait mieux.","{score}. Un partage des points qui laisse un goût mitigé."}},
            {"colere",new[]{"{score} contre {opp} ?! Honteux. Les joueurs nous doivent des explications.","Je n’ai pas de mots. {score}. On mérite beaucoup mieux que ça.","Défaite {score}. Qu’on ne vienne pas nous parler de « mauvais jour »."}},
            {"deception",new[]{"Battus {score} par {opp}. On y était presque, c’est cruel.","{score}. On a fait le match mais ça ne rentre pas. Dur.","Défaite sans honte, mais défaite quand même. On se relèvera."}}};
        static readonly Dictionary<string,string[]> JournalistText=new Dictionary<string,string[]>{
            {"triomphe",new[]{"Victoire {score} de {club} face à {opp} : une copie solide, portée par {scorer}.","{club} s’impose {score} et envoie un message à ses concurrents."}},
            {"exploit",new[]{"Surprise du jour : {club} renverse {opp} ({score}). Le favori n’a rien vu venir.","Coup d’éclat de {club}, vainqueur {score} d’{opp} contre toute attente."}},
            {"nul",new[]{"{club} et {opp} se quittent sur un nul ({score}). Un point qui n’arrange personne.","Match équilibré, score de parité ({score}) : peu d’occasions franches."}},
            {"colere",new[]{"Défaite lourde pour {club} ({score} contre {opp}) : la pression monte sur le banc.","{club} s’effondre ({score}) : questions sur le projet de jeu après {opp}."}},
            {"deception",new[]{"{club} tombe de peu face à {opp} ({score}) malgré de bonnes intentions.","Revers {score} pour {club} : des regrets devant le but."}}};
        static readonly Dictionary<string,string[]> PunditText=new Dictionary<string,string[]>{
            {"triomphe",new[]{"Ce {club}–{opp} ({score}) valide les choix tactiques : bloc compact, transitions rapides.","{score} : la différence s’est faite dans l’intensité sans ballon."}},
            {"exploit",new[]{"Le plan de {club} était parfait contre {opp} : pressing ciblé, {score}, rien à dire.","Un outsider qui bat {opp} {score}, c’est d’abord une victoire de préparation."}},
            {"nul",new[]{"{score} : deux équipes qui se neutralisent. Le milieu a verrouillé, peu de risques pris.","Le nul se lit dans les chiffres : mêmes intentions, même prudence."}},
            {"colere",new[]{"{score} : l’équipe est coupée en deux, l’entraîneur doit réagir tactiquement.","Contre {opp}, trop d’espaces entre les lignes. Le {score} est logique."}},
            {"deception",new[]{"Défaite {score} : il manquait un geste juste dans le dernier tiers.","Peu de choses à reprocher, mais {opp} a été plus efficace ({score})."}}};
        static readonly string[] ClubWin={"Victoire ! {score} contre {opp}. Merci à nos supporters ! 💙","Trois points dans la poche : {score} face à {opp}."};
        static readonly string[] ClubDraw={"Un point pris contre {opp} ({score}). On prépare la suite.","Match nul {score}. Tout le monde au travail pour la prochaine."};
        static readonly string[] ClubLoss={"Défaite {score} contre {opp}. On analyse, on se relève ensemble.","Pas le résultat espéré ({score}). Merci pour votre soutien."};
        static readonly string[] SigningFan={"{player} chez nous ?! Bienvenue au club, on a hâte de te voir au stade ! 🙌","Ça bouge au mercato : {player} signe. Reste à voir si ça suffit…","{player}, bienvenue. Maintenant, à lui de nous montrer ce qu’il vaut."};
        static readonly string[] SigningJournalist={"Officiel : {player} rejoint {club}. Un renfort attendu.","Mercato : {club} boucle l’arrivée de {player}, selon nos informations."};
        static readonly string[] SigningPundit={"{player} apporte une vraie option supplémentaire à {club}, à voir dans quel système."};
        static readonly Dictionary<string,string[]> PressFan=new Dictionary<string,string[]>{
            {"calm",new[]{"Le coach reste calme en conférence. Rassurant, ou un peu trop lisse ?","Propos mesurés du coach. On verra sur le terrain."}},
            {"ambition",new[]{"Le coach affiche de l’ambition : ça fait plaisir à entendre ! 🚀","Il vise haut, et ça change des discours prudents."}},
            {"protect",new[]{"Le coach protège ses joueurs en conférence. Bon réflexe de chef.","Défendre le vestiaire publiquement, respect."}},
            {"praise",new[]{"Le coach félicite ses joueurs. Mérité !","Beau message du coach à son groupe."}},
            {"blame",new[]{"Le coach recadre son groupe en public. Ça va secouer le vestiaire.","Propos durs du coach après le match. Dans le vestiaire, ça va parler."}}};
        static readonly string[] TribuneHigh={"L’ambiance autour du club est énorme en ce moment. Ça sent la belle saison. 🎶","Les tribunes sont pleines d’espoir : on n’avait pas ressenti ça depuis longtemps."};
        static readonly string[] TribuneMid={"Ambiance correcte autour du club, mais on attend un déclic.","Les supporters restent derrière l’équipe. Pour l’instant."};
        static readonly string[] TribuneLow={"Les tribunes grondent. La patience s’épuise, il faut des résultats.","Public inquiet : plusieurs groupes évoquent un boycott si ça continue."};

        static string Fill(string t,SocialMatchContext c)=>t.Replace("{club}",c.club).Replace("{opp}",c.opponent).Replace("{score}",c.gf+"–"+c.ga).Replace("{scorer}",string.IsNullOrEmpty(c.scorer)?"l’attaquant":c.scorer);

        internal static SocialPost Make(ref Rng rng,int day,string kind,string[] account,string text,string tone,string topic,float mood)
        {
            float viral=rng.Float();float likes=BaseLikes+mood*LikesPerMoodPoint*rng.Float()+viral*viral*MaxViralRoll*(kind=="journalist"?1.3f:kind=="club"?1.1f:1f);
            return new SocialPost{day=day,kind=kind,handle=account[0],name=account[1],text=text,tone=tone,topic=topic,likes=(int)likes,shares=(int)(likes*(.04f+.1f*rng.Float()))};
        }

        public static List<SocialPost> AfterMatch(SocialMatchContext c,int day)
        {
            var rng=new Rng(Seed(c.club,day,"match/"+c.opponent));string tone=MatchTone(c);var list=new List<SocialPost>();
            int fans=tone=="colere"||tone=="exploit"?2:1;
            for(int i=0;i<fans;i++)list.Add(Make(ref rng,day,"fan",rng.Pick(Fans),Fill(rng.Pick(FanText[tone]),c),tone,"match",c.mood));
            list.Add(Make(ref rng,day,"journalist",rng.Pick(Journalists),Fill(rng.Pick(JournalistText[tone]),c),tone,"match",c.mood));
            list.Add(Make(ref rng,day,"pundit",rng.Pick(Pundits),Fill(rng.Pick(PunditText[tone]),c),tone,"match",c.mood));
            list.Add(Make(ref rng,day,"club",new[]{ClubHandle,ClubName},Fill(rng.Pick(c.gf>c.ga?ClubWin:c.gf==c.ga?ClubDraw:ClubLoss),c),tone,"match",c.mood));
            return list.Take(MaxPostsPerEvent).ToList();
        }
        public static List<SocialPost> OnSigning(string club,string player,int day,float mood)
        {
            var rng=new Rng(Seed(club,day,"signing/"+player));var ctx=new SocialMatchContext{club=club,opponent="",scorer=player,mood=mood};
            string F(string t)=>t.Replace("{player}",player).Replace("{club}",club);
            return new List<SocialPost>{
                Make(ref rng,day,"journalist",rng.Pick(Journalists),F(rng.Pick(SigningJournalist)),"neutre","transfert",mood),
                Make(ref rng,day,"fan",rng.Pick(Fans),F(rng.Pick(SigningFan)),"joie","transfert",mood),
                Make(ref rng,day,"pundit",rng.Pick(Pundits),F(rng.Pick(SigningPundit)),"neutre","transfert",mood)};
        }
        public static List<SocialPost> OnPress(string club,string answer,int day,float mood)
        {
            var rng=new Rng(Seed(club,day,"press/"+answer));if(!PressFan.TryGetValue(answer??"",out var lines))return new List<SocialPost>();
            return new List<SocialPost>{Make(ref rng,day,"fan",rng.Pick(Fans),rng.Pick(lines),answer=="blame"?"colere":"neutre","declaration",mood)};
        }
        public static SocialPost Tribune(string club,int day,float mood)
        {
            var rng=new Rng(Seed(club,day,"tribune"));var lines=mood>=HighMood?TribuneHigh:mood<=LowMood?TribuneLow:TribuneMid;
            return Make(ref rng,day,"fan",rng.Pick(Fans),rng.Pick(lines),mood>=HighMood?"joie":mood<=LowMood?"colere":"neutre","tribunes",mood);
        }
        // Humeur des tribunes -> intensite des chants et des drapeaux du public 3D (0 a 1, 0,5 = neutre).
        public static float CrowdEnergy(float mood)=>Mathx.Clamp(.5f+(mood-FrontOfficeFans.NeutralMood)/100f,0f,1f);
        public static string MoodLabel(float mood)=>mood>=HighMood?"Tribunes en fusion":mood<=LowMood?"Tribunes inquiètes":"Tribunes patientes";
    }

    public partial class Career
    {
        public SocialState social;   // absent des anciennes sauvegardes : instance vide a la lecture, creee au besoin
        SocialState Social()=>social??=new SocialState();
        public float TribuneMood=>frontOffice!=null?frontOffice.fanMood:world?.supporterTrust??FrontOfficeFans.NeutralMood;
        public List<SocialPost> SocialFeedPosts(int count=40)=>Social().posts.OrderByDescending(p=>p.id).Take(count).ToList();
        public void SocialAdd(IEnumerable<SocialPost> posts)
        {
            var s=Social();foreach(var p in posts){p.id=++s.serial;s.posts.Add(p);}
            if(s.posts.Count>SocialFeed.MaxPosts)s.posts.RemoveRange(0,s.posts.Count-SocialFeed.MaxPosts);
        }
        string SocialClubName(Database db,string id)=>db.clubs?.FirstOrDefault(c=>c.id==id)?.name??id;
        void SocialAfterMatch(Database db,Fixture f,IList<MatchEvent> events,IList<PlayerMatchLine> lines=null)
        {
            if(f==null||f.league=="friendly"||world==null)return;bool home=f.home==club;string opp=home?f.away:f.home;
            string scorer=null;var goal=events?.FirstOrDefault(e=>e.kind=="goal"&&e.side==0);if(goal!=null)scorer=db.Find(goal.player)?.name;
            var c=new SocialMatchContext{club=SocialClubName(db,club),opponent=SocialClubName(db,opp),gf=home?f.hg:f.ag,ga=home?f.ag:f.hg,home=home,scorer=scorer,mood=TribuneMood,strengthGap=Strength(db,club)-Strength(db,opp)};
            SocialAdd(SocialFeed.AfterMatch(c,life.day));SocialReactionsAfterMatch(db,f,events,lines);
        }
        void SocialOnSigning(string text)
        {
            if(world==null||string.IsNullOrEmpty(text))return;int cut=text.IndexOf(" rejoint",StringComparison.Ordinal);if(cut<=0)return;
            string name=text.Substring(0,cut);
            // Un joueur déjà dans l'effectif de la veille prolonge : pas de message de bienvenue.
            string shown=social!=null&&social.squadClub==club&&!string.IsNullOrEmpty(social.clubName)?social.clubName:club;
            if(social!=null&&social.squadClub==club&&social.squadNames.Contains(name)){SocialAdd(SocialReactions.OnRenewal(shown,name,life.day,TribuneMood));return;}
            SocialAdd(SocialFeed.OnSigning(shown,name,life.day,TribuneMood));AchievementCount("signings");
        }
        void SocialDay(Database db)
        {
            if(world==null||world.managerStatus!="employed")return;var s=Social();SocialReactionsDay(db);
            if(life.day-s.lastTribuneDay<SocialFeed.TribuneIntervalDays)return;s.lastTribuneDay=life.day;
            SocialAdd(new[]{SocialFeed.Tribune(SocialClubName(db,club),life.day,TribuneMood)});
        }
    }
}
