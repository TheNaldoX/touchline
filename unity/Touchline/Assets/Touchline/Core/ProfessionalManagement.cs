using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Read-only explanation of the board's two spending limits; all amounts are euros.
    public sealed class ClubBudgetSummary
    {
        public long cash, reserve, committedPurchases, loanObligations, policyRemaining, cashRemaining, transferAvailable;
        public long monthlyPayroll, monthlyReservedWages, monthlyWageLimit, monthlyWageRoom;
        public string limitingFactor;
    }
    public sealed class TicketPriceForecast
    {
        public int price,availableDay;public float occupancy,supporterTrustChange;public long netIncome;
    }
    [Serializable] public class Employment:ISaveCopy {
        // Independent copy for a save snapshot (no reflection: 25 000 of them are copied on the main thread). SaveCopyTests lists every reference field.
        public object SaveCopy(){var c=(Employment)MemberwiseClone();if(playingTime!=null)c.playingTime=playingTime.SaveCopyOf();if(terms!=null)c.terms=(MarketTerms)terms.SaveCopy();if(parentConditions!=null)c.parentConditions=(LoanContractConditions)parentConditions.SaveCopy();if(purchaseConditions!=null)c.purchaseConditions=(LoanContractConditions)purchaseConditions.SaveCopy();return c;} public string player,club,parent,role="rotation";public int until,parentUntil,loanUntil,retirement=-1,joined,appearancesAtSigning,wageChangeDay;public long wage,appearanceBonus,releaseClause,originalWage,nextWage,goalBonus,cleanSheetBonus;public bool estimated=true,aiRelease,loanAppearanceTracking,loanAppearanceHistoryEstimated,clauseBreached;public int clauseShort,clauseWarnDay;public PlayingTimeUsage playingTime;public MarketTerms terms;public LoanContractConditions parentConditions,purchaseConditions;public bool parentConditionsUnavailable;public string conditionsSource; public bool IsLoan=>!string.IsNullOrEmpty(parent); }
    [Serializable] public class ScoutReport { public string player,club,scout,mission;public int started,due,confidence,judging,lastObserved,depth;public float estimate,potential,uncertainty,potentialUncertainty;public string advice;public AttributeValue[] observedAttributes;public bool attributesObserved; }
    [Serializable] public class TransferOffer { public string player,seller,status="pending",role,saleReason;public int due,years,attempts;public long fee,wage,bonus,clause;public bool loan,renewal,precontract;public int joinDay;public string destination;public MarketTerms terms;public long saleInitialFee,saleAsking;public int saleResponseDay;public ContractExtras extras;public string exchange;public long exchangeCredit; }   // exchange : joueur donné en contrepartie ; exchangeCredit : valeur qui lui est reconnue dans une offre de vente avec échange
    [Serializable] public class YouthPath { public string player,mentor,focus="balanced",group="academy";public int minutes,lastReview,loanAppearances,loanReviewedThrough=-1;public float progress; public string trainingLoad="standard"; public int trainingSessions,seniorMinutes,trackedLoanMinutes,lastAcademyDay=-1; }
    [Serializable] public class CommercialDeal { public string name,slot,status="offer";public int years=2,until,counterDay;public long annual,asking;
        // Partenariats négociables (Commercial/SponsorMarket) ; absents des anciennes sauvegardes : 0/vide = ancienne règle.
        public string brand,sector,country;public int startDay,offerUntil,rounds,preferredYears;public long ceiling,bonusTitle,bonusEurope,bonusSurvival,terminationFee;public bool exclusive,incumbent,relegationRelease; }
    [Serializable] public class PressAppearance { public string fixture,phase,answer;public string[] replies;public int day; }
    public partial class Career
    {
        void SavePlayer(PlayerData p){CloseMedicalResponsibilitiesForPlayer(p);int index=RosterChangeIndex(p.id);if(index<0){world.rosterChanges.Add(p);rosterIndex[p.id]=world.rosterChanges.Count-1;rosterIndexCount=world.rosterChanges.Count;}else world.rosterChanges[index]=p;}
        // After the first season every player is in rosterChanges (~20 000):
        // keep the first index of each id instead of scanning the list on each
        // save. Rebuilt whenever the list is replaced or changes length elsewhere.
        [NonSerialized] Dictionary<string,int> rosterIndex;[NonSerialized] List<PlayerData> rosterIndexSource;[NonSerialized] int rosterIndexCount;
        int RosterChangeIndex(string id)
        {
            var list=world.rosterChanges;
            if(rosterIndex==null||!ReferenceEquals(rosterIndexSource,list)||rosterIndexCount!=list.Count){
                rosterIndexSource=list;rosterIndexCount=list.Count;rosterIndex=new Dictionary<string,int>(list.Count);
                for(int i=0;i<list.Count;i++)if(list[i]?.id!=null&&!rosterIndex.ContainsKey(list[i].id))rosterIndex[list[i].id]=i;
            }
            if(rosterIndex.TryGetValue(id,out int index)&&index<list.Count&&list[index]?.id==id)return index;
            index=list.FindIndex(x=>x.id==id);if(index>=0)rosterIndex[id]=index;return index;
        }
        public Employment Contract(Database db,string id)
        {
            var found=LookupEmployment(id);if(found!=null)return found;
            var p=db.Find(id);var c=new Employment{player=id,club=p.team,wage=p.wage,until=DayOf(new DateTime(world.year+1+(int)(StableIdentity(id)%4),6,30)),appearanceBonus=0};world.contracts.Add(c);ContractCreatedForPersistence?.Invoke();return c;
        }
        void InitializeEmployment(Database db){ImportFreeAgents(db);EnsureStaffMarket(db);foreach(var p in db.Squad(club))Contract(db,p.id);GenerateSponsors(db);}
        public long WageBudget=>GrossWageCeiling(FinanceLeague,life.revenue,(life.staff?.members.Sum(s=>s.wage)??0)*52);
        public long TransferBudget=>life==null||world==null||world.contracts==null?0:ChallengeNoBudget?0:Math.Max(0,Math.Min(life.cash-life.revenue/40-CommittedPurchases,life.revenue*12/100+FrontOfficeBoard.SurplusTransferRoom(life.cash,life.revenue)-world.transferSpent-(world.contracts.Where(c=>c.club==club&&c.IsLoan).Sum(c=>c.terms?.obligationFee??0))));
        public ClubBudgetSummary BudgetSummary(Database db)
        {
            var b=new ClubBudgetSummary();if(life==null||world==null||db==null)return b;
            b.cash=life.cash;b.reserve=life.revenue/40;b.committedPurchases=CommittedPurchases;
            b.loanObligations=world.contracts.Where(c=>c.club==club&&c.IsLoan).Sum(c=>c.terms?.obligationFee??0);
            b.cashRemaining=Math.Max(0,b.cash-b.reserve-b.committedPurchases);
            b.policyRemaining=Math.Max(0,life.revenue*12/100+FrontOfficeBoard.SurplusTransferRoom(life.cash,life.revenue)-world.transferSpent-b.loanObligations);
            b.transferAvailable=TransferBudget;
            b.monthlyPayroll=MonthlySalary(Payroll(db));b.monthlyReservedWages=MonthlySalary(ReservedWages);
            b.monthlyWageLimit=MonthlySalary(WageBudget);b.monthlyWageRoom=RecruitmentWageRoom(db);
            b.limitingFactor=b.cashRemaining<b.policyRemaining?"Trésorerie après engagements":b.cashRemaining>b.policyRemaining?"Enveloppe accordée par la direction":"Trésorerie et enveloppe de la direction";
            return b;
        }
        public int Knowledge(string id)
        {
            if(revealAttributes||life.players.Any(p=>p.id==id))return 100;
            var r=ReportFor(id);if(r==null)return 0;
            return ReportKnowledge(r);
        }
        public void Scout(Database db,string id)
        {
            OffPitch();EnsureScouting();var p=db.Find(id);if(!Scoutable(p))throw new InvalidOperationException("Choisissez un joueur extérieur disponible.");
            RequireScout();if(Knowledge(id)>=90)throw new InvalidOperationException("Rapport complet déjà disponible.");
            if(ActiveObservations>=3)throw new InvalidOperationException("Trois observations sont déjà en cours.");
            if(ReportFor(id)?.confidence<90)throw new InvalidOperationException("Observation déjà en cours.");
            Charge(ObservationCost,"Observation individuelle de "+p.name);StartObservation(db,p,null);
            Mail(Staff("scout").name,"Observation engagée",p.name+" sera observé. Rapport attendu le "+Epoch.AddDays(ReportFor(id).due).ToString("dd/MM")+" ; l’évaluation dépend du niveau du recruteur.",id,"scout");
        }
        public bool WindowOpen=>(Date.Month==1||Date.Month==6&&Date.Day>=15||Date.Month==7||Date.Month==8||Date.Month==9&&Date.Day==1)&&!DeadlineClosed;
        bool OfferForManagedClub(TransferOffer offer)=>string.IsNullOrEmpty(offer.destination)||offer.destination==club;
        // Ownership remains with the parent until the return or purchase is processed,
        // even if the scheduled loan end date has passed. Empty legacy parents mean no loan.
        public bool HasActiveLoan(string id)=>world?.contracts?.Any(c=>c.player==id&&!string.IsNullOrEmpty(c.parent))??false;
        public void ProposeTransfer(Database db,string id,long fee,long wage,int years,string role,bool loan=false,long bonus=0,long clause=0,MarketTerms terms=null,bool precontract=false,ContractExtras extras=null,string exchange=null)
        {
            OffPitch();var p=db.Find(id);if(PlayingCareerEnded(p))throw new InvalidOperationException("La carrière de ce joueur est terminée ; aucun nouveau contrat de joueur ne peut être signé.");bool renewal=p.team==club;
            if(!renewal&&!precontract&&p.team!="free"&&!WindowOpen)throw new InvalidOperationException("Mercato fermé. Dans cette version, fenêtres simulées du 15 juin au 1er septembre et du 1er au 31 janvier.");
            if(world.offers.Any(o=>o.player==id&&o.status=="scheduled"))throw new InvalidOperationException("Un précontrat est déjà signé.");
            if(precontract&&!CanPrecontract(db,id))throw new InvalidOperationException("Le contrat doit expirer dans les six prochains mois, sans prêt en cours.");
            if(HasActiveLoan(id))throw new InvalidOperationException("Ce joueur est sous contrat avec son club prêteur. Une prolongation ne peut pas modifier ses droits : utilisez l’option d’achat prévue ou attendez son retour.");
            if(loan&&(renewal||precontract||p.team=="free"))throw new InvalidOperationException("Ce joueur ne peut pas être prêté dans cette situation.");
            if(terms==null)terms=new MarketTerms{loanEndDay=Math.Min(world.seasonEnd,life.day+365)};ValidateTerms(terms,loan);
            if(loan&&terms.loanEndDay>Contract(db,id).until)throw new InvalidOperationException("Le prêt doit prendre fin au plus tard à l’échéance du contrat parent.");
            if(terms.obligationFee>TransferBudget-fee)throw new InvalidOperationException("Budget insuffisant pour cette obligation d’achat.");
            if(p.age<18&&!renewal)throw new InvalidOperationException("Les transferts de mineurs sont exclus de cette simulation simplifiée.");
            if(extras!=null&&(extras.signingFee<0||extras.goalBonus<0||extras.cleanSheetBonus<0||extras.minFeeHigherDivision<0||extras.yearlyRisePercent<0||extras.yearlyRisePercent>ContractModel.MaxRisePercent))throw new ArgumentException("Clauses invalides.");
            if(years<1||years>(p.age<18?3:5)||fee<0||wage<=0||bonus<0||clause<0||!PlayingTimeRoles.Valid(role))throw new ArgumentException("Conditions contractuelles invalides.");
            if(role=="youth"&&p.age>=24)throw new ArgumentException("Le statut de jeune en développement est réservé aux joueurs de moins de 24 ans.");
            if(world.offers.Any(o=>o.player==id&&OfferForManagedClub(o)&&(o.status=="pending"||o.status=="accepted")))throw new InvalidOperationException("Une négociation est déjà ouverte.");
            if(!renewal&&fee>TransferBudget)throw new InvalidOperationException("L’offre dépasse l’enveloppe de recrutement.");
            if(!string.IsNullOrEmpty(exchange))ValidateExchange(db,p,exchange,renewal,loan,precontract);
            if(!renewal&&fee>0)EnforceFairPlay(db,fee);
            // A loan reallocates an existing gross salary; it does not amend the parent contract.
            if(loan)wage=p.wage;
            long effectiveWage=loan?wage*terms.loanWagePercent/100:wage;
            long payroll=Payroll(db)+ReservedWages-(renewal?p.wage:0)+effectiveWage;
            if(payroll>Math.Max(WageBudget,Payroll(db)))throw new InvalidOperationException("La masse salariale dépasserait le plafond du conseil.");
            var old=world.offers.LastOrDefault(o=>o.player==id&&OfferForManagedClub(o));int attempts=old!=null&&life.day-old.due<30?old.attempts+1:1;if(attempts>3)throw new InvalidOperationException("Négociations suspendues pendant trente jours.");
            world.offers.Add(new TransferOffer{player=id,seller=p.team,destination=club,precontract=precontract,joinDay=precontract?Contract(db,id).until+1:life.day,terms=terms,fee=renewal||precontract||p.team=="free"?0:fee,wage=wage,years=years,role=role,loan=loan&&!renewal,renewal=renewal,bonus=bonus,clause=clause,due=life.day+(DeadlineLive?0:2),attempts=attempts,extras=loan?null:extras,exchange=string.IsNullOrEmpty(exchange)?null:exchange});
            Mail("Agent de "+p.name,"Proposition reçue","Nous étudions les conditions et le statut proposé : "+PlayingTimeRoles.Label(role)+". "+PlayingTimeRoles.Description(role)+" Réponse sous deux jours.",id,"transfer");
        }
        public void SignTransfer(Database db,string id)
        {
            OffPitch();var o=world.offers.LastOrDefault(x=>x.player==id&&OfferForManagedClub(x)&&x.status=="accepted");if(o==null||o.due+7<life.day)throw new InvalidOperationException("L’accord n’est plus valable.");
            var p=db.Find(id);if(PlayingCareerEnded(p))throw new InvalidOperationException("La carrière de ce joueur est terminée ; cet accord ne peut plus être signé.");if(p.team!=o.seller||!o.renewal&&!o.precontract&&p.team!="free"&&!WindowOpen)throw new InvalidOperationException("Le joueur ou la fenêtre de transfert a changé.");
            if(HasActiveLoan(id))throw new InvalidOperationException("Le joueur appartient toujours au club prêteur. Cet accord ne peut pas remplacer son prêt ; utilisez l’option d’achat prévue ou attendez son retour.");
            if(o.loan&&(o.terms==null||o.terms.loanEndDay<=life.day||o.terms.loanEndDay>Contract(db,id).until))throw new InvalidOperationException("La fin du prêt ou l’échéance du contrat parent a changé. Renégociez les conditions.");
            if(o.loan&&o.wage!=p.wage)throw new InvalidOperationException("Le salaire du contrat parent a changé ou cet ancien accord le modifiait. Renégociez le prêt et sa prise en charge salariale.");
            if(!o.renewal&&o.fee+(o.terms?.obligationFee??0)>TransferBudget)throw new InvalidOperationException("Budget de transfert insuffisant.");
            if(Payroll(db)+ReservedWages-(o.renewal?p.wage:0)+(o.loan?o.wage*(o.terms?.loanWagePercent??100)/100:o.wage)>Math.Max(WageBudget,Payroll(db)))throw new InvalidOperationException("Budget salarial insuffisant.");
            if(o.precontract){if(!CanPrecontract(db,id))throw new InvalidOperationException("Le contrat actuel a changé.");Charge(ContractCosts(db,o),"Prime d’agent • précontrat");o.status="scheduled";o.joinDay=Contract(db,id).until+1;Mail("Secrétariat","Précontrat signé",p.name+" arrivera le "+Epoch.AddDays(o.joinDay).ToString("dd/MM/yyyy")+". Son club est informé ; le salaire ne commence qu’à son arrivée.",id,"transfer");return;}
            long immediate=o.fee*(o.terms?.upfrontPercent??100)/100;if(immediate+ContractCosts(db,o)>life.cash)throw new InvalidOperationException("La trésorerie ne couvre pas l’indemnité immédiate et la prime d’agent.");
            if(!string.IsNullOrEmpty(o.exchange)&&ExchangeCredit(db,o)<=0)throw new InvalidOperationException("Le joueur proposé en échange n’est plus disponible ou n’intéresse plus le club vendeur. Renégociez.");
            BeforeFinancialTermsChange(db,club,o.seller);SettleTransferFee(db,o);world.transferSpent+=o.fee;
            var c=Contract(db,id);if(o.loan)CaptureLoanParent(c,p);else{if(!o.renewal)SettlePermanentDepartureGrowth(p);c.parentConditions=null;c.purchaseConditions=null;c.parentConditionsUnavailable=false;}c.parentUntil=c.until;c.originalWage=p.wage;c.joined=life.day;c.appearancesAtSigning=life.players.FirstOrDefault(x=>x.id==id)?.appearances??0;c.terms=o.terms??new MarketTerms{loanEndDay=Math.Min(world.seasonEnd,life.day+365)};c.parent=o.loan?o.seller:null;c.loanUntil=o.loan?c.terms.loanEndDay:0;c.club=club;c.wage=o.wage;c.until=DayOf(new DateTime(Date.Year+o.years,6,30));c.role=o.role;c.playingTime=new PlayingTimeUsage{club=c.club};c.appearanceBonus=o.bonus;c.releaseClause=o.clause;c.estimated=false;c.aiRelease=false;c.nextWage=0;c.wageChangeDay=0;RecordContractClauses(db,o);
            if(o.loan){PrepareLoanPurchase(c,o.years,false);ApplyListedLoanClauses(c,id);}
            p.team=club;p.wage=o.wage;AfterFinancialTermsChange(db,club,o.seller);SavePlayer(p);o.status="signed";CompleteExchange(db,o);ActivateAgentPromises(db,id);if(!life.players.Any(x=>x.id==id))life.players.Add(new PlayerLife{id=id,fitness=p.fitness,morale=p.morale});
            DeadlineBreaking("deal",p.id,o.seller,"OFFICIEL · "+p.name+" signe chez vous"+(o.renewal?" (prolongation)":"")+".");Mail("Secrétariat","Contrat signé",p.name+" rejoint votre projet. Statut promis : "+PlayingTimeRoles.Label(c.role)+". "+PlayingTimeRoles.Description(c.role)+" Les salaires et primes sont désormais dus.",id,"transfer");
            if(!o.renewal&&Showcases.IsMarqueeSigning(this,db,id)){QueueShow(Showcases.SigningKey(id));Mail("Communication","Présentation de "+p.name,"La présentation officielle de la recrue est prête.",id,"show",Showcases.SigningKey(id));}
        }
        public void RejectOffer(string id){OffPitch();var o=world.offers.LastOrDefault(x=>x.player==id&&OfferForManagedClub(x)&&(x.status=="accepted"||x.status=="pending"));if(o==null)throw new InvalidOperationException("Aucune offre ouverte pour votre club.");o.status="withdrawn";}
        float SaleBuyerInterest(Database db,PlayerData player,ClubData buyer,long payroll,out string reason)
        {
            reason=null;var squad=db.Squad(buyer.id);
            const int MaximumBuyingSquad=30; // Senior players before signing; avoid stockpiling.
            const float MinimumUpgrade=2; // Ability points above the best existing option.
            if(buyer.id==club||squad.Count(p=>p.age>=21)>=MaximumBuyingSquad||squad.Count==0)return -1;
            if(payroll+player.wage>AiGrossWageCeiling(buyer))return -1;
            string role=FootballPositions.Canonical(player.positions?.FirstOrDefault()??(player.Goalkeeper?"GK":"CM"));
            var options=squad.Where(p=>p.Goalkeeper==player.Goalkeeper&&FootballPositions.Matches(p,role)).ToArray();
            float ability=player.rating+player.development,level=(float)squad.Average(p=>p.rating+p.development);
            float best=options.Length==0?level:options.Max(p=>p.rating+p.development);
            int cover=role=="CB"||role=="CM"?4:2; // Two players per usual starting position.
            if(options.Length<cover&&ability>=level-10){reason="Renforcer la rotation au poste de "+FootballPositions.Label(role)+".";return 12+(cover-options.Length)+Math.Max(-5,ability-level);}
            if(ability>=best+MinimumUpgrade){reason="Améliorer les options de son onze au poste de "+FootballPositions.Label(role)+".";return 8+ability-best;}
            return -1;
        }
        void ValidateSaleBuyer(Database db,TransferOffer offer)
        {
            EnsureFinancialAccounts(db);var buyer=db.clubs.First(t=>t.id==offer.seller);
            if(SaleBuyerInterest(db,db.Find(offer.player),buyer,ClubWeeklyPayrolls(db)[buyer.id],out _) < 0)throw new InvalidOperationException("Le club acheteur n’a plus le besoin sportif ou la marge salariale nécessaires.");
            ValidateNpcPayment(db,offer.seller,offer.fee);
        }
        public void ListForSale(Database db,string id,long askingFee=0)
        {
            OffPitch();var p=db.Find(id);if(p==null||PlayingCareerEnded(p)||p.team!=club||db.Squad(club).Count<=18||Contract(db,id).IsLoan)throw new InvalidOperationException("Le club doit conserver dix-huit joueurs et ne peut céder un joueur prêté ou indisponible.");
            if(world.offers.Any(o=>o.player==id&&(o.status=="sale"||o.status=="sale-pending")&&o.due>=life.day))throw new InvalidOperationException("Offre déjà disponible.");
            EnsureFinancialAccounts(db);var payrolls=ClubWeeklyPayrolls(db);ClubData buyer=null;string reason=null;float bestInterest=-1;
            long maximumQuote=Math.Max((long)(p.value*1.1),askingFee); // Maximum of the existing 80–110% opening quote.
            foreach(var candidate in db.clubs.Where(t=>t.id!=club&&t.annualRevenue>p.value*5).OrderBy(t=>t.id,StringComparer.Ordinal)){
                float interest=SaleBuyerInterest(db,p,candidate,payrolls[candidate.id],out var need);if(interest<=bestInterest)continue;
                try{ValidateNpcPayment(db,candidate.id,maximumQuote);}catch(InvalidOperationException){continue;}
                buyer=candidate;reason=need;bestInterest=interest;
            }
            if(buyer==null)throw new InvalidOperationException("Aucun club avec un besoin sportif et les moyens nécessaires pour le moment.");
            foreach(var expired in world.offers.Where(o=>o.player==id&&(o.status=="sale"||o.status=="sale-pending")&&o.due<life.day))expired.status="expired";
            long fee=askingFee>0?Math.Max(askingFee,MinimumSaleFee(db,id,buyer.id)):Math.Max((long)(p.value*(.8f+Roll()*.3f)),MinimumSaleFee(db,id,buyer.id));world.offers.Add(new TransferOffer{player=id,seller=buyer.id,destination=club,fee=fee,saleInitialFee=fee,saleReason=reason,status="sale",due=life.day+7});Person(id).morale=Math.Max(10,Person(id).morale-4);
            Mail(buyer.name,"Offre pour "+p.name,fee.ToString("N0")+" € proposés. Projet du club : "+reason+" Vous pouvez accepter, négocier ou refuser avant le "+Epoch.AddDays(life.day+7).ToString("dd/MM")+".",id,"transfer");
        }
        public void AcceptSale(Database db,string id)
        {
            AcceptSale(db,world.offers.LastOrDefault(x=>x.player==id&&x.status=="sale"&&x.due>=life.day));
        }
        bool SalePlayerAvailable(Database db,TransferOffer o)=>o!=null&&(string.IsNullOrEmpty(o.destination)||o.destination==club)&&db.Find(o.player)?.team==club&&!PlayingCareerEnded(db.Find(o.player))&&!HasActiveLoan(o.player)&&db.clubs.Any(t=>t.id==o.seller&&t.id!=club);
        void ValidateSale(Database db,TransferOffer o)
        {
            OffPitch();if(o==null||!world.offers.Contains(o)||o.status!="sale"||o.due<life.day||!SalePlayerAvailable(db,o))throw new InvalidOperationException("Cette offre de vente n’est plus disponible. Consultez le dossier actuel.");
        }
        public void AcceptSale(Database db,TransferOffer o)
        {
            ValidateSale(db,o);if(!WindowOpen)throw new InvalidOperationException("La fenêtre de transfert est fermée.");if(db.Squad(club).Count<=18)throw new InvalidOperationException("L’effectif deviendrait insuffisant.");var p=db.Find(o.player);
            ValidateSaleBuyer(db,o);ValidateSaleExchange(db,o,p);ReceiveNpcTransfer(db,o.seller,o.fee,"Cession de "+p.name);SettlePermanentDepartureGrowth(p);p.team=o.seller;Contract(db,p.id).club=p.team;CompleteSaleExchange(db,o);AfterFinancialTermsChange(db,club,o.seller);o.status="sold";life.players.RemoveAll(x=>x.id==p.id);SavePlayer(p);lineup=Select(db,club,tactic);
            DeadlineBreaking("deal",p.id,o.seller,"OFFICIEL · "+p.name+" quitte le club pour "+db.clubs.First(t=>t.id==o.seller).name+" ("+o.fee.ToString("N0")+" €).");Mail("Secrétariat","Vente confirmée",p.name+" rejoint "+db.clubs.First(t=>t.id==o.seller).name+" pour "+o.fee.ToString("N0")+" €"+(string.IsNullOrEmpty(o.exchange)?".":" et "+db.Find(o.exchange)?.name+" en échange."),p.id,"transfer");
        }
        public void RejectSale(Database db,TransferOffer o)
        {
            ValidateSale(db,o);o.status="sale-rejected";Mail("Secrétariat","Offre de vente refusée",db.Find(o.player).name+" reste dans l’effectif. Aucun montant n’a été encaissé.",o.player,"transfer");
        }
        public void CounterSale(Database db,TransferOffer o,long amount)
        {
            ValidateSale(db,o);if(o.attempts>=3)throw new InvalidOperationException("Le club acheteur ne souhaite plus renégocier. Acceptez ou refusez sa dernière proposition.");
            if(o.due<=life.day&&!DeadlineLive)throw new InvalidOperationException("L’offre expire aujourd’hui : le club n’a plus le temps de répondre à une contre-proposition.");
            if(amount<=o.fee||amount>1000000000L)throw new ArgumentException("Demandez un montant supérieur à l’offre actuelle, dans la limite d’un milliard d’euros.");
            if(o.saleInitialFee<=0)o.saleInitialFee=o.fee;o.saleAsking=amount;o.saleResponseDay=life.day+(DeadlineLive?0:1);o.attempts++;o.status="sale-pending";
            Mail("Secrétariat","Contre-proposition transmise",amount.ToString("N0")+" € demandés pour "+db.Find(o.player).name+". Réponse attendue "+(DeadlineLive?"à l’heure suivante":"demain")+" ; l’échéance initiale reste inchangée.",o.player,"transfer");
        }
        void SaleNegotiationDay(Database db)
        {
            foreach(var o in world.offers.Where(o=>o.status=="sale"||o.status=="sale-pending")){
                if(o.due<life.day||!SalePlayerAvailable(db,o)){o.status="expired";continue;}
                if(o.status!="sale-pending"||o.saleResponseDay>life.day)continue;
                // Buyer can stretch its original valuation by 15%, never compound each round.
                long limit=o.saleInitialFee+o.saleInitialFee*15/100;long proposed=Math.Max(o.fee,Math.Min(o.saleAsking,limit));
                try{ValidateSaleBuyer(db,o);ValidateNpcPayment(db,o.seller,proposed);}catch(InvalidOperationException){o.status="expired";Mail("Secrétariat","Acheteur retiré",db.Find(o.player).name+" : le besoin sportif ou les moyens du club acheteur ont changé.",o.player,"transfer");continue;}
                o.fee=proposed;o.status="sale";Mail(db.clubs.First(t=>t.id==o.seller).name,o.fee==o.saleAsking?"Votre prix est accepté":"Dernière proposition du club",o.fee.ToString("N0")+" € pour "+db.Find(o.player).name+". Aucun transfert n’est effectué avant votre confirmation.",o.player,"transfer");
            }
        }
        void CreateIntake(Database db)
        {
            if(world.year<youthGenerationFromYear){world.lastIntake=world.year;return;}
            if(world.lastIntake==world.year)return;world.lastIntake=world.year;AcademyReputation(db);int count=(world.youth.Any(y=>db.Find(y.player)?.team=="academy-"+club)?5+Level("academy"):14+Level("academy"))+AcademyIntakeCountBonus();
            string[] first={"Alex","Noah","Elias","Adam","Gabriel","Sacha","Amine","Léo","Mathis","Ilyes","Nolan","Hugo"};string[] last={"Martin","Morel","Bernard","Petit","Roux","Diallo","Laurent","Perrin","Henry","Simon","Benoît","Garcia"};
            float baseline=Strength(db,club);var nationality=db.Squad(club).GroupBy(p=>p.nationality).OrderByDescending(g=>g.Count()).FirstOrDefault()?.Key??"France";
            var fresh=new List<string>();
            for(int i=0;i<count;i++){
                string role=new[]{"GK","CB","CB","LB","RB","DM","CM","CM","LW","ST","RW","GK","CB","CM","ST","LW","RB","CM","ST"}[i%19];float rating=Mathx.Clamp(baseline-35+Roll()*15,25,65),potential=Mathx.Clamp(rating+12+Roll()*22+Level("academy")+AcademyIntakePotentialBonus(),rating,92);
                var p=new PlayerData{id="gen-"+club+"-"+world.year+"-"+i,name=first[(int)(Roll()*first.Length)]+" "+last[(int)(Roll()*last.Length)],team="academy-"+club,age=16+(int)(Roll()*2),number=60+i,position=role=="GK"?"GB":new[]{"CB","LB","RB"}.Contains(role)?"DEF":new[]{"CM","DM"}.Contains(role)?"MIL":"ATT",positions=new[]{role},nationality=nationality,rating=rating,potential=potential,fitness=100,morale=75,wage=150,value=50000,preferredFoot=Roll()<.2f?"Left":"Right"};
                if(db.Find(p.id)!=null)continue;
                var sample=db.Squad(club).FirstOrDefault(x=>x.attributes?.Length>0);p.attributes=(sample?.attributes??new[]{new AttributeValue{key="shortPassing"},new AttributeValue{key="sprintSpeed"},new AttributeValue{key="finishing"}}).Select(a=>new AttributeValue{key=a.key,value=Mathx.Clamp(rating+(Roll()-.5f)*18,10,85)}).ToArray();
                db.players=db.players.Concat(new[]{p}).ToArray();SavePlayer(p);world.youth.Add(new YouthPath{player=p.id,lastAcademyDay=life.day});fresh.Add(p.id);
            }
            RecordIntake(db,fresh);
            RecordYouthClass(db,count);
        }
        public void PromoteYouth(Database db,string id)
        {
            OffPitch();string issue=YouthPromotionIssue(db,id);if(issue!=null)throw new InvalidOperationException(issue);
            var y=RequireAcademyPath(db,id);var p=db.Find(id);long wage=Math.Max(250,p.wage);
            BeforeFinancialTermsChange(db,club);p.team=club;y.group="senior";y.mentor=null;ChallengeNoteAcademy(id);YouthContractMoment(db,id);p.wage=wage;SavePlayer(p);
            var contract=Contract(db,id);contract.club=club;contract.wage=wage;contract.joined=life.day;
            if(!life.players.Any(x=>x.id==id))life.players.Add(new PlayerLife{id=id,fitness=p.fitness,morale=p.morale});AfterFinancialTermsChange(db,club);
            Mail("Formation","Passage chez les professionnels",p.name+" rejoint l’entraînement de l’équipe première. Un temps de jeu adapté reste essentiel.",id,"academy");
        }
        public void SetYouthPlan(Database db,string id,string focus,string mentor)
        {
            OffPitch();if(!new[]{"balanced","physical","technical","tactical"}.Contains(focus))throw new ArgumentException("Axe inconnu.");
            var y=RequireAcademyPath(db,id);if(db.Find(id).team!="academy-"+club)throw new InvalidOperationException("Le plan dépend désormais du groupe professionnel ou du club emprunteur.");
            if(mentor!=null&&!CanMentorYouth(db,id,mentor))throw new InvalidOperationException("Choisissez un cadre du club de 26 ans ou plus, du même groupe gardiens/joueurs de champ, avec au plus trois jeunes suivis.");
            y.focus=focus;y.mentor=mentor;
        }
        void SeasonPlayers(Database db) => AnnualPlayerDevelopment(db);
        public void NegotiateSponsor(int index,long annual,int years){var d=world.sponsors[index];NegotiateSponsor(index,annual,years,d.bonusTitle,d.bonusEurope,d.bonusSurvival,d.exclusive);}
        float TicketOccupancy(int price,float trust)=>Mathx.Clamp(.93f+(trust-70)*.003f-(price-Mathx.Clamp((float)Math.Sqrt(life.revenue)/400,8,90))*.009f+FrontOfficeAttendanceBonus(),.15f,1);
        public float Occupancy=>TicketOccupancy(world.ticket,world.supporterTrust);
        public long GateIncome(float multiplier=1)=>(long)(world.capacity*(1+Level("stadium")*.04f)*Occupancy*world.ticket*.85f*multiplier);
        public TicketPriceForecast PreviewTicketPrice(int price)
        {
            if(price<5||price>250)throw new ArgumentOutOfRangeException(nameof(price),"Prix compris entre 5 et 250 €.");
            float trust=price>world.ticket*1.25f?Math.Max(0,world.supporterTrust-5):world.supporterTrust;
            float occupancy=TicketOccupancy(price,trust);
            return new TicketPriceForecast{price=price,availableDay=Math.Max(life.day,world.lastTicketDay+7),occupancy=occupancy,supporterTrustChange=trust-world.supporterTrust,
                netIncome=(long)(world.capacity*(1+Level("stadium")*.04f)*occupancy*price*.85f)};
        }
        public void SetTicketPrice(int price){OffPitch();if(price<5||price>250||life.day-world.lastTicketDay<7)throw new InvalidOperationException("Prix de 5 à 250 €, modifiable une fois par semaine.");if(price>world.ticket*1.25f)world.supporterTrust=Math.Max(0,world.supporterTrust-5);FoTicketPriceChanging(world.ticket,price);world.ticket=price;world.lastTicketDay=life.day;}
        public void RepayDebt(long amount){OffPitch();if(amount<=0||amount>world.debt)throw new InvalidOperationException("Remboursement invalide.");Charge(amount,"Remboursement de dette");world.debt-=amount;}
        public void Press(string phase,string answer)=>PressResponses(phase,new[]{answer});
        public void PressInterview(string phase,string[] answers)
        {
            if(answers==null||answers.Length!=3)throw new InvalidOperationException("Répondez aux trois questions avant de terminer la conférence.");
            PressResponses(phase,answers);
        }
        void PressResponses(string phase,string[] answers)
        {
            OffPitch();var context=Conference(phase);
            if(!context.Available||answers.Any(a=>!PressDepth.AllTones.Contains(a)))throw new InvalidOperationException(context.unavailable??"Réponse invalide.");
            var replies=answers.Select((a,i)=>PressReply(context,i,a)).ToArray();
            ApplyPressBoardEffects(context,answers);
            world.press.Add(new PressAppearance{fixture=context.fixture.id,phase=phase,answer=answers[0],replies=replies,day=life.day});SocialAdd(SocialFeed.OnPress(club,answers[0],life.day,TribuneMood));AchievementCount("press");
            foreach(var p in life.players)p.morale=Mathx.Clamp(p.morale+answers.Average(a=>PressMorale(context,a,p)),10,100);
            float support=answers.Average(a=>a=="ambition"?(phase=="after"&&context.result<0?-1f:1f):0f);
            world.supporterTrust=Mathx.Clamp(world.supporterTrust+support,0,100);
            Mail("Attaché de presse","Votre déclaration",string.Join("\n\n",replies.Select((a,i)=>PressQuestion(context,i)+"\n« "+a+" »")),null,"press");
        }
        // Reponses aux offres en attente (jour d'echeance atteint) ; appelee aussi chaque heure le jour de cloture du mercato.
        void ResolvePendingOffers(Database db)
        {
            foreach(var o in world.offers.Where(o=>o.status=="pending"&&o.due<=life.day)){
                string destination=string.IsNullOrEmpty(o.destination)?club:o.destination;var p=db.Find(o.player);
                if(p==null||!db.clubs.Any(c=>c.id==destination)){o.status="expired";continue;}
                var employment=world.contracts.FirstOrDefault(c=>c.player==p.id);
                bool loanChanged=o.loan&&(o.terms==null||o.terms.loanEndDay<=life.day||o.terms.loanEndDay>(employment?.until??0));
                bool precontractChanged=o.precontract&&(employment==null||employment.until<=life.day||Epoch.AddDays(employment.until)>Date.AddMonths(6)||world.offers.Any(other=>other.player==p.id&&other.status=="scheduled"));
                if(PlayingCareerEnded(p)||p.team!=o.seller||employment==null||employment.IsLoan||loanChanged||precontractChanged){
                    o.status="expired";
                    if(destination==club)Mail("Secrétariat","Proposition contractuelle caduque",p.name+" : la situation du joueur ou son contrat a changé pendant les discussions. Aucune nouvelle condition n’a été acceptée ; réexaminez sa disponibilité avant de négocier.",p.id,"transfer",TransferMessageReference(o));
                    continue;
                }
                long expectedFee=o.renewal||o.precontract||p.team=="free"?0:(long)(p.value*(o.loan?.12f:1.05f));long expectedWage=(long)(p.wage*(o.renewal?1.08f:o.loan?1f:1.12f));
                if(o.loan){
                    // Compensate only the parent's retained gross salary over the remaining days.
                    // Older offers without terms keep the former 26-week duration fallback.
                    int days=o.terms==null?26*7:Math.Max(0,o.terms.loanEndDay-life.day);
                    long retainedWage=p.wage-p.wage*(o.terms?.loanWagePercent??100)/100;
                    expectedFee+=(long)((decimal)retainedWage*days/7);
                }
                // Joueur placé sur une liste : le club vendeur s'en tient au prix ou aux conditions qu'il a lui-même affichés.
                {var listed=ListingFor(p.id);if(listed!=null&&listed.club==o.seller&&!o.renewal&&!o.precontract){if(!o.loan&&!listed.loan)expectedFee=Math.Min(expectedFee,listed.asking);else if(o.loan&&listed.loan&&ListedLoanTermsMet(listed,o.terms))expectedFee=listed.asking;}}
                string roleIssue=PlayingTimeOfferIssueForClub(db,p.id,o.role,destination);bool willing=o.renewal||p.rating+p.development<Strength(db,destination)+8;
                ContractDecision decision=null;long legacyWage=expectedWage;
                if(destination==club&&!o.loan){decision=EvaluateOffer(db,o,legacyWage);expectedWage=decision.verdict==ContractVerdict.Counter?decision.counterWage:Math.Max(1,decision.demandedWeekly-(decision.packageWeekly-o.wage));}
                long exchangeCredit=ExchangeCredit(db,o);bool accepted=roleIssue==null&&o.fee+exchangeCredit>=expectedFee&&o.wage>=expectedWage&&willing&&(o.clause==0||o.clause>=p.value)&&(decision==null||decision.verdict==ContractVerdict.Accept);
                bool refused=decision!=null&&decision.verdict==ContractVerdict.Refuse;
                o.status=accepted?"accepted":refused?"withdrawn":"counter";if(!accepted&&!refused){o.fee=Math.Max(0,expectedFee-exchangeCredit);o.wage=expectedWage;}
                if(refused&&destination==club){Mail("Agent de "+p.name,"Offre rejetée",string.Join(" ",decision.reasons)+" Nous ne poursuivons pas sur ces bases ; une nouvelle proposition reste possible.",p.id,"transfer",TransferMessageReference(o));continue;}
                if(destination==club)Mail("Agent de "+p.name,accepted?"Accord de principe":"Négociation à reprendre",accepted?"Conditions acceptées avec le statut de "+PlayingTimeRoles.Label(o.role)+". "+PlayingTimeRoles.Description(o.role)+" Vous avez sept jours pour confirmer la signature.":roleIssue!=null?roleIssue:willing?"La proposition doit être relevée : indemnité "+expectedFee.ToString("N0")+" €, salaire mensuel "+MonthlySalary(expectedWage).ToString("N0")+" €. Une clause libératoire ne doit pas être inférieure à la valeur du joueur.":"Le joueur ne juge pas le projet sportif suffisamment attractif.",p.id,"transfer",TransferMessageReference(o));
            }
        }
        void ManagementDay(Database db)
        {
            SaleNegotiationDay(db);
            EnsureBoardObjective(db);
            FrontOfficeMonth(db);
            ImportFreeAgents(db);
            ProcessAiEmployment(db);
            AiDepthDay(db);
            TransferListDay(db);
            InternationalDay(db);
            NationalDay(db);
            RegistrationDay(db);DeadlineDay(db);MediaDay(db);
            AiManagersDay(db);
            MarketDay(db);
            if(life.day%30==0)SponsorMonth(db);
            ScoutingDay(db);
            ResolvePendingOffers(db);
            foreach(var o in world.offers.Where(o=>o.status=="accepted"&&o.due+7<life.day))o.status="expired";
            foreach(var c in world.contracts.ToArray()){
                var p=db.Find(c.player);if(p==null)continue;
                if(c.club==club&&!c.IsLoan&&c.until-life.day==180)Mail("Agent de "+p.name,"Six mois de contrat","Le contrat arrive à échéance dans six mois. Nous devons discuter de l’avenir.",p.id,"transfer");
                if(c.club==club&&c.until<=life.day&&!c.IsLoan&&!(c.retirement>=0&&c.retirement<=life.day)&&!world.offers.Any(o=>o.player==p.id&&o.status=="scheduled")){SettlePermanentDepartureGrowth(p);p.team="free";c.club="free";life.players.RemoveAll(x=>x.id==p.id);SavePlayer(p);Mail("Secrétariat","Départ en fin de contrat",p.name+" quitte le club sans indemnité.",p.id,"transfer");}
                if(c.club==club&&p.age>=RetirementThreshold(p)-3&&c.retirement<0&&life.day%30==0&&Roll()<.035f+Math.Max(0,p.age-(RetirementThreshold(p)-3))*.012f){c.retirement=Math.Max(life.day+90,world.seasonEnd+1);Mail(p.name,"Mon avenir","J’ai décidé de prendre ma retraite après la fin de cette saison. Je voulais vous en parler personnellement.",p.id,"talk");}
                if(c.retirement>=0&&c.retirement<=life.day&&p.team!="retired"){RetireEmployment(db,p,c);life.players.RemoveAll(x=>x.id==p.id);SavePlayer(p);Mail("Secrétariat","Retraite effective",p.name+" met un terme à sa carrière.",p.id);}
            }
            AcademyDevelopmentDay(db);
            ClubDepthDay(db);
            WarnThinSquad(db);
            if(life.day%7==0){foreach(var d in world.sponsors.Where(s=>s.status=="signed"&&s.until>life.day&&s.startDay<=life.day))Account(d.annual/52,"Partenariat • "+d.name);if(world.debt>0)Account(-world.debt/1000,"Intérêts de dette estimés");}
            foreach(var d in world.sponsors.Where(d=>d.status=="signed"&&d.until<=life.day).ToArray()){d.status="expired";Mail("Direction commerciale","Partenariat terminé",d.name+" arrive à échéance."+(world.sponsors.Any(n=>n!=d&&n.slot==d.slot&&n.status=="signed"&&n.until>life.day)?" Le contrat suivant prend le relais.":" Un emplacement est à nouveau disponible."));}
            if(life.day>=world.reviewDay){world.reviewDay=life.day+30;
                ReviewBoardObjective(db);
                if(life.cash<0){world.debt+=-life.cash;Account(-life.cash,"Avance de trésorerie du propriétaire • dette");life.boardTrust=Math.Max(0,life.boardTrust-8);}
                if(life.boardTrust<FrontOfficeBoard.DismissalThreshold(frontOffice?.stakePercent??0)&&world.managerStatus=="employed"){world.managerStatus="dismissed";world.jobDay=life.day;Mail("Présidence","Fin de votre mandat","Le conseil met fin à votre contrat. Consultez les postes disponibles pour poursuivre votre carrière.",null,"jobs");}
                if(life.day>90&&Roll()<.015f&&(frontOffice?.stakePercent??0)<FrontOfficeBoard.MajorityStake){world.owner="Consortium "+(world.year+world.serial%17);bool invest=Roll()<.6f;Account(invest?life.revenue/20:0,"Rachat • apport du nouveau propriétaire");life.boardTrust=Mathx.Clamp(life.boardTrust-5,0,100);Mail("Présidence","Changement de propriétaire",world.owner+" reprend le club. "+(invest?"Un apport de fonds est annoncé, avec des attentes renforcées.":"La priorité reste l’équilibre financier. Aucun apport immédiat."));}
                Mail("Adjoint","Plan de travail",StaffAdvice(db),null,"training");
            }
            ReviewApproaches(db);
            DevelopmentAndRoles(db);
            if(lineup==null||lineup.Any(id=>db.Find(id)?.team!=club)){if(db.Squad(club).Count>=11)lineup=Select(db,club,tactic);}
        }
        public string StaffAdvice(Database db)
        {
            var next=NextFixture();var tired=life.players.Count(p=>p.fitness<80);var own=Strength(db,club);float enemy=next==null?own:Strength(db,next.home==club?next.away:next.home);
            return tired>4? tired+" joueurs sont sous 80 % de condition. Prévoyez récupération et rotation avant de maintenir un pressing intense.":enemy>own+5?"L’adversaire possède un onze supérieur. Un bloc plus compact et des transitions rapides peuvent protéger nos points faibles ; gardez un attaquant en profondeur.":tactic.width>.8f&&tactic.directness<.3f?"Notre largeur et nos passes courtes allongent les distances de soutien. Rapprochez un milieu du porteur ou autorisez des passes plus directes.":"Le groupe est disponible. Travaillez les automatismes de la formation choisie et conservez une couverture lorsque les latéraux montent.";
        }
        public void TakeJob(Database db,string id)
        {
            if(world.managerStatus!="dismissed"||life.day-world.jobDay<7||id==club||db.Squad(id).Count<18||db.clubs.First(c=>c.id==id).annualRevenue>life.revenue*1.5)throw new InvalidOperationException("Ce poste n’est pas accessible actuellement.");
            MoveManager(db,id);
        }
    }
}
