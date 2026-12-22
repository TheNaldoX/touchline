using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine.UIElements;

namespace Touchline
{
    // Recrutement : sections repliables du hub (réseau, focus, négociations, rumeurs) et onglet Analyse (données).
    public sealed partial class TouchlineApp
    {
        readonly HashSet<string> recruitFoldsOpen=new HashSet<string>{"recruit-fold-negotiations","recruit-fold-rumours"};
        string analysisAttribute="finishing",analysisRole="Tous";int analysisMinimum=12;
        static readonly (string key,string label)[] AnalysisAttributes={("finishing","Finition"),("sprintSpeed","Vitesse"),("shortPassing","Passes courtes"),("vision","Vision"),("dribbling","Dribble"),("standingTackle","Tacle debout"),("headingAccuracy","Jeu de tête"),("stamina","Endurance"),("composure","Sang-froid"),("gkReflexes","Réflexes")};

        // Section repliable : l'état plié/déplié est conservé pendant la session.
        VisualElement RecruitFold(VisualElement parent,string name,string title,string badge,string tone,bool defaultOpen=false)
        {
            if(defaultOpen&&!recruitFoldsOpen.Contains(name+"-seen")){recruitFoldsOpen.Add(name+"-seen");recruitFoldsOpen.Add(name);}
            var fold=new Foldout{text=string.IsNullOrEmpty(badge)?title:title+" · "+badge,value=recruitFoldsOpen.Contains(name),name=name};fold.AddToClassList("tl-card");fold.AddToClassList("recruit-fold");parent.Add(fold);
            fold.RegisterValueChangedCallback(e=>{if(e.target!=fold)return;if(e.newValue)recruitFoldsOpen.Add(name);else recruitFoldsOpen.Remove(name);});
            return fold;
        }

        void RecruitmentIntelligenceHub(VisualElement parent)
        {
            var negotiations=Career.Negotiations(Database);int actionable=negotiations.Count(n=>n.actionable);
            var fold=RecruitFold(parent,"recruit-fold-negotiations","Négociations en cours ("+negotiations.Count+")",actionable>0?actionable+" à traiter":null,ToneOrange,true);
            if(negotiations.Count==0)Text(fold,"Aucune négociation ouverte. Lancez une offre depuis une fiche, un rapport ou le marché.","recruit-hub-note");
            foreach(var n in negotiations)
            {
                var p=Database.Find(n.player);if(p==null)continue;var agent=Career.AgentFor(p.id);
                var item=ListItem(fold,p.name+" · "+n.kind,n.state+" · "+Money(n.fee)+" · "+Money(Core.Career.MonthlySalary(n.wage))+" / mois · agent "+agent.label.ToLowerInvariant(),()=>{recruitmentTab="Négociations et prêts";Build();},n.tone,null,n.actionable?"À traiter":null,ToneOrange,"recruit-negotiation-"+p.id);
            }
            var rumours=Career.Rumours(Database);
            var rumourFold=RecruitFold(parent,"recruit-fold-rumours","Rumeurs et concurrence ("+rumours.Count+")",rumours.Any(r=>r.tone=="red")?"Alerte":null,ToneRed,true);
            if(rumours.Count==0)Text(rumourFold,"Rien à signaler sur vos cibles. Suivez des joueurs pour recevoir les échos du marché.","recruit-hub-note");
            foreach(var r in rumours)ListItem(rumourFold,r.text,null,()=>PlayerProfile(r.player),r.tone,null,null,null,"recruit-rumour-"+r.player);

            var coverage=Career.NetworkCoverage(Database);var focuses=Career.ActiveFocuses(Database);
            var net=RecruitFold(parent,"recruit-fold-network","Réseau et couverture ("+coverage.Count(c=>c.knowledge>0)+" pays)",focuses.Count>0?focuses.Count+" focus":null,ToneBlue);
            Text(net,"Connaissance du territoire par vos recruteurs : plus elle est haute, plus les fourchettes de niveau se resserrent et les rapports arrivent vite.","recruit-hub-note");
            foreach(var row in coverage.Take(12))
            {
                var line=Row(net,"recruit-coverage-row");Text(line,row.country+(row.home?" · pays du club":""),"recruit-hub-player-name");
                MeterTrack(line,row.knowledge/100f,row.knowledge>=70?ToneLime:row.knowledge>=40?ToneBlue:ToneOrange);
                Text(line,row.knowledge+" % · "+row.reports+" rapport(s)"+(row.active>0?" · "+row.active+" en cours":"")+(row.scouts>0?" · "+row.scouts+" recruteur(s) affecté(s)":""),"recruit-hub-detail");
            }
            if(coverage.Count==0)Text(net,"Aucun recruteur en poste : le réseau est vide.","recruit-hub-note");
            if(focuses.Count>0){Text(net,"Focus actifs","section-title");foreach(var f in focuses)Text(net,f,"recruit-hub-detail");}
            HubAction(net,"Affecter un recruteur","recruit-fold-assign",()=>{recruitmentTab="Missions";Build();});

            var priority=Career.ShortlistTracking(Database).Where(r=>r.urgent).Take(4).ToList();
            if(priority.Count>0)
            {
                var prio=RecruitFold(parent,"recruit-fold-priority","Cibles prioritaires ("+priority.Count+")",null,ToneRed,true);
                foreach(var r in priority)ListItem(prio,r.player.name+" · "+r.card.grade,string.Join(" · ",r.badges),()=>PlayerProfile(r.player.id),"red",null,null,null,"recruit-priority-"+r.player.id);
            }
        }

