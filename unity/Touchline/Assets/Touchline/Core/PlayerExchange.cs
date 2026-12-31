using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Échange de joueurs : un joueur du club géré est proposé au club vendeur en contrepartie de la cible. L'IA lui reconnaît une part de sa valeur
    // (ExchangeValueShare) à condition qu'il l'intéresse (niveau proche de son effectif, disponible, pas en prêt) ; le reste se paie en argent.
    public partial class Career
    {
        public const float ExchangeValueShare=.85f;
        public const float ExchangeLevelTolerance=8f;     // points sous la moyenne de l'effectif vendeur encore acceptés
        public const int ExchangeMaxUnavailableDays=45;
        public const int ExchangeMaxAge=36,ExchangeMinAge=18;

        // Le joueur proposé intéresse-t-il le club vendeur ?
        public bool ExchangeAcceptable(Database db,PlayerData given,string seller)
        {
            if(given==null||string.IsNullOrEmpty(seller)||given.team!=club||seller==club||seller=="free")return false;
            if(HasActiveLoan(given.id)||PlayingCareerEnded(given)||given.age<ExchangeMinAge||given.age>ExchangeMaxAge||given.unavailableDays>ExchangeMaxUnavailableDays)return false;
            var squad=db.Squad(seller);if(squad.Count==0)return false;
            return given.rating+given.development>=(float)squad.Average(x=>x.rating+x.development)-ExchangeLevelTolerance;
        }
        // Valeur créditée par l'IA pour le joueur échangé (0 si l'échange n'est plus possible).
        public long ExchangeCredit(Database db,TransferOffer o)
        {
            if(o==null||string.IsNullOrEmpty(o.exchange))return 0;
            var given=db.Find(o.exchange);return ExchangeAcceptable(db,given,o.seller)?(long)(given.value*ExchangeValueShare):0;
        }
        void ValidateExchange(Database db,PlayerData target,string exchange,bool renewal,bool loan,bool precontract)
        {
            if(renewal||loan||precontract||target.team=="free")throw new InvalidOperationException("Un échange n’est possible que pour un transfert définitif depuis un autre club.");
            var given=db.Find(exchange);if(given==null||given.team!=club)throw new InvalidOperationException("Le joueur proposé en échange n’appartient pas à votre effectif.");
            if(given.id==target.id)throw new InvalidOperationException("Un joueur ne peut pas être échangé contre lui-même.");
            if(!ExchangeAcceptable(db,given,target.team))throw new InvalidOperationException(given.name+" n’intéresse pas "+(db.clubs.FirstOrDefault(c=>c.id==target.team)?.name??"ce club")+" ou n’est pas disponible.");
        }
        void CompleteExchange(Database db,TransferOffer o)
        {
            if(string.IsNullOrEmpty(o.exchange))return;var given=db.Find(o.exchange);if(given==null||given.team!=club)return;
            SettlePermanentDepartureGrowth(given);given.team=o.seller;var contract=Contract(db,given.id);if(contract!=null)contract.club=o.seller;
            AfterFinancialTermsChange(db,club,o.seller);life.players.RemoveAll(x=>x.id==given.id);SavePlayer(given);lineup=Select(db,club,tactic);
            DeadlineBreaking("deal",given.id,o.seller,"OFFICIEL · "+given.name+" part en échange.");
            Mail("Secrétariat","Échange confirmé",given.name+" rejoint "+(db.clubs.FirstOrDefault(c=>c.id==o.seller)?.name??"son nouveau club")+" dans le cadre de l’échange.",given.id,"transfer");
        }
    }
}
namespace Touchline.Core
{
    // Échanges, suite : indemnité attendue et complément en argent (affichés dans la négociation), offre d'un club de l'IA
    // pour un joueur listé du club géré avec un de ses joueurs en contrepartie, échanges entre clubs de l'IA sur les listes.
    // Les chiffres sont des cibles de conception.
    public partial class Career
    {
        public const int ExchangeOfferChance=30;              // % des offres hebdomadaires sur un joueur listé qui proposent un échange
        public const float ExchangeMaxCreditShare=.7f;        // part maximale du prix couverte par le joueur donné : il reste un complément en argent
        public const float SwapMaxComplementShare=.6f;        // échange entre clubs de l'IA : complément au plus à cette part du prix le plus élevé
        public const int ExchangeIncomingMaxSquad=30;         // le club géré ne reçoit pas de joueur en échange au-delà de cet effectif
        public const float ExchangeIncomingLevelGap=6;        // le joueur proposé est au plus à ce nombre de points sous le niveau du onze du club géré

