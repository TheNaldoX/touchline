using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Centre des données, section « Marché » : pépites, bonnes affaires, besoins de l'effectif et ventes conseillées.
    // Tout part des données de la partie : lignes de saison (notes), contrats, listes des transferts, valeurs, budget.
    // Les prix sont des estimations : prix demandé réel si le joueur est sur une liste, sinon règle du marché du jeu (TransferListRules.AskingPrice).
    public sealed class MarketPlayer
    {
        public string id,name,club,league,group;public int age,minutes,contractDays=-1;   // contractDays : jours de contrat restants, -1 = inconnu
        public bool estimated,listed;                 // estimated : statistiques estimées à partir des scores ; listed : sur la liste des transferts (prix demandé réel)
        public long value,wage,price;                 // price : 0 = non estimable (valeur inconnue)
        public float note,adjusted,ratingPct,valuePct,pricePct;
        public float levelRatio=1;                    // niveau du championnat du joueur / niveau du vôtre ; 0 = inconnu
        public ScoutLine line;                        // statistiques avancées de la saison, null si non suivies
        public float Gap=>ratingPct-valuePct;         // rang de la note ajustée moins rang de la valeur
        public float Deal=>ratingPct-pricePct;        // rang de la note ajustée moins rang du prix estimé
        public float Threat=>line==null||line.minutes<=0?0:(line.xg+line.xa)/1000f*90f/line.minutes;
    }
    public sealed class Bargain { public MarketPlayer player;public string kind; }   // kind : listed, contract, under
    public sealed class SquadNeed
    {
        public string group;public int count,minimum,slots,oldStarters,expiring,rank,clubs,priority;
        public float starterAge,starterLevel,starterNote;   // starterNote : note moyenne de la saison des titulaires, 0 si aucun n'a assez joué
        public bool thin,weak,ageing,freeLeads;             // freeLeads : aucune piste dans le budget, pistes en fin de contrat à la place
        public List<MarketPlayer> leads=new List<MarketPlayer>();
    }
    public sealed class SaleAdvice
    {
        public string id,name,group,kind;             // kind : expire, sell, extend, decline
        public int age,contractDays,squadRank;public long value,priceNow,priceNext;public bool ageCause,contractCause;
        public long Loss=>priceNow-priceNext;
        public float DropShare=>priceNow<=0?0:1f-(float)priceNext/priceNow;
    }

    public static class RecruitmentDesk
    {
        public const int GemMaxAge=20;                 // moins de 21 ans
        public const int GemCount=15,BargainCount=20,LeadCount=3;
        public const int BargainContractDays=365;      // sous douze mois de contrat, le prix demandé baisse nettement (AskingPrice)
        public const float BargainMinRank=50f;         // une affaire rend au moins autant que la médiane de son poste
        public const int AgeingAge=30,DeclineAfterAge=31;   // le jeu baisse la note chaque été après 31 ans (CareerLongTerm) ; un titulaire de 30 ans y arrive en deux saisons
        public const int ExpiringDays=180;             // fenêtre de précontrat
        public const int LeadMaxAge=29;
        public const float SaleDropShare=.2f;          // baisse du prix estimé sur un an à partir de laquelle une vente est conseillée
        public const int YearDays=365;
        public const float CloseLevelRatio=.9f;        // championnat « de votre niveau » : niveau moyen au moins égal à 90 % du vôtre

        // Prix demandé estimé d'un joueur non listé : la règle de mise en liste du jeu, sans prime de demande ni club en difficulté.
        public static long EstimatedPrice(long value,int age,int contractDays,long weeklyWage)=>
            value<=0?0:TransferListRules.AskingPrice(value,age,contractDays<0?YearDays:contractDays,weeklyWage,false,0);

        static float Rank(float value,float[] sorted)
        {
            if(sorted.Length==0)return -1;
            int Lower(bool inclusive){int lo=0,hi=sorted.Length;while(lo<hi){int mid=(lo+hi)/2;if(sorted[mid]<value||inclusive&&sorted[mid]==value)lo=mid+1;else hi=mid;}return lo;}
            int below=Lower(false),upTo=Lower(true);return 100f*(below+(upTo-below)*.5f)/sorted.Length;
        }
        // Rangs (0-100) de la note ajustée, de la valeur et du prix estimé parmi les joueurs du même poste.
        public static void RankPool(IList<MarketPlayer> pool)
        {
            foreach(var g in pool.GroupBy(p=>p.group)){
                float[] Sorted(Func<MarketPlayer,float> f){var v=g.Select(f).ToArray();Array.Sort(v);return v;}
                var notes=Sorted(p=>p.adjusted);var values=Sorted(p=>p.value);var prices=Sorted(p=>p.price);
                foreach(var p in g){p.ratingPct=Rank(p.adjusted,notes);p.valuePct=Rank(p.value,values);p.pricePct=Rank(p.price,prices);}
            }
        }
        // Pépites : moins de 21 ans dont le rang de note dépasse nettement le rang de valeur.
        public static List<MarketPlayer> Gems(IEnumerable<MarketPlayer> pool)=>
            pool.Where(p=>p.age<=GemMaxAge&&p.value>0&&p.Gap>=PlayerAnalytics.ValueGapGood)
                .OrderByDescending(p=>p.Gap).ThenByDescending(p=>p.adjusted).ThenBy(p=>p.id,StringComparer.Ordinal).Take(GemCount).ToList();

        // Bonnes affaires : sur une liste des transferts, en fin de contrat ou sous-coté (21 ans et plus : les plus jeunes sont dans les pépites),
        // toujours avec un rendement au moins médian. kind : "" = toutes ; minLevel : rapport de niveau de championnat minimal (0 = tous).
        public static List<Bargain> Bargains(IEnumerable<MarketPlayer> pool,string kind="",long budget=0,float minLevel=0)
        {
            var list=new List<Bargain>();
            foreach(var p in pool){
                if(p.price<=0||p.ratingPct<BargainMinRank||budget>0&&p.price>budget||p.levelRatio<minLevel)continue;
                string k=p.listed?"listed":p.contractDays>=0&&p.contractDays<=BargainContractDays?"contract":p.age>GemMaxAge&&p.Gap>=PlayerAnalytics.ValueGapGood?"under":null;
                if(k==null||kind!=""&&k!=kind)continue;
                list.Add(new Bargain{player=p,kind=k});
            }
            return list.OrderByDescending(b=>b.player.Deal).ThenByDescending(b=>b.player.adjusted).ThenBy(b=>b.player.id,StringComparer.Ordinal).Take(BargainCount).ToList();
        }

        public static readonly string[] Groups={"GK","DF","MF","FW"};
        // Besoins : pour chaque ligne, effectif sous le minimum, titulaires (les meilleurs par note, autant que de places dans le onze) vieillissants,
        // en fin de contrat, ou d'un niveau dans le dernier tiers du championnat. Pistes : joueurs du poste, d'un championnat de votre niveau, dont le prix estimé tient dans le budget.
        public static List<SquadNeed> Needs(IList<PlayerData> squad,Func<string,int> contractDays,IEnumerable<IList<PlayerData>> leagueSquads,IList<MarketPlayer> pool,long budget,Func<string,float> seasonNote)
        {
            var result=new List<SquadNeed>();var rivals=leagueSquads?.ToList()??new List<IList<PlayerData>>();
            List<PlayerData> Starters(IEnumerable<PlayerData> players,string g)=>players.Where(p=>PlayerStats.Group(p.position)==g).OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).Take(TransferListRules.Slots(g)).ToList();
            foreach(var g in Groups){
                var n=new SquadNeed{group=g,slots=TransferListRules.Slots(g),minimum=TransferListRules.MinByGroup(g),count=squad.Count(p=>PlayerStats.Group(p.position)==g)};
                var starters=Starters(squad,g);
                if(starters.Count>0){
                    n.starterAge=(float)starters.Average(p=>p.age);n.starterLevel=(float)starters.Average(p=>p.rating);
                    n.oldStarters=starters.Count(p=>p.age>=AgeingAge);
                    n.expiring=starters.Count(p=>{int d=contractDays(p.id);return d>=0&&d<=ExpiringDays;});
                    var notes=starters.Select(p=>seasonNote(p.id)).Where(v=>v>0).ToList();n.starterNote=notes.Count>0?notes.Average():0;
                }
                var levels=rivals.Select(s=>Starters(s,g)).Where(s=>s.Count>0).Select(s=>(float)s.Average(p=>p.rating)).ToList();
                n.clubs=levels.Count+1;n.rank=1+levels.Count(v=>v>n.starterLevel);
                n.thin=n.count<n.minimum;
                n.weak=n.clubs>=3&&n.rank>n.clubs-n.clubs/3;          // dernier tiers
                n.ageing=starters.Count>0&&n.oldStarters*2>=starters.Count;
                n.priority=(n.thin?3:0)+(n.weak?2:0)+(n.ageing?2:0)+(n.expiring>0?1:0);
                if(n.priority>0&&pool!=null){
                    var same=pool.Where(p=>p.group==g&&p.age<=LeadMaxAge&&p.levelRatio>=CloseLevelRatio&&p.adjusted>n.starterNote).OrderByDescending(p=>p.adjusted).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
                    n.leads=same.Where(p=>p.price>0&&p.price<=budget).Take(LeadCount).ToList();
                    if(n.leads.Count==0){n.leads=same.Where(p=>p.contractDays>=0&&p.contractDays<=ExpiringDays).Take(LeadCount).ToList();n.freeLeads=n.leads.Count>0;}
                }
                result.Add(n);
            }
            return result.OrderByDescending(n=>n.priority).ThenBy(n=>Array.IndexOf(Groups,n.group)).ToList();
        }

        // Vente conseillée : prix estimé aujourd'hui contre prix estimé dans un an (un an de plus, un an de contrat en moins, même valeur marchande).
        // Sous douze mois de contrat, le joueur part libre dans l'année : prix dans un an nul.
        public static SaleAdvice Sale(PlayerData p,int contractDays)
        {
            if(p==null||p.value<=0||contractDays<0)return null;
            var a=new SaleAdvice{id=p.id,name=p.name,group=PlayerStats.Group(p.position),age=p.age,contractDays=contractDays,value=p.value};
            a.priceNow=EstimatedPrice(p.value,p.age,contractDays,p.wage);
            bool leaves=contractDays<=YearDays;
            a.priceNext=leaves?0:EstimatedPrice(p.value,p.age+1,contractDays-YearDays,p.wage);
            a.ageCause=EstimatedPrice(p.value,p.age+1,contractDays,p.wage)<a.priceNow;
            a.contractCause=leaves||EstimatedPrice(p.value,p.age,contractDays-YearDays,p.wage)<a.priceNow;
            a.kind=leaves?"expire":a.DropShare>=SaleDropShare?(a.ageCause?"sell":"extend"):p.age>=DeclineAfterAge?"decline":null;
            return a.kind==null?null:a;
        }
        public static List<SaleAdvice> Sales(IList<PlayerData> squad,Func<string,int> contractDays)
        {
            var ranked=squad.OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).Select(p=>p.id).ToList();
            var list=new List<SaleAdvice>();
            foreach(var p in squad){var a=Sale(p,contractDays(p.id));if(a==null)continue;a.squadRank=ranked.IndexOf(p.id)+1;list.Add(a);}
            return list.OrderByDescending(a=>a.Loss).ThenBy(a=>a.id,StringComparer.Ordinal).ToList();
        }
    }

    public partial class Career
    {
        // Jours de contrat restants dans le club actuel ; -1 si inconnu ou si le joueur est prêté.
        public int ContractDaysLeft(PlayerData p)
        {
            if(p==null||life==null)return -1;var c=LookupEmployment(p.id);
            return c==null||c.IsLoan||c.club!=p.team?-1:Math.Max(0,c.until-life.day);
        }
        // Joueurs des autres clubs ayant assez joué cette saison, avec note ajustée au niveau du championnat, contrat, prix estimé et rangs par poste.
        public List<MarketPlayer> MarketPool(Database db,int minMinutes=PlayerAnalytics.MinMinutesForPercentile)
        {
            var pool=new List<MarketPlayer>();if(world==null||db==null)return pool;
            var levels=RecruitmentAnalytics.LeagueLevels(db);var clubLeague=db.clubs.ToDictionary(c=>c.id,c=>c.league);
            float own=clubLeague.TryGetValue(club,out var ol)&&ol!=null&&levels.TryGetValue(ol,out var lv)?lv:0f;
            var scout=new Dictionary<string,ScoutLine>(StringComparer.Ordinal);foreach(var s in ScoutLines(false))scout[s.id]=s;
            foreach(var l in SeasonStatLines(db)){
                if(l.club==club||l.minutes<Math.Max(1,minMinutes))continue;var p=db.Find(l.id);if(p==null||p.team!=l.club)continue;
                clubLeague.TryGetValue(l.club,out var league);float level=league!=null&&levels.TryGetValue(league,out var x)?x:0f;
                var listing=ListingFor(p.id);bool listed=listing!=null&&!listing.loan&&listing.asking>0;int days=ContractDaysLeft(p);
                scout.TryGetValue(p.id,out var line);
                pool.Add(new MarketPlayer{id=p.id,name=p.name,club=p.team,league=league,group=PlayerStats.Group(p.position),age=p.age,minutes=l.minutes,contractDays=days,estimated=l.estimated,listed=listed,
                    value=p.value,wage=p.wage,price=listed?listing.asking:RecruitmentDesk.EstimatedPrice(p.value,p.age,days,p.wage),note=l.Rating,adjusted=RecruitmentAnalytics.AdjustedRating(l.Rating,own,level),levelRatio=own>0&&level>0?level/own:0,line=line});
            }
            RecruitmentDesk.RankPool(pool);
            return pool;
        }
        public List<SquadNeed> SquadNeeds(Database db,IList<MarketPlayer> pool)
        {
            if(world==null||db==null)return new List<SquadNeed>();
            string league=db.clubs.FirstOrDefault(c=>c.id==club)?.league;
            var rivals=new HashSet<string>(db.clubs.Where(c=>c.league==league&&c.id!=club).Select(c=>c.id));
            var squads=db.players.Where(p=>p.team!=null&&rivals.Contains(p.team)).GroupBy(p=>p.team).Select(g=>(IList<PlayerData>)g.ToList());
            var notes=new Dictionary<string,float>(StringComparer.Ordinal);
            foreach(var l in SeasonStatLines(db))if(l.club==club&&l.minutes>=PlayerAnalytics.MinMinutesForPercentile)notes[l.id]=l.Rating;
            return RecruitmentDesk.Needs(db.Squad(club),id=>ContractDaysLeft(db.Find(id)),squads,pool,TransferBudget,id=>notes.TryGetValue(id,out var v)?v:0f);
        }
        public List<SaleAdvice> SaleAdvices(Database db)=>world==null||db==null?new List<SaleAdvice>():RecruitmentDesk.Sales(db.Squad(club),id=>ContractDaysLeft(db.Find(id)));
    }
}