        void AnalysisPanel(VisualElement parent)
        {
            parent.name="analysis-panel";parent.AddToClassList("recruit-hub");
            Text(parent,"Analyse de données : uniquement sur les joueurs déjà observés. Les fourchettes viennent de vos rapports, pas des valeurs cachées.","recruit-hub-note");
            var under=Career.UndervaluedTargets(Database,analysisRole,8);
            var card=SectionCard(parent,"Joueurs sous-évalués ("+under.Count+")",null,null,"analysis-undervalued");
            var role=new DropdownField("Poste",ScoutingRoles(),analysisRole){name="analysis-role",formatListItemCallback=FrenchFootballPositions.Label,formatSelectedValueCallback=FrenchFootballPositions.Label};card.Add(role);
            role.RegisterValueChangedCallback(e=>{analysisRole=e.newValue;RefreshRecruitZone();});
            if(under.Count==0)Text(card,"Observez davantage de joueurs : l’analyse compare niveau estimé et valeur de marché dans chaque ligne.","recruit-hub-note");
            foreach(var t in under)
            {
                var item=ListItem(card,t.player.name+" · "+t.player.age+" ans",ClubName(t.player.team)+" · "+Money(t.player.value)+" · niveau "+ClubRatingScale.Range(t.card.ability,ClubRatingBaseline()),()=>PlayerProfile(t.player.id),ToneLime,null,"Note "+t.card.grade,ToneBlue,"analysis-value-"+t.player.id);
                Text(card,t.reason,"recruit-hub-detail");
            }
            var search=SectionCard(parent,"Recherche par attribut",null,null,"analysis-search");
            var attr=new DropdownField("Attribut",AnalysisAttributes.Select(a=>a.key).ToList(),analysisAttribute){name="analysis-attribute",formatListItemCallback=k=>AnalysisAttributes.First(a=>a.key==k).label,formatSelectedValueCallback=k=>AnalysisAttributes.First(a=>a.key==k).label};search.Add(attr);
            attr.RegisterValueChangedCallback(e=>{analysisAttribute=e.newValue;RefreshRecruitZone();});
            var min=new NumberField("Minimum (fourchette basse, sur 20)",NumberSpec.Count(5,19,"sur 20")){value=analysisMinimum,name="analysis-minimum"};search.Add(min);
            IVisualElementScheduledItem rebuild=null;
            min.RegisterValueChangedCallback(e=>{analysisMinimum=(int)e.newValue;rebuild?.Pause();rebuild=min.schedule.Execute(RefreshRecruitZone).StartingIn(500);});
            var found=Career.SearchByAttribute(Database,analysisAttribute,analysisMinimum,analysisRole,12);
            if(found.Count==0)Text(search,"Aucun joueur observé ne remplit ce critère.","recruit-hub-note");
            foreach(var p in found)
            {
                var a=Career.AssessedAttribute(Database,p.id,analysisAttribute);
                ListItem(search,p.name+" · "+p.age+" ans",ClubName(p.team)+" · "+a,()=>PlayerProfile(p.id),ToneBlue,null,a.ToString(),ToneLime,"analysis-found-"+p.id);
            }
        }
    }
}
