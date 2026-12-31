using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Mode defi : scenarios predefinis (sportifs et financiers), conditions de reussite evaluees chaque jour et en fin de saison, ecran de fin.
    [Serializable] public class ChallengeState
    {
        public string id,status="active",leagueId,reason;
        public int startDay,startYear,nextEvalYear,resolvedDay=-1,qualifyingMatches,bestAcademyXi,matches;
        public long startDebt,startWages,targetWages;   // scenarios financiers : dette imposee au depart, masse salariale hebdomadaire de depart et cible
        public bool acknowledged;
        public List<string> academyIds=new List<string>();
        public List<int> seasonRanks=new List<int>();
        public bool Active=>!string.IsNullOrEmpty(id)&&status=="active";
    }
    public class ChallengePreset
    {
        public string id,name,summary,success,failure;public string[] rules;public int seasons;
    }
    public static class Challenges
    {
        public const string Survive="survive",WinNoBudget="league",Youth="youth",Europe="europe",Promotion="promotion";
        public const string Finances="finance",Continental="continental",Cup="cup",Wages="wages";
        public const int FinanceSeasons=2,ContinentalSeasons=2,CupSeasons=3;
        public const int FinanceDebtPercent=50;      // dette imposee au depart, en % des recettes annuelles
        public const int FinanceCashPercent=2;       // tresorerie de depart plafonnee a ce % des recettes annuelles
        public const int WagesCutPercent=20;         // baisse de la masse salariale exigee par le conseil, en %
        public const int PromotionSeasons=2;
        public const int EuropeSeasons=5,EuropeClubRankDivisor=5;   // un club modeste : environ un cinquième du classement de force en partant du bas
        public const int YouthRequiredInXi=5,YouthRequiredMatches=8;
        public static readonly ChallengePreset[] All={
            new ChallengePreset{id=Survive,name="Éviter la relégation",seasons=1,summary="Un club au plus petit effectif de son championnat. Une saison pour rester dans l’élite de votre division.",
                rules=new[]{"Club imposé : l’effectif le plus faible du championnat choisi.","Mercato et finances habituels.","Échec si le club descend ou si le conseil vous limoge."},
                success="Le club termine la saison hors de la zone de relégation.",failure="Le club est relégué ou vous perdez votre poste."},
            new ChallengePreset{id=WinNoBudget,name="Champion sans budget",seasons=3,summary="Un prétendant du championnat, mais aucune indemnité de transfert : joueurs libres, prêts sans frais, jeunes et prolongations seulement.",
                rules=new[]{"Budget de transfert verrouillé à 0 € : aucune indemnité.","Joueurs libres, précontrats Bosman, formation et prolongations autorisés.","Trois saisons au maximum."},
                success="Le club termine premier de son championnat en trois saisons.",failure="Aucun titre en trois saisons, ou vous perdez votre poste."},
            new ChallengePreset{id=Youth,name="Générer la relève",seasons=2,summary="Faire jouer l’académie : au moins "+YouthRequiredInXi+" joueurs formés au club dans le onze de départ, sur "+YouthRequiredMatches+" matchs officiels.",
                rules=new[]{"Club avec le plus de jeunes à l’académie du championnat choisi.","Comptent : joueurs de l’académie au départ et jeunes intégrés ensuite.","Deux saisons au maximum."},
                success=YouthRequiredInXi+" joueurs formés au club dans le onze, sur "+YouthRequiredMatches+" matchs officiels.",failure="Objectif non atteint en deux saisons, ou vous perdez votre poste."},
            new ChallengePreset{id=Europe,name="Un promu sur le toit de l’Europe",seasons=EuropeSeasons,summary="Un club modeste de votre championnat, cinq saisons pour remporter la Ligue des champions.",
                rules=new[]{"Club imposé : un effectif modeste du championnat choisi.","Mercato et finances habituels.","Cinq saisons au maximum."},
                success="Le club remporte la Ligue des champions.",failure="Pas de victoire en Ligue des champions en cinq saisons, ou vous perdez votre poste."},
            new ChallengePreset{id=Promotion,name="Monter en division",seasons=PromotionSeasons,summary="Un club du milieu de tableau de votre championnat. Deux saisons pour monter dans la division supérieure.",
                rules=new[]{"Club imposé : un effectif moyen du championnat choisi (choisir une division inférieure).","Mercato et finances habituels.","Deux saisons au maximum."},
                success="Le club est promu dans la division supérieure.",failure="Pas de promotion en deux saisons, ou vous perdez votre poste."},
            new ChallengePreset{id=Finances,name="Redresser les finances",seasons=FinanceSeasons,summary="Le club dont les salaires pèsent le plus sur les recettes, avec une dette de "+FinanceDebtPercent+" % des recettes et des caisses presque vides. Deux saisons pour tout rembourser sans descendre.",
                rules=new[]{"Club imposé : la masse salariale la plus lourde par rapport aux recettes du championnat choisi.","Règle du défi : dette de départ de "+FinanceDebtPercent+" % des recettes, trésorerie ramenée à "+FinanceCashPercent+" % des recettes.","Remboursement dans Finances, Budget. Deux saisons au maximum."},
                success="À une fin de saison : dette entièrement remboursée, trésorerie positive, club maintenu.",failure="Dette restante après deux saisons, relégation, ou vous perdez votre poste."},
            new ChallengePreset{id=Continental,name="Retrouver l’Europe",seasons=ContinentalSeasons,summary="Un club du milieu de tableau. Deux saisons pour décrocher une place en coupe d’Europe.",
                rules=new[]{"Club imposé : un effectif de milieu de tableau du championnat choisi (choisir une première division qui qualifie pour l’Europe).","Mercato et finances habituels.","Deux saisons au maximum."},
                success="Le club est engagé en Ligue des champions, Europa League ou Conference League la saison suivante.",failure="Aucune qualification européenne en deux saisons, ou vous perdez votre poste."},
            new ChallengePreset{id=Cup,name="Soulever la coupe",seasons=CupSeasons,summary="Un club du haut de tableau sans marge d’erreur : trois saisons pour gagner la coupe nationale.",
                rules=new[]{"Club imposé : un effectif du premier tiers du championnat choisi.","Seule la coupe nationale compte.","Trois saisons au maximum."},
                success="Le club remporte la coupe nationale.",failure="Pas de coupe nationale en trois saisons, ou vous perdez votre poste."},
            new ChallengePreset{id=Wages,name="Cure d’austérité",seasons=1,summary="La plus grosse masse salariale du championnat. Le conseil exige "+WagesCutPercent+" % de salaires en moins en une saison, sans quitter la première moitié du classement.",
                rules=new[]{"Club imposé : la masse salariale la plus élevée du championnat choisi.","Ventes, prêts avec salaire pris en charge et fins de contrat allègent la masse salariale.","Une saison."},
                success="En fin de saison : masse salariale réduite de "+WagesCutPercent+" % et classement dans la première moitié.",failure="Masse salariale trop haute, classement dans la seconde moitié, ou vous perdez votre poste."}};
        public static ChallengePreset Find(string id)=>All.FirstOrDefault(p=>p.id==id);

        // Club propose par scenario dans un championnat donne (deterministe, sans tirage).
        public static string PickClub(Database db,string presetId,string leagueId)
        {
            var clubs=db.clubs.Where(c=>c.playable&&c.league==leagueId).ToList();if(clubs.Count==0)return null;
            var strength=new Dictionary<string,float>();var academy=new Dictionary<string,int>();
            foreach(var c in clubs){strength[c.id]=0;academy[c.id]=0;}
            var ratings=new Dictionary<string,List<float>>();var wages=new Dictionary<string,long>();
            foreach(var p in db.players){
                if(p.team==null)continue;
                if(strength.ContainsKey(p.team)){if(!ratings.TryGetValue(p.team,out var l)){l=new List<float>();ratings[p.team]=l;}l.Add(p.rating);wages[p.team]=wages.GetValueOrDefault(p.team)+p.wage;}
                else if(p.team.StartsWith("academy-")&&academy.ContainsKey(p.team.Substring(8)))academy[p.team.Substring(8)]++;
            }
            foreach(var kv in ratings.ToArray())strength[kv.Key]=kv.Value.Count>=11?kv.Value.OrderByDescending(x=>x).Take(11).Average():0;
            var eligible=clubs.Where(c=>ratings.TryGetValue(c.id,out var l)&&l.Count>=18).OrderBy(c=>strength[c.id]).ThenBy(c=>c.id,StringComparer.Ordinal).ToList();
            if(eligible.Count==0)return null;
            switch(presetId){
                case Survive:return eligible[0].id;
                case WinNoBudget:return eligible[Math.Max(0,eligible.Count-1-Math.Min(3,eligible.Count/4))].id;   // 4e meilleur effectif (ou 1/4 haut pour un petit championnat)
                case Europe:return eligible[Math.Min(eligible.Count-1,Math.Max(1,eligible.Count/EuropeClubRankDivisor))].id;
                case Promotion:return eligible[eligible.Count/2].id;   // effectif médian du championnat
                case Continental:return eligible[eligible.Count/2].id;
                case Cup:return eligible[Math.Min(eligible.Count-1,eligible.Count*2/3)].id;   // premier tiers du classement de force
                // Salaires annuels rapportés aux recettes (données de la base) : le club le plus sous tension. Sans recettes connues, la plus grosse masse salariale.
                case Finances:return eligible.OrderByDescending(c=>c.annualRevenue>0?wages.GetValueOrDefault(c.id)*52.0/c.annualRevenue:0).ThenByDescending(c=>wages.GetValueOrDefault(c.id)).ThenBy(c=>c.id,StringComparer.Ordinal).First().id;
                case Wages:return eligible.OrderByDescending(c=>wages.GetValueOrDefault(c.id)).ThenBy(c=>c.id,StringComparer.Ordinal).First().id;
                default:return eligible.OrderByDescending(c=>academy[c.id]).ThenByDescending(c=>strength[c.id]).ThenBy(c=>c.id,StringComparer.Ordinal).First().id;
            }
        }
    }
    public partial class Career
    {
        public ChallengeState challenge;   // null ou vide (Unity cree une instance vide) : aucun defi
        public bool ChallengeActive=>challenge!=null&&challenge.Active;
        public bool ChallengeNoBudget=>ChallengeActive&&challenge.id==Challenges.WinNoBudget;
        public ChallengePreset ChallengePresetOf=>challenge==null||string.IsNullOrEmpty(challenge.id)?null:Challenges.Find(challenge.id);

        // A appeler une fois, juste apres EnsureWorld d'une nouvelle carriere.
        public void StartChallenge(Database db,string presetId)
        {
            var preset=Challenges.Find(presetId)??throw new ArgumentException("Défi inconnu.");if(world==null)throw new InvalidOperationException("Monde non initialisé.");
            var div=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club));
            challenge=new ChallengeState{id=preset.id,startDay=life.day,startYear=world.year,nextEvalYear=world.year,leagueId=div?.id};
            challenge.academyIds=db.players.Where(p=>p.team=="academy-"+club).Select(p=>p.id).ToList();
            if(preset.id==Challenges.Finances){
                // Règle du défi (pas une donnée réelle) : dette et caisses fixées en part des recettes du club.
                long debt=life.revenue/100*Challenges.FinanceDebtPercent,cashCap=life.revenue/100*Challenges.FinanceCashPercent;
                world.debt+=debt;challenge.startDebt=world.debt;if(life.cash>cashCap)life.cash=cashCap;
            }
            if(preset.id==Challenges.Wages){challenge.startWages=Payroll(db);challenge.targetWages=challenge.startWages/100*(100-Challenges.WagesCutPercent);}
            Mail("Conseil d’administration","Défi : "+preset.name,preset.summary+"\nRéussite : "+preset.success+"\nÉchec : "+preset.failure,null);
        }
        void ChallengeNoteAcademy(string id){if(ChallengeActive&&!challenge.academyIds.Contains(id))challenge.academyIds.Add(id);}
        // Joueurs formes au club dans le onze donne (ou la composition courante).
        public int AcademyProductsIn(IEnumerable<string> ids)=>ids==null||!ChallengeActive?0:ids.Count(id=>challenge.academyIds.Contains(id));

        // Apres un match officiel : compte les onzes avec assez de joueurs formes au club.
        void ChallengeAfterMatch(Database db,Fixture f)
        {
            if(!ChallengeActive||f==null||f.league=="friendly")return;
            challenge.matches++;
            if(challenge.id!=Challenges.Youth||lineup==null||lineup.Length!=11)return;
            int n=AcademyProductsIn(lineup);challenge.bestAcademyXi=Math.Max(challenge.bestAcademyXi,n);
            if(n>=Challenges.YouthRequiredInXi)challenge.qualifyingMatches++;
            if(challenge.qualifyingMatches>=Challenges.YouthRequiredMatches)EndChallenge(db,true,"Le onze de départ a compté au moins "+Challenges.YouthRequiredInXi+" joueurs formés au club sur "+Challenges.YouthRequiredMatches+" matchs officiels.");
        }
        int Tier(Database db,string leagueId)=>db.leagues?.FirstOrDefault(l=>l.id==leagueId)?.tier??1;
        void ChallengeDay(Database db)
        {
            if(!ChallengeActive||world==null)return;
            if(world.managerStatus!="employed"){EndChallenge(db,false,"Le conseil vous a limogé.");return;}
            if(challenge.id==Challenges.Europe&&world.honours.Any(h=>h.club==club&&h.competition=="ucl"&&h.year>=challenge.startYear)){EndChallenge(db,true,"Ligue des champions remportée avec ce club.");return;}
            if(challenge.id==Challenges.Cup&&world.honours.Any(h=>h.club==club&&IsDomesticCup(h.competition)&&h.year>=challenge.startYear)){EndChallenge(db,true,"Coupe nationale remportée avec ce club.");return;}
            while(ChallengeActive&&world.year>challenge.nextEvalYear){
                int year=challenge.nextEvalYear;var record=RecordBook(club).seasons.FirstOrDefault(s=>s.year==year);challenge.nextEvalYear++;
                if(record==null)continue;challenge.seasonRanks.Add(record.rank);
                var now=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club))?.id;bool relegated=now!=null&&now!=record.league&&Tier(db,now)>Tier(db,record.league);
                int played=year-challenge.startYear+1;var preset=ChallengePresetOf;
                switch(challenge.id){
                    case Challenges.Survive:
                        if(relegated)EndChallenge(db,false,"Relégué après une "+record.rank+"e place sur "+record.teams+".");
                        else EndChallenge(db,true,"Maintien acquis : "+record.rank+"e place sur "+record.teams+" avec "+record.points+" points.");break;
                    case Challenges.WinNoBudget:
                        if(record.rank==1&&!relegated)EndChallenge(db,true,"Champion en "+played+" saison(s), sans indemnité de transfert.");
                        else if(played>=preset.seasons)EndChallenge(db,false,"Pas de titre en "+preset.seasons+" saisons : meilleur classement "+challenge.seasonRanks.Min()+"e.");break;
                    case Challenges.Promotion:
                        bool promoted=now!=null&&now!=record.league&&Tier(db,now)<Tier(db,record.league);
                        if(promoted)EndChallenge(db,true,"Promu après une "+record.rank+"e place sur "+record.teams+" en "+played+" saison(s).");
                        else if(played>=preset.seasons)EndChallenge(db,false,"Pas de promotion en "+preset.seasons+" saisons : meilleur classement "+challenge.seasonRanks.Min()+"e.");break;
                    case Challenges.Finances:
                        if(relegated)EndChallenge(db,false,"Relégué avant d’avoir assaini les comptes.");
                        else if(world.debt<=0&&life.cash>=0)EndChallenge(db,true,"Dette de "+ChallengeMoney(challenge.startDebt)+" remboursée en "+played+" saison(s), trésorerie de "+ChallengeMoney(life.cash)+".");
                        else if(played>=preset.seasons)EndChallenge(db,false,world.debt>0?"Il reste "+ChallengeMoney(world.debt)+" de dette après "+preset.seasons+" saisons.":"Dette remboursée, mais la trésorerie est négative.");break;
                    case Challenges.Continental:
                        var europe=world.cups.FirstOrDefault(t=>t.european&&t.entrants.Contains(club));
                        if(europe!=null&&!relegated)EndChallenge(db,true,"Qualifié pour la "+CompetitionName(db,europe.id)+" après une "+record.rank+"e place.");
                        else if(played>=preset.seasons)EndChallenge(db,false,"Aucune qualification européenne en "+preset.seasons+" saisons : meilleur classement "+challenge.seasonRanks.Min()+"e.");break;
                    case Challenges.Cup:
                        if(played>=preset.seasons)EndChallenge(db,false,"Pas de coupe nationale en "+preset.seasons+" saisons.");break;
                    case Challenges.Wages:
                        long payroll=Payroll(db);bool topHalf=record.rank<=Math.Max(1,record.teams/2);
                        if(payroll<=challenge.targetWages&&topHalf&&!relegated)EndChallenge(db,true,"Masse salariale ramenée de "+ChallengeMoney(challenge.startWages)+" à "+ChallengeMoney(payroll)+" par semaine, "+record.rank+"e sur "+record.teams+".");
                        else EndChallenge(db,false,payroll>challenge.targetWages?"Masse salariale de "+ChallengeMoney(payroll)+" par semaine pour une cible de "+ChallengeMoney(challenge.targetWages)+".":"Salaires réduits, mais "+record.rank+"e place sur "+record.teams+".");break;
                    case Challenges.Europe:
                        if(played>=preset.seasons)EndChallenge(db,false,"Pas de Ligue des champions remportée en "+preset.seasons+" saisons : meilleur classement "+challenge.seasonRanks.Min()+"e.");break;
                    default:
                        if(played>=preset.seasons)EndChallenge(db,false,"Seulement "+challenge.qualifyingMatches+" match(s) sur "+Challenges.YouthRequiredMatches+" avec "+Challenges.YouthRequiredInXi+" joueurs formés au club dans le onze (record "+challenge.bestAcademyXi+").");break;
                }
            }
        }
        void EndChallenge(Database db,bool won,string reason)
        {
            if(!ChallengeActive)return;challenge.status=won?"won":"lost";challenge.reason=reason;challenge.resolvedDay=life.day;
            Mail("Conseil d’administration",(won?"Défi réussi : ":"Défi perdu : ")+ChallengePresetOf?.name,reason+" Le dossier de fin de défi est disponible dans Carrière.",null);
        }
        static bool IsDomesticCup(string competition)=>competition!=null&&competition.StartsWith("cup-",StringComparison.Ordinal);
        static string ChallengeMoney(long v)=>v<0?"-"+ListingMoney(-v):ListingMoney(v);
        public void ChallengeDayForTests(Database db)=>ChallengeDay(db);
        public void ChallengeAfterMatchForTests(Database db,Fixture f)=>ChallengeAfterMatch(db,f);
        public void AcknowledgeChallenge(){if(challenge!=null&&challenge.status!="active")challenge.acknowledged=true;}
        public bool ChallengeNeedsEndScreen=>challenge!=null&&!string.IsNullOrEmpty(challenge.id)&&challenge.status!="active"&&!challenge.acknowledged;
        // Lignes de l'ecran de progression / de fin.
        public List<string> ChallengeReport(Database db)
        {
            var lines=new List<string>();var preset=ChallengePresetOf;if(preset==null)return lines;
            lines.Add(preset.name);lines.Add(challenge.status=="won"?"Défi réussi":challenge.status=="lost"?"Défi perdu":"En cours");
            if(!string.IsNullOrEmpty(challenge.reason))lines.Add(challenge.reason);
            lines.Add("Objectif : "+preset.success);
            int days=(challenge.resolvedDay>=0?challenge.resolvedDay:life.day)-challenge.startDay;
            lines.Add("Durée : "+days+" jours, "+challenge.matches+" matchs officiels");
            if(challenge.seasonRanks.Count>0)lines.Add("Classements : "+string.Join(", ",challenge.seasonRanks.Select(r=>r+"e")));
            if(challenge.id==Challenges.Youth)lines.Add("Onzes avec "+Challenges.YouthRequiredInXi+" formés au club : "+challenge.qualifyingMatches+" / "+Challenges.YouthRequiredMatches+" (record "+challenge.bestAcademyXi+")");
            if(challenge.id==Challenges.WinNoBudget)lines.Add("Budget de transfert : verrouillé à 0 €");
            if(challenge.id==Challenges.Finances&&world!=null)lines.Add("Dette : "+ChallengeMoney(world.debt)+" sur "+ChallengeMoney(challenge.startDebt)+" au départ · trésorerie "+ChallengeMoney(life.cash));
            if(challenge.id==Challenges.Wages&&challenge.status=="active")lines.Add("Masse salariale : "+ChallengeMoney(Payroll(db))+" par semaine · cible "+ChallengeMoney(challenge.targetWages));
            return lines;
        }
    }
}
