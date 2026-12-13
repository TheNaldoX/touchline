using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Secondes carrieres : certains joueurs qui prennent leur retraite deviennent coachs, recruteurs ou futurs managers et entrent sur le
    // marche du staff avec leur ancien club et leur personnalite. Une legende du club gere se voit proposer un poste chez nous.
    public partial class Career
    {
        public const float SecondCareerBase=.10f,SecondCareerPerRating=1f/200f,SecondCareerMax=.35f,LegendBonus=.5f;   // probabilite de reconversion a la retraite
        public const float MinSecondCareerRating=55f,ManagerMinRating=65f,LegendWageShare=.85f;
        public const int LegendApps=150,LegendGoals=60,LegendTenureDays=8*365,MaxSecondCareerMarket=60;
        const int CoachWeight=50,ScoutWeight=30;   // sur 100 ; le reste = manager

        // Legende : beaucoup de matchs ou de buts pour le club gere, ou huit ans de contrat (joueur reste jusqu'a la retraite).
        public bool IsClubLegend(PlayerData p,string clubId,bool retiredHere)
        {
            if(p==null||clubId==null)return false;
            int apps=0,goals=0;foreach(var l in playerStats??new List<PlayerStatLine>())if(l.id==p.id&&l.club==clubId){apps+=l.apps;goals+=l.goals;}
            var c=world?.contracts.FirstOrDefault(x=>x.player==p.id);
            return apps>=LegendApps||goals>=LegendGoals||retiredHere&&c!=null&&life.day-c.joined>=LegendTenureDays;
        }

        // Appele au passage en retraite (formerTeam = equipe juste avant). Deterministe par joueur, sans tirage du generateur.
        public void SecondCareerAtRetirement(Database db,PlayerData p,string formerTeam)
        {
            if(world==null||p==null)return;var d=Depth();
            float rating=p.rating+p.development;if(rating<MinSecondCareerRating||d.secondCareers.Any(s=>s.player==p.id))return;
            bool ours=formerTeam!=null&&formerTeam==club;bool legend=ours&&IsClubLegend(p,club,true);
            float chance=Math.Min(SecondCareerMax,SecondCareerBase+(rating-MinSecondCareerRating)*SecondCareerPerRating)+(legend?LegendBonus:0);
            if(DepthUnit("second:"+p.id+":"+world.year)>=chance)return;
            string personality=CareerPersonality(p.id);float pick=DepthUnit("kind:"+p.id)*100;
            string kind=pick<CoachWeight?"coach":pick<CoachWeight+ScoutWeight?"scout":"manager";
            if(kind=="manager"&&(rating<ManagerMinRating||personality=="Réservé"))kind="coach";
            d.secondCareers.Add(new SecondCareer{player=p.id,name=p.name,kind=kind,role=SecondCareerRole(p,kind,personality),formerClub=formerTeam=="free"?null:formerTeam,personality=personality,day=life.day,legend=legend});
            if(legend){
                Mail("Présidence","Légende du club : "+p.name,p.name+" met fin à sa carrière après de longues années chez nous. Il souhaite rester dans la maison comme "+KindLabel(kind)+". Son profil est disponible sur le marché du staff, avec un salaire de faveur.",p.id,"staff");
            }
        }
        static string KindLabel(string kind)=>kind=="coach"?"entraîneur":kind=="scout"?"recruteur":"futur manager";
        static string SecondCareerRole(PlayerData p,string kind,string personality)
        {
            if(kind=="scout")return "scout";if(kind=="manager")return "assistant";
            if((personality=="Collectif"||personality=="Réservé")&&DepthUnit("youthcoach:"+p.id)<.3f)return "youth";
            switch(PlayerStats.Group(p.position)){case "GK":return StaffRoles.CoachGk;case "DF":return StaffRoles.CoachDefence;case "FW":return StaffRoles.CoachAttack;default:return "assistant";}
        }
        StaffMember SecondCareerStaff(Database db,SecondCareer s)
        {
            var p=db.Find(s.player);if(p==null)return null;float rating=p.rating+p.development;
            int level=(int)Mathx.Clamp(5+(rating-50)*.22f+(p.age-30)*.15f,4,17);int tactics=level,coaching=level,judging=Math.Max(1,level-2),people=level;
            switch(s.personality){
                case "Ambitieux":tactics+=2;people-=1;break;
                case "Collectif":people+=3;coaching+=1;break;
                case "Réservé":judging+=2;people-=2;break;
                case "Exigeant":coaching+=2;tactics+=1;people-=2;break;
            }
            if(s.kind=="scout")judging=level+2;if(s.kind=="manager")tactics=level+3;
            int skill=Math.Max(1,Math.Min(20,level+(s.kind=="scout"||s.kind=="manager"?2:1)));
            var member=new StaffMember{id="second-"+s.player,name=p.name,role=s.role,club=null,until=0,fictional=true,formerClub=s.formerClub,personality=s.personality,secondCareer=s.kind,legend=s.legend,
                tactics=Math.Min(20,Math.Max(1,tactics)),coaching=Math.Min(20,Math.Max(1,coaching)),judging=Math.Min(20,Math.Max(1,judging)),judgingPotential=Math.Max(1,judging-2),people=Math.Min(20,Math.Max(1,people)),
                wage=(long)(AiSpecialistWage(life?.revenue??0,skill)*(s.legend?LegendWageShare:1))};
            switch(s.role){case StaffRoles.CoachGk:member.goalkeeping=skill;break;case StaffRoles.CoachDefence:member.defending=skill;break;case StaffRoles.CoachAttack:member.attacking=skill;break;case StaffRoles.Physio:member.physio=skill;break;}
            string former=s.formerClub==null?null:db.clubs.FirstOrDefault(c=>c.id==s.formerClub)?.name;
            member.biography="Ancien joueur"+(former!=null?" ("+former+")":"")+", reconverti comme "+KindLabel(s.kind)+". Personnalité : "+s.personality+"."+(s.kind=="manager"?" Ambitionne un poste de numéro un.":"")+(s.legend?" Légende de votre club, salaire de faveur.":"")+" Profil de reconversion simulé.";
            return member;
        }
        // Ajoute au marche du staff les reconversions encore absentes (reste sans effet tant que le marche n'est pas initialise).
        void SyncSecondCareerStaff(Database db)
        {
            if(staffMarket==null||staffMarket.Count==0)return;var d=Depth();
            foreach(var s in d.secondCareers.Where(s=>s.staffId==null).ToArray()){
                var member=SecondCareerStaff(db,s);s.staffId=member?.id??"none";if(member!=null&&!staffMarket.Any(m=>m.id==member.id))staffMarket.Add(member);
            }
            var extra=staffMarket.Where(m=>m.secondCareer!=null&&m.club==null).ToList();
            if(extra.Count>MaxSecondCareerMarket){
                var drop=new HashSet<string>(extra.OrderBy(m=>m.legend?1:0).ThenBy(m=>d.secondCareers.FirstOrDefault(s=>s.staffId==m.id)?.day??0).Take(extra.Count-MaxSecondCareerMarket).Select(m=>m.id));
                staffMarket.RemoveAll(m=>drop.Contains(m.id));
            }
        }
        public List<StaffMember> SecondCareerMarket()=>(staffMarket??new List<StaffMember>()).Where(m=>m.secondCareer!=null&&m.club==null).OrderByDescending(m=>m.legend).ThenByDescending(m=>m.tactics+m.coaching+m.judging).ThenBy(m=>m.id,StringComparer.Ordinal).ToList();
    }
}