        // Indemnité attendue par le club vendeur pour un transfert définitif (même règle que sa réponse à une offre).
        public long ExpectedTransferFee(Database db,PlayerData target)
        {
            if(target==null||target.team=="free"||target.team==club)return 0;
            long expected=(long)(target.value*1.05f);var l=ListingFor(target.id);if(l!=null&&!l.loan&&l.club==target.team)expected=Math.Min(expected,l.asking);return expected;
        }
        // Complément en argent à prévoir une fois le joueur donné déduit (0 si le joueur couvre tout).
        public long ExchangeComplement(Database db,PlayerData target,PlayerData given)=>Math.Max(0,ExpectedTransferFee(db,target)-(ExchangeAcceptable(db,given,target?.team)?(long)(given.value*ExchangeValueShare):0));
        // Joueurs du club géré que le club vendeur accepterait en échange, les plus chers d'abord.
        public System.Collections.Generic.List<PlayerData> ExchangeCandidates(Database db,string target,int limit)
        {
            var p=db.Find(target);if(p==null||p.team=="free"||p.team==club)return new System.Collections.Generic.List<PlayerData>();
            return db.Squad(club).Where(x=>x.id!=target&&ExchangeAcceptable(db,x,p.team)).OrderByDescending(x=>x.value).ThenBy(x=>x.id,StringComparer.Ordinal).Take(limit).ToList();
        }

