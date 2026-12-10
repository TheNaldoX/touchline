using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public enum Verdict { Recommended, Acceptable, Discouraged, Blocked }
    public class StadiumOption
    {
        public string id,label,reason;public Verdict verdict;
        public long cost,council,clubShare,installment;public int seats,months,years;public long annualIncome,upfront;
    }

    // Stade : agrandissement, nouveau stade (plusieurs saisons, mensualités), location, naming 10/15/25 ans,
    // cofinancement de la ville (budget plafonné par mandat).
    public static class FrontOfficeStadium
    {
        public const int MinCapacity=4000,MaxCapacity=95000;       // places
        public const long ExpansionSeatCost=1500,NewSeatCost=4500;  // € par place
        public const int ExpansionBaseDays=60,ExpansionSeatsPerDay=100,NewStadiumMonths=18; // durée des travaux
        public static readonly int[] ExpansionSeats={3000,8000,15000};
        public const float NewStadiumGrowth=1.4f;                  // capacité visée / capacité actuelle
        public const int NewStadiumMinSeats=15000;
        public const int CouncilTermYears=6;                       // mandat municipal
        public const float CouncilBudgetShare=.04f;                // budget de mandat = 4 % des recettes
        public const float CouncilShareExpansion=.20f,CouncilShareNew=.30f; // part cofinancée avant bonne volonté
        public const int RentSeatsSmall=8000,RentSeatsMedium=15000,RentSeatsLarge=25000;
        public const long RentPerSeatYear=70;                      // € par place et par an
        public const int RentYears=5;
        public static readonly int[] NamingYears={10,15,25};
        public const float NamingBaseShare=.012f;                  // part des recettes (comme l'emplacement naming existant)
        public const int DaysPerMonth=30;

        public static long CouncilBudget(long revenue)=>(long)(revenue*CouncilBudgetShare);
        // Un nouveau mandat remet le compteur à zéro. Renvoie le budget restant.
        public static long CouncilRemaining(FrontOfficeState s,int year,long revenue)
        {
            if(s.councilTermStart<0||year-s.councilTermStart>=CouncilTermYears){s.councilTermStart=year;s.councilSpent=0;}
            return Math.Max(0,CouncilBudget(revenue)-s.councilSpent);
        }
        public static long CouncilContribution(long cost,float share,float goodwill,long remaining)
            =>Math.Min(remaining,(long)(cost*share*(.5f+goodwill/100f)));

        public static long ExpansionCost(int seats)=>seats*ExpansionSeatCost;
        public static int ExpansionDays(int seats)=>ExpansionBaseDays+seats/ExpansionSeatsPerDay;
        public static int NewStadiumSeats(int capacity)=>Math.Min(MaxCapacity,Math.Max(NewStadiumMinSeats,(int)(capacity*NewStadiumGrowth)));

        public static List<StadiumOption> Expansions(FrontOfficeState s,int capacity,long revenue,int year,float confidence,BoardContext board)
        {
            var list=new List<StadiumOption>();long remaining=CouncilRemaining(s,year,revenue);
            foreach(int seats in ExpansionSeats){
                if(capacity+seats>MaxCapacity)continue;
                long cost=ExpansionCost(seats);var o=new StadiumOption{id="expansion-"+seats,label="+"+seats.ToString("N0")+" places",seats=seats,cost=cost,months=Math.Max(1,(ExpansionDays(seats)+DaysPerMonth-1)/DaysPerMonth)};
                o.council=CouncilContribution(cost,CouncilShareExpansion,s.cityGoodwill,remaining);o.clubShare=cost-o.council;
                var v=FrontOfficeBoard.Review(BoardProjectKind.Stadium,cost,board);
                if(s.works.kind!="none"){o.verdict=Verdict.Blocked;o.reason="Des travaux de stade sont déjà en cours.";}
                else if(!v.approved){o.verdict=Verdict.Blocked;o.reason=v.Summary;}
                else if(seats>capacity/2){o.verdict=Verdict.Discouraged;o.reason="Agrandissement très supérieur à la demande actuelle : risque de tribunes vides.";}
                else{o.verdict=cost<=revenue*.05?Verdict.Recommended:Verdict.Acceptable;o.reason=o.council>0?"La ville cofinance "+o.council.ToString("N0")+" € sur le budget de mandat.":"Budget de la ville épuisé pour ce mandat : le club paie tout.";}
                list.Add(o);
            }
            return list;
        }

        public static StadiumOption NewStadium(FrontOfficeState s,int capacity,long revenue,int year,BoardContext board)
        {
            int seats=NewStadiumSeats(capacity);long cost=seats*NewSeatCost;long remaining=CouncilRemaining(s,year,revenue);
            var o=new StadiumOption{id="new",label="Nouveau stade de "+seats.ToString("N0")+" places",seats=seats,cost=cost,months=NewStadiumMonths};
            o.council=CouncilContribution(cost,CouncilShareNew,s.cityGoodwill,remaining);o.clubShare=cost-o.council;o.installment=o.clubShare/NewStadiumMonths;
            var v=FrontOfficeBoard.Review(BoardProjectKind.Stadium,cost,board);
            if(!s.ownsGround){o.verdict=Verdict.Blocked;o.reason="Le club ne possède pas de terrain : louez d'abord un stade.";}
            else if(s.works.kind!="none"){o.verdict=Verdict.Blocked;o.reason="Des travaux de stade sont déjà en cours.";}
            else if(!v.approved){o.verdict=Verdict.Blocked;o.reason=v.Summary;}
            else if(o.installment*12>revenue*.25f){o.verdict=Verdict.Discouraged;o.reason="Les mensualités ("+o.installment.ToString("N0")+" € par mois) pèsent plus d'un quart des recettes.";}
            else{o.verdict=Verdict.Acceptable;o.reason="Chantier de "+NewStadiumMonths+" mois, mensualités de "+o.installment.ToString("N0")+" € ; la ville apporte "+o.council.ToString("N0")+" €.";}
            return o;
        }

        // Avance d'un mois. Renvoie vrai si le stade est livré. Un mois sans trésorerie suspend le chantier.
        public static bool AdvanceWorks(StadiumWorks w,long cash,out long toPay,out bool suspended)
        {
            toPay=0;suspended=false;if(w.kind=="none")return false;
            if(cash<w.installment){suspended=true;w.suspendedMonths++;return false;}
            toPay=w.installment;w.paidMonths++;
            return w.paidMonths>=w.totalMonths;
        }
        public static int Progress(StadiumWorks w)=>w.kind=="none"||w.totalMonths<=0?0:Math.Min(100,w.paidMonths*100/w.totalMonths);

        public static List<StadiumOption> Rentals(FrontOfficeState s,long revenue)
        {
            var list=new List<StadiumOption>();
            foreach(int seats in new[]{RentSeatsSmall,RentSeatsMedium,RentSeatsLarge}){
                long annual=seats*RentPerSeatYear;var o=new StadiumOption{id="rent-"+seats,label="Louer un stade de "+seats.ToString("N0")+" places",seats=seats,annualIncome=-annual,years=RentYears};
                if(s.ownsGround){o.verdict=Verdict.Blocked;o.reason="Le club possède déjà son stade.";}
                else if(s.rentedCapacity>0){o.verdict=Verdict.Blocked;o.reason="Un bail est déjà en cours.";}
                else if(annual>revenue*.08f){o.verdict=Verdict.Discouraged;o.reason="Le loyer ("+annual.ToString("N0")+" € par an) dépasse 8 % des recettes.";}
                else{o.verdict=seats==RentSeatsMedium?Verdict.Recommended:Verdict.Acceptable;o.reason="Bail de "+RentYears+" ans, loyer "+annual.ToString("N0")+" € par an.";}
                list.Add(o);
            }
            return list;
        }

        public static float NamingTermFactor(int years)=>years<=10?1f:years<=15?.88f:.72f;       // annuité relative
        public static float NamingUpfrontYears(int years)=>years<=10?.5f:years<=15?1f:2f;       // prime à la signature, en annuités
        public static float TraditionAnger(int years)=>years<=10?4f:years<=15?8f:15f;           // humeur perdue par les traditionalistes
        public static float OtherAnger(int years)=>years<=10?1f:years<=15?2f:4f;
        public static long NamingAnnual(long revenue,long followers,int years)
        {
            float reach=1+Math.Min(.25f,followers/20000000f);   // 20 M d'abonnés = +25 %
            return Math.Max(10000,(long)(revenue*NamingBaseShare*reach*NamingTermFactor(years)));
        }
        public static List<StadiumOption> Naming(FrontOfficeState s,long revenue,long cash,long debt,float traditionMood,int day,bool activeNaming)
        {
            var list=new List<StadiumOption>();bool pressed=cash<0||debt>revenue*FrontOfficeBoard.DebtCeilingShare;
            foreach(int years in NamingYears){
                long annual=NamingAnnual(revenue,s.followers,years);
                var o=new StadiumOption{id="naming-"+years,label="Naming "+years+" ans",years=years,annualIncome=annual,upfront=(long)(annual*NamingUpfrontYears(years))};
                if(activeNaming||s.namingUntilDay>day){o.verdict=Verdict.Blocked;o.reason="Un contrat de naming est déjà actif.";}
                else if(years>=25&&!pressed){o.verdict=Verdict.Discouraged;o.reason="25 ans engagent le club sur une génération : colère des traditionalistes (-"+TraditionAnger(years).ToString("0")+").";}
                else if(years==10&&traditionMood>=50&&!pressed){o.verdict=Verdict.Recommended;o.reason="Durée courte : revenu élevé, tribune peu heurtée (-"+TraditionAnger(years).ToString("0")+").";}
                else if(pressed&&years<=15){o.verdict=Verdict.Recommended;o.reason="Le club a besoin de liquidités : prime de "+o.upfront.ToString("N0")+" € à la signature.";}
                else{o.verdict=Verdict.Acceptable;o.reason="Humeur des traditionalistes -"+TraditionAnger(years).ToString("0")+", autres supporteurs -"+OtherAnger(years).ToString("0")+".";}
                list.Add(o);
            }
            return list;
        }
        public static string VerdictLabel(Verdict v)=>v==Verdict.Recommended?"Recommandé":v==Verdict.Acceptable?"Acceptable":v==Verdict.Discouraged?"Déconseillé":"Impossible";
    }
}
