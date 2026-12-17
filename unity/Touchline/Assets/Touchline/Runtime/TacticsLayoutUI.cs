using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Écran Tactique : en-tête compact, terrain entier à l'échelle, panneau latéral unique
    // (un seul défilement). Les classes de style ajoutées portent le préfixe `tac-`.
    public sealed partial class TouchlineApp
    {
        // Largeur / hauteur du terrain affiché (les postes sont des pourcentages).
        const float TacPitchAspect=.72f;
        // Vrai sur l'onglet Sans ballon (hors placement) : le terrain montre le système défensif choisi.
        bool pitchDefensiveView;
        // Seuils de condition (0 à 100) pour la couleur de l'anneau des joueurs.
        const float TacConditionGood=80f,TacConditionMid=60f;
        // Au plus 5 choix et ce nombre de caractères : boutons visibles ensemble, sinon feuille de choix.
        const int TacChipMaxOptions=5,TacChipMaxChars=64;

        static VisualElement Grid(VisualElement parent){var g=new VisualElement();g.AddToClassList("tac-grid");parent.Add(g);return g;}

        // Choix parmi quelques options courtes : boutons côte à côte ; sinon un champ qui ouvre une feuille sombre.
        VisualElement Choice(VisualElement parent,string label,IList<string> options,int index,Action<int> apply,string name)
        {
            if(options.Count<=TacChipMaxOptions&&options.Sum(o=>o.Length)<=TacChipMaxChars)
            {var buttons=Segmented(parent,options.ToArray(),index,apply,name);buttons[0].parent.AddToClassList("tac-choice");return buttons[0].parent;}
            int current=Mathf.Clamp(index,0,options.Count-1);var field=new Button{name=name};field.AddToClassList("tac-picker");parent.Add(field);
            void Refresh(){field.text=label+" : "+options[current];}Refresh();
            field.clicked+=()=>OpenChoiceSheet(label,options,current,i=>{current=i;Refresh();apply(i);});
            return field;
        }

        void OpenChoiceSheet(string title,IList<string> options,int selected,Action<int> pick)
        {
            var back=new VisualElement{name="tac-sheet"};back.AddToClassList("tac-sheet-backdrop");root.Add(back);
            var panel=new VisualElement();panel.AddToClassList("tac-sheet-panel");back.Add(panel);
            var head=Row(panel,"tac-sheet-head");Heading(head,title);Button(head,"Fermer",()=>back.RemoveFromHierarchy());
            var list=Scroll(panel);list.AddToClassList("tac-sheet-list");
            for(int i=0;i<options.Count;i++){int index=i;var b=new Button(()=>{back.RemoveFromHierarchy();pick(index);}){name="tac-sheet-option-"+i};b.AddToClassList("tac-sheet-option");b.EnableInClassList("active",i==selected);
                var mark=new VisualElement{pickingMode=PickingMode.Ignore};mark.AddToClassList("tac-check");mark.EnableInClassList("on",i==selected);b.Add(mark);
                var text=new Label(options[i]){pickingMode=PickingMode.Ignore};text.AddToClassList("tac-sheet-text");b.Add(text);list.Add(b);}
            back.RegisterCallback<PointerDownEvent>(e=>{if(e.target==back)back.RemoveFromHierarchy();});
        }

        void Tactics()
        {
            pitchDefensiveView=false;if(arena!=null)arena.Paused=true;selectedSlot=Mathf.Clamp(selectedSlot,0,10);if(tacticalFeedbackState!=TacticalSelectionState())tacticalFeedback=null;
            TacticsHeader();TacticContextRow();
            if(tacticalTab=="Transitions")tacticalTab="Phases";
            if(!(root.ClassListContains("narrow")&&tacticalTab=="Composition"))TacticsOverviewStrip();
            if(tacticalTab=="Adjoint"){var advice=Scroll(content);Heading(advice,"Lecture de votre adjoint");TacticalAdvicePanel(advice);var fold=advice.Q<Foldout>();if(fold!=null)fold.value=true;TacticsInsight(advice);return;}
            if(tacticalTab=="Phases"){PhasesTab();return;}if(tacticalTab=="Rôles"){RolesTab();return;}if(tacticalTab=="Coups arrêtés"){SetPiecesTab();return;}if(tacticalTab=="Plans"){PlansTab();return;}
            if(tacticalTab!="Composition"){TacticalInstructions();return;}
            var toolbar=Row(content,"tactics-tools");toolbar.AddToClassList("tac-tools");
            Text(toolbar,Career.match==null?"Glissez pour permuter. Touchez un poste, puis un remplaçant.":"Glissez pour permuter. Préparez les entrées du banc au prochain arrêt de jeu.","muted");
            if(Career.match==null){var undo=Button(toolbar,"Annuler",()=>{if(lineupUndo==null)return;Career.lineup=lineupUndo;lineupUndo=null;SaveSoon();Build();});undo.name="tactics-undo";undo.SetEnabled(lineupUndo!=null);Button(toolbar,"Onze conseillé",()=>{lineupUndo=(string[])Career.lineup.Clone();Career.lineup=Core.Career.Select(Database,Career.club,Career.tactic);SaveSoon();Build();}).name="tactics-advised";}
            else Text(toolbar,Career.match.substitutions[0]+" / 5 changements · "+Career.match.homeWindows.Count+" / 3 fenêtres utilisées","muted");
            var side=TacticsWorkspace(true,false,false);
            SelectedPlayerCard(side);PendingChanges(side);
            var filter=new TextField("Rechercher"){value=benchSearch,name="tactics-bench-search",tooltip="Rechercher un joueur, avec ou sans accents"};side.Add(filter);filter.RegisterValueChangedCallback(e=>{benchSearch=e.newValue;PopulateTacticalBench();});
            var all=new Toggle("Inclure les titulaires pour permuter"){value=includeStarters,name="tactics-include-starters"};side.Add(all);all.RegisterValueChangedCallback(e=>{includeStarters=e.newValue;PopulateTacticalBench();});
            benchList=new VisualElement();benchList.AddToClassList("tac-bench-list");side.Add(benchList);PopulateTacticalBench();
            TacticsSystemCard(side);
        }

        // Carte « Le système » : familiarité, cohésion, bilan du système et principaux constats de l'adjoint.
        void TacticsSystemCard(VisualElement parent)
        {
            var card=SectionCard(parent,"Le système · "+Career.tactic.formation,"Analyse complète",()=>{tacticalTab="Adjoint";placement=false;Build();},"tactics-system");card.AddToClassList("tac-system");
            float familiarity=Career.TacticalFamiliarity(),cohesion=Career.Cohesion(Career.lineup.Take(11).Where(id=>id!=null));
            Meter(card,"Familiarité tactique",familiarity/100f,familiarity.ToString("0")+" %",familiarity>=TacWellDrilled?ToneLime:familiarity>=TacHalfDrilled?ToneBlue:ToneOrange).name="tactics-familiarity";
            Meter(card,"Cohésion du onze",cohesion/100f,cohesion.ToString("0")+" %",cohesion>=TacWellDrilled?ToneLime:cohesion>=TacHalfDrilled?ToneBlue:ToneOrange).name="tactics-cohesion";
            var record=Career.formationRecords?.FirstOrDefault(r=>r.formation==Career.tactic.formation&&r.matches>0);
            if(record!=null)KeyValue(card,"Bilan avec ce système",record.matches+" J · "+record.wins+"V "+record.draws+"N "+record.losses+"D · buts "+record.goalsFor+"-"+record.goalsAgainst);
            var findings=Career.AssistantTacticalAnalysis(Database);
            foreach(var f in findings.Where(f=>f.strength).Take(2).Concat(findings.Where(f=>!f.strength).Take(2)))
                ListItem(card,f.title,f.text,()=>{tacticalTab="Adjoint";placement=false;Build();},dotTone:f.strength?ToneLime:ToneOrange,tag:f.strength?"Force":"Faiblesse",tagTone:f.strength?ToneLime:ToneOrange);
            if(findings.Count==0)Text(card,"Votre adjoint n’a pas encore d’analyse : composez un onze complet.","muted");
            Text(card,"La familiarité progresse avec les séances tactiques et la préparation des matchs ; la cohésion avec le temps passé ensemble.","tl-hint");
        }
        const float TacWellDrilled=75f,TacHalfDrilled=50f; // seuils (0-100) de familiarité et de cohésion : bien rodé / en cours

        // Bandeau de la refonte : système, mentalité, niveau, condition et absents du onze (masqué sur la composition pliée pour garder le terrain).
        void TacticsOverviewStrip()
        {
            var eleven=Career.lineup.Take(11).Where(id=>id!=null).Select(Database.Find).Where(p=>p!=null).ToList();if(eleven.Count==0)return;
            float fitness=eleven.Average(p=>PlayerFitness(p));int absent=eleven.Count(p=>!Career.Available(p.id));
            StatStrip(content,"tactics-overview",("système",Career.tactic.formation,null),("mentalité",PhoneShortcuts.MentalityLabels[PhoneShortcuts.NearestMentality(Career.tactic.mentality)],null),
                ("note du onze",eleven.Average(p=>p.rating).ToString("0"),null),("condition",fitness.ToString("0")+" %",fitness<TiredFitness?ToneOrange:ToneLime),("absents",absent.ToString(),absent>0?ToneRed:null));
        }

        void TacticsHeader()
        {
            var head=Row(content,"tactics-title");head.AddToClassList("tac-head");Heading(head,"Tactique");
            TacticsFormationControl(head);
            var advice=Button(head,"Adjoint",()=>{tacticalTab="Adjoint";placement=false;Build();});advice.name="tactics-adjoint";advice.AddToClassList("tac-pill");advice.tooltip="Lecture tactique de votre adjoint";advice.EnableInClassList("active",tacticalTab=="Adjoint");
            var shareLineup=Button(head,"Partager",ShareLineup);shareLineup.name="tactics-share";shareLineup.AddToClassList("tac-pill");shareLineup.tooltip="Composition en image PNG";
            TacticsMentality(head);
            if(Career.match!=null){var back=Button(head,"Retour au match",()=>Navigate("Match"));back.name="tactics-return-match";back.AddToClassList("primary");}
            // Onglets soulignés de la charte, sur une ligne défilante (plié comme déplié) : libellés jamais coupés.
            TabStrip(content,new[]{"Composition","Rôles","Avec ballon","Sans ballon","Phases","Coups arrêtés","Plans"}.Select(t=>(t,t,"tactics-tab-"+t)).ToArray(),tacticalTab,tab=>{tacticalTab=tab;placement=false;Build();}).name="tactics-tabs";
        }

        // Terrain à gauche (déplié) ou en haut (plié), puis un unique panneau défilant.
        VisualElement TacticsWorkspace(bool withPitch,bool withBall,bool allowPlacement)
        {
            if(root.ClassListContains("narrow")){
                // Le terrain reste fixe en haut de la page ; seul le panneau dessous défile (fiche du joueur, remplaçants).
                VisualElement top=null;
                if(withPitch){top=new VisualElement();top.AddToClassList("tac-pitch-holder");top.style.flexGrow=0;top.style.flexShrink=0;top.style.height=Mathf.Clamp(root.resolvedStyle.height*TacNarrowPitchShare,TacNarrowPitchMin,TacNarrowPitchMax);content.Add(top);CreateTacticalPitch(top,withBall,allowPlacement);var fitted=top;top.RegisterCallback<GeometryChangedEvent>(_=>FitTacticalPitch(fitted));}
                var page=Scroll(content);tacticsOuter=page;
                var below=new VisualElement();below.AddToClassList("tactics-bench");below.AddToClassList("tac-side");page.Add(below);return below;
            }
            var ws=new VisualElement();ws.AddToClassList("tactics-workspace");ws.AddToClassList("tac-workspace");content.Add(ws);
            if(withPitch){var holder=new VisualElement();holder.AddToClassList("tac-pitch-holder");ws.Add(holder);CreateTacticalPitch(holder,withBall,allowPlacement);holder.RegisterCallback<GeometryChangedEvent>(_=>FitTacticalPitch(holder));}
            var side=Scroll(ws);side.AddToClassList("tactics-bench");side.AddToClassList("tac-side");tacticsOuter=side;return side;
        }

        // Plié : le terrain garde une hauteur proportionnelle à l'écran ; le terrain est fixe et le panneau dessous défile.
        const float TacNarrowPitchShare=.33f,TacNarrowPitchMin=250f,TacNarrowPitchMax=400f; // part de la hauteur de l'écran, puis bornes (dp)

        // Le terrain remplit la zone disponible en gardant ses proportions : jamais coupé.
        void FitTacticalPitch(VisualElement holder)
        {
            var pitch=tacticalPitch;if(pitch==null||pitch.parent!=holder)return;float w=holder.contentRect.width,h=holder.contentRect.height;if(w<=1||h<=1)return;
            float pw=Mathf.Min(w,h*TacPitchAspect),ph=pw/TacPitchAspect;
            if(Mathf.Abs(pitch.resolvedStyle.width-pw)>.5f||Mathf.Abs(pitch.resolvedStyle.height-ph)>.5f){pitch.style.width=pw;pitch.style.height=ph;}
        }

        void CreateTacticalPitch(VisualElement parent,bool withBall,bool allowPlacement)
        {
            tacticalPitch=new VisualElement{name="tactical-pitch"};tacticalPitch.AddToClassList("pitch");tacticalPitch.AddToClassList("tactics-board");tacticalPitch.AddToClassList("tac-pitch");parent.Add(tacticalPitch);PitchLines(tacticalPitch);
            tacticalField=new VisualElement{pickingMode=PickingMode.Ignore};tacticalField.AddToClassList("tac-field");tacticalPitch.Add(tacticalField);var slots=withBall?Career.tactic.withBall:pitchDefensiveView&&Career.tactic.defensiveSlots!=null&&Career.tactic.defensiveSlots.Length==11?Career.tactic.defensiveSlots:Career.tactic.withoutBall;
            for(int i=0;i<11;i++){
                int index=i;var p=Database.Find(Lineup[i]);float condition=PlayerFitness(p);
                var chip=new VisualElement{name="tactical-slot-"+i,focusable=true,tooltip=p.name+" · "+FrenchFootballPositions.Short(slots[i].role)+" · "+condition.ToString("0")+" %"};chip.AddToClassList("tac-chip");chip.EnableInClassList("selected-player",i==selectedSlot);tacticalField.Add(chip);tacticalTokens[i]=chip;Position(chip,slots[i]);
                var dot=new VisualElement();dot.AddToClassList("tac-dot");dot.AddToClassList(condition>=TacConditionGood?"tac-cond-good":condition>=TacConditionMid?"tac-cond-mid":"tac-cond-low");chip.Add(dot);Text(dot,p.number.ToString(),"tac-number");Text(chip,MatchPlayerLabels.Surname(p.name,p.nationality),"tac-name");
                foreach(var part in chip.Query<VisualElement>().ToList())if(part!=chip)part.pickingMode=PickingMode.Ignore;
                bool excluded=Career.match?.actors[i].sentOff==true;chip.EnableInClassList("unavailable-player",excluded||!Career.Available(p.id));
                AttachTacticalDrag(chip,p.id,index,allowPlacement);chip.RegisterCallback<NavigationSubmitEvent>(e=>{if(selectedSlot!=index)tacticalFeedback=null;selectedSlot=index;Build();FocusTacticalSelection();e.StopPropagation();});
            }
        }

        static string TacFamiliarity(Core.PlayerData p,string role)=>p.Familiarity(role)!='\0'?Core.PositionFamiliarity.Label(p.Familiarity(role)):p.Fit(role)>=.8f?"Poste proche":"Hors poste";

        // Carte du joueur sélectionné : rôle, mission, consigne individuelle, familiarité.
        void SelectedPlayerCard(VisualElement side)
        {
            var selected=Database.Find(Lineup[selectedSlot]);var slot=Career.tactic.withoutBall[selectedSlot];string position=slot.role;
            var card=Card(side,"selected-post");card.AddToClassList("tac-selected");
            var head=Row(card,"tac-selected-head");var info=new VisualElement();info.AddToClassList("tac-grow");head.Add(info);
            Text(info,selected.number+"  "+selected.name,"section-title");
            Text(info,FrenchFootballPositions.Short(position)+" · "+FrenchFootballPositions.Label(position)+" · "+PlayerFitness(selected).ToString("0")+" % de condition","muted");
            Button(head,"Fiche",()=>PlayerProfile(selected.id)).AddToClassList("tac-pill");
            var facts=Row(card,"tac-facts");
            Button(facts,"Rôle : "+TacticalRoles.Find(slot.playerRole).label,()=>{tacticalTab="Rôles";Build();}).AddToClassList("tac-pill");
            Text(facts,"Familiarité : "+TacFamiliarity(selected,position),"tac-fact");
            Text(card,"Mission","tac-label");var duties=new[]{"defend","support","attack"};string current=Career.tactic.withBall[selectedSlot].duty;
            var duty=Choice(card,"Mission",new[]{"Défense","Soutien","Attaque"},Math.Max(0,Array.IndexOf(duties,current)),i=>{Career.tactic.withBall[selectedSlot].duty=duties[i];SaveSoon();},"tactics-player-duty");duty.SetEnabled(selectedSlot!=0);
            Text(card,"Consigne individuelle","tac-label");string instruction=slot.instruction??"";
            var individual=Choice(card,"Consigne",PlayerInstructions.All.Select(PlayerInstructions.Label).ToList(),Mathf.Max(0,Array.IndexOf(PlayerInstructions.All,instruction)),i=>{PlayerInstructions.Set(Career.tactic,selectedSlot,PlayerInstructions.All[i]);SaveSoon();Build();},"tactics-player-instruction");individual.SetEnabled(selectedSlot!=0);
            if(selectedSlot!=0)Text(card,PlayerInstructions.Tradeoff(instruction),"muted");
            if(!string.IsNullOrEmpty(tacticalFeedback)){var feedback=Text(card,tacticalFeedback,"tactics-feedback");feedback.name="tactics-assignment-feedback";}
        }

        void TacticalInstructions()
        {
            bool narrow=root.ClassListContains("narrow");
            bool with=tacticalTab=="Avec ballon";var tools=Row(content,"tactics-tools");tools.AddToClassList("tac-tools");Text(tools,with?"Organisation en possession":"Organisation défensive","section-title");
            var move=new Toggle("Déplacer les postes"){value=placement};tools.Add(move);move.RegisterValueChangedCallback(e=>{placement=e.newValue;Build();});
            if(narrow){var preview=Button(tools,phasePitchVisible?"Masquer le terrain":"Voir le terrain",()=>{phasePitchVisible=!phasePitchVisible;Build();});preview.name="phase-pitch-preview";preview.SetEnabled(!placement);}
            pitchDefensiveView=!with&&!placement;
            var side=TacticsWorkspace(!narrow||placement||phasePitchVisible,with,placement);
            Text(side,placement?"Glissez un poste vers sa nouvelle zone. Seule cette phase est modifiée.":"Activez Déplacer les postes pour ajuster la structure. Les permutations se font dans Composition.","muted");
            if(with)DeliveryInstructions(side);else DefensiveShapeCard(side);
            if(with){InstructionChoice(side,"Largeur offensive",new[]{"Étroite","Resserrée","Normale","Large","Très large"},Career.tactic.width,v=>Career.tactic.width=v,"Écarte les joueurs pour ouvrir les couloirs, au prix de soutiens plus éloignés.");InstructionChoice(side,"Rythme",new[]{"Très patient","Patient","Normal","Rapide","Très rapide"},Career.tactic.tempo,v=>Career.tactic.tempo=v,"Accélère la circulation et les décisions ; exige plus de qualité technique.");InstructionChoice(side,"Longueur des passes",new[]{"Très courtes","Courtes","Mixtes","Directes","Très directes"},Career.tactic.directness,v=>Career.tactic.directness=v,"Privilégie les relais proches ou des transmissions plus longues.");InstructionChoice(side,"Prise de risque",new[]{"Très prudente","Prudente","Équilibrée","Offensive","Très offensive"},Career.tactic.mentality,v=>Career.tactic.mentality=v,"Fait avancer davantage de joueurs, avec moins de couverture derrière eux.");InstructionToggle(side,"Dernier tiers","Construire dans la surface",Career.tactic.workIntoBox,v=>Career.tactic.workIntoBox=v,"Cherche une meilleure position avant de tirer ; réduit les tentatives lointaines.");}
            else{InstructionChoice(side,"Ligne défensive",new[]{"Très basse","Basse","Normale","Haute","Très haute"},Career.tactic.line,v=>Career.tactic.line=v,"Rapproche la défense du milieu, mais laisse davantage de profondeur dans son dos.");InstructionChoice(side,"Déclenchement du pressing",new[]{"Rare","Mesuré","Normal","Fréquent","Très intense"},Career.tactic.pressing,v=>Career.tactic.pressing=v,"Augmente la pression sur le porteur et la fatigue de votre équipe.");InstructionChoice(side,"Largeur du bloc",new[]{"Très resserré","Resserré","Normal","Large","Très large"},Career.tactic.defensiveWidth,v=>Career.tactic.defensiveWidth=v,"Protège l’axe ou les côtés ; écarter le bloc ouvre davantage d’intervalles au centre.");}
        }

        void DeliveryInstructions(VisualElement parent)
        {
            var card=Card(parent,"instruction-card");Text(card,"Orientation des attaques","section-title");
            var focusCodes=new[]{"balanced","left","centre","right"};
            Text(card,"Construire","tac-label");Choice(card,"Construire",new List<string>{"Tous les couloirs","Côté gauche","Dans l’axe","Côté droit"},Math.Max(0,Array.IndexOf(focusCodes,Career.tactic.attackFocus)),i=>{Career.tactic.attackFocus=focusCodes[i];Career.BindMatchTactic();SaveSoon();},"tactic-attack-focus");
            Text(card,"Favorise les partenaires disponibles dans ce couloir. Le porteur conserve la possibilité de jouer ailleurs si la passe est risquée.","muted");
            var crossCodes=new[]{"mixed","low","floated"};
            Text(card,"Centres","tac-label");Choice(card,"Centres",new List<string>{"Variés","Rasants","Aériens"},Math.Max(0,Array.IndexOf(crossCodes,Career.tactic.crossing)),i=>{Career.tactic.crossing=crossCodes[i];Career.BindMatchTactic();SaveSoon();},"tactic-crossing-style");
            Text(card,"Variés : selon le couloir libre. Un centre rasant arrive rapidement dans les pieds ; un ballon aérien laisse davantage de temps aux appels et aux duels de tête.","muted");
        }

        void InstructionToggle(VisualElement parent,string title,string label,bool value,Action<bool> apply,string explanation){var card=Card(parent,"instruction-card");Text(card,title,"section-title");var toggle=new Toggle(label){value=value};card.Add(toggle);toggle.RegisterValueChangedCallback(e=>{apply(e.newValue);SaveSoon();});Text(card,explanation,"muted");}
    }
}
