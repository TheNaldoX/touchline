using System;
using System.Linq;
using System.Collections.Generic;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        static readonly string[] AcademyFocusKeys={"balanced","physical","technical","tactical"};
        static readonly string[] AcademyLoadKeys={"rest","light","standard","intensive"};
        static readonly string[] AcademyLoadNames={"Repos","Allégée","Normale","Soutenue"};
        void AcademyPlayerPlan(string id)
        {
            var y=Career.AcademyPaths(Database).FirstOrDefault(x=>x.player==id);if(y==null){Message("Ce parcours n’est plus sous votre responsabilité.");return;}
            var p=Database.Find(id);bool academy=p.team=="academy-"+Career.club;
            var panel=Modal("Parcours · "+p.name);panel.name="academy-plan";panel.AddToClassList("academy-plan");panel.AddToClassList("mk-sheet");var (s,bar)=KitScreen(panel,"academy-plan-sheet");
            Text(s,AcademyGroupOf(p,y)+" · "+p.age+" ans · "+FrenchFootballPositions.Label(p.position),"eyebrow");Text(s,Career.AcademyAdvice(Database,id),"academy-advice");
            Text(s,"Condition · "+p.fitness.ToString("0")+" %","academy-staff");var condition=new ProgressBar{value=p.fitness};s.Add(condition);
            Text(s,"Moral : "+p.morale.ToString("0")+" % · séances suivies : "+y.trainingSessions+"\nProfessionnels : "+y.seniorMinutes+" minutes jouées · prêts : "+y.trackedLoanMinutes+" minutes estimées","body-text");
            int legacy=Math.Max(0,y.minutes-y.trackedLoanMinutes);if(legacy>0)Text(s,legacy+" minutes d’ancien suivi non ventilées : elles ne sont pas présentées comme des matchs réellement joués.","footnote");
            if(academy){
                var focus=new DropdownField("Travail individuel",new List<string>{"Équilibré","Physique","Technique","Tactique"},Math.Max(0,Array.IndexOf(AcademyFocusKeys,y.focus))){name="academy-focus"};s.Add(focus);
                var load=new DropdownField("Charge",AcademyLoadNames.ToList(),Math.Max(0,Array.IndexOf(AcademyLoadKeys,y.trainingLoad??"standard"))){name="academy-load"};s.Add(load);
                Text(s,"La charge soutenue augmente le travail et la fatigue. Sous 65 % de condition, la séance devient de la récupération ; un joueur indisponible ne progresse pas à l’entraînement.","muted");
                var mentors=Database.Squad(Career.club).Where(m=>Career.CanMentorYouth(Database,id,m.id)).OrderBy(m=>m.name).ToArray();
                var names=new[]{"Sans mentor"}.Concat(mentors.Select(m=>m.name)).ToList();var mentor=new DropdownField("Mentor",names,Math.Max(0,Array.FindIndex(mentors,m=>m.id==y.mentor)+1)){name="academy-mentor"};s.Add(mentor);
                Text(s,"Un cadre de 26 ans ou plus pour trois jeunes au maximum. Les gardiens sont accompagnés par un gardien. Le bonus est suspendu si le mentor est indisponible ou démoralisé.","muted");
                bool requested=Career.life.staff.youth,delegated=requested&&Career.Staff("youth").wage>0;focus.SetEnabled(!delegated);mentor.SetEnabled(!delegated);if(requested)Text(s,delegated?"L’axe et le mentor sont délégués ; vous gardez la main sur la charge.":"Délégation en attente : le poste de responsable de formation est vacant. Vous pouvez choisir l’axe et le mentor ; votre préférence de délégation est conservée pour son remplacement.","notice").name="academy-plan-delegation-status";
                var save=Button(bar,"Enregistrer le plan",()=>RunDecision(()=>{if(!delegated)Career.SetYouthPlan(Database,id,AcademyFocusKeys[focus.index],mentor.index==0?null:mentors[mentor.index-1].id);Career.SetAcademyLoad(Database,id,AcademyLoadKeys[load.index]);}));save.name="academy-save-plan";
                AcademyPlanExtras(s,y,p,delegated);
                Heading(s,"La prochaine étape");
                Text(s,"Intégration au groupe professionnel : salaire de base simulé "+Money(Core.Career.MonthlySalary(Math.Max(250,p.wage)))+" / mois. Le plafond salarial sera vérifié. Vous devrez ensuite gérer son contrat et ses apparitions.","muted");
                string issue=Career.YouthPromotionIssue(Database,id);if(issue!=null)Text(s,issue,"notice").name="academy-promotion-issue";
                var promote=Button(bar,"Proposer l’intégration",()=>ConfirmPromotion(p));promote.AddToClassList("primary");promote.name="academy-promote";promote.SetEnabled(issue==null);promote.tooltip=issue??"Intégration soumise à confirmation";
            }else if(p.team==Career.club){
                Text(s,"Sa charge dépend maintenant du groupe professionnel. Les apparitions sont comptées à partir des matchs réellement disputés.","muted");
                Button(bar,"Discuter de son rôle",()=>Conversation(id));
                if(p.age>=18&&p.age<=23)Button(bar,"Chercher un prêt adapté",()=>YouthLoanDialog(id)).name="academy-loan";
            }else Text(s,"Le club emprunteur gère sa charge et ses sélections. Le responsable des prêts envoie un suivi mensuel fondé sur ses rencontres terminées.","muted");
            if(bar.childCount==0)bar.style.display=DisplayStyle.None;
        }
    }
}
