using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Fin de contrat : approches de clubs etrangers (Bosman) sur vos joueurs dans leurs six derniers mois, rappels de renouvellement,
    // joueurs approchables chez les autres clubs et marche des joueurs libres.
    public class FreeAgentListing { public PlayerData player;public long askingWage; }
    public class ExpiringListing { public PlayerData player;public Employment contract;public int daysLeft;public ContractApproach approach;public bool approachable; }
    public partial class Career
    {
        public const int BosmanWindowDays=180,ApproachDeadlineDays=14,ApproachMinDaysLeft=15,ApproachRetryDays=45,MaxOpenApproaches=3,MaxApproachesPerContract=2,FreeAgentListMax=80;
        public static readonly int[] ReminderStages={90,30};   // jours restants ; les 180 jours sont deja annonces par l'agent (ManagementDay)
        public const float BosmanMinRating=62f,BosmanChanceSlope=1f/180f,BosmanChanceMax=.18f,BosmanVeteranFactor=.4f,BosmanWageRise=1.15f;
        public const float LeaveBaseChance=.35f,LeaveChanceMin=.1f,LeaveChanceMax=.9f;   // probabilite de signer le precontrat a l'echeance de l'approche

        public bool InBosmanWindow(Employment c)=>c!=null&&!c.IsLoan&&c.until>life.day&&c.until-life.day<=BosmanWindowDays;
        bool RenewalInProgress(string id)=>world.offers.Any(o=>o.player==id&&o.renewal&&(o.status=="pending"||o.status=="accepted"||o.status=="counter"));

        void ContractWatchDay(Database db,ClubDepthState d)
        {
            // Echeances d'approche : chaque jour (liste courte).
            foreach(var a in d.approaches.Where(a=>a.status=="open"&&a.deadline<=life.day).ToArray())ResolveApproach(db,d,a);
            int week=life.day/7;if(week==d.lastWeek||world.managerStatus!="employed")return;d.lastWeek=week;
            var mine=world.contracts.Where(c=>c.club==club&&!c.IsLoan&&c.until>life.day&&c.until-life.day<=BosmanWindowDays&&c.retirement<0).ToList();
            foreach(var c in mine){
                var p=db.Find(c.player);if(p==null||p.team!=club)continue;int left=c.until-life.day;
                foreach(int stage in ReminderStages){
                    if(left>stage||d.reminders.Any(r=>r.player==c.player&&r.until==c.until&&r.stage<=stage))continue;
                    d.reminders.Add(new ContractReminder{player=c.player,until=c.until,stage=stage});
                    if(RenewalInProgress(c.player)||world.offers.Any(o=>o.player==c.player&&o.status=="scheduled"))continue;
                    Mail("Agent de "+p.name,"Contrat : "+left+" jours restants","Le contrat de "+p.name+" expire le "+Epoch.AddDays(c.until).ToString("dd/MM/yyyy")+". "+(left<=30?"Sans accord, il partira libre sans indemnité et pourra déjà signer ailleurs.":"Depuis six mois, un club étranger peut lui faire signer un précontrat (loi Bosman). Prolonger maintenant évite ce risque.")+" Ouvrez Fins de contrat pour agir.",p.id,"transfer");
                }
                TryForeignApproach(db,d,c,p);
            }
            d.reminders.RemoveAll(r=>r.until<life.day-30);
            d.approaches.RemoveAll(a=>a.status!="open"&&a.deadline<life.day-365);
        }
        void TryForeignApproach(Database db,ClubDepthState d,Employment c,PlayerData p)
        {
            int left=c.until-life.day;float rating=p.rating+p.development;
            if(left<ApproachMinDaysLeft||rating<BosmanMinRating||p.age<18||p.team!=club)return;
            if(world.offers.Any(o=>o.player==p.id&&(o.status=="scheduled"||o.status=="accepted"))||RenewalInProgress(p.id))return;
            if(d.approaches.Count(a=>a.status=="open")>=MaxOpenApproaches)return;
            var history=d.approaches.Where(a=>a.player==p.id&&a.until==c.until).ToList();
            if(history.Count>=MaxApproachesPerContract||history.Any(a=>a.status=="open"||life.day-a.day<ApproachRetryDays))return;
            var person=life.players.FirstOrDefault(x=>x.id==p.id);float morale=person?.morale??p.morale;
            float chance=Mathx.Clamp((rating-BosmanMinRating)*BosmanChanceSlope,0,BosmanChanceMax)*(p.age>=33?BosmanVeteranFactor:1f)*(morale<60?1.4f:1f);
            if(DepthUnit("bosman:"+p.id+":"+c.until+":"+life.day/7)>=chance)return;
            var buyer=ForeignBuyer(db,p,rating);if(buyer==null)return;
            long wage=(long)(Math.Max(c.wage,p.wage)*BosmanWageRise*(1+Math.Max(0,rating-70)/200f));
            d.approaches.Add(new ContractApproach{player=p.id,club=buyer.id,day=life.day,until=c.until,deadline=life.day+ApproachDeadlineDays,wage=wage});
            Mail("Agent de "+p.name,"Précontrat proposé par un club étranger",buyer.name+" ("+buyer.country+") a contacté l’agent de "+p.name+" pour un précontrat à "+Money(MonthlySalary(wage))+" € par mois à l’expiration de son contrat. Sans prolongation avant le "+Epoch.AddDays(life.day+ApproachDeadlineDays).ToString("dd/MM")+", il pourrait accepter.",p.id,"transfer");
        }
        static string Money(long v)=>v.ToString("N0");
        ClubData ForeignBuyer(Database db,PlayerData p,float rating)
        {
            var own=db.clubs.FirstOrDefault(x=>x.id==club);string country=own?.country;
            var candidates=db.clubs.Where(x=>x.playable&&!x.reserve&&x.id!=club&&!string.IsNullOrEmpty(x.country)&&x.country!=country&&x.annualRevenue>=Math.Max(1,(own?.annualRevenue??0)/2)&&x.annualRevenue/52>=p.wage*8)
                .OrderByDescending(x=>x.annualRevenue).ThenBy(x=>x.id,StringComparer.Ordinal).Take(40).ToList();
            if(candidates.Count==0)return null;return candidates[(int)(DepthUnit("buyer:"+p.id+":"+life.day/7)*candidates.Count)%candidates.Count];
        }
        void ResolveApproach(Database db,ClubDepthState d,ContractApproach a)
        {
            var p=db.Find(a.player);var c=LookupEmployment(a.player);
            if(p==null||c==null||p.team!=club||c.club!=club||c.until>a.until||c.until<=life.day){a.status="void";return;}   // prolonge, parti ou retraite : l'approche tombe
            if(world.offers.Any(o=>o.player==p.id&&o.status=="scheduled")){a.status="void";return;}
            var person=life.players.FirstOrDefault(x=>x.id==p.id);float morale=person?.morale??p.morale;string personality=CareerPersonality(p.id);
            float chance=LeaveBaseChance+(60-morale)/200f+(personality=="Ambitieux"?.2f:personality=="Collectif"?-.15f:0)+((float)a.wage/Math.Max(1,c.wage)-1)*.5f;
            chance=Mathx.Clamp(chance,LeaveChanceMin,LeaveChanceMax);var buyer=db.clubs.FirstOrDefault(x=>x.id==a.club);
            if(DepthUnit("leave:"+p.id+":"+a.day)<chance){
                a.status="signed";
                world.offers.Add(new TransferOffer{player=p.id,seller=club,destination=a.club,precontract=true,joinDay=c.until+1,fee=0,wage=a.wage,years=3,role="rotation",status="scheduled",due=life.day});
                Mail("Agent de "+p.name,"Précontrat signé à l’étranger",p.name+" a signé un précontrat avec "+(buyer?.name??"un club étranger")+" et partira libre le "+Epoch.AddDays(c.until+1).ToString("dd/MM/yyyy")+". Une vente anticipée n’est plus possible.",p.id,"transfer");
            }else{
                a.status="declined";
                Mail("Agent de "+p.name,"Il reste fidèle pour l’instant",p.name+" a décliné l’offre de "+(buyer?.name??"un club étranger")+" mais son contrat expire le "+Epoch.AddDays(c.until).ToString("dd/MM/yyyy")+". Une nouvelle approche reste possible.",p.id,"transfer");
            }
        }
        public ContractApproach ActiveApproach(string id)=>Depth().approaches.LastOrDefault(a=>a.player==id&&a.status=="open"||a.player==id&&a.status=="signed");

        // Joueurs du club dont le contrat expire sous six mois (du plus urgent au moins urgent).
        public List<ExpiringListing> ExpiringOwn(Database db)
        {
            var list=new List<ExpiringListing>();if(world==null)return list;
            foreach(var c in world.contracts.Where(c=>c.club==club&&!c.IsLoan&&c.until>life.day&&c.until-life.day<=BosmanWindowDays)){
                var p=db.Find(c.player);if(p==null||p.team!=club)continue;
                list.Add(new ExpiringListing{player=p,contract=c,daysLeft=c.until-life.day,approach=ActiveApproach(p.id)});
            }
            return list.OrderBy(x=>x.daysLeft).ThenBy(x=>x.player.id,StringComparer.Ordinal).ToList();
        }
        // Joueurs d'autres clubs que vous pouvez approcher (derniers six mois), du meilleur au moins bon.
        public List<ExpiringListing> ApproachableExpiring(Database db,int max=60)
        {
            var list=new List<ExpiringListing>();if(world==null)return list;
            foreach(var c in world.contracts.Where(c=>c.club!=club&&!c.IsLoan&&c.until>life.day&&c.until-life.day<=BosmanWindowDays&&c.club!="free"&&c.club!="retired")){
                var p=db.Find(c.player);if(p==null||p.team!=c.club||!CanPrecontract(db,p.id))continue;
                list.Add(new ExpiringListing{player=p,contract=c,daysLeft=c.until-life.day,approachable=true});
            }
            return list.OrderByDescending(x=>x.player.rating+x.player.development).ThenBy(x=>x.player.id,StringComparer.Ordinal).Take(max).ToList();
        }
        // Marche des joueurs libres apres expiration : du meilleur au moins bon, salaire demande = dernier salaire connu (au moins 250).
        public List<FreeAgentListing> FreeAgentMarket(Database db,string position=null,float minRating=0,int max=FreeAgentListMax)
        {
            var list=db.players.Where(p=>p.team=="free"&&p.age>=16&&p.rating+p.development>=minRating&&(string.IsNullOrEmpty(position)||PlayerStats.Group(p.position)==position))
                .OrderByDescending(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).Take(max).Select(p=>new FreeAgentListing{player=p,askingWage=Math.Max(250,p.wage)}).ToList();
            return list;
        }
    }
}
