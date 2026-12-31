using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Réactions du fil d'actualité aux choix de l'entraîneur et aux résultats : supporters, journalistes, consultants et
    // tribune adverse. Complète SocialFeed (compte rendu du match, signature, conférence de presse). Tous les comptes sont
    // inventés ; les seuls noms réels sont ceux des clubs et des joueurs de la partie. Tirages à graine propre
    // (club + jour + sujet) : aucun effet sur la carrière ni sur les simulations.
    public sealed class SocialMatchFacts
    {
        public string club,opponent;public int gf,ga;public bool rivalry;         // derby ou rivalité ouverte
        public int winStreak,loseStreak;                                           // séries en cours, ce match compris
        public int rank,teams,played;                                              // classement après le match (0 : inconnu)
        public string benchedStar,youngStarter,hatTrick,sentOff;                   // noms ; nul : rien à signaler
        public float mentality=.5f;                                                // consigne de mentalité du match (0 défensif, 1 offensif)
        public float mood=70;
    }
    public static class SocialReactions
    {
        public const string Rival="rival";
        public const int MaxReactionsPerMatch=3;       // en plus du compte rendu de SocialFeed.AfterMatch
        public const int StreakLength=3;               // matchs de suite pour parler de série
        public const int LeaderMinPlayed=5;            // journées jouées avant de parler de leader ou de zone rouge
        public const int DropZone=3;                   // dernières places considérées comme zone rouge
        public const int YoungAge=19;                  // âge maximal d'un « jeune » titularisé
        public const int StarStarterMinutes=1;         // un joueur entré en jeu n'est pas « laissé sur le banc »
        public const float LowMentality=.3f,HighMentality=.7f;
        public const float RivalChance=.35f;           // tribune adverse hors derby
        public const int MaxMarketPostsPerDay=2;       // mouvements du championnat commentés par jour
        public const int KeyPlayerRank=5;              // un départ parmi les 5 meilleurs de l'effectif fâche les supporters

        static readonly string[][] Rivals={
            new[]{"@tribune_d_en_face","Tribune d’en Face"},new[]{"@le_voisin_moqueur","Le Voisin Moqueur"},new[]{"@parcage_visiteurs","Parcage Visiteurs"},new[]{"@ceux_d_a_cote","Ceux d’à Côté"}};
        static readonly string[][] Fans={
            new[]{"@virage_des_oublies","Les Oubliés du Virage"},new[]{"@mathis_au_kop","Mathis du Kop"},new[]{"@la_vieille_tribune","La Vieille Tribune"},
            new[]{"@ines_abonnee_12","Inès · abonnée n°12"},new[]{"@un_fan_qui_crie","Un fan qui crie"},new[]{"@derniere_minute_fc","Dernière Minute FC"}};
        static readonly string[][] Journalists={
            new[]{"@claire_ligne9","Claire Aubrac · Radio Ligne 9"},new[]{"@lucien_gazette","Lucien Maury · La Gazette du Ballon"},new[]{"@sofia_terrain","Sofia Delmar · Terrain Libre"}};
        static readonly string[][] Pundits={
            new[]{"@le_tacticien_anonyme","Le Tacticien Anonyme"},new[]{"@prof_du_milieu","Professeur du Milieu"},new[]{"@bruno_au_micro","Bruno Castel · ancien capitaine (fictif)"}};

        static readonly string[] RivalWeWon={"Bravo à {club}, {score}. Profitez, la roue tourne vite.","{score} pour {club}. On s’en souviendra au match retour.","Rien à dire ce soir : {club} était meilleur ({score}). Ça ne durera pas."};
        static readonly string[] RivalWeLost={"{score} contre {club}. Merci pour les trois points, à la prochaine !","On les attendait, {club} n’est jamais venu. {score}.","{club} repart les mains vides ({score}). Quelle surprise."};
        static readonly string[] RivalDraw={"{score} contre {club}. Un point chacun, et ils fêtent ça ?","Match nul face à {club}. On méritait mieux, eux aussi peut-être."};
        static readonly string[] DerbyWon={"Le derby est à nous ! {score} contre {opp}, la ville a choisi ses couleurs.","{score} dans le derby. Demain, on ira au travail la tête haute."};
        static readonly string[] DerbyLost={"Perdre le derby {score} contre {opp}, ça ne passe pas. Pas celui-là.","{score} contre {opp}. Lundi sera long pour tout le monde."};
        static readonly string[] BenchedLost={"{player} sur le banc et on ne gagne pas ({score}). Il faudra nous expliquer ce choix.","Pourquoi se passer de {player} un soir pareil ? Le coach devra répondre."};
        static readonly string[] BenchedJournalist={"Choix fort : {player} n’était pas titulaire contre {opp}. Le résultat ({score}) relance le débat.","{club} sans {player} au coup d’envoi : décision assumée par le staff, discutée en tribune."};
        static readonly string[] BenchedWon={"Sans {player} au coup d’envoi et {score} quand même : la rotation fonctionne.","Faire souffler {player} et gagner {score}, c’est aussi ça gérer un effectif."};
        static readonly string[] YoungStarter={"{player} titulaire à son âge, et il n’a pas tremblé. Le centre de formation travaille bien.","Lancer {player} d’entrée, il fallait oser. On veut le revoir."};
        static readonly string[] WinStreak={"{n} victoires de suite pour {club} : la série commence à compter au classement.","{club} enchaîne : {n} succès consécutifs, le groupe a trouvé son rythme."};
        static readonly string[] LoseStreakFan={"{n} défaites de suite. On soutient, mais il faut que ça change vite.","{n} matchs perdus d’affilée. Le coach a-t-il encore la solution ?"};
        static readonly string[] LoseStreakRival={"{n} défaites de rang pour {club}. On ne se moque pas. Enfin, un peu.","{club} n’y arrive plus : {n} revers de suite. On compatit de loin."};
        static readonly string[] Leader={"{club} est en tête après {played} journées. Rien n’est fait, tout est possible.","Leader ce soir. On garde les pieds sur terre et on continue."};
        static readonly string[] DropZoneText={"{club} est {rank}e sur {teams} : la zone rouge n’est plus une menace, c’est une adresse.","Classement inquiétant pour {club} ({rank}e sur {teams}). Les prochains matchs pèseront lourd."};
        static readonly string[] HatTrick={"Triplé de {player} ! Le ballon du match est pour lui.","{player}, trois buts ce soir. On s’en souviendra longtemps."};
        static readonly string[] SentOff={"L’expulsion de {player} a changé le match. Un geste qui coûte cher.","À dix après le rouge de {player} : le plan de jeu n’y a pas résisté."};
        static readonly string[] CautiousWon={"Bloc bas assumé et {score} au bout : {club} a choisi l’efficacité.","Peu de risques, un plan clair, {score}. Le pragmatisme a payé."};
        static readonly string[] CautiousLost={"Jouer aussi bas pour perdre {score} : le plan n’a servi à rien.","Trop prudent. À force d’attendre, {club} a fini par céder ({score})."};
        static readonly string[] BoldWon={"Du jeu vers l’avant du début à la fin et {score} : {club} a pris des risques, à raison.","Bloc haut, beaucoup de monde devant : le pari offensif de {club} est récompensé ({score})."};
        static readonly string[] BoldLost={"Tout pour l’attaque et {score} à l’arrivée : {club} s’est exposé tout seul.","Belle intention offensive, mais trop d’espaces derrière ({score})."};
        static readonly string[] KeyDepartureFan={"{player} s’en va ? On perd un des meilleurs, il faudra le remplacer vite.","Voir partir {player}, ça fait mal. La direction a intérêt à avoir un plan."};
        static readonly string[] DepartureFan={"{player} quitte le club. Merci pour tout et bonne route.","Bonne continuation à {player}. Place aux autres."};
        static readonly string[] DepartureJournalist={"{player} ne fait plus partie de l’effectif de {club}.","Mouvement à {club} : {player} n’est plus dans le groupe."};
        static readonly string[] DepartureRival={"{club} laisse filer {player} ? Chez nous, on ne s’en plaint pas.","{player} quitte {club}. Un souci de moins pour nous."};
        static readonly string[] SoldJournalist={"{player} quitte {club} pour {to}{fee}.","Officiel : {player} passe de {club} à {to}{fee}."};
        static readonly string[] LoanedJournalist={"{player} est prêté par {club} à {to}.","Prêt : {player} rejoint {to}, {club} garde la main sur son contrat."};
        static readonly string[] LeagueMove={"Mercato : {player} quitte {from} pour {to}{fee}.","{to} recrute {player}, en provenance de {from}{fee}."};
        static readonly string[] LeagueSwap={"Échange : {player} rejoint {to}, {swap} fait le chemin inverse vers {from}."};
        static readonly string[] RivalSigns={"{player} est des nôtres. À {club}, ils regarderont ça de loin.","Bienvenue à {player} ! Un renfort de plus pour recevoir {club}."};
        static readonly string[] PromiseKept={"Promesse tenue pour {player}. Dans ce vestiaire, la parole du coach compte.","Le coach avait donné sa parole à {player}, il l’a tenue. Ça se respecte."};
        static readonly string[] PromiseBroken={"Selon nos informations, une promesse faite à {player} n’a pas été tenue. Le vestiaire s’en souviendra.","{player} attendait un geste du coach de {club} : il n’est pas venu."};
        static readonly string[] WordDown={"La parole du coach de {club} ne vaut plus grand-chose dans le vestiaire, glisse-t-on en interne.","Trop de promesses non tenues à {club} : les joueurs n’écoutent plus de la même oreille."};
        static readonly string[] WordUp={"À {club}, le coach fait ce qu’il dit. Les joueurs le savent, et ça se voit.","Promesses tenues, vestiaire apaisé : la méthode du coach de {club} porte ses fruits."};
        static readonly string[] RenewalFan={"{player} prolonge ! Voilà une bonne nouvelle pour le club.","{player} reste avec nous. C’est tout ce qu’on demandait."};
        static readonly string[] RenewalJournalist={"{club} verrouille {player} : prolongation signée.","Prolongation de {player} à {club}, un dossier bouclé pour la direction."};
        static readonly string[] StanceFireRival={"Ça parle beaucoup du côté de {club} avant le match. Réponse sur le terrain.","Le coach de {club} chauffe son vestiaire ? On adore, ça nous motive aussi."};
        static readonly string[] StanceFireFan={"Le coach promet du combat contre {opp}. C’est ce qu’on voulait entendre.","Enfin un discours de derby avant {opp}. Tous derrière l’équipe."};
        static readonly string[] StanceCalm={"Pas de surenchère avant {opp} : le coach de {club} calme le jeu.","Le staff de {club} refuse la guerre des mots avant {opp}. Sage, ou trop sage ?"};

        static string Fill(string t,SocialMatchFacts f,string player=null,int n=0)=>t.Replace("{club}",f.club).Replace("{opp}",f.opponent).Replace("{score}",f.gf+"–"+f.ga)
            .Replace("{player}",player??"").Replace("{n}",n.ToString()).Replace("{rank}",f.rank.ToString()).Replace("{teams}",f.teams.ToString()).Replace("{played}",f.played.ToString());
        static string Fill(string t,string club,string player,string opponent="")=>t.Replace("{club}",club).Replace("{player}",player).Replace("{opp}",opponent);

        // Réactions à un match, par ordre d'intérêt ; au plus MaxReactionsPerMatch.
        public static List<SocialPost> AfterMatch(SocialMatchFacts f,int day)
        {
            var rng=new SocialFeed.Rng(SocialFeed.Seed(f.club,day,"reactions/"+f.opponent));var list=new List<SocialPost>();int d=f.gf-f.ga;
            void Add(string kind,string[][] accounts,string text,string tone,string topic)=>list.Add(SocialFeed.Make(ref rng,day,kind,rng.Pick(accounts),text,tone,topic,f.mood));
            if(f.rivalry){
                if(d!=0)Add("fan",Fans,Fill(rng.Pick(d>0?DerbyWon:DerbyLost),f),d>0?"joie":"colere","derby");
                Add(Rival,Rivals,Fill(rng.Pick(d>0?RivalWeWon:d<0?RivalWeLost:RivalDraw),f),d>0?"deception":d<0?"joie":"neutre","derby");
            }
            if(f.benchedStar!=null){
                if(d>0)Add("pundit",Pundits,Fill(rng.Pick(BenchedWon),f,f.benchedStar),"neutre","composition");
                else{Add("fan",Fans,Fill(rng.Pick(BenchedLost),f,f.benchedStar),"colere","composition");Add("journalist",Journalists,Fill(rng.Pick(BenchedJournalist),f,f.benchedStar),"neutre","composition");}
            }
            if(f.loseStreak>=StreakLength){Add("fan",Fans,Fill(rng.Pick(LoseStreakFan),f,null,f.loseStreak),"colere","serie");Add(Rival,Rivals,Fill(rng.Pick(LoseStreakRival),f,null,f.loseStreak),"joie","serie");}
            if(f.winStreak>=StreakLength)Add("journalist",Journalists,Fill(rng.Pick(WinStreak),f,null,f.winStreak),"joie","serie");
            if(f.hatTrick!=null)Add("fan",Fans,Fill(rng.Pick(HatTrick),f,f.hatTrick),"joie","joueur");
            if(f.youngStarter!=null&&d>=0)Add("fan",Fans,Fill(rng.Pick(YoungStarter),f,f.youngStarter),"joie","composition");
            if(f.sentOff!=null&&d<=0)Add("pundit",Pundits,Fill(rng.Pick(SentOff),f,f.sentOff),"neutre","joueur");
            if(d!=0&&f.mentality<=LowMentality)Add("pundit",Pundits,Fill(rng.Pick(d>0?CautiousWon:CautiousLost),f),"neutre","tactique");
            else if(d!=0&&f.mentality>=HighMentality)Add("pundit",Pundits,Fill(rng.Pick(d>0?BoldWon:BoldLost),f),"neutre","tactique");
            if(f.rank==1&&f.played>=LeaderMinPlayed&&d>0)Add("fan",Fans,Fill(rng.Pick(Leader),f),"joie","classement");
            else if(f.rank>0&&f.teams>=2*DropZone&&f.rank>f.teams-DropZone&&f.played>=LeaderMinPlayed&&d<0)Add("journalist",Journalists,Fill(rng.Pick(DropZoneText),f),"colere","classement");
            if(!f.rivalry&&d!=0&&rng.Float()<RivalChance)Add(Rival,Rivals,Fill(rng.Pick(d>0?RivalWeWon:RivalWeLost),f),d>0?"deception":"joie","match");
            return list.Take(MaxReactionsPerMatch).ToList();
        }
        // Un joueur a quitté l'effectif (vente, prêt, fin de contrat) : la cause n'est pas dite, seul le départ est commenté.
        public static List<SocialPost> OnDeparture(string club,string player,bool key,int day,float mood)
        {
            var rng=new SocialFeed.Rng(SocialFeed.Seed(club,day,"depart/"+player));var list=new List<SocialPost>();
            list.Add(SocialFeed.Make(ref rng,day,"fan",rng.Pick(Fans),Fill(rng.Pick(key?KeyDepartureFan:DepartureFan),club,player),key?"colere":"neutre","transfert",mood));
            if(key){list.Add(SocialFeed.Make(ref rng,day,"journalist",rng.Pick(Journalists),Fill(rng.Pick(DepartureJournalist),club,player),"neutre","transfert",mood));
                list.Add(SocialFeed.Make(ref rng,day,Rival,rng.Pick(Rivals),Fill(rng.Pick(DepartureRival),club,player),"joie","transfert",mood));}
            return list;
        }
        static string FeeText(long fee)=>fee>=1000000?" contre "+(fee/1000000f).ToString(fee%1000000==0?"0":"0.0",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))+" M€":fee>0?" contre "+Math.Round(fee/1000.0).ToString("0")+" k€":"";
        // Départ dont le marché connaît la suite (Career.MarketMoves) : destination, prêt ou vente, montant.
        public static List<SocialPost> OnDepartureTo(string club,string player,string destination,bool loan,long fee,bool key,int day,float mood)
        {
            var list=OnDeparture(club,player,key,day,mood);var rng=new SocialFeed.Rng(SocialFeed.Seed(club,day,"suite/"+player));
            string text=rng.Pick(loan?LoanedJournalist:SoldJournalist).Replace("{player}",player).Replace("{club}",club).Replace("{to}",destination).Replace("{fee}",loan?"":FeeText(fee));
            list.RemoveAll(p=>p.kind=="journalist");list.Insert(0,SocialFeed.Make(ref rng,day,"journalist",rng.Pick(Journalists),text,"neutre","transfert",mood));return list;
        }
        // Mouvement entre deux autres clubs du championnat ; si l'acheteur est un rival, sa tribune s'en mêle.
        public static List<SocialPost> OnLeagueMove(string club,string player,string from,string to,long fee,string swap,bool rivalBuyer,int day,float mood)
        {
            var rng=new SocialFeed.Rng(SocialFeed.Seed(club,day,"marche/"+player));
            string text=rng.Pick(swap!=null?LeagueSwap:LeagueMove).Replace("{player}",player).Replace("{from}",from).Replace("{to}",to).Replace("{swap}",swap??"").Replace("{fee}",swap!=null?"":FeeText(fee));
            var list=new List<SocialPost>{SocialFeed.Make(ref rng,day,"journalist",rng.Pick(Journalists),text,"neutre","transfert",mood)};
            if(rivalBuyer)list.Add(SocialFeed.Make(ref rng,day,Rival,rng.Pick(Rivals),Fill(rng.Pick(RivalSigns),club,player),"joie","transfert",mood));
            return list;
        }
        // Promesse du registre tenue ou rompue.
        public static List<SocialPost> OnPromise(string club,string player,bool kept,int day,float mood)
        {
            var rng=new SocialFeed.Rng(SocialFeed.Seed(club,day,"promesse/"+player+(kept?"/tenue":"/rompue")));
            return new List<SocialPost>{SocialFeed.Make(ref rng,day,kept?"fan":"journalist",rng.Pick(kept?Fans:Journalists),Fill(rng.Pick(kept?PromiseKept:PromiseBroken),club,player),kept?"joie":"colere","parole",mood)};
        }
        // La parole du manager change de palier (WordRules.Label) : vers le bas ou vers le haut.
        public static List<SocialPost> OnWordChange(string club,bool better,int day,float mood)
        {
            var rng=new SocialFeed.Rng(SocialFeed.Seed(club,day,"parole/"+(better?"haut":"bas")));
            return new List<SocialPost>{SocialFeed.Make(ref rng,day,"pundit",rng.Pick(Pundits),Fill(rng.Pick(better?WordUp:WordDown),club,""),better?"joie":"colere","parole",mood)};
        }
        public static List<SocialPost> OnRenewal(string club,string player,int day,float mood)
        {
            var rng=new SocialFeed.Rng(SocialFeed.Seed(club,day,"prolongation/"+player));
            return new List<SocialPost>{SocialFeed.Make(ref rng,day,"fan",rng.Pick(Fans),Fill(rng.Pick(RenewalFan),club,player),"joie","contrat",mood),
                SocialFeed.Make(ref rng,day,"journalist",rng.Pick(Journalists),Fill(rng.Pick(RenewalJournalist),club,player),"neutre","contrat",mood)};
        }
        // Choix de l'entraîneur avant un match de rivalité : « fire » (chauffer le vestiaire) ou « calm ».
        public static List<SocialPost> OnRivalryStance(string club,string rival,string choice,int day,float mood)
        {
            var rng=new SocialFeed.Rng(SocialFeed.Seed(club,day,"posture/"+rival+"/"+choice));
            if(choice=="fire")return new List<SocialPost>{SocialFeed.Make(ref rng,day,"fan",rng.Pick(Fans),Fill(rng.Pick(StanceFireFan),club,"",rival),"joie","declaration",mood),
                SocialFeed.Make(ref rng,day,Rival,rng.Pick(Rivals),Fill(rng.Pick(StanceFireRival),club,"",rival),"colere","declaration",mood)};
            if(choice=="calm")return new List<SocialPost>{SocialFeed.Make(ref rng,day,"journalist",rng.Pick(Journalists),Fill(rng.Pick(StanceCalm),club,"",rival),"neutre","declaration",mood)};
            return new List<SocialPost>();
        }
        // Filtres de la page : qui parle.
        public static readonly (string key,string label)[] Filters={("tous","Tous"),("fan","Supporters"),("presse","Presse"),(Rival,"Rivaux"),("club","Club")};
        public static bool Matches(SocialPost p,string filter)=>filter==null||filter=="tous"||(filter=="presse"?p.kind=="journalist"||p.kind=="pundit":p.kind==filter);
        public static string TopicLabel(string topic)=>topic switch{"match"=>"Match","derby"=>"Derby","composition"=>"Composition","serie"=>"Série","joueur"=>"Joueur","tactique"=>"Tactique","classement"=>"Classement",
            "transfert"=>"Mercato","contrat"=>"Contrat","parole"=>"Parole","declaration"=>"Déclaration","tribunes"=>"Tribunes",_=>"Actualité"};
    }

    public partial class Career
    {
        // Faits du match du club dirigé, lus après l'enregistrement du résultat.
        public SocialMatchFacts SocialFacts(Database db,Fixture f,IList<MatchEvent> events,IList<PlayerMatchLine> lines)
        {
            bool home=f.home==club;string opp=home?f.away:f.home;
            var facts=new SocialMatchFacts{club=SocialClubName(db,club),opponent=SocialClubName(db,opp),gf=home?f.hg:f.ag,ga=home?f.ag:f.hg,mood=TribuneMood,mentality=tactic?.mentality??.5f};
            facts.rivalry=StoryRules.IsDerby(facts.club,facts.opponent)||RivalryWith(opp)!=null;
            var past=world.fixtures.Where(x=>x.played&&x.league!="friendly"&&(x.home==club||x.away==club)).OrderByDescending(x=>x.day).ThenByDescending(x=>x.id,StringComparer.Ordinal).ToList();
            int Sign(Fixture x)=>Math.Sign(x.home==club?x.hg-x.ag:x.ag-x.hg);
            facts.winStreak=past.TakeWhile(x=>Sign(x)>0).Count();facts.loseStreak=past.TakeWhile(x=>Sign(x)<0).Count();
            var div=world.divisions.FirstOrDefault(x=>x.id==f.league&&x.clubs.Contains(club));
            if(div!=null){var table=Table(div.id);int at=table.FindIndex(t=>t.club==club);if(at>=0){facts.rank=at+1;facts.teams=table.Count;facts.played=table[at].played;}}
            if(lines!=null){
                var own=lines.Where(l=>db.Find(l.id)?.team==club).ToList();var played=new HashSet<string>(own.Where(l=>l.minutes>=SocialReactions.StarStarterMinutes).Select(l=>l.id));
                var squad=db.Squad(club);
                if(own.Count>0&&squad.Count>0){
                    var star=squad.OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).First();
                    if(!played.Contains(star.id)&&Available(star.id))facts.benchedStar=star.name;
                    var young=own.Where(l=>l.minutes>=60).Select(l=>db.Find(l.id)).Where(p=>p!=null&&p.age<=SocialReactions.YoungAge).OrderBy(p=>p.age).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault();
                    if(young!=null)facts.youngStarter=young.name;
                    var triple=own.Where(l=>l.goals>=3).OrderByDescending(l=>l.goals).FirstOrDefault();if(triple!=null)facts.hatTrick=db.Find(triple.id)?.name;
                    var red=own.FirstOrDefault(l=>l.reds>0);if(red!=null)facts.sentOff=db.Find(red.id)?.name;
                }
            }
            return facts;
        }
        // Mouvements datés entre d'autres clubs du championnat depuis le dernier relevé (les mouvements du club dirigé ont leurs propres réactions).
        void SocialMarketDay(Database db,SocialState s)
        {
            if(s.marketDay<0){s.marketDay=life.day;return;}   // premier relevé : rien n'est commenté rétroactivement
            var moves=MarketMoves(db,MarketBoardFilter.MyLeague,"Transferts",200,out _).Where(m=>!m.mine&&m.day>s.marketDay&&m.day<=life.day).OrderByDescending(m=>m.fee).ThenBy(m=>m.player,StringComparer.Ordinal).Take(SocialReactions.MaxMarketPostsPerDay);
            foreach(var m in moves)SocialAdd(SocialReactions.OnLeagueMove(SocialClubName(db,club),m.name,SocialClubName(db,m.from),SocialClubName(db,m.to),m.fee,m.swap,RivalryWith(m.to)!=null||StoryRules.IsDerby(SocialClubName(db,club),SocialClubName(db,m.to)),life.day,TribuneMood));
            s.marketDay=life.day;
        }
        // Promesses du registre résolues depuis le dernier relevé, et palier de la parole du manager.
        void SocialWordDay(Database db,SocialState s)
        {
            var word=ManagerWord();
            if(s.promiseSeen<0){s.promiseSeen=life.day-1;s.wordLabel=word.label;return;}   // premier relevé : rien n'est commenté rétroactivement
            // Promesses résolues jusqu'à la veille : aucune n'échappe au relevé, quel que soit l'ordre des traitements du jour.
            foreach(var r in Promises().Where(r=>(r.status=="kept"||r.status=="broken")&&r.resolved>s.promiseSeen&&r.resolved<life.day).OrderBy(r=>r.id).Take(2)){var p=db.Find(r.player);if(p!=null)SocialAdd(SocialReactions.OnPromise(SocialClubName(db,club),p.name,r.status=="kept",life.day,TribuneMood));}
            s.promiseSeen=life.day-1;
            if(!string.IsNullOrEmpty(s.wordLabel)&&s.wordLabel!=word.label)SocialAdd(SocialReactions.OnWordChange(SocialClubName(db,club),WordRank(word.label)>WordRank(s.wordLabel),life.day,TribuneMood));
            s.wordLabel=word.label;
        }
        static int WordRank(string label)=>label==WordRules.Label(100)?3:label==WordRules.Label(WordRules.Reliable)?2:label==WordRules.Label(WordRules.Discredited)?1:0;
        void SocialReactionsAfterMatch(Database db,Fixture f,IList<MatchEvent> events,IList<PlayerMatchLine> lines)
        {
            if(f==null||f.league=="friendly"||world==null)return;SocialAdd(SocialReactions.AfterMatch(SocialFacts(db,f,events,lines),life.day));
        }
        // Chaque jour : départs de l'effectif depuis la veille, et choix faits dans les dossiers de rivalité.
        void SocialReactionsDay(Database db)
        {
            var s=Social();var squadNow=db.Squad(club);var now=squadNow.Select(p=>p.id).ToList();
            if(s.squad.Count>0&&s.squadClub==club){
                var top=new HashSet<string>(s.squad.Select(db.Find).Where(p=>p!=null).OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).Take(SocialReactions.KeyPlayerRank).Select(p=>p.id));
                int said=0;
                var mine=MarketMoves(db,MarketBoardFilter.MyClub,MarketBoardFilter.All,200,out _);
                foreach(var id in s.squad.Where(id=>!now.Contains(id))){var p=db.Find(id);if(p==null||p.team=="retired"||PlayerRetirementEffective(id)||said>=2)continue;
                    var move=mine.FirstOrDefault(m=>m.player==id&&m.from==club);   // le marché sait où il est parti : vente ou prêt, sinon le départ est commenté sans sa cause
                    SocialAdd(move!=null?SocialReactions.OnDepartureTo(SocialClubName(db,club),p.name,SocialClubName(db,move.to),move.loan,move.fee,top.Contains(id),life.day,TribuneMood)
                        :SocialReactions.OnDeparture(SocialClubName(db,club),p.name,top.Contains(id),life.day,TribuneMood));said++;}
            }
            s.squad=now;s.squadNames=squadNow.Select(p=>p.name).ToList();s.squadClub=club;s.clubName=SocialClubName(db,club);
            SocialMarketDay(db,s);SocialWordDay(db,s);
            var events=management?.stories?.events;if(events==null)return;
            foreach(var e in events.Where(e=>e.id>s.storySeen&&e.status=="resolved"&&e.kind==StoryRules.Rivalry&&!string.IsNullOrEmpty(e.rival)))
                SocialAdd(SocialReactions.OnRivalryStance(SocialClubName(db,club),SocialClubName(db,e.rival),e.choice,life.day,TribuneMood));
            s.storySeen=events.Count==0?s.storySeen:Math.Max(s.storySeen,events.Where(e=>e.status!="open").Select(e=>e.id).DefaultIfEmpty(s.storySeen).Max());
        }
    }
}
