using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Jour de cloture du mercato (31 janvier, 1er septembre) : horloge heure par heure de 8 h a 23 h, offres de derniere minute pour les joueurs
    // du club, achats et ventes "de panique" des clubs IA, fil d'actualite. Le manager peut negocier jusqu'a 23 h (reponses a l'heure suivante).
    public partial class Career
    {
        public const int DeadlineOpeningHour=8,DeadlineClosingHour=23;   // heures
        public const int DeadlineMaxInbound=4;                            // offres de derniere minute par jour de cloture
        public const float DeadlineBuyPremium=1.25f,DeadlineSellDiscount=.85f;   // fraction de la valeur payee : achat de panique, vente forcee
        public const float DeadlineForcedSaleCash=.05f;                    // un club IA dont la tresorerie passe sous 5 % de ses recettes vend par necessite
        const float DeadlineInboundChance=.3f,DeadlineFailedDealChance=.2f,DeadlineSellShare=.35f;
        const int DeadlineTickerMax=60,DeadlineBuyersTried=6;

        // Dernier jour de la fenetre de transfert de la date courante (31 janvier ou 1er septembre), ou -1 hors fenetre.
        public int CloseDayOfWindow
        {
            get{if(life==null)return -1;var d=Date;
                if(d.Month==1)return DayOf(new DateTime(d.Year,1,31));
                if(d.Month==6&&d.Day>=15||d.Month==7||d.Month==8||d.Month==9&&d.Day==1)return DayOf(new DateTime(d.Year,9,1));
                return -1;}
        }
        public bool IsDeadlineDay=>life!=null&&CloseDayOfWindow==life.day;
        public DeadlineDayState DeadlineState=>MatchLife()?.deadline;
        public int DeadlineHourNow=>!IsDeadlineDay?-1:DeadlineState.day==life.day?DeadlineState.hour:DeadlineOpeningHour;
        public bool DeadlineClosed=>world!=null&&life!=null&&IsDeadlineDay&&DeadlineState.day==life.day&&DeadlineState.hour>=DeadlineClosingHour;
        public bool DeadlineLive=>IsDeadlineDay&&!DeadlineClosed;
        public IEnumerable<TickerItem> DeadlineTicker(int count)=>(DeadlineState?.ticker??new List<TickerItem>()).AsEnumerable().Reverse().Take(count);

        string DeadlineKey(int hour,string tag)=>"deadline/"+world.year+"/"+life.day+"/"+hour+"/"+tag;
        void Tick(string kind,string text,string player=null,string clubId=null)
        {
            var s=DeadlineState;s.ticker.Add(new TickerItem{day=life.day,hour=s.hour,kind=kind,text=text,player=player,club=clubId});
            if(s.ticker.Count>DeadlineTickerMax)s.ticker.RemoveRange(0,s.ticker.Count-DeadlineTickerMax);
        }
        // Appele par les ventes et signatures du club : une ligne du fil si on est le jour de cloture.
        void DeadlineBreaking(string kind,string player,string clubId,string text){if(IsDeadlineDay&&DeadlineState.day==life.day)Tick(kind,text,player,clubId);}

        // Ouverture du jour de cloture (tick quotidien).
        void DeadlineDay(Database db)
        {
            if(world==null||life==null||!IsDeadlineDay||DeadlineState.day==life.day)return;
            var s=DeadlineState;s.day=life.day;s.hour=DeadlineOpeningHour;s.offers=0;s.ticker.Clear();
            Tick("close","Dernier jour du mercato : clôture à "+DeadlineClosingHour+" h. Les affaires se concluent maintenant.");
            if(world.managerStatus=="employed")Mail("Directeur sportif","Jour de clôture du mercato","Le marché ferme à "+DeadlineClosingHour+" h. Avancez heure par heure depuis l’écran Mercato : des offres de dernière minute peuvent arriver, et vous pouvez négocier jusqu’à la fermeture. Les joueurs non inscrits à une liste ne joueront pas la compétition concernée.",null,"transfer");
        }
        public void DeadlineDayForTests(Database db)=>DeadlineDay(db);

        // Une heure de plus : reponses aux offres en attente, activite des clubs IA, offres de derniere minute, rumeurs.
        public void DeadlineStep(Database db)
        {
            OffPitch(allowSuspended:true,requireEmployment:false);
            if(!IsDeadlineDay)throw new InvalidOperationException("Ce n’est pas le jour de clôture du mercato.");
            DeadlineDay(db);if(DeadlineClosed)throw new InvalidOperationException("Le mercato est clos.");
            var s=DeadlineState;int hour=s.hour;
            ResolvePendingOffers(db);SaleNegotiationDay(db);
            DeadlineAiMoves(db,hour);
            if(world.managerStatus=="employed"){DeadlineInbound(db,hour);MediaDeadlineHour(db,hour);}
            s.hour=hour+1;
            if(s.hour>=DeadlineClosingHour){Tick("close","Le mercato est clos. Plus aucun transfert n’est possible.");
                if(world.managerStatus=="employed")Mail("Directeur sportif","Mercato clos","La fenêtre est fermée : "+s.ticker.Count(t=>t.kind=="buy"||t.kind=="sell")+" transferts de dernière minute entre autres clubs, "+s.offers+" offre(s) reçue(s) pour vos joueurs.",null,"transfer");}
        }
        // Finit la journee de cloture (clics sur "Continuer" sans suivre l'horloge).
        void DeadlineFinish(Database db)
        {
            if(world==null||life==null||!IsDeadlineDay)return;DeadlineDay(db);
            while(!DeadlineClosed)DeadlineStep(db);
        }
        public void DeadlineFinishForTests(Database db)=>DeadlineFinish(db);

        // ---- clubs IA ----
        void DeadlineAiMoves(Database db,int hour)
        {
            EnsureAiClubAccounts(db);
            int low=hour<13?0:hour<22?1:3,high=hour<13?1:hour<18?2:hour<22?3:5;   // activite croissante, ruee de la derniere heure
            int moves=low+(int)(MixedIdentity(DeadlineKey(hour,"n"))%(uint)(high-low+1));
            var accounts=world.aiAccounts.ToDictionary(a=>a.club);var teams=db.clubs.Where(t=>t.playable&&accounts.ContainsKey(t.id)&&(t.id!=club||world.managerStatus!="employed")).ToDictionary(t=>t.id);
            var counts=db.players.Where(p=>p.team!=null).GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.Count());
            var busy=new HashSet<string>(world.offers.Where(o=>o.status=="accepted"||o.status=="scheduled"||o.status=="pending"||o.status=="sale"||o.status=="sale-pending").Select(o=>o.player));
            var rich=teams.Values.Where(t=>AiAmbition(t.id)>.35f).OrderByDescending(t=>t.annualRevenue).ThenBy(t=>t.id,StringComparer.Ordinal).Take(80).ToList();
            for(int k=0;k<moves;k++){
                string key=DeadlineKey(hour,"m"+k);bool sell=MixedIdentity(key+"/kind")%100<DeadlineSellShare*100;
                bool done=sell?PanicSell(db,key,rich,teams,accounts,counts,busy):PanicBuy(db,key,rich,teams,accounts,counts,busy);
                if(!done&&MixedIdentity(key+"/fail")%100<DeadlineFailedDealChance*100&&rich.Count>0){
                    var b=rich[(int)(MixedIdentity(key+"/fb")%(uint)rich.Count)];Tick("sell",b.name+" ne parvient pas à boucler son dossier à temps : la fax ne passe pas.",null,b.id);}
            }
        }
        bool PanicBuy(Database db,string key,List<ClubData> rich,Dictionary<string,ClubData> teams,Dictionary<string,AiClubAccount> accounts,Dictionary<string,int> counts,HashSet<string> busy)
        {
            foreach(var buyer in rich.OrderBy(t=>MixedIdentity(key+"/buyer/"+t.id)).Take(DeadlineBuyersTried)){
                var payer=accounts[buyer.id];long room=payer.cash-buyer.annualRevenue/4-AiCommitted(buyer.id);if(room<=0)continue;
                float level=AiStrength(db,buyer.id);PlayerData pick=null;uint best=uint.MaxValue;
                foreach(var p in db.players){
                    if(p.team==buyer.id||p.age<18||!teams.ContainsKey(p.team??"")||busy.Contains(p.id)||counts.GetValueOrDefault(p.team)<=AiClauseMinSquad)continue;
                    float seen=p.rating+p.development;if(seen<level-1||seen>level+7||p.value*DeadlineBuyPremium+p.wage*4.4>room)continue;
                    uint h=MixedIdentity(key+"/p/"+p.id);if(h<best&&!HasActiveLoan(p.id)){best=h;pick=p;}
                }
                if(pick==null)continue;
                if(DeadlineAiTransfer(db,pick,buyer,(long)(pick.value*DeadlineBuyPremium),accounts,counts,busy,"Achat de dernière minute IA")){
                    Tick("buy","OFFICIEL · "+buyer.name+" boucle "+pick.name+" au buzzer ("+(long)(pick.value*DeadlineBuyPremium)/1000+" k€).",pick.id,buyer.id);return true;}
            }
            return false;
        }
        bool PanicSell(Database db,string key,List<ClubData> rich,Dictionary<string,ClubData> teams,Dictionary<string,AiClubAccount> accounts,Dictionary<string,int> counts,HashSet<string> busy)
        {
            var strained=teams.Values.Where(t=>accounts[t.id].cash<t.annualRevenue*DeadlineForcedSaleCash&&counts.GetValueOrDefault(t.id)>AiClauseMinSquad+1)
                .OrderBy(t=>(float)accounts[t.id].cash/Math.Max(1,t.annualRevenue)).ThenBy(t=>t.id,StringComparer.Ordinal).Take(5).ToList();
            if(strained.Count==0)return false;
            var seller=strained[(int)(MixedIdentity(key+"/seller")%(uint)strained.Count)];
            var star=db.Squad(seller.id).Where(p=>p.age>=18&&!busy.Contains(p.id)&&!HasActiveLoan(p.id)).OrderByDescending(p=>p.value).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault();
            if(star==null)return false;long fee=(long)(star.value*DeadlineSellDiscount);
            foreach(var buyer in rich.Where(t=>t.id!=seller.id).OrderBy(t=>MixedIdentity(key+"/sbuyer/"+t.id)).Take(DeadlineBuyersTried)){
                if(star.rating+star.development<AiStrength(db,buyer.id)-2)continue;
                if(DeadlineAiTransfer(db,star,buyer,fee,accounts,counts,busy,"Vente forcée IA")){
                    Tick("sell","OFFICIEL · "+seller.name+", pris à la gorge financièrement, cède "+star.name+" à "+buyer.name+" ("+fee/1000+" k€).",star.id,seller.id);return true;}
            }
            return false;
        }
        // Meme ecritures qu'une clause liberatoire IA : comptes des deux clubs, contrat, historique de transferts.
        bool DeadlineAiTransfer(Database db,PlayerData p,ClubData buyer,long fee,Dictionary<string,AiClubAccount> accounts,Dictionary<string,int> counts,HashSet<string> busy,string label)
        {
            string from=p.team;if(!accounts.TryGetValue(buyer.id,out var payer)||!accounts.TryGetValue(from,out var receiver))return false;
            long wage=Math.Max(p.wage,(long)(p.wage*1.15)),agent=ContractModel.AgentFee(wage,3,p.rating,false);
            if(payer.cash-buyer.annualRevenue/4-AiCommitted(buyer.id)<fee+agent)return false;
            AiEntry(payer,-fee,label+" · "+p.name);AiEntry(receiver,fee,label+" · vente de "+p.name);AiEntry(payer,-agent,"Honoraires agent IA · "+p.name);
            SettlePermanentDepartureGrowth(p);var c=Contract(db,p.id);p.team=buyer.id;p.wage=wage;c.club=buyer.id;c.wage=wage;c.until=life.day+365*3;c.joined=life.day;c.releaseClause=(long)(p.value*2);c.estimated=true;c.parent=null;
            counts[from]=counts.GetValueOrDefault(from)-1;counts[buyer.id]=counts.GetValueOrDefault(buyer.id)+1;busy.Add(p.id);SavePlayer(p);
            world.aiTransfers.Add(new AiTransferRecord{day=life.day,player=p.id,buyer=buyer.id,seller=from,year=world.year,fee=fee,agentFee=agent,wage=wage});AiDepth().agentFeesPaid+=agent;
            return true;
        }

        // ---- offres de derniere minute pour les joueurs du club ----
        void DeadlineInbound(Database db,int hour)
        {
            var s=DeadlineState;if(hour<10||s.offers>=DeadlineMaxInbound||MixedIdentity(DeadlineKey(hour,"in"))%100>=DeadlineInboundChance*100)return;
            var squad=db.Squad(club);if(squad.Count<=19)return;float median=squad.OrderBy(p=>p.rating).ElementAt(squad.Count/2).rating;
            var p=squad.Where(x=>x.rating>=median&&x.age>=18&&!HasActiveLoan(x.id)&&!PlayingCareerEnded(x)&&!world.offers.Any(o=>o.player==x.id&&(o.status=="sale"||o.status=="sale-pending")&&o.due>=life.day))
                .OrderBy(x=>MixedIdentity(DeadlineKey(hour,"inp/"+x.id))).FirstOrDefault();if(p==null)return;
            EnsureFinancialAccounts(db);var payrolls=ClubWeeklyPayrolls(db);ClubData buyer=null;string reason=null;float bestInterest=-1;long maximumQuote=(long)(p.value*1.5);
            foreach(var candidate in db.clubs.Where(t=>t.id!=club&&t.annualRevenue>p.value*5).OrderBy(t=>t.id,StringComparer.Ordinal)){
                float interest=SaleBuyerInterest(db,p,candidate,payrolls[candidate.id],out var need);if(interest<=bestInterest)continue;
                try{ValidateNpcPayment(db,candidate.id,maximumQuote);}catch(InvalidOperationException){continue;}
                buyer=candidate;reason=need;bestInterest=interest;
            }
            if(buyer==null)return;
            long fee=Math.Max((long)(p.value*(1f+MixedIdentity(DeadlineKey(hour,"fee"))%400/1000f)),MinimumSaleFee(db,p.id,buyer.id));   // 100 a 140 % de la valeur : prime d'urgence
            world.offers.Add(new TransferOffer{player=p.id,seller=buyer.id,destination=club,fee=fee,saleInitialFee=fee,saleReason=reason,status="sale",due=life.day});s.offers++;
            Mail(buyer.name,"Offre de dernière minute pour "+p.name,fee.ToString("N0")+" € proposés, valable jusqu’à la clôture à "+DeadlineClosingHour+" h. Projet : "+reason+" Vous pouvez accepter, négocier (réponse à l’heure suivante) ou refuser.",p.id,"transfer");
            Tick("offer","Dernière minute : "+buyer.name+" dépose une offre de "+fee/1000+" k€ pour "+p.name+".",p.id,buyer.id);
        }
    }
}
