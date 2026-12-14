using System;
using System.Linq;

namespace Touchline.Core
{
    public static class SponsorSlots
    {
        public const string Shirt="maillot",Sleeve="manche",Shorts="short",Kit="équipementier",Naming="naming",Boards="panneaux";
        public static readonly string[] All={Shirt,Kit,Sleeve,Naming,Boards,Shorts};
        public static string Label(string slot)=>slot switch{Shirt=>"Face du maillot",Sleeve=>"Manche",Shorts=>"Short",Kit=>"Équipementier",Naming=>"Naming du stade",Boards=>"Panneaux LED et bannières",_=>slot};
    }

    public enum SponsorVerdict{Accept,Counter,Withdraw}
    public struct SponsorReply{public SponsorVerdict verdict;public long asking;public float withdrawRisk;}

    // Valeur et négociation des partenariats. Montants calés sur les recettes du jeu (pas sur les recettes réelles,
    // la base sous-estime certains clubs) avec des parts réalistes. Repères sourcés (consultés le 2026-12-14) :
    // - maillot : ~70 M€/an pour Real Madrid, PSG, Barcelone, Manchester United (financefootball.com, 2025-09-04),
    //   soit 7 à 9 % des recettes d'un grand club ; renouvellement Real Madrid–Emirates ~100 M€/an (sportcal.com) ;
    // - équipementier : plus de 100 M€/an pour Real, Barça, City, United (footballbenchmark.com) ; OM–Puma ~20 M€/an,
    //   Adidas 32–35 M€/an à partir de 2027-28 (footyheadlines.com, 2026-10-29) ;
    // - naming : Decathlon Arena (Lille) 6 M€ sur 5 ans (sgieurope.com), ~1 % des recettes du LOSC.
    // Durées : maillot souvent 1–2 ans pour les petits clubs, 4 ans et plus pour les grands ; équipementier ~5 ans.
    public static class SponsorMarket
    {
        public const long BigClubRevenue=150000000,MidClubRevenue=25000000; // € : seuils des niveaux de club
        public const float BigClubReputation=80;                             // 0–100
        public const int RenewalWindowDays=180;      // renégociation possible six mois avant l'échéance
        public const int OfferValidityDays=21;       // une offre non traitée est retirée après trois semaines
        public const int MaxOpenOffersPerSlot=2;
        public const float OfferChancePerMonth=.45f; // chance mensuelle d'une offre pour un emplacement ouvert (déjà occupé)
        public const float OfferFloor=.82f,OfferSpread=.13f;     // première offre : 82 à 95 % de la valeur
        public const float AppetiteFloor=1.04f,AppetiteSpread=.18f; // plafond de la marque : 104 à 122 % de la valeur
        public const float IncumbentAppetite=.06f;   // le partenaire en place paie un peu plus pour rester
        public const float ExclusivityPremium=.08f;  // une exclusivité sectorielle accordée vaut 8 % de plus
        public const float YearMismatchPenalty=.04f; // par année d'écart avec la durée souhaitée par la marque
        public const float WithdrawBase=.05f,WithdrawPerOvershoot=1.4f,WithdrawPerRound=.08f,WithdrawMax=.85f;
        public const float TerminationShare=.5f;     // indemnité de résiliation anticipée : 50 % de l'annuité par année restante

        public static int ClubLevel(long revenue,float reputation)=>revenue>=BigClubRevenue||reputation>=BigClubReputation?1:revenue>=MidClubRevenue?2:3;
        // 0 pour un club à 10 M€ de recettes, 1 pour 1 Md€ (échelle logarithmique).
        public static float Elite(long revenue)=>Mathx.Clamp(((float)Math.Log10(Math.Max(1,revenue))-7f)/2f,0,1);

        // Part des recettes que représente chaque emplacement (valeur de référence, aussi retirée des recettes implicites).
        public static float ReferenceShare(string slot,long revenue)
        {
            float e=Elite(revenue);
            switch(slot){
                case SponsorSlots.Shirt:return .05f+.03f*e;   // 5 % (petit) à 8 % (Real : 93 M€ pour 1,16 Md€)
                case SponsorSlots.Kit:return .025f+.075f*e;   // 2,5 % à 10 % (contrats > 100 M€ des géants)
                case SponsorSlots.Sleeve:return .008f+.012f*e;// 0,8 % à 2 %
                case SponsorSlots.Naming:return FrontOfficeStadium.NamingBaseShare; // 1,2 % comme le naming existant
                case SponsorSlots.Boards:return .01f+.01f*e;  // panneaux LED : 1 % à 2 %
                case SponsorSlots.Shorts:return .003f+.004f*e;
                default:return 0;
            }
        }
        public static long ReferenceValue(string slot,long revenue)=>(long)(revenue*(double)ReferenceShare(slot,revenue));

