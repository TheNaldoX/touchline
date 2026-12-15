using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Écran Tactique, suite : choix du système (feuille), mentalité, forme sans ballon, styles, phases,
    // analyse de l'adjoint, comparaison avec l'adversaire et bilans par système. Classes de style `tac-`.
    public sealed partial class TouchlineApp
    {
        static readonly string[] MentalityNames={"Très défensive","Défensive","Équilibrée","Offensive","Très offensive"};
        // Familiarité (0-100) à partir de laquelle la jauge passe de rouge à ambre, puis à verte.
        const float GaugeGood=70f,GaugeMid=45f;
        // Largeur de la mini-composition (px) et rapport hauteur/largeur.
        const float MiniPitchWidth=120f,MiniPitchRatio=1.4f;

        VisualElement Gauge(VisualElement parent,float value,string tooltip=null)
        {
            var track=new VisualElement();track.AddToClassList("tac-gauge");if(tooltip!=null)track.tooltip=tooltip;parent.Add(track);
            var fill=new VisualElement();fill.AddToClassList("tac-gauge-fill");fill.AddToClassList(value>=GaugeGood?"tac-gauge-good":value>=GaugeMid?"tac-gauge-mid":"tac-gauge-low");fill.style.width=Length.Percent(Mathf.Clamp(value,0,100));track.Add(fill);return track;
        }

        void TacticsFormationControl(VisualElement parent)
        {
            Career.TrackPreparation();float familiarity=Career.FormationFamiliarityValue(Career.tactic.formation);
            var group=new VisualElement();group.AddToClassList("tac-formation");parent.Add(group);
            string label="Système "+Career.tactic.formation+(string.IsNullOrEmpty(Career.tactic.defensiveFormation)?"":" / "+Career.tactic.defensiveFormation);
            var button=Button(group,label,OpenFormationSheet);button.name="tactics-formation";button.AddToClassList("tac-pill");button.tooltip="Changer de système";
            var gauge=new VisualElement();gauge.AddToClassList("tac-gauge-box");group.Add(gauge);Text(gauge,"Familiarité "+Mathf.RoundToInt(familiarity)+" %","tac-gauge-label");Gauge(gauge,familiarity,"Familiarité avec "+Career.tactic.formation);
        }

        void TacticsMentality(VisualElement parent)
        {
            var box=new VisualElement();box.AddToClassList("tac-mentality");parent.Add(box);
            int index=Mathf.Clamp(Mathf.RoundToInt(Career.tactic.mentality*4),0,4);
            var value=Text(box,"Mentalité · "+MentalityNames[index],"tac-mentality-value");
            var slider=new SliderInt(0,4){value=index,name="tactics-mentality"};slider.AddToClassList("tac-slider");box.Add(slider);
            slider.RegisterValueChangedCallback(e=>{Career.tactic.mentality=e.newValue/4f;Career.BindMatchTactic();SaveSoon();value.text="Mentalité · "+MentalityNames[Mathf.Clamp(e.newValue,0,4)];});
        }

        // Feuille de choix avec jauge : chaque ligne a un titre, un détail et une jauge facultative.
        void OpenRichSheet(string title,IList<(string title,string detail,float gauge,bool selected,Action pick)> rows,string name)
        {
            var back=new VisualElement{name=name};back.AddToClassList("tac-sheet-backdrop");root.Add(back);
            var panel=new VisualElement();panel.AddToClassList("tac-sheet-panel");back.Add(panel);
            var head=Row(panel,"tac-sheet-head");Heading(head,title);Button(head,"Fermer",()=>back.RemoveFromHierarchy());
            var list=Scroll(panel);list.AddToClassList("tac-sheet-list");
            for(int i=0;i<rows.Count;i++){var row=rows[i];var b=new Button(()=>{back.RemoveFromHierarchy();row.pick();}){name=name+"-option-"+i};b.AddToClassList("tac-sheet-option");b.AddToClassList("tac-rich");b.EnableInClassList("active",row.selected);
                var mark=new VisualElement{pickingMode=PickingMode.Ignore};mark.AddToClassList("tac-check");mark.EnableInClassList("on",row.selected);b.Add(mark);
                var texts=new VisualElement{pickingMode=PickingMode.Ignore};texts.AddToClassList("tac-grow");b.Add(texts);
                var t=new Label(row.title){pickingMode=PickingMode.Ignore};t.AddToClassList("tac-sheet-text");texts.Add(t);
                if(!string.IsNullOrEmpty(row.detail)){var d=new Label(row.detail){pickingMode=PickingMode.Ignore};d.AddToClassList("tac-sheet-detail");texts.Add(d);}
                if(row.gauge>=0){var g=Gauge(b,row.gauge);g.pickingMode=PickingMode.Ignore;}
                list.Add(b);}
            back.RegisterCallback<PointerDownEvent>(e=>{if(e.target==back)back.RemoveFromHierarchy();});
        }

        void OpenFormationSheet()
        {
            Career.TrackPreparation();var rows=new List<(string,string,float,bool,Action)>();
            foreach(var shape in Formations.All){string value=shape;var r=Career.RecordOfFormation(value);float fam=Career.FormationFamiliarityValue(value);
                string record=r==null||r.matches==0?"Jamais utilisé":r.matches+" match(s) · "+r.wins+"V "+r.draws+"N "+r.losses+"D · "+r.goalsFor+"-"+r.goalsAgainst;
                rows.Add((value,"Familiarité "+Mathf.RoundToInt(fam)+" % · "+record,fam,value==Career.tactic.formation,()=>{if(value==Career.tactic.formation)return;try{Career.ChangeTacticalFormation(Database,value);lineupUndo=null;SaveSoon();Build();}catch(Exception error){Message(error.Message);}}));}
            OpenRichSheet("Système de jeu",rows,"tactics-formation-sheet");
        }

        // Forme sans ballon : un second système facultatif, appliqué au placement défensif.
        void DefensiveShapeCard(VisualElement parent)
        {
            var card=Card(parent,"instruction-card");Text(card,"Forme sans ballon","section-title");
            var codes=new List<string>{""};codes.AddRange(Formations.All.Where(s=>s!=Career.tactic.formation));
            var names=codes.Select(c=>c==""?"Identique ("+Career.tactic.formation+")":c).ToList();
            Choice(card,"Système",names,Math.Max(0,codes.IndexOf(Career.tactic.defensiveFormation??"")),i=>{try{Career.SetDefensiveFormation(codes[i]);SaveSoon();Build();}catch(Exception error){Message(error.Message);}},"tactics-defensive-shape");
            Text(card,string.IsNullOrEmpty(Career.tactic.defensiveFormation)?"L’équipe défend dans le même système qu’elle attaque.":"En défense, l’équipe se replace en "+Career.tactic.defensiveFormation+" ; les postes se déplacent vers le plus proche (le terrain montre cette forme).","muted");
        }

        void TacticalGroup(VisualElement parent,string title,string hint=null){Text(parent,title,"tac-group");if(hint!=null)Text(parent,hint,"muted");}

        // Onglet Phases : transitions, relance du gardien, pressing, ligne défensive.
        void PhasesTab()
        {
            var scroll=Scroll(content);tacticsOuter=scroll;
            TacticalGroup(scroll,"Transitions");var transitions=Grid(scroll);
            InstructionToggle(transitions,"Après la perte","Contre-pressing",Career.tactic.counterPress,v=>Career.tactic.counterPress=v,"Presser immédiatement pour récupérer ; demande plus d’efforts et peut ouvrir des espaces.");
            InstructionToggle(transitions,"À la récupération","Contre-attaque",Career.tactic.counterAttack,v=>Career.tactic.counterAttack=v,"Accélérer vers l’avant lorsque l’adversaire est désorganisé.");
            TacticalGroup(scroll,"Relance du gardien");var keeper=Grid(scroll);var kcard=Card(keeper,"instruction-card");Text(kcard,"Relance","section-title");
            var codes=new[]{"short","mixed","long"};var hints=new[]{"Jeu court depuis la surface : moins de risque, mais un pressing haut adverse peut piéger.","Selon le jeu direct réglé dans Avec ballon.","Dégagement ou lancer long : on saute le pressing, mais on perd souvent le ballon."};var hint=Text(kcard,hints[Math.Max(0,Array.IndexOf(codes,Career.tactic.keeperDistribution))],"muted");
            Choice(kcard,"Relance",new List<string>{"Courte","Mixte","Longue"},Math.Max(0,Array.IndexOf(codes,Career.tactic.keeperDistribution)),i=>{Career.tactic.keeperDistribution=codes[i];hint.text=hints[i];Career.BindMatchTactic();SaveSoon();},"tactic-keeper-distribution");kcard.Remove(hint);kcard.Add(hint);
            TacticalGroup(scroll,"Pressing");var press=Grid(scroll);
            InstructionChoice(press,"Hauteur du pressing",new[]{"Très bas","Bas","Médian","Haut","Très haut"},Career.tactic.pressHeight,v=>Career.tactic.pressHeight=v,"Où l’équipe commence à presser : un pressing haut gêne la relance adverse mais étire le bloc.");
            TacticalGroup(scroll,"Ligne défensive");var line=Grid(scroll);
            InstructionToggle(line,"Hors-jeu","Piège du hors-jeu",Career.tactic.offsideTrap,v=>Career.tactic.offsideTrap=v,"La ligne monte d’un bloc pour piéger les attaquants ; une défense lente sera punie.");
        }

        // Styles prédéfinis (en tête de l’onglet Plans) : à appliquer puis à ajuster.
        void PresetsSection(VisualElement parent)
        {
            var card=Card(parent,"instruction-card");card.name="tactic-presets";Text(card,"Styles prédéfinis","section-title");var active=Career.ActivePreset();
            var hint=Text(card,active?.summary??"Appliquez un style, puis ajustez les curseurs : le système et les rôles ne changent pas.","muted");
            var row=Row(card,"instruction-options");row.AddToClassList("tac-choice");
            foreach(var preset in TacticPreset.All){var p=preset;var b=Button(row,p.label,()=>RunDecision(()=>{Career.ApplyTacticPreset(p.code);SaveSoon();Build();}));b.name="tactic-preset-"+p.code;b.EnableInClassList("active",active==p);}
            card.Remove(hint);card.Add(hint);
        }

        void MiniFormation(VisualElement parent,Slot[] slots,string caption)
        {
            var box=new VisualElement();box.AddToClassList("tac-mini-box");parent.Add(box);
            var pitch=new VisualElement();pitch.AddToClassList("tac-mini");pitch.style.width=MiniPitchWidth;pitch.style.height=MiniPitchWidth*MiniPitchRatio;box.Add(pitch);
            foreach(var s in slots){var dot=new VisualElement();dot.AddToClassList("tac-mini-dot");dot.style.left=Length.Percent(s.x);dot.style.top=Length.Percent(100-s.y);pitch.Add(dot);}
            Text(box,caption,"muted");
        }

        void DuelRow(VisualElement parent,ZoneDuel duel)
        {
            var row=new VisualElement();row.AddToClassList("tac-duel");parent.Add(row);
            var head=Row(row,"tac-duel-head");Text(head,duel.zone,"tac-label");var verdict=Text(head,duel.Verdict,"tac-verdict");verdict.AddToClassList(duel.Verdict=="Avantage"?"tac-verdict-good":duel.Verdict=="Danger"?"tac-verdict-bad":"tac-verdict-even");
            Gauge(row,duel.own,"Nous : "+duel.own.ToString("0"));var theirs=Gauge(row,duel.opponent,"Eux : "+duel.opponent.ToString("0"));theirs.AddToClassList("tac-gauge-opponent");
            Text(row,"Nous "+duel.own.ToString("0")+" · Eux "+duel.opponent.ToString("0"),"muted");
        }

        // Vue de l’adjoint : forces et faiblesses, face à l’adversaire, bilan par système.
        void TacticsInsight(VisualElement parent)
        {
            var staff=Career.Staff("assistant");
            // Déplié : constats de l'adjoint à gauche, adversaire et bilans à droite.
            var (findingsColumn,aside)=SplitColumns(parent,"tactic-insight-columns");parent=findingsColumn;
            Text(parent,"Analyse de la tactique","tac-group");Text(parent,"Adjoint · tactique "+staff.tactics+" / 20. Plus il est compétent, plus l’analyse est complète et précise.","muted");
            var grid=Grid(parent);
            foreach(var finding in Career.AssistantTacticalAnalysis(Database)){var card=Card(grid,"instruction-card");card.AddToClassList("tac-finding");card.AddToClassList(finding.strength?"tac-finding-good":"tac-finding-bad");
                Text(card,(finding.strength?"Point fort · ":"À surveiller · ")+finding.title,"section-title");Text(card,finding.text,"muted");if(!string.IsNullOrEmpty(finding.suggestion))Text(card,"Suggestion : "+finding.suggestion,"tac-suggestion");}
            parent=aside;
            var report=Career.world!=null?Career.BuildOppositionReport(Database):null;
            if(report!=null){
                Text(parent,"Face à "+report.clubName,"tac-group");var compare=Card(parent,"instruction-card");compare.name="tactic-opponent";var sides=Row(compare,"tac-versus");
                MiniFormation(sides,Career.tactic.withoutBall,"Vous · "+Career.tactic.formation);Text(sides,"contre","tac-label");
                var expected=MatchSimulation.OpponentTactic(Database,report.club,Career.lineup??Core.Career.Select(Database,Career.club,Career.tactic));MiniFormation(sides,expected.withoutBall,report.clubName+" · "+report.formation);
                Text(compare,"Système attendu : "+report.formation+" · "+report.style,"muted");
                foreach(var duel in Career.OpponentDuels(Database,report))DuelRow(compare,duel);
            }
            Text(parent,"Bilan par système","tac-group");var records=Career.formationRecords?.Where(r=>r.matches>0).OrderByDescending(r=>r.matches).ToList()??new List<FormationRecord>();
            if(records.Count==0)Text(parent,"Aucun match joué avec un système suivi : les bilans apparaissent après la prochaine rencontre.","muted");
            else{var table=Card(parent,"instruction-card");table.name="tactic-formation-stats";foreach(var r in records){var row=Row(table,"tac-stat-row");Text(row,r.formation,"tac-stat-name");Text(row,r.matches+" J · "+r.wins+"V "+r.draws+"N "+r.losses+"D · buts "+r.goalsFor+"-"+r.goalsAgainst+" · xG "+(r.xg/r.matches).ToString("0.0")+" / match","muted");}}
        }
    }
}
