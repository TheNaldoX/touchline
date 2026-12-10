using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public enum BoardProjectKind { Stadium, Facilities, Youth, Budget }
    public class BoardContext { public long cash,debt,annualRevenue,unpaidInvestments;public float confidence,stakePercent; }
    public class BoardVerdict
    {
        public bool approved;public long contribution;public List<string> blockers=new List<string>(),titles=new List<string>();
        // Objet du courrier : reprend le premier motif de refus.
        public string Subject=>approved?"Projet soutenu":"Projet refusé : "+(titles.Count>0?titles[0]:"dossier");
        public string Summary=>approved?"Le conseil soutient ce projet.":"Le conseil refuse : "+string.Join(" ; ",blockers)+".";
    }

    // Conseil d'administration : examine les projets selon trésorerie, dette et investissements impayés,
    // porte la confiance (Career.life.boardTrust), le président vendeur et la prise de participation du manager.
    public static class FrontOfficeBoard
    {
        public const float DebtCeilingShare=.30f;          // dette / recettes annuelles au-delà de laquelle le conseil refuse
        public const float MinReserveShare=.025f;          // trésorerie minimale (part des recettes) pour financer un projet
        public const float UnpaidToleranceShare=.02f;      // investissements engagés mais non réglés tolérés (part des recettes)
        public const float MaxProjectShare=.10f;           // plafond d'un projet courant (part des recettes)
        public const float MaxStadiumShare=1.5f;           // plafond d'un nouveau stade (part des recettes, étalé sur plusieurs saisons)
        public const float BoardShareFacilities=.5f, BoardShareStadium=.4f, BoardShareYouth=.5f, BoardShareBudget=1f;
        public const float MinConfidenceStadium=60,MinConfidenceFacilities=55,MinConfidenceYouth=50,MinConfidenceBudget=55; // 0-100
        public const float StakeConfidenceRelief=5;        // allègement des seuils dès 10 % du capital
        public const float StakeConfidenceReliefAt=10,SecureJobStake=25,MajorityStake=51; // pourcentages du capital
        public const float DismissalConfidence=25,SecuredDismissalConfidence=10; // seuil de licenciement (0-100)
        public const float SellThreshold=70;               // volonté de vendre (0-100) au-delà de laquelle le président cède
        public const float ValuationMultiple=1.2f;         // valeur du club = 1,2 x recettes annuelles - dette
        public const float UnwillingPremium=1.25f,WillingDiscount=.85f;
        public const float MaxStakeWithoutSale=30;         // au-delà, le président doit vouloir vendre
        public const float SavingsRate=.40f;               // part du salaire mensuel épargnée
        public const float MonthlyReturn=.002f;            // rendement mensuel de la fortune
        public const int StartingFortuneMonths=12;         // fortune de départ en mois d'épargne
        public const long BudgetUnitShare=100;             // un montant de demande de budget = recettes / 100 x multiple
        public static readonly int[] BudgetMultiples={1,2,4};

        public const long MinManagerWeeklySalary=2500;       // € par semaine, même pour un petit club
        public const long ManagerSalaryDivisor=4000;         // salaire hebdomadaire = recettes annuelles / 4000
        public const int SigningBonusMonths=6,TitleBonusMonths=12,ObjectiveBonusMonths=3; // primes du manager, en mois de salaire
        public static long ManagerWeeklySalary(long revenue)=>Math.Max(MinManagerWeeklySalary,revenue/ManagerSalaryDivisor);
        public static long MonthlySalaryOf(long revenue)=>Career.MonthlySalary(ManagerWeeklySalary(revenue));
        public static long Bonus(long revenue,int months)=>MonthlySalaryOf(revenue)*months;

        static float MinConfidence(BoardProjectKind k)=>k==BoardProjectKind.Stadium?MinConfidenceStadium:k==BoardProjectKind.Facilities?MinConfidenceFacilities:k==BoardProjectKind.Youth?MinConfidenceYouth:MinConfidenceBudget;
        static float BoardShare(BoardProjectKind k)=>k==BoardProjectKind.Stadium?BoardShareStadium:k==BoardProjectKind.Facilities?BoardShareFacilities:k==BoardProjectKind.Youth?BoardShareYouth:BoardShareBudget;
        public static string KindLabel(BoardProjectKind k)=>k==BoardProjectKind.Stadium?"Stade":k==BoardProjectKind.Facilities?"Installations":k==BoardProjectKind.Youth?"Formation":"Budget";

        public static long BudgetRequestAmount(long revenue,int multiple)=>revenue/BudgetUnitShare*multiple;

        public static BoardVerdict Review(BoardProjectKind kind,long amount,BoardContext c)
        {
            var v=new BoardVerdict();long rev=Math.Max(1,c.annualRevenue);bool majority=c.stakePercent>=MajorityStake;
            // Les blocages financiers pèsent même sur un actionnaire majoritaire : le club ne peut pas payer ce qu'il n'a pas.
            if(c.cash<0){v.titles.Add("trésorerie négative");v.blockers.Add("le club est dans le rouge (trésorerie "+c.cash.ToString("N0")+" €)");}
            else if(c.cash<=rev*MinReserveShare){v.titles.Add("réserve insuffisante");v.blockers.Add("la réserve de trésorerie est insuffisante (minimum "+((long)(rev*MinReserveShare)).ToString("N0")+" €)");}
            if(c.debt>rev*DebtCeilingShare){v.titles.Add("dette trop élevée");v.blockers.Add("la dette dépasse "+(int)(DebtCeilingShare*100)+" % des recettes ("+c.debt.ToString("N0")+" €)");}
            if(c.unpaidInvestments>rev*UnpaidToleranceShare){v.titles.Add("investissements non réglés");v.blockers.Add("des investissements engagés ne sont pas réglés ("+c.unpaidInvestments.ToString("N0")+" €)");}
            float need=MinConfidence(kind)-(c.stakePercent>=StakeConfidenceReliefAt?StakeConfidenceRelief:0);
            if(!majority&&c.confidence<need){v.titles.Add("confiance insuffisante");v.blockers.Add("la confiance du conseil est trop faible ("+c.confidence.ToString("0")+" / 100, minimum "+need.ToString("0")+")");}
            float cap=kind==BoardProjectKind.Stadium?MaxStadiumShare:kind==BoardProjectKind.Budget?.05f:MaxProjectShare;
            if(amount>rev*cap){v.titles.Add("montant trop élevé");v.blockers.Add("le montant dépasse le plafond de "+((long)(rev*cap)).ToString("N0")+" €");}
            if(amount<=0){v.titles.Add("montant invalide");v.blockers.Add("montant invalide");};
            v.approved=v.blockers.Count==0;
            if(v.approved)v.contribution=(long)(amount*BoardShare(kind));
            return v;
        }

        // Le président veut-il vendre ? Dégradation de confiance, trésorerie négative et dette poussent à la vente ;
        // résultats et titres l'en dissuadent. Renvoie la nouvelle valeur 0-100.
        public static float NextSellWill(float will,float confidence,bool cashNegative,float debtShare,bool titleThisMonth,bool ownerIsManager,ref uint seed)
        {
            if(ownerIsManager)return 0;
            float delta=(50-confidence)*.04f+(cashNegative?5:-1)+debtShare*8+(titleThisMonth?-15:0)+(FrontOfficeRng.Next(ref seed)-.5f)*2;
            return Mathx.Clamp(will+delta,0,100);
        }

        public static long ClubValuation(long revenue,long debt)=>Math.Max(revenue/10,(long)(revenue*ValuationMultiple)-debt);

        public static long StakePrice(long revenue,long debt,float percentPoints,float sellWill)
        {
            double factor=sellWill>=SellThreshold?WillingDiscount:UnwillingPremium;
            return (long)(ClubValuation(revenue,debt)*percentPoints/100.0*factor);
        }

        // Refuse avec explication ; renvoie null si l'achat est possible.
        public static string StakeBlocker(FrontOfficeState s,long revenue,long debt,float percentPoints)
        {
            if(percentPoints<=0)return "Choisissez une part positive.";
            if(s.stakePercent+percentPoints>MajorityStake+.001f)return "La participation est plafonnée à la majorité ("+MajorityStake.ToString("0")+" %).";
            if(s.stakePercent+percentPoints>MaxStakeWithoutSale&&s.sellWill<SellThreshold)return "Le président refuse de céder plus de "+MaxStakeWithoutSale.ToString("0")+" % tant qu'il ne souhaite pas vendre.";
            long price=StakePrice(revenue,debt,percentPoints,s.sellWill);
            if(price>s.personalFortune)return "Fortune personnelle insuffisante : "+price.ToString("N0")+" € requis, "+s.personalFortune.ToString("N0")+" € disponibles.";
            return null;
        }

        public static long MonthlySavings(long annualRevenue)=>(long)(Career.MonthlySalary(ManagerWeeklySalary(annualRevenue))*SavingsRate);
        public static long InitialFortune(long annualRevenue)=>MonthlySavings(annualRevenue)*StartingFortuneMonths;
        public static long NextFortune(long fortune,long annualRevenue)=>fortune+MonthlySavings(annualRevenue)+(long)(fortune*MonthlyReturn);

        // Surplus de trésorerie : au-delà d'une réserve de 25 % des recettes (trois mois), le conseil verse un dividende
        // de 60 % de l'excédent en fin de saison, et une part de la trésorerie s'ajoute au plafond de transferts de la saison (SurplusTransferRoom)
        // (un grand club dépense ce qu'il gagne au lieu d'accumuler).
        public const float SurplusReserveShare=.25f,SurplusDividendShare=.6f,SurplusTransferShare=.4f,TransferReserveShare=.12f;
        public static long Surplus(long cash,long annualRevenue)=>Math.Max(0,cash-(long)(annualRevenue*SurplusReserveShare));
        public static long Dividend(long cash,long annualRevenue)=>(long)(Surplus(cash,annualRevenue)*SurplusDividendShare);
        // Marge de transferts : 40 % de la trésorerie au-delà de 12 % des recettes (réserve plus basse que celle du dividende, pour qu'un club riche puisse engager un joueur à la hauteur de ses moyens la même saison).
        public static long SurplusTransferRoom(long cash,long annualRevenue)=>(long)(Math.Max(0,cash-(long)(annualRevenue*TransferReserveShare))*SurplusTransferShare);

        public static float DismissalThreshold(float stakePercent)=>stakePercent>=SecureJobStake?SecuredDismissalConfidence:DismissalConfidence;
    }
}