        // Valeur de marché : réputation (0,85–1,15), audience (abonnés rapportés à la base, 0,85–1,2), forme (points par match).
        public static long FairValue(string slot,long revenue,float reputation,float audienceRatio,float pointsPerMatch)
        {
            float rep=.85f+Mathx.Clamp(reputation,0,100)*.003f;
            float audience=Mathx.Clamp((float)Math.Pow(Math.Max(.01f,audienceRatio),.3f),.85f,1.2f);
            float form=Mathx.Clamp(1+(pointsPerMatch-1.4f)*.1f,.9f,1.1f);
            return Math.Max(5000,(long)(ReferenceValue(slot,revenue)*rep*audience*form));
        }

        public static int PreferredYears(string slot,int clubLevel)=>slot==SponsorSlots.Kit?5:slot==SponsorSlots.Naming?5:clubLevel==1?4:clubLevel==2?3:2;
        public static float TitleChance(int level)=>level==1?.3f:level==2?.04f:.01f;
        public static float EuropeChance(int level)=>level==1?.75f:level==2?.2f:.03f;
        public static float SurvivalChance(int level)=>level==1?.99f:level==2?.85f:.7f;

        // Première offre d'une marque. rng : générateur à graine de la carrière (valeurs 0–1).
        public static CommercialDeal Offer(SponsorBrand b,string slot,long fair,int clubLevel,int day,bool incumbent,Func<float> rng)
        {
            float appetite=AppetiteFloor+rng()*AppetiteSpread+(incumbent?IncumbentAppetite:0);
            long annual=(long)(fair*(OfferFloor+rng()*OfferSpread+(incumbent?IncumbentAppetite:0)));
            int years=PreferredYears(slot,clubLevel);
            var d=new CommercialDeal{name=b.name+" · "+slot,brand=b.name,sector=b.sector,country=b.country,slot=slot,status="offer",annual=annual,asking=annual,years=years,
                ceiling=(long)(fair*appetite),offerUntil=day+OfferValidityDays,incumbent=incumbent,preferredYears=years};
            // Bonus de performance proposés selon le niveau : titre pour les grands, maintien pour les petits.
            d.bonusTitle=clubLevel<=2?(long)(annual*.15f):0;
            d.bonusEurope=clubLevel<=2?(long)(annual*.08f):(long)(annual*.1f);
            d.bonusSurvival=clubLevel>=2?(long)(annual*.1f):0;
            d.exclusive=rng()<.4f;
            d.relegationRelease=clubLevel>=2&&rng()<.5f;
            d.terminationFee=(long)(annual*TerminationShare);
            return d;
        }

        public static long ExpectedBonusCost(CommercialDeal d,int clubLevel)=>(long)(d.bonusTitle*TitleChance(clubLevel)+d.bonusEurope*EuropeChance(clubLevel)+d.bonusSurvival*SurvivalChance(clubLevel));

        // Réponse de la marque à une proposition du club (montant, durée, bonus, exclusivité).
        public static SponsorReply Evaluate(CommercialDeal d,long annual,int years,long bonusTitle,long bonusEurope,long bonusSurvival,bool exclusive,int clubLevel,float roll)
        {
            float yearFactor=1-YearMismatchPenalty*Math.Abs(years-(d.preferredYears>0?d.preferredYears:d.years));
            float budget=d.ceiling*(exclusive?1+ExclusivityPremium:1)*yearFactor;
            var probe=new CommercialDeal{bonusTitle=bonusTitle,bonusEurope=bonusEurope,bonusSurvival=bonusSurvival};
            long bonusCost=ExpectedBonusCost(probe,clubLevel);float cost=annual+bonusCost;
            if(cost<=budget)return new SponsorReply{verdict=SponsorVerdict.Accept,asking=annual};
            float risk=Mathx.Clamp(WithdrawBase+(cost/Math.Max(1,budget)-1)*WithdrawPerOvershoot+d.rounds*WithdrawPerRound,0,WithdrawMax);
            if(roll<risk)return new SponsorReply{verdict=SponsorVerdict.Withdraw,withdrawRisk=risk};
            return new SponsorReply{verdict=SponsorVerdict.Counter,asking=Math.Max(1,(long)(budget-bonusCost)),withdrawRisk=risk};
        }

        // Risque de retrait affiché à l'utilisateur avant d'envoyer sa proposition.
        public static float PreviewRisk(CommercialDeal d,long annual,int years,long bonusTitle,long bonusEurope,long bonusSurvival,bool exclusive,int clubLevel)
        {
            if(d.ceiling<=0)return 0;
            var r=Evaluate(d,annual,years,bonusTitle,bonusEurope,bonusSurvival,exclusive,clubLevel,1f);
            return r.verdict==SponsorVerdict.Accept?0:r.withdrawRisk;
        }
    }
}
