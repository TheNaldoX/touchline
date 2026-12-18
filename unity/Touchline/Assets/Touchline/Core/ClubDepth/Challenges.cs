using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Mode defi : trois scenarios predefinis, conditions de reussite evaluees chaque jour et en fin de saison, ecran de fin.
    [Serializable] public class ChallengeState
    {
        public string id,status="active",leagueId,reason;
        public int startDay,startYear,nextEvalYear,resolvedDay=-1,qualifyingMatches,bestAcademyXi,matches;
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
                success="Le club est promu dans la division supérieure.",failure="Pas de promotion en deux saisons, ou vous perdez votre poste."}};
        public static ChallengePreset Find(string id)=>All.FirstOrDefault(p=>p.id==id);

        // Club propose par scenario dans un championnat donne (deterministe, sans tirage).
        public static string PickClub(Database db,string presetId,string leagueId)
        {
            var clubs=db.clubs.Where(c=>c.playable&&c.league==leagueId).ToList();if(clubs.Count==0)return null;
            var strength=new Dictionary<string,float>();var academy=new Dictionary<string,int>();
            foreach(var c in clubs){strength[c.id]=0;academy[c.id]=0;}
            var ratings=new Dictionary<string,List<float>>();
            foreach(var p in db.players){
                if(p.team==null)continue;
                if(strength.ContainsKey(p.team)){if(!ratings.TryGetValue(p.team,out var l)){l=new List<float>();ratings[p.team]=l;}l.Add(p.rating);}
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
            return lines;
        }
    }
}
