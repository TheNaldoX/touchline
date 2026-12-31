using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Liste des transferts et liste des prêts des clubs (voir docs/IA_TRANSFERTS.md). Les chiffres sont des cibles de conception, pas des données réelles.
    [Serializable] public class TransferListing
    {
        public string player,club,window;                     // club propriétaire ; fenêtre ("2026-E" été, "2027-J" janvier)
        public bool loan,human;                                // prêt plutôt que transfert ; placé par le joueur sur son propre club
        public int reason,status;                              // TransferListRules.Reason*, 0 actif 1 vendu 2 prêté 3 retiré 4 expiré 5 parti ailleurs
        public int listedDay,until,cuts,lastCutDay;            // jour de mise en liste, dernier jour de validité, baisses de prix
        public long value,asking;                              // valeur de marché à la mise en liste, prix demandé (indemnité de prêt pour un prêt)
        public int loanEndDay,wagePercent;                     // prêt : fin et part du salaire payée par le club d'accueil
        public int minutes;                                    // prêt : minutes par match attendues par le club prêteur (0 = sans exigence)
        public long optionFee,obligationFee;                   // prêt : option d'achat, obligation d'achat (0 = aucune)
        public string buyer;                                   // club preneur une fois conclu
        public bool Active=>status==0;
    }
    [Serializable] public class ListingWindowStats
    {
        public string window;
        public int saleListed,loanListed,sold,loaned,expired,withdrawn,elsewhere,cuts,optionsTaken,humanListed,recalled,swaps;
        public int[] reasons=new int[12];
    }
    public sealed class ListingSuggestion { public string player,reasonLabel;public bool loan;public int reason;public long asking;public int loanEndDay,wagePercent;public long optionFee,obligationFee; }

    public static class TransferListRules
    {
        // Cibles de conception : le plafond par club et par fenêtre vient d'une règle simple (quelques joueurs, jamais l'effectif).
        public const int MaxSalePerClubWindow=3,MaxLoanPerClubWindow=2,MinSquadAfterListing=22,ProtectedRank=14,StarRanks=5;
        public const int ReasonSurplus=1,ReasonVeteran=2,ReasonContract=3,ReasonUnhappy=4,ReasonFinance=5,ReasonOverpaid=6,ReasonYouth=7,ReasonRhythm=8,ReasonDepth=9,ReasonHuman=10;
        public const float WindowSaleShare=.9f;                 // part cible de listés dont le dossier est examiné par des acheteurs dans la fenêtre (la vente exige en plus un besoin, un budget et une place)
        public const int CutEveryDays=14,PanicDays=7,StageDays=5,MarketEveryDays=3;
        public const float CutStep=.93f,CutFloor=.3f;           // baisse de prix toutes les deux semaines, plancher en part de la valeur
        public static string ReasonLabel(int reason)
        {
            switch(reason){
                case ReasonSurplus:return "Surnombre à son poste";case ReasonVeteran:return "Fin de carrière, salaire élevé";case ReasonContract:return "Contrat court, pas de prolongation";
                case ReasonUnhappy:return "Peu de temps de jeu, demande à partir";case ReasonFinance:return "Équilibre financier du club";case ReasonOverpaid:return "Coût élevé par rapport à son utilité";
                case ReasonYouth:return "Jeune à fort potentiel qui ne joue pas";case ReasonRhythm:return "Retour de blessure : besoin de rythme";case ReasonDepth:return "Joueur moyen en surnombre";
                case ReasonHuman:return "Décision de l’entraîneur";default:return "";
            }
        }
        public static int MaxByGroup(string group)=>group=="GK"?4:group=="DF"?10:group=="MF"?10:7;
        public static int MinByGroup(string group)=>group=="GK"?Career.AiMinKeepers:group=="DF"?Career.AiMinDefenders:group=="MF"?Career.AiMinMidfielders:Career.AiMinForwards;
        public static int Slots(string group)=>group=="GK"?1:group=="DF"?4:group=="MF"?3:3;   // places dans le onze de base
        // Prix demandé : valeur de marché, remise pour contrat court, âge, salaire lourd, club sous contrainte ; prime ou remise selon la demande (-1..1).
        public static long AskingPrice(long value,int age,int daysLeft,long weeklyWage,bool distress,float demand)
        {
            double f=1,months=Math.Max(0,daysLeft)/30.0;
            if(months<12)f*=.35+.55*months/12;else if(months<24)f*=.9+.1*(months-12)/12;
            if(age>=33)f*=.7;else if(age>=31)f*=.85;else if(age>=29)f*=.95;
            if(weeklyWage*52>value*.5)f*=.88;
            if(distress)f*=.92;
            f*=1+.1*Math.Max(-.5,Math.Min(1,demand));
            return Math.Max(25000,(long)(value*Math.Max(CutFloor,f)));
        }
        public static long CutPrice(long asking,long value)=>Math.Max(Math.Max(25000,(long)(value*CutFloor)),(long)(asking*CutStep));
    }

    public partial class Career
    {
        [NonSerialized] public Action<string,TransferListing> listingEvent;     // "listed", "sold", "loaned", "expired", "withdrawn", "elsewhere", "option" : tests et SeasonSim
        [NonSerialized] Dictionary<string,TransferListing> listingIndex;[NonSerialized] int listingIndexCount=-1,listingIndexVersion;[NonSerialized] List<TransferListing> listingIndexSource;
        [NonSerialized] ListingWorld listingCache;
        int listingVersion;

        sealed class ListingWorld
        {
            public int builtDay;public PlayerData[] source;
            public Dictionary<string,List<PlayerData>> squads;public Dictionary<string,ClubData> teams;public Dictionary<string,AiClubAccount> accounts;
            public Dictionary<string,long> weeklyWages,committed;public Dictionary<string,float> level;
            public HashSet<string> busy,loanContracts;public HashSet<string> managed;
            public (float level,string club)[] byLevel;
            public Dictionary<string,Employment> contractOf;public Dictionary<string,int> recoveredDay;public Dictionary<string,(int count,float cutoff)> needs=new Dictionary<string,(int,float)>();
        }
        sealed class ListPick { public PlayerData p;public int reason,priority;public bool loan; }

        // ---- lecture (interface, filtres, tests) ----
        void RebuildListingIndex()
        {
            var list=world?.transferListings;listingIndex=new Dictionary<string,TransferListing>(StringComparer.Ordinal);listingIndexSource=list;listingIndexVersion=listingVersion;listingIndexCount=list?.Count??0;
            if(list!=null)foreach(var l in list)if(l.player!=null)listingIndex[l.player]=l;   // le plus récent gagne ; ListingFor ne rend que les actifs
        }
        public TransferListing ListingFor(string player)
        {
            if(world?.transferListings==null||player==null)return null;
            if(listingIndex==null||!ReferenceEquals(listingIndexSource,world.transferListings)||listingIndexCount!=world.transferListings.Count)RebuildListingIndex();
            return listingIndex.TryGetValue(player,out var l)&&l.Active?l:null;
        }
        public IEnumerable<TransferListing> ActiveListings(bool? loan=null)=>(world?.transferListings??new List<TransferListing>()).Where(l=>l.Active&&(loan==null||l.loan==loan.Value));
        public bool IsTransferListed(string player){var l=ListingFor(player);return l!=null&&!l.loan;}
        public bool IsLoanListed(string player){var l=ListingFor(player);return l!=null&&l.loan;}
        // Étiquette courte pour une ligne ou une fiche : « Transférable · 4,2 M€ » ou « Prêt possible · jusqu’au 15/06 · option 8 M€ ».
        public string ListingLabel(string player)
        {
            var l=ListingFor(player);if(l==null)return null;
            if(!l.loan)return "Transférable · "+ListingMoney(l.asking);
            string text="Prêt possible · jusqu’au "+Epoch.AddDays(l.loanEndDay).ToString("dd/MM/yyyy");
            if(l.wagePercent<100)text+=" · "+l.wagePercent+" % du salaire pour l’accueil";
            if(l.asking>0)text+=" · frais "+ListingMoney(l.asking);
            if(l.optionFee>0)text+=" · option "+ListingMoney(l.optionFee);else if(l.obligationFee>0)text+=" · obligation "+ListingMoney(l.obligationFee);
            if(l.minutes>0)text+=" · "+LoanClauses.Short(l.minutes);
            return text;
        }
        // Version courte pour une ligne de liste.
        public string ListingShort(string player){var l=ListingFor(player);if(l==null)return null;return l.loan?"Prêt possible":"Transférable "+ListingMoney(l.asking);}
        public string ListingReasonLabel(string player){var l=ListingFor(player);return l==null?null:TransferListRules.ReasonLabel(l.reason);}
        static string ListingMoney(long v)=>v>=1000000?(v/1000000.0).ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))+" M€":v>=1000?(v/1000)+" k€":v+" €";
        public List<ListingWindowStats> ListingStats=>world?.listingStats;
        ListingWindowStats StatsFor(string window)
        {
            world.listingStats??=new List<ListingWindowStats>();var s=world.listingStats.FirstOrDefault(x=>x.window==window);
            if(s==null){s=new ListingWindowStats{window=window};world.listingStats.Add(s);if(world.listingStats.Count>12)world.listingStats.RemoveAt(0);}
            if(s.reasons==null||s.reasons.Length<12)s.reasons=new int[12];return s;
        }

        // ---- fenêtres ----
        string ListingWindowKey()=>Date.Year+(Date.Month==1?"-J":"-E");
        int ListingWindowStart()=>Date.Month==1?DayOf(new DateTime(Date.Year,1,1)):DayOf(new DateTime(Date.Year,6,15));
        string ListingStageToday()
        {
            if(WindowOpen){
                int start=ListingWindowStart(),close=WindowCloseDay;string key=ListingWindowKey();
                if(close-life.day<TransferListRules.PanicDays)return key+"/panic";
                if(life.day>=start+(close-start)/2)return key+"/mid";
                return key+"/open";
            }
            return Date.Day<=TransferListRules.StageDays&&(Date.Month==3||Date.Month==10)?Date.Year+"-"+Date.Month+"/contract":null;
        }
        void TransferListDay(Database db)
        {
            if(world==null||life==null)return;
            world.transferListings??=new List<TransferListing>();world.listingDone??=new List<string>();
            CleanListings(db);
            var stage=ListingStageToday();
            // Une étape est étalée sur quelques jours (un cinquième des clubs par jour) pour ne pas figer un jour de jeu sur mobile.
            for(int slice=0;stage!=null&&slice<TransferListRules.StageDays;slice++){
                string key=stage+"#"+slice;if(world.listingDone.Contains(key))continue;
                world.listingDone.Add(key);if(world.listingDone.Count>60)world.listingDone.RemoveAt(0);RunListingStage(db,stage,slice);break;
            }
            if(WindowOpen){ListingMarketDay(db);if(life.day%7==0)HumanListingOffers(db);}
            if(life.day%7==3)AiLoanOptionWeek(db);
            LoanClauseDay(db);
        }

        public void ListingStageForTests(Database db,string stage){world.transferListings??=new List<TransferListing>();world.listingDone??=new List<string>();RunListingStage(db,stage);}
        public void ListingMarketForTests(Database db){ListingMarketDay(db);}
        public void TransferListDayForTests(Database db)=>TransferListDay(db);
        // ---- ménage : joueur parti, retraité, échéance atteinte ----
        void CleanListings(Database db)
        {
            var list=world.transferListings;if(list.Count==0)return;bool changed=false;
            foreach(var l in list){
                if(!l.Active)continue;var p=db.Find(l.player);string end=null;int status=0;
                if(p==null||p.team=="retired"){end="withdrawn";status=3;}
                else if(p.team!=l.club){end=p.team=="free"?"withdrawn":"elsewhere";status=p.team=="free"?3:5;}
                else if(life.day>l.until){end="expired";status=4;}
                else if(l.loan&&life.day>=l.loanEndDay-14){end="expired";status=4;}
                if(end==null)continue;
                l.status=status;changed=true;var s=StatsFor(l.window);if(status==4)s.expired++;else if(status==5)s.elsewhere++;else s.withdrawn++;listingEvent?.Invoke(end,l);
            }
            // Les dossiers clos restent jusqu'à la fin de leur fenêtre (plafond par club et par fenêtre), puis disparaissent de la sauvegarde.
            int before=list.Count;list.RemoveAll(l=>!l.Active&&life.day>l.until);
            if(changed||list.Count!=before)listingVersion++;
        }

        // ---- contexte monde (une fois par jour de traitement, reconstruit chaque semaine) ----
        ListingWorld ListingContext(Database db,bool force=false)
        {
            // Valable le jour même seulement : une partie rechargée prend ainsi les mêmes décisions qu’une partie continue.
            if(!force&&listingCache!=null&&listingCache.builtDay==life.day&&ReferenceEquals(listingCache.source,db.players))return listingCache;
            EnsureAiClubAccounts(db);
            var w=new ListingWorld{builtDay=life.day,source=db.players,teams=db.clubs.Where(t=>t.playable).ToDictionary(t=>t.id),accounts=world.aiAccounts.ToDictionary(a=>a.club)};
            w.squads=new Dictionary<string,List<PlayerData>>(StringComparer.Ordinal);
            // Comme au lot d'été : un départ annoncé (non renouvelé, échéance proche) ne compte plus dans l'effectif.
            var leaving=new HashSet<string>(world.contracts.Where(e=>e.aiRelease&&!e.IsLoan&&e.until<=life.day+45).Select(e=>e.player));
            foreach(var p in db.players){if(leaving.Contains(p.id))continue;if(p.team==null||p.team=="free"||p.team=="retired"||p.team.StartsWith("academy-",StringComparison.Ordinal)||!w.teams.ContainsKey(p.team))continue;if(!w.squads.TryGetValue(p.team,out var l))w.squads[p.team]=l=new List<PlayerData>(30);l.Add(p);}
            w.weeklyWages=w.squads.ToDictionary(k=>k.Key,k=>k.Value.Sum(p=>p.wage));
            w.level=w.squads.ToDictionary(k=>k.Key,k=>ClubLevel(k.Value));
            w.byLevel=w.level.Select(k=>(k.Value,k.Key)).OrderBy(x=>x.Item1).ThenBy(x=>x.Item2,StringComparer.Ordinal).ToArray();
            w.committed=AiCommittedByClub(w.teams.Keys.ToArray());
            w.busy=new HashSet<string>(world.offers.Where(o=>o.status=="accepted"||o.status=="scheduled"||o.status=="pending"||o.status=="sale"||o.status=="sale-pending").Select(o=>o.player));
            w.loanContracts=new HashSet<string>(world.contracts.Where(c=>c.IsLoan).Select(c=>c.player));
            w.contractOf=new Dictionary<string,Employment>(StringComparer.Ordinal);foreach(var c in world.contracts)w.contractOf[c.player]=c;
            w.recoveredDay=new Dictionary<string,int>(StringComparer.Ordinal);foreach(var r in AiDepth().recent)if(r.player!=null)w.recoveredDay[r.player]=r.until;
            listingCache=w;return w;
        }
        static float ClubLevel(List<PlayerData> squad)=>squad.Count==0?30:(float)squad.Select(p=>p.rating+p.development).OrderByDescending(v=>v).Take(11).Average();
        static string GroupOf(PlayerData p)=>PlayerStats.Group(p.positions?.FirstOrDefault()??p.position);
        bool ManagedClub(string id)=>id==club&&world.managerStatus=="employed";
        bool Distress(ClubData team,AiClubAccount a,long weeklyWages)
        {
            if(team.annualRevenue<=0)return false;
            if(a!=null&&(a.operatingDebt>team.annualRevenue*AiOwnerDebtTolerance||a.cash<team.annualRevenue*DeadlineForcedSaleCash))return true;
            return weeklyWages*52>team.annualRevenue*.72;
        }

        // ---- règles de mise en liste (valables pour tout club, dont le club géré via l'adjoint) ----
        List<ListPick> EvaluateListings(Database db,ClubData team,List<PlayerData> squad,ListingWorld w,string stage,int saleRoom,int loanRoom,bool human=false)
        {
            int wantSale=saleRoom,wantLoan=loanRoom;saleRoom+=4;loanRoom+=2;   // on collecte large puis on garde les motifs les plus prioritaires
            var picks=new List<ListPick>();bool contractOnly=stage.EndsWith("/contract"),panic=stage.EndsWith("/panic");
            if(squad.Count<TransferListRules.MinSquadAfterListing+1||team.annualRevenue<=0)return picks;
            var ordered=squad.OrderByDescending(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            var rank=new Dictionary<string,int>(StringComparer.Ordinal);for(int i=0;i<ordered.Count;i++)rank[ordered[i].id]=i;
            float level=ClubLevel(squad);
            var valueTop=new HashSet<string>(squad.OrderByDescending(p=>p.value).ThenBy(p=>p.id,StringComparer.Ordinal).Take(3).Select(p=>p.id),StringComparer.Ordinal);
            var wages=squad.Select(p=>p.wage).OrderBy(x=>x).ToArray();long medianWage=wages[wages.Length/2];
            w.accounts.TryGetValue(team.id,out var account);long total=squad.Sum(p=>p.wage);bool distress=Distress(team,account,total);
            bool severe=account!=null&&account.operatingDebt>team.annualRevenue*AiOwnerDebtLimit;
            var groupCount=squad.GroupBy(GroupOf).ToDictionary(g=>g.Key,g=>g.Count());int size=squad.Count;
            var chosen=new HashSet<string>(StringComparer.Ordinal);
            bool Protected(PlayerData p)=>rank[p.id]<TransferListRules.ProtectedRank||valueTop.Contains(p.id)||p.rating+p.development>=level+4;
            bool Star(PlayerData p)=>rank[p.id]<TransferListRules.StarRanks||valueTop.Contains(p.id);
            Employment ContractOf(PlayerData p)=>w.contractOf.TryGetValue(p.id,out var c)?c:null;
            bool Eligible(PlayerData p,bool forSale)
            {
                if(chosen.Contains(p.id)||w.busy.Contains(p.id)||w.loanContracts.Contains(p.id)||p.unavailableDays>30||p.age<(forSale?19:18)||ListingFor(p.id)!=null)return false;
                var c=ContractOf(p);return c==null||!c.IsLoan&&c.until>life.day+30&&!(c.retirement>=0&&c.retirement<=life.day+60);
            }
            bool CanLose(PlayerData p){string g=GroupOf(p);return groupCount.GetValueOrDefault(g)-picks.Count(x=>GroupOf(x.p)==g)-1>=TransferListRules.MinByGroup(g);}
            void Add(PlayerData p,int reason,int priority,bool loan){if(chosen.Add(p.id))picks.Add(new ListPick{p=p,reason=reason,priority=priority,loan=loan});}
            int sales()=>picks.Count(x=>!x.loan);
            int loans()=>picks.Count(x=>x.loan);
            // Contrat : dernière année, pas de prolongation (tirage stable par joueur et par saison) ; vendu avant de partir libre.
            foreach(var p in squad){
                if(sales()>=saleRoom)break;if(!Eligible(p,true)||Star(p))continue;var c=ContractOf(p);if(c==null)continue;int left=c.until-life.day;if(left<45||left>300)continue;
                int chance=6+(rank[p.id]>=TransferListRules.ProtectedRank?10:0)+(p.age>=30?8:0);
                bool refuses=c.aiRelease||MixedIdentity("renew/"+p.id+"/"+(world.year+(Date.Month>=6?1:0)))%100<chance;
                if(!refuses||rank[p.id]<TransferListRules.StarRanks+6&&!(c.aiRelease&&left<=240)||Protected(p)&&!c.aiRelease&&left>240||!CanLose(p))continue;
                Add(p,TransferListRules.ReasonContract,80,false);
            }
            if(contractOnly)return Finish();
            // Club sous contrainte financière : on vend les plus gros salaires hors cadres, quelques-uns seulement.
            if(distress){
                int cap=panic?3:2,took=0;
                foreach(var p in squad.OrderByDescending(p=>p.wage).ThenBy(p=>p.id,StringComparer.Ordinal)){
                    if(took>=cap||sales()>=saleRoom)break;if(!Eligible(p,true)||Star(p)||Protected(p)&&!(severe&&rank[p.id]>=8)||!CanLose(p)||p.wage<medianWage)continue;
                    Add(p,TransferListRules.ReasonFinance,90,false);took++;
                }
            }
            // Surnombre : au-delà du maximum d'un poste, ou effectif trop large ; on propose les moins utiles (prêt si jeune et sous contrat longtemps).
            foreach(var g in new[]{"GK","DF","MF","FW"}){
                int excess=Math.Min(1,groupCount.GetValueOrDefault(g)-TransferListRules.MaxByGroup(g));
                foreach(var p in ordered.AsEnumerable().Reverse()){
                    if(excess<=0||sales()+loans()>=saleRoom+loanRoom)break;if(GroupOf(p)!=g||!Eligible(p,true)||Protected(p)||!CanLose(p))continue;
                    var c=ContractOf(p);bool lend=!panic&&p.age<=27&&c!=null&&c.until-life.day>=400&&loans()<loanRoom&&p.value>=250000&&MixedIdentity("depth/"+p.id+"/"+world.year)%100<25;
                    if(lend)Add(p,TransferListRules.ReasonDepth,70,true);else if(sales()<saleRoom)Add(p,TransferListRules.ReasonSurplus,70,false);else continue;
                    excess--;
                }
            }
            int over=size-(AiSquadTargetMax+2)-picks.Count;
            foreach(var p in ordered.AsEnumerable().Reverse()){
                if(over<=0||sales()>=saleRoom)break;if(!Eligible(p,true)||Protected(p)||!CanLose(p)||p.age<AiListedMinAge)continue;
                Add(p,TransferListRules.ReasonSurplus,68,false);over--;
            }
            // Fin de carrière : âgé, salaire élevé, hors cadres.
            foreach(var p in ordered.AsEnumerable().Reverse()){
                if(sales()>=saleRoom)break;if(p.age<(p.Goalkeeper?34:32)||!Eligible(p,true)||Protected(p)||!CanLose(p))continue;
                if(p.wage>=medianWage*1.2||rank[p.id]>=TransferListRules.ProtectedRank+3)Add(p,TransferListRules.ReasonVeteran,60,false);
            }
            // Malheureux : bon niveau mais hors du groupe qui joue (rôle inférieur à leur valeur), un seul par club.
            if(sales()<saleRoom)foreach(var p in ordered.Skip(TransferListRules.ProtectedRank)){
                if(!Eligible(p,true)||p.age>30||!CanLose(p))continue;
                if(p.rating+p.development>=level-4||p.morale<45&&rank[p.id]>=12){Add(p,TransferListRules.ReasonUnhappy,55,false);break;}
            }
            // Trop cher pour son utilité.
            if(sales()<saleRoom)foreach(var p in squad.OrderByDescending(p=>p.wage).ThenBy(p=>p.id,StringComparer.Ordinal)){
                if(sales()>=saleRoom)break;if(rank[p.id]<TransferListRules.ProtectedRank||!Eligible(p,true)||Protected(p)||!CanLose(p))continue;
                if(p.wage>=medianWage*1.8&&p.wage*52>p.value*.5)Add(p,TransferListRules.ReasonOverpaid,50,false);
            }
            // Prêts : jeune à fort potentiel bloqué, retour de blessure.
            if(!panic&&loans()<loanRoom){
                foreach(var p in ordered.Skip(TransferListRules.ProtectedRank-2)){
                    if(loans()>=loanRoom)break;if(p.age>22||p.potential<p.rating+p.development+6||p.potential<level-2||!Eligible(p,false)||!CanLose(p))continue;
                    var c=ContractOf(p);if(c==null||c.until-life.day<260)continue;if(p.Goalkeeper&&groupCount.GetValueOrDefault("GK")<=2)continue;
                    Add(p,TransferListRules.ReasonYouth,45,true);
                }
                if(Date.Month==1||Date.Month==6||Date.Month==7)foreach(var p in squad){
                    if(loans()>=loanRoom)break;if(!w.recoveredDay.TryGetValue(p.id,out var back)||life.day-back<0||life.day-back>50||p.unavailableDays>0||p.age<19||p.age>31)continue;
                    if(rank[p.id]<8||p.rating+p.development<level-8||!Eligible(p,false)||!CanLose(p))continue;var c=ContractOf(p);if(c==null||c.until-life.day<260)continue;
                    Add(p,TransferListRules.ReasonRhythm,40,true);
                }
            }
            return Finish();
            List<ListPick> Finish()
            {
                var final=new List<ListPick>();
                foreach(var x in picks.OrderByDescending(x=>x.priority).ThenBy(x=>x.p.rating+x.p.development).ThenBy(x=>x.p.id,StringComparer.Ordinal)){
                    if(!x.loan&&final.Count(f=>!f.loan)>=wantSale||x.loan&&final.Count(f=>f.loan)>=wantLoan)continue;if(size-final.Count-1<TransferListRules.MinSquadAfterListing)break;final.Add(x);
                }
                return final;
            }
        }

        // ---- étapes : ouverture, mi-fenêtre, fin de fenêtre, contrats hors fenêtre ----
        void RunListingStage(Database db,string stage,int slice=-1)
        {
            var w=ListingContext(db);string window=ListingWindowKey();if(stage.EndsWith("/contract"))window=Date.Year+"-"+Date.Month;
            // Le mois hors fenêtre se rattache à la fenêtre suivante (plafond commun).
            if(stage.EndsWith("/contract"))window=Date.Month>=2&&Date.Month<=5||Date.Month==6?Date.Year+"-E":Date.Month>=10?(Date.Year+1)+"-J":Date.Year+"-E";
            var stats=StatsFor(window);
            var perClub=world.transferListings.Where(l=>l.window==window).GroupBy(l=>l.club).ToDictionary(g=>g.Key,g=>(sales:g.Count(x=>!x.loan),loans:g.Count(x=>x.loan)));
            bool panic=stage.EndsWith("/panic"),open=stage.EndsWith("/open"),contract=stage.EndsWith("/contract");
            foreach(var team in w.teams.Values.OrderBy(t=>t.id,StringComparer.Ordinal)){
                if(slice>=0&&StableIdentity(team.id)%TransferListRules.StageDays!=slice)continue;
                if(!w.squads.TryGetValue(team.id,out var squad))continue;
                var used=perClub.TryGetValue(team.id,out var u)?u:(0,0);
                // Plafond propre à chaque club et fenêtre (1 à 3 transferts, 1 ou 2 prêts) : tous les clubs ne remplissent pas leur liste.
                uint habit=MixedIdentity("listcap/"+team.id+"/"+window);
                int saleMax=1+(int)(habit%TransferListRules.MaxSalePerClubWindow),loanMax=1+(int)(habit/8%TransferListRules.MaxLoanPerClubWindow);
                int saleCap=saleMax-used.Item1-(open&&!contract&&saleMax>1?1:0),loanCap=loanMax-used.Item2-(open&&!contract&&loanMax>1?1:0);
                bool managed=ManagedClub(team.id);
                if(managed){if(!contract)SuggestForManagedClub(db,team,squad,w,stage,Math.Max(0,saleCap+(open?1:0)),Math.Max(0,loanCap+(open?1:0)),window);continue;}
                if(saleCap<=0&&loanCap<=0)continue;
                foreach(var pick in EvaluateListings(db,team,squad,w,stage,Math.Max(0,saleCap),Math.Max(0,loanCap)))PlaceListing(db,team,pick,w,window,stats,stage);
            }
            listingVersion++;
            if(world.managerStatus=="employed"&&!contract&&(slice<0||slice==TransferListRules.StageDays-1))ListingNews(db,window,stage);
        }
        void PlaceListing(Database db,ClubData team,ListPick pick,ListingWorld w,string window,ListingWindowStats stats,string stage,bool human=false)
        {
            var p=pick.p;var c=w.contractOf.TryGetValue(p.id,out var emp)?emp:null;int until=WindowOpen?WindowCloseDay:c?.until??life.day+120;
            if(!WindowOpen)until=Math.Min(until,c!=null?c.until:until);
            if(!WindowOpen&&stage.EndsWith("/contract")){int nextOpen=Date.Month>=7?DayOf(new DateTime(Date.Year+1,1,31)):Date.Month==1?DayOf(new DateTime(Date.Year,1,31)):DayOf(new DateTime(Date.Year,9,1));until=nextOpen;}
            w.accounts.TryGetValue(team.id,out var account);bool distress=Distress(team,account,w.weeklyWages.GetValueOrDefault(team.id));
            var l=new TransferListing{player=p.id,club=team.id,window=window,loan=pick.loan,reason=pick.reason,listedDay=life.day,until=until,value=p.value,human=human,lastCutDay=life.day};
            if(!pick.loan){
                l.asking=TransferListRules.AskingPrice(p.value,p.age,c==null?365:c.until-life.day,p.wage,distress,ListingDemand(w,p,team.id));
                if(stage.EndsWith("/panic"))l.asking=(long)(l.asking*.9);
            }else FillLoanTerms(l,p,team,c,w);
            world.transferListings.Add(l);if(listingIndex!=null&&ReferenceEquals(listingIndexSource,world.transferListings)){listingIndex[l.player]=l;listingIndexCount=world.transferListings.Count;}listingVersion++;
            if(human)stats.humanListed++;else if(pick.loan)stats.loanListed++;else stats.saleListed++;
            if(pick.reason>=0&&pick.reason<stats.reasons.Length)stats.reasons[pick.reason]++;
            listingEvent?.Invoke("listed",l);
        }
        void FillLoanTerms(TransferListing l,PlayerData p,ClubData team,Employment c,ListingWorld w)
        {
            int seasonEnd=Math.Min(world.seasonEnd,life.day+360);int end=Math.Max(life.day+60,seasonEnd);
            if(l.reason==TransferListRules.ReasonRhythm)end=Math.Min(end,life.day+120);
            if(c!=null)end=Math.Min(end,c.until-30);end=Math.Max(end,life.day+28);
            l.loanEndDay=end;uint h=MixedIdentity("loanterms/"+p.id+"/"+world.year+"/"+life.day);
            if(l.reason==TransferListRules.ReasonYouth){l.wagePercent=40+(int)(h%21);l.optionFee=(long)(p.value*1.2);}
            else if(l.reason==TransferListRules.ReasonRhythm){l.wagePercent=100;l.asking=p.value>=1000000?(long)(p.value*.02):0;}
            else{l.wagePercent=h%100<35?100:70;if(l.wagePercent==100&&p.value>=1000000)l.asking=(long)(p.value*.03);
                if(p.age<=27&&c!=null&&c.until-life.day>=500&&p.value>=500000&&h/100%100<25)l.obligationFee=(long)(p.value*.85);else if(h/100%100<50)l.optionFee=(long)(p.value*1.1);}
            l.minutes=l.reason==TransferListRules.ReasonRhythm?LoanClauses.Starter:LoanClauses.Rotation;
            l.until=WindowOpen?Math.Max(WindowCloseDay,life.day+1):l.until;
        }
        // Part (-1..1) des clubs plausibles de l'échantillon qui ont un besoin pour ce joueur : prime ou remise du prix demandé.
        float ListingDemand(ListingWorld w,PlayerData p,string seller)
        {
            int tried=0,fit=0;foreach(var buyer in SampleBuyers(w,p,seller,10)){tried++;if(BuyerNeeds(w,buyer,p))fit++;}
            return tried==0?-.5f:fit*2f/tried-.6f;
        }
        IEnumerable<string> SampleBuyers(ListingWorld w,PlayerData p,string seller,int count)
        {
            float e=p.rating+p.development;int n=w.byLevel.Length;if(n==0)yield break;
            int lo=LowerBound(w.byLevel,e-6),hi=LowerBound(w.byLevel,e+4.0001f);if(hi<=lo)yield break;int span=hi-lo,start=(int)(MixedIdentity("buyers/"+p.id+"/"+life.day/7)%(uint)span),taken=0;
            for(int i=0;i<span&&taken<count;i++){var id=w.byLevel[lo+(start+i)%span].club;if(id==seller)continue;taken++;yield return id;}
        }
        static int LowerBound((float level,string club)[] a,float v){int lo=0,hi=a.Length;while(lo<hi){int mid=(lo+hi)/2;if(a[mid].level<v)lo=mid+1;else hi=mid;}return lo;}
        // Besoin sportif de l'acheteur (sans budget) : ligne sous son minimum, ou le joueur entre dans son meilleur onze de ce poste.
        bool BuyerNeeds(ListingWorld w,string buyerId,PlayerData p)
        {
            if(!w.squads.TryGetValue(buyerId,out var squad)||squad.Count>=AiSquadTargetMax+2||ManagedClub(buyerId))return false;
            string g=GroupOf(p),key=buyerId+"/"+g;
            if(!w.needs.TryGetValue(key,out var n)){
                var best=new List<float>();foreach(var x in squad)if(GroupOf(x)==g)best.Add(x.rating+x.development);best.Sort();int slots=TransferListRules.Slots(g);
                w.needs[key]=n=(best.Count,best.Count>=slots?best[best.Count-slots]:0);
            }
            if(n.count>=TransferListRules.MaxByGroup(g)+1&&squad.Count>=AiSquadTargetMax)return false;
            return n.count<TransferListRules.MinByGroup(g)||p.rating+p.development>=n.cutoff+1;
        }
        static void ForgetNeeds(ListingWorld w,string clubId){w.needs.Remove(clubId+"/GK");w.needs.Remove(clubId+"/DF");w.needs.Remove(clubId+"/MF");w.needs.Remove(clubId+"/FW");}

        // ---- marché quotidien des listés : acheteurs IA, baisses de prix ----
        void ListingMarketDay(Database db)
        {
            var list=world.transferListings;if(list.Count==0)return;ListingWorld w=null;int close=WindowCloseDay,windowDays=Math.Max(1,close-ListingWindowStart());
            bool panic=close-life.day<TransferListRules.PanicDays;
            // Un jour sur trois (chaque jour en fin de fenêtre) : la probabilité est multipliée d'autant, pour le budget mobile.
            int every=panic?1:TransferListRules.MarketEveryDays;if(life.day%every!=0)return;
            foreach(var l in list.ToArray()){
                if(!l.Active||l.human||ManagedClub(l.club))continue;
                if(!l.loan&&life.day-l.lastCutDay>=TransferListRules.CutEveryDays){l.asking=TransferListRules.CutPrice(l.asking,l.value);l.lastCutDay=life.day;l.cuts++;StatsFor(l.window).cuts++;}
                // Probabilité journalière : atteindre la cible de la fenêtre, plus forte en fin de fenêtre, modulée par le prix demandé.
                double daily=1-Math.Pow(1-TransferListRules.WindowSaleShare,1.0/windowDays);double ratio=l.loan?1:l.value<=0?1:(double)l.asking/l.value;
                double hazard=daily*every*Math.Max(.3,Math.Min(1.8,1.6-ratio))*(panic?2.5:1);
                if(MixedIdentity("listday/"+l.player+"/"+life.day)%100000>=hazard*100000)continue;
                w??=ListingContext(db);var p=db.Find(l.player);if(p==null||p.team!=l.club)continue;
                if(l.loan)TryLoanListing(db,w,l,p);else TrySaleListing(db,w,l,p);
            }
        }
        void TrySaleListing(Database db,ListingWorld w,TransferListing l,PlayerData p)
        {
            if(!w.squads.TryGetValue(l.club,out var from)||from.Count<=TransferListRules.MinSquadAfterListing-1)return;
            if(w.busy.Contains(p.id)||w.loanContracts.Contains(p.id)||!w.accounts.TryGetValue(l.club,out var receiver))return;
            string best=null;float bestScore=float.MinValue;float e=p.rating+p.development;
            foreach(var id in SampleBuyers(w,p,l.club,24)){
                if(!w.teams.TryGetValue(id,out var buyer)||!w.accounts.TryGetValue(id,out var payer)||payer.operatingDebt>0||!BuyerNeeds(w,id,p))continue;
                var squad=w.squads[id];float ambition=AiAmbition(id);long agent=ContractModel.AgentFee(p.wage,AiContractYears(p.age),p.rating,false);
                long budget=Math.Min((long)(buyer.annualRevenue*(AiTransferShareMin+AiTransferShareRange*ambition)),payer.cash-(long)(buyer.annualRevenue*(AiCashReserveMax-AiCashReserveRange*ambition))-w.committed.GetValueOrDefault(id));
                if(l.asking+agent>budget)continue;
                if(w.weeklyWages.GetValueOrDefault(id)+p.wage*1.1>WageRoomCeiling(buyer))continue;
                float score=-Math.Abs(w.level[id]-e)+(AiLineShortage(squad,GroupOf(p))>0?3:0)+MixedIdentity("pick/"+p.id+"/"+id+"/"+life.day)%100/100f;
                if(score>bestScore){bestScore=score;best=id;}
            }
            if(best==null){TrySwapListing(db,w,l,p);return;}ExecuteListedSale(db,w,l,p,best);
        }
        // Plafond de salaires bruts hebdomadaires, même formule que AiGrossWageCeiling sans ses termes de trésorerie (trop coûteux à chaque dossier).
        long WageRoomCeiling(ClubData team)
        {
            float stance=AiAmbition(team.id);double loaded=team.annualRevenue*(AiWageShareMin+AiWageShareRange*stance);
            return (long)(loaded*ProfessionalPersonnelShare(team.league)/(1+EmployerRatio(team.league))/52);
        }
        void ExecuteListedSale(Database db,ListingWorld w,TransferListing l,PlayerData p,string buyerId)
        {
            var buyer=w.teams[buyerId];var payer=w.accounts[buyerId];var receiver=w.accounts[l.club];var squad=w.squads[buyerId];string sellerId=l.club;long fee=l.asking;
            float avg=squad.Count==0?p.rating:(float)squad.Average(x=>x.rating);int rank=squad.Count(x=>x.rating>p.rating);
            long wage=AiTransferWage(p,buyer,avg,rank),agent=ContractModel.AgentFee(wage,AiContractYears(p.age),p.rating,false);
            AiEntry(payer,-fee,"Recrutement IA · "+p.name);AiEntry(receiver,fee,"Vente IA · "+p.name);AiEntry(payer,-agent,"Honoraires agent IA · "+p.name);AiDepth().agentFeesPaid+=agent;
            SettlePermanentDepartureGrowth(p);w.squads[sellerId].Remove(p);squad.Add(p);w.weeklyWages[sellerId]=w.weeklyWages.GetValueOrDefault(sellerId)-p.wage;w.weeklyWages[buyerId]=w.weeklyWages.GetValueOrDefault(buyerId)+wage;
            ForgetNeeds(w,sellerId);ForgetNeeds(w,buyerId);p.team=buyerId;p.wage=wage;p.salarySource="Salaire négocié dans la simulation IA";
            var c=Contract(db,p.id);c.club=buyerId;c.wage=wage;c.until=life.day+365*AiContractYears(p.age);c.joined=life.day;c.estimated=true;c.parent=null;c.aiRelease=false;c.nextWage=0;c.wageChangeDay=0;
            var extras=AiExtras(PlayerStats.Group(p.position),wage);c.goalBonus=extras.goalBonus;c.cleanSheetBonus=extras.cleanSheetBonus;c.releaseClause=AiReleaseClauseFor(p,avg,MixedIdentity("clause/"+p.id+"/"+life.day));
            SavePlayer(p);world.aiTransfers.Add(new AiTransferRecord{day=life.day,player=p.id,buyer=buyerId,seller=sellerId,year=world.year,fee=fee,agentFee=agent,wage=wage});
            w.busy.Add(p.id);
            l.status=1;l.buyer=buyerId;listingVersion++;StatsFor(l.window).sold++;listingEvent?.Invoke("sold",l);
        }
        void TryLoanListing(Database db,ListingWorld w,TransferListing l,PlayerData p)
        {
            if(!w.squads.TryGetValue(l.club,out var from)||from.Count<=TransferListRules.MinSquadAfterListing||w.busy.Contains(p.id)||w.loanContracts.Contains(p.id))return;
            var c=w.contractOf.TryGetValue(p.id,out var emp)?emp:null;if(c==null||c.IsLoan||l.loanEndDay>c.until-14||l.loanEndDay<=life.day+14)return;
            var owner=w.teams[l.club];float e=p.rating+p.development;string best=null;float bestScore=float.MinValue;
            var terms=ListedLoanTerms(l);
            foreach(var id in LoanBorrowerCandidates(w,p,l,14)){
                if(!w.teams.TryGetValue(id,out var borrower)||!w.accounts.TryGetValue(id,out var payer)||!w.squads.TryGetValue(id,out var squad)||squad.Count>=AiSquadTargetMax+1||ManagedClub(id)||payer.operatingDebt>0)continue;
                float bl=w.level[id];bool youth=l.reason==TransferListRules.ReasonYouth;
                // Niveau d'accueil adapté : le joueur doit y jouer, sans que le club soit trop faible pour lui.
                if(e<bl-2||e>bl+(youth?5:8))continue;
                if(borrower.annualRevenue>owner.annualRevenue*1.2f&&l.reason!=TransferListRules.ReasonRhythm)continue;   // les gros clubs prêtent vers le bas
                if(borrower.league==owner.league&&!(MixedIdentity("rival/"+p.id+"/"+id)%100<3&&bl<w.level[l.club]-6))continue;
                string g=GroupOf(p);if(squad.Count(x=>GroupOf(x)==g)>=TransferListRules.MaxByGroup(g))continue;
                // Le salaire pris en charge reste dans les habitudes du club d'accueil.
                if(p.wage*l.wagePercent/100>w.weeklyWages.GetValueOrDefault(id)/Math.Max(1,squad.Count)*3/2)continue;
                var assessment=AssessLoan(p,borrower,squad,terms,l.asking,true);
                if(!assessment.levelCompatible||!assessment.affordable||assessment.estimatedMinutesPerMatch<Math.Max(45,l.minutes))continue;
                // Une obligation d’achat est un engagement ferme : elle doit être financée dès la signature.
                long reserve=(long)(borrower.annualRevenue*(AiCashReserveMax-AiCashReserveRange*AiAmbition(id)));
                if(l.obligationFee>0&&payer.cash-reserve-w.committed.GetValueOrDefault(id)<l.obligationFee+l.asking)continue;
                if(payer.cash-borrower.annualRevenue/10-w.committed.GetValueOrDefault(id)<l.asking||w.weeklyWages.GetValueOrDefault(id)+p.wage*l.wagePercent/100>WageRoomCeiling(borrower))continue;
                float score=-Math.Abs(bl-e)+MixedIdentity("lpick/"+p.id+"/"+id+"/"+life.day)%100/100f;
                if(score>bestScore){bestScore=score;best=id;}
            }
            if(best!=null)ExecuteListedLoan(db,w,l,p,c,best,terms);
        }
        IEnumerable<string> LoanBorrowerCandidates(ListingWorld w,PlayerData p,TransferListing l,int count)
        {
            float e=p.rating+p.development;int lo=LowerBound(w.byLevel,e-5),hi=LowerBound(w.byLevel,e+2.0001f);if(hi<=lo)yield break;int span=hi-lo,start=(int)(MixedIdentity("lbuyers/"+p.id+"/"+life.day/7)%(uint)span),taken=0;
            for(int i=0;i<span&&taken<count;i++){var id=w.byLevel[lo+(start+i)%span].club;if(id==l.club)continue;taken++;yield return id;}
        }
        void ExecuteListedLoan(Database db,ListingWorld w,TransferListing l,PlayerData p,Employment c,string borrowerId,MarketTerms terms)
        {
            var payer=w.accounts[borrowerId];var receiver=w.accounts[l.club];string owner=l.club;
            if(l.asking>0){AiEntry(payer,-l.asking,"Indemnité de prêt IA · "+p.name);AiEntry(receiver,l.asking,"Indemnité de prêt IA · "+p.name);}
            CaptureLoanParent(c,p);if(c.parentConditions!=null)c.parentConditions.source=ListingLoanSource;c.parentUntil=c.until;c.parent=owner;c.club=borrowerId;c.originalWage=p.wage;c.wage=p.wage;c.terms=terms;c.loanUntil=terms.loanEndDay;PrepareLoanPurchase(c,3,true);
            w.squads[owner].Remove(p);w.squads[borrowerId].Add(p);long share=p.wage*terms.loanWagePercent/100;w.weeklyWages[owner]=w.weeklyWages.GetValueOrDefault(owner)-share;w.weeklyWages[borrowerId]=w.weeklyWages.GetValueOrDefault(borrowerId)+share;
            ForgetNeeds(w,owner);ForgetNeeds(w,borrowerId);p.team=borrowerId;SavePlayer(p);w.busy.Add(p.id);w.loanContracts.Add(p.id);
            w.committed[borrowerId]=w.committed.GetValueOrDefault(borrowerId)+terms.obligationFee;l.status=2;l.buyer=borrowerId;listingVersion++;StatsFor(l.window).loaned++;listingEvent?.Invoke("loaned",l);
        }
        // Les prêts IA issus de la liste suivent la convention des autres transferts IA : la projection annuelle des comptes est mise à jour à la fin de saison.
        public const string ListingLoanSource="Prêt entre clubs IA (liste des prêts)";
        static bool IsListingLoan(Employment c)=>c.parentConditions?.source==ListingLoanSource;
        // Un club d'accueil lève parfois l'option d'achat juste avant la fin du prêt (joueur à son niveau, budget disponible).
        void AiLoanOptionWeek(Database db)
        {
            ListingWorld w=null;
            foreach(var c in world.contracts.ToArray()){
                if(!c.IsLoan||c.terms==null||c.terms.optionFee<=0||c.loanUntil-life.day<0||c.loanUntil-life.day>9||c.club==club&&world.managerStatus=="employed")continue;
                var p=db.Find(c.player);if(p==null||p.team!=c.club||c.parent==club&&world.managerStatus=="employed")continue;w??=ListingContext(db);
                if(!w.teams.TryGetValue(c.club,out var borrower)||!w.accounts.TryGetValue(c.club,out var payer)||!w.level.TryGetValue(c.club,out var bl))continue;
                float e=p.rating+p.development;long fee=c.terms.optionFee;
                if(e<bl-1||MixedIdentity("option/"+p.id+"/"+c.loanUntil)%100>=55||payer.cash-borrower.annualRevenue/4-w.committed.GetValueOrDefault(c.club)<fee+p.wage*26)continue;
                string owner=c.parent;SettleSignedPrincipal(db,c.club,owner,fee,"Option d’achat IA · "+p.name);ConvertLoanPurchase(c,p);
                world.aiTransfers.Add(new AiTransferRecord{day=life.day,player=p.id,buyer=c.club,seller=owner,year=world.year,fee=fee,wage=p.wage});SavePlayer(p);StatsFor(WindowKeyFor(c.loanUntil)).optionsTaken++;
                listingEvent?.Invoke("option",new TransferListing{player=p.id,club=owner,buyer=c.club,loan=true,asking=fee,window=WindowKeyFor(c.loanUntil)});
            }
        }
        string WindowKeyFor(int day){var d=Epoch.AddDays(day);return d.Year+(d.Month==1?"-J":"-E");}
    }
}
