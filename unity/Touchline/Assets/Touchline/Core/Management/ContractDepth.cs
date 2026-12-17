using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Clauses et primes négociables en plus du salaire, de la durée, du statut, de la prime de présence et de la clause libératoire
    // déjà portés par TransferOffer / Employment. Les montants sont en euros (hebdomadaires pour le salaire, forfaitaires sinon).
    [Serializable] public class ContractExtras
    {
        public long signingFee;              // prime à la signature, payée une fois
        public long goalBonus,cleanSheetBonus; // par but marqué ; par match sans but encaissé (gardiens et défenseurs)
        public float yearlyRisePercent;      // hausse salariale annuelle (0-20 %)
        public long minFeeHigherDivision;    // indemnité minimale si un club d'une division supérieure veut le joueur
    }
    [Serializable] public class ClauseRecord
    {
        public string player;
        public long goalBonus,cleanSheetBonus,minFeeHigherDivision,signingFeePaid,agentFeePaid;
        public float yearlyRisePercent;
        public int signedDay,lastRiseDay;
    }

    public enum ContractVerdict { Accept, Counter, Refuse }
    public sealed class ContractDecision { public ContractVerdict verdict;public long demandedWeekly,packageWeekly,counterWage;public List<string> reasons=new List<string>(); }
    public struct ContractContext
    {
        public float rating,squadAverage,clubReputation,happiness;public int age,years;public long value,currentWage,legacyWage;
        public string role,position;public bool renewal,free;
    }

    public static class ContractModel
    {
        public const float RefuseShare=.6f,MaxRisePercent=20,GoodStatusGap=.01f,MaxStatusPremium=.15f,MinStatusDiscount=-.08f,SmallClubPremium=1f/200f,MaxClubPremium=.15f,BigClubDiscount=-.05f;
        public const float YouthDiscount=-.08f,KeyPremium=.06f,YoungAgeDiscount=-.10f,OldAgeDiscount=-.08f,HappinessSlope=.003f,MaxUnhappyPremium=.15f,MinHappyDiscount=-.05f;
        public const int YoungAge=20,OldAge=33,MaxYearsOld=2,OldContractAge=34;
        public const float ExpectedAppsPerWeek=.8f,CleanSheetShare=.3f,RiseWeight=.5f,SigningWeeks=8;   // pondérations d'équivalence en salaire hebdomadaire
        public static readonly float[] AgentRates={.05f,.07f,.10f};
        public static float WageFactor(ContractContext c)
        {
            float f=0;
            f+=Mathx.Clamp((c.rating-c.squadAverage)*GoodStatusGap,MinStatusDiscount,MaxStatusPremium);
            f+=c.clubReputation<60?Math.Min(MaxClubPremium,(60-c.clubReputation)*SmallClubPremium):c.clubReputation>80?Math.Max(BigClubDiscount,-(c.clubReputation-80)*SmallClubPremium):0;
            string role=PlayingTimeRoles.Normalize(c.role);f+=role=="key"?KeyPremium:role=="youth"?YouthDiscount:0;
            f+=c.age<=YoungAge?YoungAgeDiscount:c.age>=OldAge?OldAgeDiscount:0;
            if(c.renewal)f+=Mathx.Clamp((50-c.happiness)*HappinessSlope,MinHappyDiscount,MaxUnhappyPremium);
            return 1+f;
        }
        public static long DemandedWeekly(ContractContext c)=>(long)(c.legacyWage*WageFactor(c));
        // Taux de l'agent : plus le joueur est fort, plus il commissionne ; moitié pour un renouvellement.
        public static long AgentFee(long weeklyWage,int years,float rating,bool renewal)
        {
            float rate=AgentRates[rating>=80?2:rating>=70?1:0];return (long)(weeklyWage*52L*years*rate*(renewal?.5f:1f));
        }
        public static long ExpectedSigningFee(ContractContext c,long weekly)=>c.free?(long)(weekly*SigningWeeks):c.renewal?0:(long)(weekly*SigningWeeks/2);
        // Valeur hebdomadaire équivalente de tout ce que le club offre (le salaire compte pour 1).
        public static long PackageWeekly(long wage,long appearanceBonus,ContractExtras x,int years,string position,float rating)
        {
            if(x==null)x=new ContractExtras();bool defensive=position=="GK"||position=="DF"||position=="GB"||position=="DEF";
            float goalsPerWeek=position=="FW"||position=="ATT"?.45f:position=="MF"||position=="MIL"?.15f:.05f;
            float csPerWeek=defensive?CleanSheetShare:0;
            float value=wage+appearanceBonus*ExpectedAppsPerWeek+x.goalBonus*goalsPerWeek+x.cleanSheetBonus*csPerWeek;
            value+=wage*(Mathx.Clamp(x.yearlyRisePercent,0,MaxRisePercent)/100f)*Math.Max(0,years-1)/2f*RiseWeight;
            value+=x.signingFee/(52f*Math.Max(1,years));
            return (long)value;
        }
        public static ContractDecision Evaluate(ContractContext c,long offeredWage,long appearanceBonus,ContractExtras extras)
        {
            var d=new ContractDecision{demandedWeekly=DemandedWeekly(c)};
            d.packageWeekly=PackageWeekly(offeredWage,appearanceBonus,extras,c.years,c.position,c.rating);
            long nonWage=d.packageWeekly-offeredWage;
            if(c.age>=OldContractAge&&c.years>MaxYearsOld){d.verdict=ContractVerdict.Refuse;d.reasons.Add("À son âge, il ne veut pas dépasser "+MaxYearsOld+" ans de contrat.");return d;}
            if(d.packageWeekly<d.demandedWeekly*RefuseShare){d.verdict=ContractVerdict.Refuse;d.reasons.Add("L'offre est très en dessous de ses attentes.");return d;}
            if(d.packageWeekly>=d.demandedWeekly){d.verdict=ContractVerdict.Accept;return d;}
            d.verdict=ContractVerdict.Counter;d.counterWage=Math.Max(1,d.demandedWeekly-nonWage);
            d.reasons.Add("Salaire réclamé : "+d.counterWage.ToString("N0")+" € par semaine (primes et clauses comprises dans l'équivalent).");
            return d;
        }
        public static string Reasons(ContractContext c)
        {
            var list=new List<string>();
            if(c.rating-c.squadAverage>=5)list.Add("il est au-dessus du niveau de l'effectif");
            if(c.clubReputation<60)list.Add("la réputation du club est modeste");
            if(c.age<=YoungAge)list.Add("son jeune âge");else if(c.age>=OldAge)list.Add("sa fin de carrière");
            if(c.renewal&&c.happiness<45)list.Add("il n'est pas satisfait de sa situation");
            string role=PlayingTimeRoles.Normalize(c.role);if(role=="key")list.Add("le statut de titulaire indiscutable");
            return list.Count==0?"conditions de marché standard":string.Join(", ",list);
        }
    }

    public partial class Career
    {
        public List<ClauseRecord> ContractClauses(){EnsureManagement().clauses??=new List<ClauseRecord>();return management.clauses;}
        public ClauseRecord ClausesOf(string player)=>ContractClauses().FirstOrDefault(x=>x.player==player);
        public ContractContext ContractContextFor(Database db,string id,string role,int years,bool renewal,long legacyWage)
        {
            var p=db.Find(id);var squad=db.Squad(club);
            return new ContractContext{rating=p.rating+p.development,squadAverage=squad.Count==0?p.rating:(float)squad.Average(x=>x.rating),clubReputation=life.reputation,happiness=renewal&&life.players.Any(x=>x.id==id)?Happiness(db,id):55,
                age=p.age,years=years,value=p.value,currentWage=p.wage,legacyWage=legacyWage,role=role,position=p.position,renewal=renewal,free=p.team=="free"};
        }
        public ContractDecision EvaluateOffer(Database db,TransferOffer o,long legacyWage)
        {
            var c=ContractContextFor(db,o.player,o.role,o.years,o.renewal,legacyWage);var d=ContractModel.Evaluate(c,o.wage,o.bonus,o.extras);return ApplyAgentPersonality(o,d);
        }
        // La personnalité de l'agent ne change que le montant de la contre-offre (stable, jamais aléatoire).
        ContractDecision ApplyAgentPersonality(TransferOffer o,ContractDecision d)
        {
            if(d==null||o.renewal||d.verdict!=ContractVerdict.Counter)return d;var agent=AgentFor(o.player);
            if(agent.counterFactor!=1f){d.counterWage=(long)Math.Ceiling(d.counterWage*agent.counterFactor);d.reasons.Add("Agent "+agent.label.ToLowerInvariant()+" : "+agent.description);}
            return d;
        }
        // Frais d'agent et prime de signature d'une offre (ancienne règle : deux semaines de salaire sans extras).
        public long ContractCosts(Database db,TransferOffer o)
        {
            if(o.extras==null)return o.wage*2;
            var p=db.Find(o.player);return ContractModel.AgentFee(o.wage,o.years,p?.rating??60,o.renewal)+o.extras.signingFee;
        }
        public long AgentFeeQuote(Database db,string id,long weeklyWage,int years)
        {
            var p=db.Find(id);return ContractModel.AgentFee(weeklyWage,years,p.rating,p.team==club);
        }
        void RecordContractClauses(Database db,TransferOffer o)
        {
            if(o.extras==null)return;var rec=ContractClauses().FirstOrDefault(x=>x.player==o.player);if(rec==null){rec=new ClauseRecord{player=o.player};ContractClauses().Add(rec);}
            var p=db.Find(o.player);rec.goalBonus=o.extras.goalBonus;rec.cleanSheetBonus=o.extras.cleanSheetBonus;rec.minFeeHigherDivision=o.extras.minFeeHigherDivision;rec.yearlyRisePercent=o.extras.yearlyRisePercent;
            rec.signingFeePaid=o.extras.signingFee;rec.agentFeePaid=ContractModel.AgentFee(o.wage,o.years,p?.rating??60,o.renewal);rec.signedDay=life.day;rec.lastRiseDay=life.day;
        }
        public static int DivisionTier(Database db,string clubId)=>db.leagues?.FirstOrDefault(l=>l.id==db.clubs?.FirstOrDefault(c=>c.id==clubId)?.league)?.tier??1;
        // Prix plancher d'une cession vers une division supérieure ou égale (tier plus petit = division supérieure).
        public long MinimumSaleFee(Database db,string player,string buyerClub)
        {
            var rec=ClausesOf(player);if(rec==null||rec.minFeeHigherDivision<=0)return 0;
            return DivisionTier(db,buyerClub)<DivisionTier(db,club)?rec.minFeeHigherDivision:0;
        }

        // Primes de match (buts, clean sheets) payées après un match officiel du club géré.
        public void PayMatchClauseBonuses(Database db,IEnumerable<string> used,IList<MatchEvent> events,int goalsAgainst)
        {
            if(management?.clauses==null)return;
            foreach(var id in used){
                var rec=management.clauses.FirstOrDefault(x=>x.player==id);if(rec==null)continue;
                int goals=events.Count(e=>e.kind=="goal"&&e.side==0&&e.player==id);
                if(rec.goalBonus>0&&goals>0)Account(-rec.goalBonus*goals,"Prime de but");
                var p=db.Find(id);bool defensive=p!=null&&(p.Goalkeeper||PlayerStats.Group(p.position)=="DF");
                if(rec.cleanSheetBonus>0&&defensive&&goalsAgainst==0)Account(-rec.cleanSheetBonus,"Prime de clean sheet");
            }
        }
        // Hausse annuelle : à chaque anniversaire de signature, le salaire monte du pourcentage convenu.
        public void ClauseRisesDay(Database db)
        {
            if(management?.clauses==null||world?.managerStatus!="employed"||life.day%7!=0)return;
            foreach(var rec in management.clauses){
                if(rec.yearlyRisePercent<=0||life.day-rec.lastRiseDay<365)continue;var c=world.contracts.FirstOrDefault(x=>x.player==rec.player&&x.club==club);var p=db.Find(rec.player);
                if(c==null||p==null||p.team!=club||c.until<=life.day){continue;}
                rec.lastRiseDay=life.day;long wage=(long)(p.wage*(1+rec.yearlyRisePercent/100f));c.wage=wage;p.wage=wage;SavePlayer(p);
                Mail("Agent de "+p.name,"Hausse salariale prévue au contrat","Son salaire passe à "+MonthlySalary(wage).ToString("N0")+" € par mois, comme convenu.",p.id,"transfer");
            }
        }
        // Clause libératoire : un club plus riche paie la clause et le joueur, mécontent ou attiré, accepte.
        public const int ClauseCheckDays=10;public const float ClauseTriggerChance=.25f,ClauseHappyBelow=62;
        public void ReleaseClauseDay(Database db)
        {
            if(world?.managerStatus!="employed"||!WindowOpen||life.day%ClauseCheckDays!=0)return;
            foreach(var c in world.contracts.Where(c=>c.club==club&&!c.IsLoan&&c.releaseClause>0&&c.until>life.day).ToList()){
                var p=db.Find(c.player);if(p==null||p.team!=club||db.Squad(club).Count<=18||PlayingCareerEnded(p))continue;
                if(Happiness(db,p.id)>=ClauseHappyBelow&&p.rating+p.development<Strength(db,club)-4)continue;   // heureux, et pas une vedette recherchée
                if(MixedIdentity("clause/"+p.id+"/"+life.day)%1000>=ClauseTriggerChance*1000)continue;
                var buyer=db.clubs.Where(t=>t.id!=club&&t.annualRevenue>c.releaseClause*4).Where(t=>t.annualRevenue>=db.clubs.First(x=>x.id==club).annualRevenue).OrderBy(t=>MixedIdentity("clausebuyer/"+p.id+"/"+t.id)).FirstOrDefault(t=>{try{ValidateNpcPayment(db,t.id,c.releaseClause);return true;}catch(InvalidOperationException){return false;}});
                if(buyer==null)continue;
                ReceiveNpcTransfer(db,buyer.id,c.releaseClause,"Clause libératoire de "+p.name);SettlePermanentDepartureGrowth(p);p.team=buyer.id;c.club=buyer.id;AfterFinancialTermsChange(db,club,buyer.id);
                life.players.RemoveAll(x=>x.id==p.id);SavePlayer(p);lineup=Select(db,club,tactic);
                Mail(buyer.name,"Clause libératoire activée",buyer.name+" a payé la clause de "+c.releaseClause.ToString("N0")+" € pour "+p.name+". Le joueur rejoint son nouveau club.",p.id,"transfer");
            }
        }
    }
}
