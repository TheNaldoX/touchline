using System;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Recrutement > Suivis (tableau de bord de la sélection) et Détection (pépites, journées de détection).
    public sealed partial class TouchlineApp
    {
        string trialCountry;

        void ShortlistTrackingPanel(VisualElement parent)
        {
            parent.name="watch-panel";parent.AddToClassList("watch-panel");parent.AddToClassList("recruit-hub");
            var rows=Career.ShortlistTracking(Database);int urgent=rows.Count(r=>r.urgent),alerts=rows.Count(r=>r.badges.Any(b=>b!="À observer"));
            var summary=Row(parent,"recruit-hub-finances");summary.AddToClassList("watch-summary");
            RecruitmentMetric(summary,"Joueurs suivis",rows.Count.ToString(),"watch-count");
            RecruitmentMetric(summary,"À traiter",urgent.ToString(),"watch-urgent",urgent>0);
            RecruitmentMetric(summary,"Avec alerte",alerts.ToString(),"watch-alerts");
            Text(parent,"La cellule surveille chaque joueur suivi : fin de contrat, offres rivales, transfert, libération et variation de valeur arrivent dans vos messages.","recruit-hub-note");
            if(rows.Count==0)
            {
                Text(parent,"Aucun joueur suivi. Ajoutez des profils avec ☆ depuis Marché, Rapports ou une fiche.","empty-state");
                HubAction(parent,"Chercher sur le marché","watch-open-market",()=>{recruitmentTab="Marché";Build();}).AddToClassList("primary");return;
            }
            float baseline=ClubRatingBaseline();
            foreach(var r in rows)
            {
                var p=r.player;var card=Card(parent,"watch-card");card.name="watch-card-"+p.id;card.EnableInClassList("watch-card-urgent",r.urgent);
                var head=Row(card,"watch-head");GradeBadge(head,r.card.grade);
                var identity=new VisualElement();identity.AddToClassList("watch-identity");head.Add(identity);
                Text(identity,p.name,"section-title");
                Text(identity,p.age+" ans · "+FrenchFootballPositions.PlayerLabel(p)+" · "+ClubName(p.team)+(r.fromTeam!=null?" (ex-"+ClubName(r.fromTeam)+")":""),"muted");
                if(r.badges.Count>0){var chips=Row(card,"watch-badges");foreach(var b in r.badges){var chip=Text(chips,b,"watch-badge");chip.EnableInClassList("watch-badge-alert",b=="Offre rivale"||b=="Libre"||b=="Précontrat possible"||b=="Transféré"||b=="Libéré");chip.EnableInClassList("watch-badge-gem",b=="Pépite");}}
                var stars=Row(card,"watch-stars");
                Text(stars,r.card.ability.known?"Niveau "+ClubRatingScale.Range(r.card.ability,baseline):"Niveau à observer","watch-star-line");
                Text(stars,r.card.potential.known?"Potentiel "+ClubRatingScale.Range(r.card.potential,baseline):"Potentiel incertain","watch-star-line");
                var facts=Row(card,"watch-facts");
                string trend=r.addedValue>0&&Math.Abs(r.valueChange)>=.01f?" ("+(r.valueChange>0?"+":"")+Mathf.RoundToInt(r.valueChange*100)+" %)":"";
                WatchFact(facts,"Valeur",Money(p.value)+trend);
                WatchFact(facts,"Salaire",Money(Core.Career.MonthlySalary(p.wage))+" / mois");
                WatchFact(facts,"Contrat",p.team=="free"?"Libre":r.contractDays<0?"Inconnu":r.contractDays<60?r.contractDays+" j":Mathf.RoundToInt(r.contractDays/30.4f)+" mois");
                WatchFact(facts,"Suivi depuis",r.days==0?"aujourd’hui":r.days+" j");
                if(!string.IsNullOrEmpty(r.card.gradeReason)&&r.card.ability.known)Text(card,r.card.gradeReason,"scout-report-advice");
                if(!string.IsNullOrEmpty(r.rival))Text(card,r.rival,"scout-status").name="watch-rival-"+p.id;
                var actions=Row(card,"scout-actions");
                Button(actions,"Fiche",()=>PlayerProfile(p.id)).name="watch-profile-"+p.id;Button(actions,"Comparer",()=>ComparePlayer(p.id));
                int knowledge=Career.Knowledge(p.id);bool pending=Career.ReportFor(p.id)?.confidence<90;
                if(!pending&&knowledge<90)Button(actions,Career.ReportFor(p.id)!=null?"Actualiser":"Observer",()=>RunDecision(()=>Career.Scout(Database,p.id))).name="watch-observe-"+p.id;
                Button(actions,"Agent / offre",()=>TransferDialog(p.id));
                Button(actions,"Retirer",()=>RunDecision(()=>Career.ToggleShortlist(p.id))).name="watch-remove-"+p.id;
            }
        }
        static void WatchFact(VisualElement parent,string label,string value){var cell=new VisualElement();cell.AddToClassList("watch-fact");parent.Add(cell);Text(cell,label,"eyebrow");Text(cell,value,"watch-fact-value");}

        void DetectionPanel(VisualElement parent)
        {
            parent.name="detection-panel";parent.AddToClassList("watch-panel");parent.AddToClassList("recruit-hub");float baseline=ClubRatingBaseline();
            var gemsCard=Card(parent,"recruit-hub-section");gemsCard.name="detection-gems";
            Text(gemsCard,"Pépites repérées","section-title");
            Text(gemsCard,"Joueurs de "+Core.Career.GemMaxAge+" ans ou moins dont le potentiel estimé atteint quatre étoiles de votre club. Seuls les joueurs bien observés apparaissent.","recruit-hub-note");
            var gems=Career.Gems(Database,8);
            if(gems.Count==0)
            {
                Text(gemsCard,"Aucune pépite confirmée. Une mission « Développement des jeunes » ou un recruteur affecté aux jeunes en trouvera.","recruit-hub-detail");
                var launch=HubAction(gemsCard,"Mission jeunes","detection-youth-mission",()=>{ResetRecruitmentCriteria();recruitMaxAge=Core.Career.GemMaxAge;NewScoutingMission();});launch.SetEnabled(Career.Staff("scout").wage>0);
            }
            foreach(var g in gems)
            {
                var p=g.player;var row=new VisualElement();row.AddToClassList("recruit-hub-candidate");row.name="detection-gem-"+p.id;gemsCard.Add(row);
                var title=Row(row,"recruit-hub-need-title");Text(title,p.name,"recruit-hub-player-name");if(g.fresh)Text(title,"Nouveau","watch-badge").AddToClassList("watch-badge-gem");
                Text(row,p.age+" ans · "+FrenchFootballPositions.PlayerLabel(p)+" · "+ClubName(p.team),"recruit-hub-detail");
                Text(row,"Potentiel "+ClubRatingScale.Range(g.card.potential,baseline)+" · niveau "+ClubRatingScale.Range(g.card.ability,baseline)+" · note "+g.card.grade,"recruit-hub-assessment");
                Text(row,Money(p.value)+" · "+Money(Core.Career.MonthlySalary(p.wage))+" / mois","recruit-hub-note");
                var actions=Row(row,"recruit-hub-actions");
                HubAction(actions,"Fiche","detection-gem-profile-"+p.id,()=>PlayerProfile(p.id));
                HubAction(actions,Career.shortlist.Contains(p.id)?"★ Suivi":"☆ Suivre","detection-gem-follow-"+p.id,()=>RunDecision(()=>Career.ToggleShortlist(p.id)));
                HubAction(actions,"Agent","detection-gem-agent-"+p.id,()=>TransferDialog(p.id));
            }
            YouthTrialSection(parent,baseline);
        }

        void YouthTrialSection(VisualElement parent,float baseline)
        {
            var card=Card(parent,"recruit-hub-section");card.name="detection-trial";
            Text(card,"Journée de détection","section-title");
            Text(card,"Invitez des jeunes de 15 à 17 ans d’un pays à un essai. Le recruteur juge chaque joueur selon son coup d’œil ; signez jusqu’à trois stagiaires au centre de formation.","recruit-hub-note");
            var trial=Career.ActiveYouthTrial;
            if(trial==null)
            {
                var countries=ScoutingTerritories().Where(c=>c!="Tous").ToList();if(countries.Count==0)countries.Add("France");
                trialCountry??=countries.Contains(Career.HomeCountry(Database))?Career.HomeCountry(Database):countries[0];if(!countries.Contains(trialCountry))trialCountry=countries[0];
                var country=new DropdownField("Pays",countries,trialCountry){name="trial-country"};card.Add(country);
                var cost=Text(card,"Coût : "+Money(Career.YouthTrialCost(Database,trialCountry))+" · séance dans 7 jours","recruit-hub-detail");
                country.RegisterValueChangedCallback(e=>{trialCountry=e.newValue;cost.text="Coût : "+Money(Career.YouthTrialCost(Database,trialCountry))+" · séance dans 7 jours";});
                int wait=Career.YouthTrialCooldown;
                var organise=HubAction(card,wait>0?"Prochaine journée dans "+wait+" j":"Organiser la journée","trial-organise",()=>RunDecision(()=>Career.OrganiseYouthTrial(Database,trialCountry)));
                organise.AddToClassList("primary");organise.SetEnabled(wait==0);return;
            }
            if(trial.status=="planned"){Text(card,"Séance prévue le "+Core.Career.Epoch.AddDays(trial.day).ToString("dd MMM",French)+" · "+trial.country+" · "+Money(trial.cost)+" engagés.","scout-status").name="trial-planned";return;}
            Text(card,trial.country+" · "+trial.signed+" / "+Core.Career.TrialMaxSignings+" signés · décision avant le "+Core.Career.Epoch.AddDays(trial.closes).ToString("dd MMM",French),"scout-status").name="trial-held";
            foreach(var y in trial.trialists)
            {
                var row=new VisualElement();row.AddToClassList("recruit-hub-candidate");row.name="trialist-"+y.id;card.Add(row);
                var title=Row(row,"recruit-hub-need-title");Text(title,y.name,"recruit-hub-player-name");
                Text(title,y.status=="signed"?"Signé":y.status=="released"?"Remercié":"À l’essai","watch-badge").EnableInClassList("watch-badge-gem",y.status=="signed");
                Text(row,y.age+" ans · "+FrenchFootballPositions.Label(y.role)+" · "+Core.Career.NationLabel(y.nationality)+" · pied "+(y.foot=="Left"?"gauche":"droit"),"recruit-hub-detail");
                Text(row,"Potentiel "+ClubRatingScale.Range(new ScoutRange{known=true,low=y.potentialLow,high=y.potentialHigh},baseline)+" · niveau actuel "+y.abilityLow+"–"+y.abilityHigh+" / 99","recruit-hub-assessment");
                if(y.status!="trial")continue;
                var actions=Row(row,"recruit-hub-actions");
                var sign=HubAction(actions,"Signer stagiaire","trialist-sign-"+y.id,()=>RunDecision(()=>Career.SignTrialist(Database,y.id)));sign.AddToClassList("primary");sign.SetEnabled(trial.signed<Core.Career.TrialMaxSignings);
                HubAction(actions,"Remercier","trialist-release-"+y.id,()=>RunDecision(()=>Career.ReleaseTrialist(y.id)));
            }
        }
    }
}
