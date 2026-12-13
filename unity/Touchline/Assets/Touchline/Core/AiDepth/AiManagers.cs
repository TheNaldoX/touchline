using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Entraineurs des clubs IA : limogeage apres une mauvaise serie, poste vacant quelques semaines, approche du club gere
    // quand son poste correspond a la reputation du manager. Reputation du manager : variation de fin de saison.
    public partial class Career
    {
        public const int ManagerMinPlayed=10,ManagerCooldownDays=120,VacancyDays=21,ApproachCooldownDays=45;
        public const float SackScoreStart=-.7f,SackChanceBase=.35f,SackChanceExtreme=.5f;     // score de sous-performance (-1..1) puis probabilite mensuelle
        public const float VacancyReputationBelow=25f,VacancyReputationAbove=8f;              // fenetre de reputation des clubs qui s'adressent au manager
        public const int SackingsKept=200;

        // Sous-performance d'un club : (rang attendu d'apres les recettes - rang reel) / max(3, taille/3), borne a [-1, 1].
        float ClubPerformanceScore(Database db,Division d,List<Standing> table,string id)
        {
            var own=table.FirstOrDefault(t=>t.club==id);if(own==null||own.played<ManagerMinPlayed)return 0;
            int expected=d.clubs.OrderByDescending(x=>db.clubs.First(c=>c.id==x).annualRevenue).ThenBy(x=>x,StringComparer.Ordinal).ToList().IndexOf(id)+1;
            return Mathx.Clamp((expected-(table.IndexOf(own)+1))/(float)Math.Max(3,d.clubs.Count/3),-1,1);
        }
        public static float SackChance(float score)=>score<=-1f?SackChanceExtreme:score<=SackScoreStart?SackChanceBase:0f;
        public bool HasVacancy(string id)=>AiDepth().vacancies.Any(v=>v.club==id);

        public void AiManagersDayForTests(Database db)=>AiManagersDay(db);
        void AiManagersDay(Database db)
        {
            if(world==null||life==null)return;var d=AiDepth();int month=life.day/30;if(month==d.lastManagerMonth)return;bool first=d.lastManagerMonth<0;d.lastManagerMonth=month;
            // nominations
            foreach(var v in d.vacancies.Where(v=>life.day-v.since>=VacancyDays).ToArray()){
                d.vacancies.Remove(v);d.appointments.RemoveAll(a=>a.club==v.club);d.appointments.Add(new AiAppointment{club=v.club,day=life.day});
                foreach(var o in approaches.Where(o=>o.club==v.club&&o.status=="open"))o.status="expired";
            }
            if(first)return;
            if(world.divisions.Count>0)foreach(var div in world.divisions){
                var table=Table(div.id);if(table.Count==0)continue;
                foreach(var id in div.clubs){
                    if(id==club||HasVacancy(id))continue;
                    float score=ClubPerformanceScore(db,div,table,id);float chance=SackChance(score);if(chance<=0)continue;
                    var last=d.appointments.FirstOrDefault(a=>a.club==id);if(last!=null&&life.day-last.day<ManagerCooldownDays)continue;
                    if(MixedIdentity("sack/"+id+"/"+month)%1000>=chance*1000)continue;
                    d.vacancies.Add(new AiVacancy{club=id,since=life.day});d.sackings.Add(new AiSacking{season=world.year,day=life.day,club=id});
                }
            }
            if(d.sackings.Count>SackingsKept)d.sackings.RemoveRange(0,d.sackings.Count-SackingsKept);
            VacancyApproach(db);
        }

        // Le club d'un poste vacant s'adresse au manager si sa reputation est proche de celle du manager.
        void VacancyApproach(Database db)
        {
            approaches??=new List<JobApproach>();
            if(world.managerStatus=="employed"&&life.day<=ManagerMinPlayed*7)return;
            if(approaches.Any(o=>o.status=="open")||approaches.Any(o=>life.day-o.offered<ApproachCooldownDays))return;
            foreach(var v in AiDepth().vacancies.OrderBy(v=>v.since)){
                var team=db.clubs.FirstOrDefault(c=>c.id==v.club);if(team==null||!team.playable||v.club==club||db.Squad(v.club).Count<18)continue;
                float rep=AiClubReputation(team.annualRevenue);
                if(rep<life.reputation-VacancyReputationBelow||rep>life.reputation+VacancyReputationAbove)continue;
                string style=team.annualRevenue>200000000?"possession":team.annualRevenue<40000000?"transitions":"équilibre";
                var offer=new JobApproach{club=team.id,offered=life.day,until=Math.Min(life.day+14,v.since+VacancyDays),style=style,fit=Philosophy==style?90:Philosophy=="équilibre"?72:55,weeklySalary=Math.Max(1000,team.annualRevenue/10000),
                    reason="Poste vacant après le limogeage de leur entraîneur ; prestige du club "+rep.ToString("0")+" pour votre réputation de "+life.reputation.ToString("0")+". Le club recherche un jeu de "+style+"."};
                approaches.Add(offer);
                Mail("Agent • carrière","Poste vacant : "+team.name,offer.reason+" Répondez avant le "+Epoch.AddDays(offer.until).ToString("dd/MM")+" dans Carrière.",null,"jobs",ApproachMessageReference(offer));return;
            }
        }

        // Variation de reputation en fin de saison selon le classement du club gere (premiere division = prestige plus fort).
        public const float ReputationTitle=5f,ReputationPodium=2f,ReputationRelegation=-4f,ReputationCup=3f,ReputationTopTierBonus=1f;
        public static float SeasonReputationDelta(int rank,int clubs,int tier,bool cupWinner)
        {
            float delta=cupWinner?ReputationCup:0f;
            if(rank==1)delta+=ReputationTitle;else if(rank<=3)delta+=ReputationPodium;else if(rank>clubs-3)delta+=ReputationRelegation;
            if(delta>0&&tier==1)delta+=ReputationTopTierBonus;return delta;
        }
        void ManagerSeasonReputation(Database db)
        {
            if(world.managerStatus!="employed")return;var div=world.divisions.FirstOrDefault(x=>x.clubs.Contains(club));if(div==null)return;
            var table=Table(div.id);int rank=table.FindIndex(t=>t.club==club)+1;if(rank<=0)return;
            bool cup=world.honours.Any(h=>h.year==world.year&&h.club==club&&h.competition.StartsWith("cup-"));
            float delta=SeasonReputationDelta(rank,table.Count,ClubTier(club),cup);if(delta==0)return;
            life.reputation=Mathx.Clamp(life.reputation+delta,0,100);
            Mail("Agent • carrière","Réputation "+(delta>0?"en hausse":"en baisse"),"Saison "+world.year+" : "+rank+"e sur "+table.Count+(cup?" et vainqueur de coupe":"")+". Votre réputation passe à "+life.reputation.ToString("0")+".",null,"jobs");
        }
    }
}
