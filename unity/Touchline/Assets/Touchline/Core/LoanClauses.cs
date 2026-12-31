using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Clause de temps de jeu d'un prêt et rappel par le club prêteur (cibles de conception, pas des données réelles).
    // Prêt sortant du club géré : le club d'accueil refuse la clause s'il ne compte pas faire jouer le joueur ; s'il ne la tient pas,
    // il paie tout le salaire et le rappel devient possible. Prêt entrant : le prêteur avertit puis rappelle le joueur en janvier.
    public static class LoanClauses
    {
        public const int Rotation=45,Starter=70;         // minutes par match attendues
        public const int MinMatches=8;                   // matchs officiels disputés par le club d'accueil avant de juger la clause
        public const int ShortMatchesBreach=4;           // prêt sortant : matchs sous la clause avant de constater le manquement
        public const int WarningDays=14;                 // prêt entrant : délai entre l'avertissement et un rappel
        public static bool Valid(int minutes)=>minutes==0||minutes==Rotation||minutes==Starter;
        public static string Label(int minutes)=>minutes<=0?"Aucune":minutes>=Starter?"Titulaire : 70 minutes par match":"Rotation : 45 minutes par match";
        public static string Short(int minutes)=>minutes>=Starter?"70 min par match attendues":"45 min par match attendues";
        // Prêt entrant : le joueur doit disputer un match officiel sur deux (titulaire) ou sur trois (rotation). Division entière : un produit en float arrondit autrement sous Unity.
        public static int RequiredMatches(int minutes,int matches)=>minutes<=0?0:minutes>=Starter?(matches+1)/2:(matches+2)/3;
    }
    public sealed class LoanClauseStatus { public int minutes,matches,appearances,required;public bool judged,respected; }

    public partial class Career
    {
        MarketTerms ListedLoanTerms(TransferListing l)=>new MarketTerms{loanWagePercent=l.wagePercent,loanEndDay=l.loanEndDay,upfrontPercent=100,optionFee=l.optionFee,obligationFee=l.obligationFee,minutesClause=l.minutes,recall=l.obligationFee==0&&l.minutes>0};
        // L'offre de prêt du club géré reprend-elle au moins les conditions affichées sur la liste ?
        public static bool ListedLoanTermsMet(TransferListing l,MarketTerms t)
        {
            if(l==null||t==null||t.loanWagePercent<l.wagePercent||t.loanEndDay>l.loanEndDay||t.obligationFee<l.obligationFee)return false;
            if(t.optionFee>0&&t.optionFee<(l.optionFee>0?l.optionFee:l.value))return false;   // une option non prévue se paie au moins la valeur du joueur
            return true;
        }
        // À la signature d'un prêt pris sur la liste : la clause de temps de jeu et le droit de rappel du prêteur entrent au contrat.
        void ApplyListedLoanClauses(Employment c,string player)
        {
            var l=ListingFor(player);if(l==null||!l.loan||c.terms==null)return;
            if(c.terms.minutesClause<l.minutes)c.terms.minutesClause=l.minutes;
            if(c.terms.obligationFee==0&&l.minutes>0)c.terms.recall=true;
            l.status=2;l.buyer=club;listingVersion++;StatsFor(l.window).loaned++;listingEvent?.Invoke("loaned",l);
        }
        public bool LoanRecallAllowed(Employment c)=>c?.terms?.recall==true&&WindowOpen&&c.IsLoan;
        // Suivi de la clause pour un joueur emprunté par le club géré : matchs officiels du club depuis la signature (hors absences médicales) et apparitions.
        public LoanClauseStatus BorrowedClauseStatus(Employment c)
        {
            var s=new LoanClauseStatus{minutes=c?.terms?.minutesClause??0,respected=true};if(c==null||s.minutes<=0||c.club!=club||life==null)return s;
            s.matches=(world.fixtures??new List<Fixture>()).Concat(world.history??new List<Fixture>())
                .Where(f=>f!=null&&f.played&&f.league!="friendly"&&f.day>=c.joined&&f.day<=life.day&&(f.home==club||f.away==club))
                .GroupBy(f=>f.id??f.league+"/"+f.day+"/"+f.home+"/"+f.away).Select(g=>g.First()).Count(f=>!KnownMedicalAbsence(c.player,f.day));
            s.appearances=Math.Max(0,(life.players.FirstOrDefault(p=>p.id==c.player)?.appearances??0)-c.appearancesAtSigning);
            s.required=LoanClauses.RequiredMatches(s.minutes,s.matches);
            s.judged=s.matches>=LoanClauses.MinMatches;s.respected=!s.judged||s.appearances>=s.required;return s;
        }
        // Prêt sortant : le club d'accueil qui ne tient pas la clause paie tout le salaire et le joueur peut être rappelé.
        void OutgoingLoanClauseReview(Database db,Employment c,PlayerData p,int minutesPerMatch,int games)
        {
            if(c.terms==null||c.terms.minutesClause<=0||c.clauseBreached||games<=0||c.parent!=club)return;
            if(minutesPerMatch>=c.terms.minutesClause){c.clauseShort=Math.Max(0,c.clauseShort-games);return;}
            c.clauseShort+=games;if(c.clauseShort<LoanClauses.ShortMatchesBreach)return;
            c.clauseBreached=true;BeforeFinancialTermsChange(db,club,c.club);
            c.terms.loanWagePercent=100;if(c.terms.obligationFee==0)c.terms.recall=true;
            AfterFinancialTermsChange(db,club,c.club);
            string host=db.clubs.FirstOrDefault(t=>t.id==c.club)?.name??"Le club d’accueil";
            Mail("Secrétariat","Clause de temps de jeu non respectée",p.name+" joue environ "+minutesPerMatch+" minutes par match pour "+c.terms.minutesClause+" prévues. "+host+" prend désormais tout son salaire en charge"+(c.terms.recall?" et vous pouvez le rappeler pendant un mercato (Recrutement, Listes, Mes prêts).":"."),p.id,"transfer");
        }
        // Chaque jour : avertissement puis rappel des joueurs empruntés qui ne jouent pas ; rappel d'un prêt entre clubs de l'IA quand le prêteur n'a plus de doublure.
        void LoanClauseDay(Database db)
        {
            if(world?.contracts==null)return;
            bool managed=world.managerStatus=="employed";
            if(managed)foreach(var c in world.contracts.Where(c=>c.IsLoan&&c.club==club&&c.terms?.minutesClause>0&&!c.clauseBreached).ToArray()){
                var p=db.Find(c.player);if(p==null||p.team!=club||c.loanUntil<=life.day+LoanClauses.WarningDays)continue;
                var s=BorrowedClauseStatus(c);if(!s.judged)continue;
                if(s.respected){c.clauseWarnDay=0;continue;}
                string owner=db.clubs.FirstOrDefault(t=>t.id==c.parent)?.name??"Le club prêteur";
                if(c.clauseWarnDay<=0){
                    c.clauseWarnDay=life.day;
                    Mail(owner,"Temps de jeu de "+p.name,p.name+" a disputé "+s.appearances+" match(s) sur "+s.matches+" ; le prêt en prévoit au moins "+s.required+" ("+LoanClauses.Label(s.minutes).ToLowerInvariant()+")."+(c.terms.recall?" Sans amélioration, nous le rappellerons au mercato d’hiver.":" Nous attendons qu’il joue davantage."),p.id,"transfer");
                }else if(c.terms.recall&&WindowOpen&&Date.Month==1&&life.day-c.clauseWarnDay>=LoanClauses.WarningDays){
                    c.clauseBreached=true;c.loanUntil=life.day;StatsFor(ListingWindowKey()).recalled++;
                    Mail(owner,"Rappel de "+p.name,p.name+" n’a disputé que "+s.appearances+" match(s) sur "+s.matches+". "+owner+" met fin au prêt, comme la clause de rappel le permet.",p.id,"transfer");
                }
            }
            if(!WindowOpen||Date.Month!=1||Date.Day<2||Date.Day>6)return;
            ListingWorld w=null;
            foreach(var c in world.contracts.Where(c=>c.IsLoan&&c.terms?.recall==true&&IsListingLoan(c)&&c.loanUntil>life.day+30).ToArray()){
                if(ManagedClub(c.parent)||ManagedClub(c.club)||StableIdentity(c.player)%5!=(uint)(Date.Day-2))continue;
                var p=db.Find(c.player);if(p==null||p.team!=c.club)continue;w??=ListingContext(db);
                if(!w.squads.TryGetValue(c.parent,out var home)||!w.squads.TryGetValue(c.club,out var host))continue;
                string g=GroupOf(p);int need=TransferListRules.MinByGroup(g);
                // Le prêteur est tombé au minimum de son poste (départ ou blessure longue) ; le club d'accueil garde un effectif complet.
                if(home.Count(x=>GroupOf(x)==g&&x.unavailableDays<=30)>need||host.Count<=TransferListRules.MinSquadAfterListing||host.Count(x=>GroupOf(x)==g)<=need)continue;
                c.loanUntil=life.day;host.Remove(p);home.Add(p);ForgetNeeds(w,c.parent);ForgetNeeds(w,c.club);StatsFor(ListingWindowKey()).recalled++;
                listingEvent?.Invoke("recalled",new TransferListing{player=p.id,club=c.parent,buyer=c.club,loan=true,window=ListingWindowKey()});
            }
        }
        public void LoanClauseDayForTests(Database db)=>LoanClauseDay(db);
        public void OutgoingLoanClauseReviewForTests(Database db,Employment c,PlayerData p,int minutesPerMatch,int games)=>OutgoingLoanClauseReview(db,c,p,minutesPerMatch,games);
    }
}