        // ---- offre de vente avec échange : un club de l'IA propose un de ses joueurs plus un complément pour un joueur listé du club géré ----
        bool ProposeSaleExchange(Database db,TransferListing l,PlayerData p)
        {
            var mine=db.Squad(club);if(mine.Count>=ExchangeIncomingMaxSquad)return false;
            float level=ClubLevel(mine);var payrolls=ClubWeeklyPayrolls(db);string group=GroupOf(p);
            ClubData best=null;PlayerData offered=null;string reason=null;float bestScore=float.MinValue;long bestCredit=0;
            foreach(var buyer in db.clubs.Where(t=>t.id!=club&&t.playable&&t.annualRevenue>p.value*2).OrderBy(t=>t.id,StringComparer.Ordinal)){
                if(!payrolls.TryGetValue(buyer.id,out var payroll))continue;
                float interest=SaleBuyerInterest(db,p,buyer,payroll,out var need);if(interest<0)continue;
                var squad=db.Squad(buyer.id);if(squad.Count<=TransferListRules.MinSquadAfterListing)continue;
                var ranked=squad.OrderByDescending(x=>x.rating+x.development).ThenBy(x=>x.id,StringComparer.Ordinal).ToList();
                // Le club donne un joueur hors de ses quatorze meilleurs, d'un autre poste que celui qu'il vient chercher, utile au club géré.
                foreach(var q in ranked.Skip(TransferListRules.ProtectedRank)){
                    if(GroupOf(q)==group||q.age<ExchangeMinAge||q.age>31||q.unavailableDays>ExchangeMaxUnavailableDays||HasActiveLoan(q.id)||PlayingCareerEnded(q))continue;
                    if(q.rating+q.development<level-ExchangeIncomingLevelGap||squad.Count(x=>GroupOf(x)==GroupOf(q))<=TransferListRules.MinByGroup(GroupOf(q)))continue;
                    long credit=(long)(q.value*ExchangeValueShare);if(credit<=0||credit>l.asking*ExchangeMaxCreditShare)continue;
                    if(Payroll(db)+ReservedWages-p.wage+q.wage>Math.Max(WageBudget,Payroll(db)))continue;
                    try{ValidateNpcPayment(db,buyer.id,l.asking-credit);}catch(InvalidOperationException){continue;}
                    float score=interest+q.rating+q.development-level;if(score>bestScore){bestScore=score;best=buyer;offered=q;reason=need;bestCredit=credit;}
                }
            }
            if(best==null)return false;
            foreach(var expired in world.offers.Where(o=>o.player==p.id&&(o.status=="sale"||o.status=="sale-pending")&&o.due<life.day))expired.status="expired";
            long cash=l.asking-bestCredit;
            world.offers.Add(new TransferOffer{player=p.id,seller=best.id,destination=club,fee=cash,saleInitialFee=cash,saleReason=reason,status="sale",due=life.day+7,exchange=offered.id,exchangeCredit=bestCredit});
            Mail(best.name,"Offre avec échange pour "+p.name,ListingMoney(cash)+" et "+offered.name+" ("+offered.age+" ans, "+FootballPositions.Label(offered.positions?.FirstOrDefault()??offered.position)+", estimé "+ListingMoney(bestCredit)+") contre "+p.name+". Projet du club : "+reason+" Vous pouvez accepter, demander une offre tout en argent, négocier le complément ou refuser avant le "+Epoch.AddDays(life.day+7).ToString("dd/MM")+".",p.id,"transfer");
            return true;
        }
        public void ProposeSaleExchangeForTests(Database db,string player){var l=ListingFor(player);if(l==null||!ProposeSaleExchange(db,l,db.Find(player)))throw new InvalidOperationException("Aucun échange possible.");}
        void ValidateSaleExchange(Database db,TransferOffer o,PlayerData sold)
        {
            if(string.IsNullOrEmpty(o.exchange))return;var q=db.Find(o.exchange);
            if(q==null||q.team!=o.seller||HasActiveLoan(q.id)||PlayingCareerEnded(q))throw new InvalidOperationException("Le joueur proposé en échange n’est plus disponible. Demandez une offre tout en argent ou refusez.");
            if(Payroll(db)+ReservedWages-sold.wage+q.wage>Math.Max(WageBudget,Payroll(db)))throw new InvalidOperationException("Le salaire du joueur proposé en échange dépasse votre plafond salarial.");
        }
        // Le joueur donné par l'acheteur rejoint le club géré avec son contrat (un an au moins).
        void CompleteSaleExchange(Database db,TransferOffer o)
        {
            if(string.IsNullOrEmpty(o.exchange))return;var q=db.Find(o.exchange);if(q==null||q.team!=o.seller)return;
            SettlePermanentDepartureGrowth(q);q.team=club;var c=Contract(db,q.id);
            c.club=club;c.joined=life.day;c.parent=null;c.aiRelease=false;c.role="rotation";c.playingTime=new PlayingTimeUsage{club=club};c.appearancesAtSigning=0;
            c.until=Math.Max(c.until,DayOf(new DateTime(Date.Year+1,6,30)));
            if(!life.players.Any(x=>x.id==q.id))life.players.Add(new PlayerLife{id=q.id,fitness=q.fitness,morale=q.morale});
            SavePlayer(q);var listing=ListingFor(q.id);if(listing!=null){listing.status=1;listing.buyer=club;listingVersion++;}
            Mail("Secrétariat","Échange confirmé",q.name+" arrive en échange, avec son contrat en cours ("+ListingMoney(MonthlySalary(q.wage))+" par mois).",q.id,"transfer");
        }
        // Le club géré préfère de l'argent : l'acheteur paie tout, s'il le peut.
        public void RequestCashSale(Database db,TransferOffer o)
        {
            ValidateSale(db,o);if(string.IsNullOrEmpty(o.exchange))throw new InvalidOperationException("Cette offre est déjà tout en argent.");
            long cash=o.fee+o.exchangeCredit;string buyer=db.clubs.First(t=>t.id==o.seller).name;
            try{ValidateNpcPayment(db,o.seller,cash);}catch(InvalidOperationException){throw new InvalidOperationException(buyer+" ne peut pas payer "+ListingMoney(cash)+" en argent : l’échange est sa seule proposition.");}
            o.exchange=null;o.exchangeCredit=0;o.fee=cash;o.saleInitialFee=cash;
            Mail(buyer,"Offre tout en argent",ListingMoney(cash)+" pour "+db.Find(o.player).name+", sans joueur en échange. L’échéance de l’offre ne change pas.",o.player,"transfer");
        }

