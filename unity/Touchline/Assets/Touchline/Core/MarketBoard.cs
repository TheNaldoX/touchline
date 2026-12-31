using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Tableau du marché (Recrutement > Listes) : toutes les listes de transferts et de prêts, club géré et clubs de l'IA,
    // avec filtres à choix fixes (aucun nombre à saisir), mouvements conclus de la saison et prêts du club géré. Lecture seule.
    public sealed class MarketBoardFilter
    {
        public const string All="Tous",Sales="À vendre",Loans="En prêt",MyLeague="Mon championnat",InBudget="Dans mon budget",MyClub="Mon club";
        public static readonly string[] Groups={All,"Gardiens","Défenseurs","Milieux","Attaquants"};
        public static readonly string[] Ages={All,"21 ans et moins","24 ans et moins","29 ans et moins","30 ans et plus"};
        public static readonly string[] Prices={All,InBudget,"1 M€ et moins","5 M€ et moins","20 M€ et moins"};
        public static readonly string[] Orders={"Prix","Valeur","Âge","Récents"};
        public static readonly string[] MoveKinds={All,"Transferts","Prêts"};
        public static readonly string[] MoveScopes={All,MyLeague,MyClub};
        public string kind=Sales,group=All,age=All,price=All,league=All,order="Prix",search="";
        public int reason;                               // TransferListRules.Reason*, 0 = tous les motifs
        public static string GroupCode(string label)=>label=="Gardiens"?"GK":label=="Défenseurs"?"DF":label=="Milieux"?"MF":label=="Attaquants"?"FW":null;
        public static bool AgeFits(string label,int age)=>label=="21 ans et moins"?age<=21:label=="24 ans et moins"?age<=24:label=="29 ans et moins"?age<=29:label=="30 ans et plus"?age>=30:true;
        public static long PriceCap(string label)=>label=="1 M€ et moins"?1000000:label=="5 M€ et moins"?5000000:label=="20 M€ et moins"?20000000:-1;
        public int ActiveCount=>new[]{group!=All,age!=All,price!=All,league!=All,reason!=0,!string.IsNullOrWhiteSpace(search)}.Count(x=>x);
        public void Reset(){group=age=price=league=All;reason=0;search="";}
    }
    public sealed class MarketBoardRow
    {
        public TransferListing listing;public PlayerData player;
        public string clubName,leagueId,terms,reason;
        public long price;                               // prix demandé, ou indemnité de prêt
        public bool mine,affordable;
    }
    public sealed class MarketMove
    {
        public string player,name,from,to,swap;public bool loan,mine;public long fee;public int day,until;   // swap : nom du joueur échangé (fee = complément en argent pour le club géré, valeur convenue entre clubs de l'IA)
    }
    public sealed class LoanBookRow
    {
        public Employment contract;public PlayerData player;public bool incoming,canRecall,canBuy,clauseBroken;
        public string otherClub,clause;
    }
    public partial class Career
    {
        // Conditions affichées d'un dossier : prix pour un transfert ; fin, part de salaire, clauses pour un prêt.
        public static string MarketBoardTerms(TransferListing l)
        {
            if(l==null)return "";
            if(!l.loan)return ListingMoney(l.asking);
            var parts=new List<string>{"jusqu’au "+Epoch.AddDays(l.loanEndDay).ToString("dd/MM/yyyy"),l.wagePercent+" % du salaire à payer"};
            if(l.asking>0)parts.Add("frais "+ListingMoney(l.asking));
            if(l.optionFee>0)parts.Add("option "+ListingMoney(l.optionFee));else if(l.obligationFee>0)parts.Add("obligation "+ListingMoney(l.obligationFee));
            if(l.minutes>0)parts.Add(LoanClauses.Short(l.minutes));
            return string.Join(" · ",parts);
        }
        // Nombre de dossiers actifs par type, tous clubs confondus.
        public (int sales,int loans,int mine) MarketBoardCounts()
        {
            int sales=0,loans=0,mine=0;foreach(var l in ActiveListings()){if(l.loan)loans++;else sales++;if(l.club==club)mine++;}return (sales,loans,mine);
        }
        // Dossiers actifs filtrés et triés ; total = nombre de dossiers avant la coupe à `limit`.
        public List<MarketBoardRow> MarketBoard(Database db,MarketBoardFilter f,int limit,out int total)
        {
            f??=new MarketBoardFilter();var rows=new List<MarketBoardRow>();total=0;if(world==null||db==null)return rows;
            var clubs=db.clubs.ToDictionary(c=>c.id);string myLeague=clubs.TryGetValue(club??"",out var me)?me.league:null;
            string group=MarketBoardFilter.GroupCode(f.group);long cap=f.price==MarketBoardFilter.InBudget?TransferBudget:MarketBoardFilter.PriceCap(f.price);
            string search=f.search?.Trim();long budget=TransferBudget;
            foreach(var l in ActiveListings(f.kind==MarketBoardFilter.Loans?true:f.kind==MarketBoardFilter.Sales?false:(bool?)null)){
                var p=db.Find(l.player);if(p==null||p.team!=l.club||!clubs.TryGetValue(l.club,out var owner))continue;
                if(group!=null&&GroupOf(p)!=group||!MarketBoardFilter.AgeFits(f.age,p.age)||f.reason!=0&&l.reason!=f.reason)continue;
                if(f.league==MarketBoardFilter.MyLeague?owner.league!=myLeague:f.league!=MarketBoardFilter.All&&owner.league!=f.league)continue;
                if(cap>=0&&l.asking>cap)continue;
                if(!string.IsNullOrEmpty(search)&&p.name.IndexOf(search,StringComparison.OrdinalIgnoreCase)<0&&owner.name.IndexOf(search,StringComparison.OrdinalIgnoreCase)<0)continue;
                rows.Add(new MarketBoardRow{listing=l,player=p,clubName=owner.name,leagueId=owner.league,terms=MarketBoardTerms(l),reason=TransferListRules.ReasonLabel(l.reason),price=l.asking,mine=l.club==club,affordable=l.asking<=budget});
            }
            total=rows.Count;IOrderedEnumerable<MarketBoardRow> ordered=
                f.order=="Valeur"?rows.OrderByDescending(r=>r.player.value):f.order=="Âge"?rows.OrderBy(r=>r.player.age):f.order=="Récents"?rows.OrderByDescending(r=>r.listing.listedDay):rows.OrderByDescending(r=>r.price);
            return ordered.ThenBy(r=>r.player.id,StringComparer.Ordinal).Take(Math.Max(1,limit)).ToList();
        }
        // Championnats qui ont au moins un dossier actif (pour le filtre).
        public List<string> MarketBoardLeagues(Database db)
        {
            var clubs=db.clubs.ToDictionary(c=>c.id,c=>c.league);var set=new HashSet<string>();
            foreach(var l in ActiveListings())if(clubs.TryGetValue(l.club,out var league)&&league!=null)set.Add(league);
            return set.OrderBy(id=>CompetitionName(db,id),StringComparer.Ordinal).ToList();
        }
        int MarketSeasonStart=>DayOf(new DateTime(world.year,6,15));
        // Mouvements de la saison en cours : transferts entre clubs de l'IA, transferts du club géré, prêts en cours. Du plus récent au plus ancien.
        public List<MarketMove> MarketMoves(Database db,string scope,string kind,int limit,out int total)
        {
            var moves=new List<MarketMove>();total=0;if(world==null||db==null)return moves;
            var clubs=db.clubs.ToDictionary(c=>c.id);string myLeague=clubs.TryGetValue(club??"",out var me)?me.league:null;int start=MarketSeasonStart;
            bool wantLoans=kind!="Transferts",wantSales=kind!="Prêts";
            void Add(string player,string from,string to,bool loan,long fee,int day,int until,string swap=null)
            {
                var p=db.Find(player);if(p==null||from==null||to==null)return;bool mine=from==club||to==club;
                if(scope==MarketBoardFilter.MyClub&&!mine)return;
                if(scope==MarketBoardFilter.MyLeague&&!(clubs.TryGetValue(from,out var a)&&a.league==myLeague||clubs.TryGetValue(to,out var b)&&b.league==myLeague))return;
                moves.Add(new MarketMove{player=player,name=p.name,from=from,to=to,loan=loan,fee=fee,day=day,until=until,mine=mine,swap=string.IsNullOrEmpty(swap)?null:db.Find(swap)?.name});
            }
            if(wantSales){
                foreach(var t in world.aiTransfers??new List<AiTransferRecord>())if(t.year==world.year)Add(t.player,t.seller,t.buyer,false,t.fee,t.day,0,t.swap);
                foreach(var o in world.offers??new List<TransferOffer>()){
                    if(o.due<start||o.renewal||o.loan)continue;
                    if(o.status=="signed"&&o.seller!="free"&&o.seller!=club)Add(o.player,o.seller,club,false,o.fee,o.due,0,o.exchange);
                    else if(o.status=="sold")Add(o.player,club,o.seller,false,o.fee,o.due,0,o.exchange);
                }
            }
            if(wantLoans)foreach(var c in world.contracts)if(c.IsLoan&&c.loanUntil>=life.day)Add(c.player,c.parent,c.club,true,0,c.joined>0&&c.parent!=club&&c.club==club?c.joined:0,c.loanUntil);
            total=moves.Count;
            return moves.OrderByDescending(m=>m.mine).ThenByDescending(m=>m.day).ThenByDescending(m=>m.fee).ThenBy(m=>m.player,StringComparer.Ordinal).Take(Math.Max(1,limit)).ToList();
        }
        // Prêts du club géré, entrants puis sortants, avec ce que le contrat permet aujourd'hui.
        public List<LoanBookRow> LoanBook(Database db)
        {
            var rows=new List<LoanBookRow>();if(world?.contracts==null)return rows;
            foreach(var c in world.contracts.Where(c=>c.IsLoan&&(c.club==club||c.parent==club)).OrderBy(c=>c.loanUntil).ThenBy(c=>c.player,StringComparer.Ordinal)){
                var p=db.Find(c.player);if(p==null||p.team!=c.club)continue;bool incoming=c.club==club;int minutes=c.terms?.minutesClause??0;
                var row=new LoanBookRow{contract=c,player=p,incoming=incoming,otherClub=incoming?c.parent:c.club,canRecall=!incoming&&LoanRecallAllowed(c),canBuy=incoming&&c.terms?.optionFee>0&&c.loanUntil>=life.day};
                if(minutes<=0)row.clause="Aucune clause de temps de jeu";
                else if(incoming){
                    var s=BorrowedClauseStatus(c);row.clauseBroken=!s.respected;
                    row.clause=LoanClauses.Label(minutes)+" · "+(s.judged?s.appearances+" match(s) joué(s) sur "+s.matches+", "+s.required+" attendu(s)":"jugée après "+LoanClauses.MinMatches+" matchs officiels ("+s.matches+" joués)");
                }else{row.clauseBroken=c.clauseBreached;row.clause=LoanClauses.Label(minutes)+" · "+(c.clauseBreached?"non respectée : salaire payé en entier par le club d’accueil":"respectée à ce jour");}
                rows.Add(row);
            }
            return rows.OrderByDescending(r=>r.incoming).ToList();
        }
        // Demande de prêt aux conditions de la liste, en une touche : le club prêteur les accepte telles qu'il les a affichées.
        public void RequestListedLoan(Database db,string player)
        {
            var l=ListingFor(player);var p=db.Find(player);if(l==null||!l.loan||p==null||l.club==club)throw new InvalidOperationException("Ce joueur n’est plus proposé en prêt.");
            var terms=ListedLoanTerms(l);terms.recall=false;   // le droit de rappel du prêteur est ajouté à la signature (ApplyListedLoanClauses)
            if(terms.loanEndDay<life.day+28)throw new InvalidOperationException("Le prêt proposé est trop court pour être signé.");
            ProposeTransfer(db,player,l.asking,p.wage,1,l.minutes>=LoanClauses.Starter?"starter":"rotation",true,terms:terms);
        }
    }
}
