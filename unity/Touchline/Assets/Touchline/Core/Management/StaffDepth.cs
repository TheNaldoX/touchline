using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Rôles de staff spécialisés, budget de staff lié au conseil, effets sur entraînement, blessures et conseils de l'adjoint.
    public static class StaffRoles
    {
        public const string CoachAttack="coachAttack",CoachDefence="coachDefence",CoachGk="coachGk",Physio="physio",Analyst="analyst",YouthCoach="youthCoach";
        public static readonly string[] Specialists={CoachAttack,CoachDefence,CoachGk,Physio,Analyst};
        public static readonly string[] AllSpecialists={CoachAttack,CoachDefence,CoachGk,Physio,Analyst,YouthCoach};   // + entraîneur des jeunes (compétence = coaching)
        public static readonly string[] Core={"assistant","fitness","scout","youth"};
        public static string Label(string role)=>role switch{"assistant"=>"Adjoint","fitness"=>"Préparateur physique","scout"=>"Recruteur","youth"=>"Directeur du centre",
            CoachAttack=>"Coach attaque et technique",CoachDefence=>"Coach défense",CoachGk=>"Entraîneur des gardiens",Physio=>"Kinésithérapeute",Analyst=>"Analyste vidéo",YouthCoach=>"Entraîneur des jeunes",_=>role};
        // Compétence propre au rôle (1-20), affichée dans l'écran de staff.
        public static string SkillLabel(string role)=>role switch{Physio=>"Soins",Analyst=>"Analyse",CoachAttack=>"Attaque",CoachDefence=>"Défense",CoachGk=>"Gardiens","fitness"=>"Préparation","scout"=>"Jugement","youth"=>"Formation",YouthCoach=>"Pédagogie",_=>"Tactique"};
        public static int Skill(StaffMember s)=>s==null||s.wage<=0?0:s.role switch{Physio=>s.physio,Analyst=>s.analysis,CoachAttack=>s.attacking,CoachDefence=>s.defending,CoachGk=>s.goalkeeping,"fitness"=>s.coaching,"scout"=>s.judging,"youth"=>s.coaching,YouthCoach=>s.coaching,_=>s.tactics};
    }

    public partial class Career
    {
        public const int SpecialistCandidates=4,MaxBudgetRaisePercent=50,BudgetRaiseStep=10,BudgetRequestCooldown=60;
        public const float PhysioRiskReduction=.012f,PhysioExtraRecoveryShare=.3f,BudgetTrustSlope=250f,BudgetTrustFloor=.8f,BudgetTrustCeiling=1.2f,StaffWageScaleDivisor=300f;

        // Candidats libres déterministes pour les rôles spécialisés (compétence 6 à 17, salaire selon le niveau).
        public void EnsureStaffDepth(Database db)
        {
            staffMarket??=new List<StaffMember>();
            foreach(var role in StaffRoles.AllSpecialists)for(int i=0;i<SpecialistCandidates;i++){
                string id=(role==StaffRoles.YouthCoach?"staff-youth-":"staff-depth-")+role+"-"+i;if(staffMarket.Any(s=>s.id==id))continue;
                int skill=6+(int)(MixedIdentity("skill/"+id)%12),second=Math.Max(1,Math.Min(20,skill+(int)(MixedIdentity("second/"+id)%5)-2));
                long baseWage=Math.Max(900,(long)(Math.Max(1000000,life?.revenue??1000000)/52/StaffWageScaleDivisor*Math.Pow(skill/12.0,2)));
                var member=new StaffMember{id=id,role=role,name=new[]{"Thomas","Karim","Julien","Mathieu","Samir","Olivier"}[(int)(MixedIdentity("n/"+id)%6)]+" "+new[]{"Roux","Haddad","Lefèvre","Navarro","Benoit","Costa"}[(int)(MixedIdentity("s/"+id)%6)],
                    tactics=second,coaching=second,judging=Math.Max(1,skill-3),judgingPotential=Math.Max(1,skill-4),people=second,wage=baseWage,club=null,until=0,fictional=true,source=null,biography="Profil fictif de la simulation."};
                switch(role){case StaffRoles.Physio:member.physio=skill;break;case StaffRoles.Analyst:member.analysis=skill;break;case StaffRoles.CoachAttack:member.attacking=skill;break;case StaffRoles.CoachDefence:member.defending=skill;break;case StaffRoles.YouthCoach:member.coaching=skill;break;default:member.goalkeeping=skill;break;}
                staffMarket.Add(member);
            }
        }
        public int StaffSkill(string role)=>StaffRoles.Skill(Staff(role));
        // Qualité d'entraînement d'une catégorie : coach spécialisé, à défaut l'adjoint (compétence réduite), jamais pire que sans staff.
        public float CoachQuality(string category)
        {
            string role=category switch{"physical"=>"fitness","technical"=>StaffRoles.CoachAttack,"defending"=>StaffRoles.CoachDefence,"goalkeeping"=>StaffRoles.CoachGk,_=>"assistant"};
            int skill=StaffSkill(role);
            if(skill==0)skill=(int)(StaffSkill("assistant")*.6f);
            return TrainingSessions.QualityFromSkill(skill);
        }
        public float PhysioRiskFactor()=>1-Math.Min(20,StaffSkill(StaffRoles.Physio))*PhysioRiskReduction;
        // Part des jours de blessure gagnés par un kiné : tirage stable (aucun tirage du générateur de carrière).
        public bool PhysioSavesADay(int injuryId,int day)
        {
            int skill=Math.Min(20,StaffSkill(StaffRoles.Physio));if(skill<=0)return false;
            return MixedIdentity("physio/"+injuryId+"/"+day)%1000<skill/20f*PhysioExtraRecoveryShare*1000;
        }

        // ---- budget du staff lié au conseil ----
        public int StaffBudgetRaisePercent=>management?.staffBudgetPercent??0;
        public long StaffWeeklyBudget()
        {
            long baseBudget=Math.Max(1500,life.revenue/52/40);
            float trust=Mathx.Clamp(BudgetTrustFloor+life.boardTrust/BudgetTrustSlope,BudgetTrustFloor,BudgetTrustCeiling);
            return (long)(baseBudget*trust*(1+StaffBudgetRaisePercent/100f));
        }
        public long StaffWeeklyPayroll()=>life.staff?.members?.Sum(m=>m.wage)??0;
        public long StaffBudgetLeft()=>StaffWeeklyBudget()-StaffWeeklyPayroll();
        public BoardVerdict RequestStaffBudgetRaise(Database db)
        {
            OffPitch();var m=EnsureManagement();EnsureFrontOffice(db);
            if(m.staffBudgetPercent>=MaxBudgetRaisePercent)throw new InvalidOperationException("Le conseil ne relèvera pas davantage l’enveloppe du staff.");
            if(life.day-m.lastStaffBudgetRequest<BudgetRequestCooldown)throw new InvalidOperationException("Une demande par "+BudgetRequestCooldown+" jours.");
            long extraYear=(long)(Math.Max(1500,life.revenue/52/40)*BudgetRaiseStep/100f)*52;
            var verdict=FrontOfficeBoard.Review(BoardProjectKind.Youth,extraYear,BoardContextNow());m.lastStaffBudgetRequest=life.day;
            if(verdict.approved){m.staffBudgetPercent+=BudgetRaiseStep;Mail("Présidence","Enveloppe du staff relevée","Le conseil accepte de porter l’enveloppe salariale du staff à "+StaffWeeklyBudget().ToString("N0")+" € par semaine.",null,"staff");}
            else{life.boardTrust=Mathx.Clamp(life.boardTrust-1,0,100);Mail("Présidence",verdict.Subject,verdict.Summary,null,"staff");}
            return verdict;
        }

        // ---- conseils de l'adjoint hors match : humeur, contrats, charge, jeunes ----
        public List<TacticalAdvice> ManagementAdvice(Database db)
        {
            var result=new List<TacticalAdvice>();var assistant=Staff("assistant");if(assistant.wage<=0||life==null)return result;
            var squad=life.players.Where(p=>db.Find(p.id)?.team==club).ToList();if(squad.Count==0)return result;int confidence=Math.Min(95,45+assistant.tactics*2);
            void Add(string key,string title,string evidence,string tradeoff)=>result.Add(new TacticalAdvice{key=key,title=title,evidence=evidence,tradeoff=tradeoff,confidence=confidence});
            int unhappy=squad.Count(p=>p.morale<50);
            if(unhappy>=2)Add("morale","Le vestiaire s’inquiète",unhappy+" joueurs ont un moral sous 50.","Parlez aux concernés ou tenez vos promesses avant d’exiger davantage.");
            int due=squad.Count(p=>p.promiseUntil>=0&&p.promiseUntil-life.day<=7&&!PlayerPromiseFulfilled(p.id));
            if(due>0)Add("promises",due+" promesse(s) à tenir cette semaine","Des joueurs attendent encore les apparitions promises.","Les titulariser coûte un peu de fraîcheur ; les ignorer coûte de la confiance.");
            int expiring=world?.contracts?.Count(c=>c.club==club&&!c.IsLoan&&c.until>life.day&&c.until-life.day<=180&&db.Find(c.player)?.rating>=db.Squad(club).Average(x=>x.rating))??0;
            if(expiring>0)Add("contracts",expiring+" cadre(s) en fin de contrat","Des joueurs au-dessus de la moyenne de l’effectif expirent dans six mois.","Renouveler coûte de la masse salariale ; attendre fragilise votre position.");
            if(management!=null&&management.scheduleOn&&WeekInjuryFactor()>1.25f)Add("load","Semaine trop chargée","Le risque de blessure moyen de votre planning est x"+WeekInjuryFactor().ToString("0.00")+".","Plus de récupération réduit le risque mais ralentit la familiarité.");
            if(squad.Average(p=>p.fitness)<80)Add("fatigue","Effectif fatigué","Condition moyenne "+squad.Average(p=>p.fitness).ToString("0")+" %.","Une séance de récupération rend de la condition au prix d’une semaine de progression.");
            int idle=squad.Count(p=>{var d=db.Find(p.id);return d.age<=21&&d.potential-d.rating>=8&&string.IsNullOrEmpty(IndividualTrainingOf(p.id));});
            if(idle>0&&assistant.coaching>=8)Add("individual",idle+" jeune(s) à fort potentiel sans travail individuel","Un programme individuel accélère leur progression.","Le joueur suivi se fatigue un peu plus vite.");
            return result.Take(assistant.tactics<10?2:assistant.tactics<15?4:6).ToList();
        }
    }
}
