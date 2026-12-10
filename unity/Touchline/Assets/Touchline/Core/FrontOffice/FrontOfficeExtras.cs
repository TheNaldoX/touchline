using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    [Serializable] public class SatelliteClub
    {
        public string club;public int sinceDay,lastDeclineDay=-999;
        public int clubSharePercent=50;    // part du salaire des prêtés que le club d'origine continue de payer
        public float willingness=60;       // 0-100 : bonne volonté du satellite à accueillir nos joueurs
        public long injected;
        public List<string> loaned=new List<string>();
    }
    [Serializable] public class ElectionPromise { public string id;public float baseline;public bool kept,broken;}
    [Serializable] public class ElectionState
    {
        public bool membersClub;public int nextYear,lastYear;public float lastSupport;public string lastOutcome;
        public bool committed;public List<ElectionPromise> promises=new List<ElectionPromise>();
    }

    // Satellites : clubs affiliés où prêter des joueurs, avec partage de salaire et possibilité de refus.
    public static class FrontOfficeSatellites
    {
        public const int MaxSatellites=2,MaxLoansPerSatellite=4;
        public const float MaxRevenueShare=.5f;            // un satellite pèse au plus la moitié de nos recettes
        public const float AffiliationFeeShare=.005f;      // droit d'affiliation, part des recettes du satellite
        public const float InjectionPerPoint=.0005f;       // part des recettes du satellite pour gagner 1 point de volonté
        public const float MaxInjectionPoints=30;
        public const float LowShareWillingnessCost=15,SharePenaltyBelow=50; // un club d'origine qui paie peu agace le satellite
        public const float DeclineCooldownDays=14;
        public const float MonthlyDrift=.05f;              // retour vers la volonté neutre (60)
        public static readonly int[] ShareChoices={25,50,75,100};

        public static string EligibilityBlocker(long ownRevenue,long satelliteRevenue,int existing,bool alreadyAffiliated,bool sameClub)
        {
            if(sameClub)return "Impossible de s'affilier à soi-même.";
            if(alreadyAffiliated)return "Ce club est déjà un satellite.";
            if(existing>=MaxSatellites)return "Le club est limité à "+MaxSatellites+" satellites.";
            if(satelliteRevenue>ownRevenue*MaxRevenueShare)return "Ce club est trop grand pour devenir un satellite (plus de "+(int)(MaxRevenueShare*100)+" % de vos recettes).";
            return null;
        }
        public static long AffiliationFee(long satelliteRevenue)=>Math.Max(5000,(long)(satelliteRevenue*AffiliationFeeShare));
        // Volonté effective : tient compte de la part de salaire payée par le club d'origine.
        public static float EffectiveWillingness(SatelliteClub s)=>Mathx.Clamp(s.willingness-(s.clubSharePercent<SharePenaltyBelow?LowShareWillingnessCost:0)+s.clubSharePercent*.1f-5,0,100);
        // Un satellite peut refuser : trop de prêtés, refus récent, ou tirage défavorable.
        public static bool Accepts(SatelliteClub s,int day,int playerRating,int satelliteStrength,ref uint seed,out string reason)
        {
            reason=null;
            if(s.loaned.Count>=MaxLoansPerSatellite){reason="Le satellite n'a plus de place pour vos prêtés ("+MaxLoansPerSatellite+" maximum).";return false;}
            if(day-s.lastDeclineDay<DeclineCooldownDays){reason="Le satellite a refusé récemment : attendez "+(int)(DeclineCooldownDays-(day-s.lastDeclineDay))+" jour(s) ou injectez des fonds.";return false;}
            float chance=Mathx.Clamp(EffectiveWillingness(s)/100f+(playerRating<satelliteStrength+8?.1f:-.1f*(playerRating-satelliteStrength-8)/10f),.05f,.97f);
            if(FrontOfficeRng.Next(ref seed)>chance){reason="Le satellite décline : il préfère ses propres joueurs pour le moment.";s.lastDeclineDay=day;return false;}
            return true;
        }
        public static float InjectionGain(long amount,long satelliteRevenue)=>Math.Min(MaxInjectionPoints,amount/Math.Max(1f,satelliteRevenue*InjectionPerPoint));
        public static void Inject(SatelliteClub s,long amount,long satelliteRevenue){s.willingness=Mathx.Clamp(s.willingness+InjectionGain(amount,satelliteRevenue),0,100);s.injected+=amount;s.lastDeclineDay=-999;}
        public static void Monthly(SatelliteClub s){s.willingness+=(60-s.willingness)*MonthlyDrift;}
    }

    // Élections des membres : un programme de promesses jugé à l'échéance.
    public static class FrontOfficeElections
    {
        public const int TermYears=4,MaxPromises=3;
        public const float BaseSupport=50,MoodWeight=.5f,TrustWeight=.3f,KeptBonus=12,BrokenPenalty=10,NeutralMood=60,NeutralTrust=60;
        public const float ReelectionTrustGain=.2f,DefeatTrustLoss=.4f;
        public static readonly string[] PromiseIds={"prix","stade","formation","titre","comptes"};
        public static string Label(string id)=>id=="prix"?"Ne pas augmenter le prix des places":id=="stade"?"Agrandir ou rénover le stade":id=="formation"?"Investir dans le centre de formation":id=="titre"?"Remporter un titre":"Réduire la dette du club";

        // La base ne dit pas qui possède un club (ni association de membres, ni société) : seul le pays (ClubData.country, noms français)
        // est connu. Le pays fixe donc la part de clubs de membres (tradition : 50+1 allemand, associations espagnoles et argentines),
        // et l'empreinte stable de l'identifiant désigne lesquels. Sans pays connu : 25 % comme avant. Simulé, pas sourcé.
        public const int DefaultMembersPercent=10,UnknownCountryMembersPercent=25;
        public static int MembersPercent(string country)
        {
            switch(country){
                case null:case "":case "Tous":return UnknownCountryMembersPercent;
                case "Allemagne":case "Argentine":return 75;
                case "Portugal":case "Autriche":return 50;
                case "Espagne":case "Suisse":return 25;
                default:return DefaultMembersPercent;}
        }
        public static bool IsMembersClub(string clubId,string country=null)
        {
            unchecked{int h=17;foreach(char ch in clubId??"")h=h*31+ch;return Math.Abs(h%100)<MembersPercent(country);}
        }
        public class Snapshot { public int ticket,capacity,academyLevel,titles;public long debt; }
        public static float Baseline(string id,Snapshot s)=>id=="prix"?s.ticket:id=="stade"?s.capacity:id=="formation"?s.academyLevel:id=="titre"?s.titles:s.debt;
        public static bool IsKept(string id,float baseline,Snapshot now)=>id=="prix"?now.ticket<=baseline:id=="stade"?now.capacity>baseline:id=="formation"?now.academyLevel>baseline:id=="titre"?now.titles>baseline:now.debt<baseline||now.debt==0;

        public static string CommitBlocker(ElectionState e,string id)
        {
            if(!e.membersClub)return "Ce club n'a pas d'élections de membres.";if(e.committed)return "Le programme est déjà engagé pour ce mandat.";
            if(!PromiseIds.Contains(id))return "Promesse inconnue.";if(e.promises.Count>=MaxPromises)return "Trois promesses au maximum.";if(e.promises.Any(p=>p.id==id))return "Promesse déjà inscrite.";
            return null;
        }
        public static float Support(float fanMood,float boardTrust,int kept,int broken)
            =>Mathx.Clamp(BaseSupport+(fanMood-NeutralMood)*MoodWeight+(boardTrust-NeutralTrust)*TrustWeight+kept*KeptBonus-broken*BrokenPenalty,0,100);
    }

    public partial class Career
    {
        // ---- satellites ----
        public SatelliteClub Satellite(string id)=>frontOffice?.satellites.FirstOrDefault(s=>s.club==id);
        public void AffiliateSatellite(Database db,string id)
        {
            OffPitch();var s=EnsureFrontOffice(db);var data=db.clubs.FirstOrDefault(c=>c.id==id);if(data==null)throw new InvalidOperationException("Club inconnu.");
            string blocker=FrontOfficeSatellites.EligibilityBlocker(life.revenue,data.annualRevenue,s.satellites.Count,s.satellites.Any(x=>x.club==id),id==club);if(blocker!=null)throw new InvalidOperationException(blocker);
            long fee=FrontOfficeSatellites.AffiliationFee(data.annualRevenue);Charge(fee,"Affiliation • "+data.name);CreditTransferRecipient(db,id,fee,"Affiliation avec "+club);
            s.satellites.Add(new SatelliteClub{club=id,sinceDay=life.day});
            Mail("Direction sportive","Club satellite",data.name+" devient club satellite (droit d'affiliation "+fee.ToString("N0")+" €). Vos jeunes pourront y être prêtés.",null,"direction");
        }
        public void InjectIntoSatellite(Database db,string id,long amount)
        {
            OffPitch();var s=EnsureFrontOffice(db);var sat=Satellite(id);var data=db.clubs.FirstOrDefault(c=>c.id==id);if(sat==null||data==null)throw new InvalidOperationException("Ce club n'est pas votre satellite.");
            if(amount<=0)throw new InvalidOperationException("Montant invalide.");Charge(amount,"Injection de fonds • "+data.name);CreditTransferRecipient(db,id,amount,"Apport du club d'origine");
            FrontOfficeSatellites.Inject(sat,amount,data.annualRevenue);
            Mail("Direction sportive","Apport au satellite",data.name+" reçoit "+amount.ToString("N0")+" € ; sa bonne volonté passe à "+sat.willingness.ToString("0")+" / 100.",null,"direction");
        }
        public void SetSatelliteShare(Database db,string id,int percent)
        {
            var s=EnsureFrontOffice(db);var sat=Satellite(id);if(sat==null||!FrontOfficeSatellites.ShareChoices.Contains(percent))throw new InvalidOperationException("Partage de salaire invalide.");sat.clubSharePercent=percent;
        }
        // Prêt vers un satellite : renvoie le motif du refus (null si la proposition part). Sinon la proposition suit le circuit de prêt existant.
        public string LoanToSatellite(Database db,string player,string satelliteId)
        {
            OffPitch();var s=EnsureFrontOffice(db);var sat=Satellite(satelliteId);if(sat==null)throw new InvalidOperationException("Ce club n'est pas votre satellite.");
            var p=db.Find(player);if(p==null||p.team!=club)throw new InvalidOperationException("Ce joueur n'est pas dans votre effectif.");
            if(!FrontOfficeSatellites.Accepts(sat,life.day,(int)p.rating,(int)Strength(db,satelliteId),ref s.seed,out string reason))return reason;
            var contract=Contract(db,player);int end=Math.Min(contract.until,world.seasonEnd);
            ProposeOutgoingLoan(db,player,satelliteId,0,new MarketTerms{loanWagePercent=100-sat.clubSharePercent,loanEndDay=end});
            if(!sat.loaned.Contains(player))sat.loaned.Add(player);
            return null;
        }
        void FoSatellitesAndElections(Database db)
        {
            var s=frontOffice;
            foreach(var sat in s.satellites){FrontOfficeSatellites.Monthly(sat);sat.loaned.RemoveAll(id=>db.Find(id)?.team!=sat.club&&!(outgoingLoans?.Any(o=>o.player==id&&(o.status=="pending"||o.status=="accepted"))??false));}
            var e=s.election;
            if(e.nextYear==0){e.membersClub=FrontOfficeElections.IsMembersClub(club,db.clubs?.FirstOrDefault(x=>x.id==club)?.country);e.nextYear=world.year+FrontOfficeElections.TermYears;}
        }
        public FrontOfficeElections.Snapshot ElectionSnapshot()=>new FrontOfficeElections.Snapshot{ticket=world.ticket,capacity=world.capacity,academyLevel=Level("academy"),titles=ClubTitles(),debt=world.debt};
        public void CommitPromise(Database db,string id)
        {
            OffPitch();var s=EnsureFrontOffice(db);var e=s.election;if(e.nextYear==0){e.membersClub=FrontOfficeElections.IsMembersClub(club,db.clubs?.FirstOrDefault(x=>x.id==club)?.country);e.nextYear=world.year+FrontOfficeElections.TermYears;}
            string blocker=FrontOfficeElections.CommitBlocker(e,id);if(blocker!=null)throw new InvalidOperationException(blocker);
            e.promises.Add(new ElectionPromise{id=id,baseline=FrontOfficeElections.Baseline(id,ElectionSnapshot())});
        }
        public void LockElectionProgramme(Database db)
        {
            OffPitch();var s=EnsureFrontOffice(db);if(!s.election.membersClub||s.election.promises.Count==0)throw new InvalidOperationException("Inscrivez au moins une promesse.");s.election.committed=true;
            Mail("Présidence","Programme déposé","Votre programme de "+s.election.promises.Count+" promesse(s) est déposé pour l'élection de "+s.election.nextYear+".",null,"direction");
        }
        // Appelé en fin de saison (FoSeasonEnd) : l'élection a lieu l'année prévue.
        void FoElection(Database db)
        {
            var s=frontOffice;var e=s.election;if(!e.membersClub||e.nextYear==0||world.year<e.nextYear)return;
            var now=ElectionSnapshot();int kept=0,broken=0;
            foreach(var p in e.promises){p.kept=FrontOfficeElections.IsKept(p.id,p.baseline,now);p.broken=!p.kept;if(p.kept)kept++;else broken++;}
            float support=FrontOfficeElections.Support(s.fanMood,life.boardTrust,kept,broken);e.lastSupport=support;e.lastYear=world.year;
            if(support>=50){
                e.lastOutcome="réélu";life.boardTrust=Mathx.Clamp(life.boardTrust+(support-50)*FrontOfficeElections.ReelectionTrustGain,0,100);
                Mail("Présidence","Élections : le président est réélu",s.chairman+" est réélu avec "+support.ToString("0")+" % ("+kept+" promesse(s) tenue(s), "+broken+" non tenue(s)). Le conseil vous renouvelle sa confiance.",null,"direction");
            }else{
                e.lastOutcome="battu";life.boardTrust=Mathx.Clamp(life.boardTrust-(50-support)*FrontOfficeElections.DefeatTrustLoss,0,100);
                string old=s.chairman;s.chairman=FoChairmen[(int)(FrontOfficeRng.Next(ref s.seed)*FoChairmen.Length)%FoChairmen.Length];s.sellWill=15;
                Mail("Présidence","Élections : changement de président",old+" est battu ("+support.ToString("0")+" %). "+s.chairman+" prend la présidence ; "+kept+" promesse(s) tenue(s), "+broken+" non tenue(s). Votre poste est réexaminé.",null,"direction");
            }
            e.promises=new List<ElectionPromise>();e.committed=false;e.nextYear=world.year+FrontOfficeElections.TermYears;
        }

        // Accès de test aux tâches internes.
        public void FrontOfficeMonthForTests(Database db)=>FrontOfficeMonth(db);
        public void FoSeasonEndForTests(Database db)=>FoSeasonEnd(db);
        public void FoElectionForTests(Database db)=>FoElection(db);
    }
}