        // ---- échange entre clubs de l'IA : un acheteur sans le budget donne un de ses joueurs listés que le vendeur recherche ----
        void TrySwapListing(Database db,ListingWorld w,TransferListing l,PlayerData p)
        {
            if(!w.accounts.TryGetValue(l.club,out var sellerAccount)||!w.teams.TryGetValue(l.club,out var seller)||ManagedClub(l.club))return;
            TransferListing bestListing=null;PlayerData bestGiven=null;string bestBuyer=null;float bestScore=float.MinValue;
            foreach(var id in SampleBuyers(w,p,l.club,24)){
                if(!w.teams.TryGetValue(id,out var buyer)||!w.accounts.TryGetValue(id,out var payer)||payer.operatingDebt>0||!BuyerNeeds(w,id,p))continue;
                foreach(var other in world.transferListings){
                    if(!other.Active||other.loan||other.human||other.club!=id)continue;
                    var q=db.Find(other.player);if(q==null||q.team!=id||w.busy.Contains(q.id)||w.loanContracts.Contains(q.id)||GroupOf(q)==GroupOf(p)||!BuyerNeeds(w,l.club,q))continue;
                    long complement=l.asking-other.asking;   // positif : l'acheteur ajoute de l'argent ; négatif : le vendeur en rend
                    if(Math.Abs(complement)>Math.Max(l.asking,other.asking)*SwapMaxComplementShare)continue;
                    long agentIn=ContractModel.AgentFee(p.wage,AiContractYears(p.age),p.rating,false),agentOut=ContractModel.AgentFee(q.wage,AiContractYears(q.age),q.rating,false);
                    if(SwapRoom(w,buyer,payer)<Math.Max(0,complement)+agentIn||SwapRoom(w,seller,sellerAccount)<Math.Max(0,-complement)+agentOut)continue;
                    if(w.weeklyWages.GetValueOrDefault(id)-q.wage+p.wage*1.1>WageRoomCeiling(buyer)||w.weeklyWages.GetValueOrDefault(l.club)-p.wage+q.wage*1.1>WageRoomCeiling(seller))continue;
                    float score=-Math.Abs(complement)/(float)Math.Max(1,l.asking)+MixedIdentity("swap/"+p.id+"/"+q.id+"/"+life.day)%100/1000f;
                    if(score>bestScore){bestScore=score;bestListing=other;bestGiven=q;bestBuyer=id;}
                }
            }
            if(bestListing==null)return;
            string sellerId=l.club;int before=world.aiTransfers.Count;
            ExecuteListedSale(db,w,l,p,bestBuyer);ExecuteListedSale(db,w,bestListing,bestGiven,sellerId);
            if(world.aiTransfers.Count>=before+2){world.aiTransfers[before].swap=bestGiven.id;world.aiTransfers[before+1].swap=p.id;}
            StatsFor(l.window).swaps++;listingEvent?.Invoke("swap",l);
        }
        // Argent qu'un club de l'IA peut engager aujourd'hui (même enveloppe qu'un achat sur la liste).
        long SwapRoom(ListingWorld w,ClubData team,AiClubAccount account)
        {
            float ambition=AiAmbition(team.id);
            return Math.Min((long)(team.annualRevenue*(AiTransferShareMin+AiTransferShareRange*ambition)),account.cash-(long)(team.annualRevenue*(AiCashReserveMax-AiCashReserveRange*ambition))-w.committed.GetValueOrDefault(team.id));
        }
    }
}
namespace Touchline.Core
{
    public partial class Career
    {
        // Essaie un échange entre clubs de l'IA pour un dossier (tests).
        public bool SwapListingForTests(Database db,string player){var l=ListingFor(player);if(l==null)return false;int before=world.aiTransfers.Count;TrySwapListing(db,ListingContext(db,true),l,db.Find(player));return world.aiTransfers.Count>before;}
    }
}
