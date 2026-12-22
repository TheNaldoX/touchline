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
        const float TacPitchAspect=.72f,TacPitchMaxAspect=1f,TacPitchMaxAspectNarrow=1.02f,TacPitchMaxAspectLow=1.2f; // le terrain s'élargit jusque-là pour espacer les noms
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

        VisualElement tacticsBody;Button tacticsFormationButton;
        static readonly (string key,string label,string name)[] TacticsNav={("Composition","Composition","tactics-tab-Composition"),("Rôles","Rôles","tactics-tab-Rôles"),
            ("Avec ballon","Avec ballon","tactics-tab-Avec ballon"),("Sans ballon","Sans ballon","tactics-tab-Sans ballon"),("Phases","Transitions","tactics-tab-Phases"),
            ("Coups arrêtés","Coups arrêtés","tactics-tab-Coups arrêtés"),("Plans","Plans","tactics-tab-Plans"),("Adjoint","Adjoint","tactics-adjoint")};
        void UseTacticsStyles(){var sheet=Resources.Load<StyleSheet>("UI/Tactics");if(sheet!=null&&!root.styleSheets.Contains(sheet))root.styleSheets.Add(sheet);}
        static string TacticsFormationLabel(Tactic t)=>t.formation+(string.IsNullOrEmpty(t.defensiveFormation)?"":" / "+t.defensiveFormation);

        // Une rangée (système, onglets) puis le corps : changer d'onglet ou de choix ne reconstruit que le corps.
        void Tactics()
        {
            UseTacticsStyles();if(arena!=null)arena.Paused=true;selectedSlot=Mathf.Clamp(selectedSlot,0,10);if(tacticalFeedbackState!=TacticalSelectionState())tacticalFeedback=null;
            if(tacticalTab=="Transitions")tacticalTab="Phases";
            var nav=Row(content,"tac-nav");nav.name="tactics-tabs";
            Career.TrackPreparation();tacticsFormationButton=Button(nav,TacticsFormationLabel(Career.tactic),OpenFormationSheet);tacticsFormationButton.name="tactics-formation";tacticsFormationButton.AddToClassList("tac-nav-formation");tacticsFormationButton.tooltip="Changer de système";
            foreach(var tab in TacticsNav){var key=tab.key;var b=Button(nav,tab.label,()=>SwitchTacticsTab(key));b.name=tab.name;b.AddToClassList("tac-nav-tab");b.EnableInClassList("active",key==tacticalTab);}
            if(Career.match!=null){var back=Button(nav,"Retour au match",()=>Navigate("Match"));back.name="tactics-return-match";back.AddToClassList("primary");back.AddToClassList("tac-nav-return");}
            tacticsBody=new VisualElement{name="tactics-body"};tacticsBody.AddToClassList("tac-body");content.Add(tacticsBody);
            FillTacticsBody();
        }

        // Écran bas (paysage) : la rangée passe en tête du volet de droite pour laisser toute la hauteur au terrain.
        void PlaceTacticsNav(VisualElement column)
        {
            var nav=content.Q("tactics-tabs");if(nav==null)return;
            if(column!=null)column.Insert(0,nav);else if(nav.parent!=content)content.Insert(content.IndexOf(tacticsBody),nav);
        }

        void FillTacticsBody()
        {
            PlaceTacticsNav(null); // avant de vider le corps, qui peut la contenir
            ClearTacticalDrag();tacticsBody.Clear();tacticalPitch=null;tacticalField=null;benchList=null;tacticsOuter=null;pitchDefensiveView=false;
            if(tacticalTab=="Adjoint"){var advice=Scroll(tacticsBody);tacticsOuter=advice;Heading(advice,"Lecture de votre adjoint");TacticalAdvicePanel(advice);var fold=advice.Q<Foldout>();if(fold!=null)fold.value=true;TacticsInsight(advice);return;}
            if(tacticalTab=="Phases"){PhasesTab();return;}if(tacticalTab=="Rôles"){RolesTab();return;}if(tacticalTab=="Coups arrêtés"){SetPiecesTab();return;}if(tacticalTab=="Plans"){PlansTab();return;}
            if(tacticalTab!="Composition"){TacticalInstructions();return;}
            CompositionView();
        }

        void SwitchTacticsTab(string tab)
        {
            if(tab==tacticalTab)return;
            RememberScrolls(ScrollPageKey,ScrollFormat);tacticalTab=tab;placement=false;ShowTacticsBody();
        }
        // Même onglet, contenu à jour : les listes restent là où elles sont. Hors écran Tactique, ne fait rien.
        void RefreshTactics()
        {
            if(page!="Tactique"||tacticsBody?.panel==null)return;
            RememberScrolls(ScrollPageKey,ScrollFormat);ShowTacticsBody();
        }
        void ShowTacticsBody()
        {
            foreach(var tab in TacticsNav)content.Q<Button>(tab.name)?.EnableInClassList("active",tab.key==tacticalTab);
            if(tacticsFormationButton!=null)tacticsFormationButton.text=TacticsFormationLabel(Career.tactic);
            FillTacticsBody();builtScrollKey=ScrollPageKey;RestoreScrolls(builtScrollKey);
        }
        // Toucher un poste : le volet montre ses remplaçants, lus depuis le début.
        void SelectSlot(int index)
        {
            bool other=selectedSlot!=index;if(other)tacticalFeedback=null;selectedSlot=index;RefreshTactics();
            if(other&&tacticsOuter!=null){scrollPending.Remove(tacticsOuter);tacticsOuter.scrollOffset=Vector2.zero;}
        }

        // Composition : terrain à gauche sur toute la hauteur (au-dessus en plié), volet du poste choisi à côté.
        // Le volet garde en tête le joueur à remplacer et la recherche ; seuls les remplaçants et les compléments défilent.
        void CompositionView()
        {
            bool narrow=root.ClassListContains("narrow");
            var ws=new VisualElement();ws.AddToClassList("tac-workspace");ws.AddToClassList("tac-composition");ws.EnableInClassList("tac-stacked",narrow);tacticsBody.Add(ws);
            var holder=new VisualElement();holder.AddToClassList("tac-pitch-holder");ws.Add(holder);
            if(narrow)holder.style.height=Mathf.Clamp(root.resolvedStyle.height*TacNarrowPitchShare,TacNarrowPitchMin,TacNarrowPitchMax);
            CreateTacticalPitch(holder,false,false);holder.RegisterCallback<GeometryChangedEvent>(_=>FitTacticalPitch(holder));
            var column=new VisualElement();column.AddToClassList("tac-column");ws.Add(column);
            bool lowScreen=root.ClassListContains("short-wide");if(lowScreen)PlaceTacticsNav(column);
            SelectionHeader(column);
            var filterRow=new VisualElement();filterRow.AddToClassList("tac-filter-row");column.Add(filterRow);
            var filter=new TextField{value=benchSearch,name="tactics-bench-search",tooltip="Rechercher un joueur, avec ou sans accents"};filter.textEdition.placeholder="Rechercher";filterRow.Add(filter);filter.RegisterValueChangedCallback(e=>{benchSearch=e.newValue;PopulateTacticalBench();});
            var all=new Toggle("Titulaires"){value=includeStarters,name="tactics-include-starters",tooltip="Inclure les titulaires pour permuter deux joueurs du onze"};filterRow.Add(all);all.RegisterValueChangedCallback(e=>{includeStarters=e.newValue;PopulateTacticalBench();});
            if(Career.match==null)Button(filterRow,"Onze conseillé",()=>{var before=(string[])Career.lineup.Clone();Career.lineup=Core.Career.Select(Database,Career.club,Career.tactic);LineupChanged(before,"Onze conseillé aligné.");}).name="tactics-advised";
            var side=Scroll(column);side.name="tactics-side";side.AddToClassList("tactics-bench");side.AddToClassList("tac-side");tacticsOuter=side;
            // Écran étroit ou bas : le raccourci vers un blessé défile avec la liste, pour ne pas la réduire.
            if(narrow||lowScreen)UnavailableShortcut(side);else UnavailableShortcut(column,column.IndexOf(filterRow));
            PendingChanges(side);
            benchList=new VisualElement();benchList.AddToClassList("tac-bench-list");side.Add(benchList);PopulateTacticalBench();
            Text(side,CompositionSummary(),"muted").name="tactics-summary";
            var share=Button(side,"Partager la composition",ShareLineup);share.name="tactics-share";share.AddToClassList("tac-pill");share.tooltip="Composition en image PNG";
            var detail=new Foldout{text="Rôle, mission et consigne du joueur",value=false,name="tactics-player-detail"};side.Add(detail);SelectedPlayerCard(detail);
            TacticsSystemCard(side);
        }

        // Résumé du onze (et des changements restants pendant un match).
        string CompositionSummary()
        {
            var eleven=Career.lineup.Take(11).Where(id=>id!=null).Select(Database.Find).Where(p=>p!=null).ToList();if(eleven.Count==0)return "Composez votre onze.";
            float fitness=eleven.Average(p=>PlayerFitness(p));int absent=eleven.Count(p=>!Career.Available(p.id));
            return "Note du onze "+eleven.Average(p=>p.rating).ToString("0")+" · condition "+fitness.ToString("0")+" % · "+(absent==0?"aucun absent":absent+(absent>1?" absents":" absent"));
        }
        // Premier titulaire indisponible (avant match) : un raccourci vers son poste.
        int UnavailableSlot(){if(Career.match!=null)return -1;for(int i=0;i<11;i++)if(Lineup[i]!=null&&!Career.Available(Lineup[i]))return i;return -1;}

        // En tête du volet : qui sera remplacé, le dernier changement, la fiche et l'annulation.
        void SelectionHeader(VisualElement column)
        {
            var selected=Database.Find(Lineup[selectedSlot]);var slot=Career.tactic.withoutBall[selectedSlot];
            var head=new VisualElement{name="tactics-selection"};head.AddToClassList("tac-banner");column.Add(head);
            var info=new VisualElement();info.AddToClassList("tac-grow");head.Add(info);
            Text(info,FrenchFootballPositions.Short(slot.role)+" · "+selected.name,"tac-selected-name").name="tactics-selected-name";
            Text(info,"Note "+Mathf.RoundToInt(selected.rating)+" · "+PlayerFitness(selected).ToString("0")+" % · "+TacFamiliarity(selected,slot.role)+(Career.Available(selected.id)?"":" · indisponible"),"tac-selected-detail");
            if(Career.match!=null)Text(info,Career.match.substitutions[0]+" / 5 changements · "+Career.match.homeWindows.Count+" / 3 fenêtres","tac-selected-detail");
            if(!string.IsNullOrEmpty(tacticalFeedback))Text(info,tacticalFeedback,"tactics-feedback").name="tactics-assignment-feedback";
            Button(head,"Fiche",()=>PlayerProfile(selected.id)).AddToClassList("tac-pill");
            if(Career.match==null&&lineupUndo!=null){var undo=Button(head,"Annuler",UndoLineup);undo.name="tactics-undo";undo.AddToClassList("tac-pill");}
        }
        void UnavailableShortcut(VisualElement parent,int at=-1)
        {
            int slot=UnavailableSlot();if(slot<0||slot==selectedSlot)return;
            var warn=Button(parent,"Indisponible dans le onze : "+Database.Find(Lineup[slot]).name,()=>SelectSlot(slot));warn.name="tactics-absent";warn.AddToClassList("tac-absent");if(at>=0)parent.Insert(at,warn);
        }
        void UndoLineup(){if(lineupUndo==null||Career.match!=null)return;Career.lineup=lineupUndo;lineupUndo=null;tacticalFeedback=null;SaveSoon();RefreshTactics();}
        // Onze modifié avant match : annulable depuis le bandeau et depuis le volet.
        void LineupChanged(string[] before,string message)
        {
            lineupUndo=before;tacticalFeedback=message;tacticalFeedbackState=TacticalSelectionState();SaveSoon();RefreshTactics();ToastUndo(message,UndoLineup);
        }

        // Carte « Le système » : familiarité, cohésion, bilan du système et principaux constats de l'adjoint.
        void TacticsSystemCard(VisualElement parent)
        {
            var card=SectionCard(parent,"Le système · "+Career.tactic.formation,"Analyse complète",()=>SwitchTacticsTab("Adjoint"),"tactics-system");card.AddToClassList("tac-system");
            float familiarity=Career.TacticalFamiliarity(),cohesion=Career.Cohesion(Career.lineup.Take(11).Where(id=>id!=null));
            Meter(card,"Familiarité tactique",familiarity/100f,familiarity.ToString("0")+" %",familiarity>=TacWellDrilled?ToneLime:familiarity>=TacHalfDrilled?ToneBlue:ToneOrange).name="tactics-familiarity";
            Meter(card,"Cohésion du onze",cohesion/100f,cohesion.ToString("0")+" %",cohesion>=TacWellDrilled?ToneLime:cohesion>=TacHalfDrilled?ToneBlue:ToneOrange).name="tactics-cohesion";
            var record=Career.formationRecords?.FirstOrDefault(r=>r.formation==Career.tactic.formation&&r.matches>0);
            if(record!=null)KeyValue(card,"Bilan avec ce système",record.matches+" J · "+record.wins+"V "+record.draws+"N "+record.losses+"D · buts "+record.goalsFor+"-"+record.goalsAgainst);
            var findings=Career.AssistantTacticalAnalysis(Database);
            foreach(var f in findings.Where(f=>f.strength).Take(2).Concat(findings.Where(f=>!f.strength).Take(2)))
                ListItem(card,f.title,f.text,()=>SwitchTacticsTab("Adjoint"),dotTone:f.strength?ToneLime:ToneOrange,tag:f.strength?"Force":"Faiblesse",tagTone:f.strength?ToneLime:ToneOrange);
            if(findings.Count==0)Text(card,"Votre adjoint n’a pas encore d’analyse : composez un onze complet.","muted");
            Text(card,"La familiarité progresse avec les séances tactiques et la préparation des matchs ; la cohésion avec le temps passé ensemble.","tl-hint");
        }
        const float TacWellDrilled=75f,TacHalfDrilled=50f; // seuils (0-100) de familiarité et de cohésion : bien rodé / en cours

        // Terrain à gauche (déplié) ou en haut (plié), puis un unique panneau défilant.
        VisualElement TacticsWorkspace(bool withPitch,bool withBall,bool allowPlacement)
        {
            if(root.ClassListContains("narrow")){
                // Le terrain reste fixe en haut de la page ; seul le panneau dessous défile (fiche du joueur, remplaçants).
                VisualElement top=null;
                if(withPitch){top=new VisualElement();top.AddToClassList("tac-pitch-holder");top.style.flexGrow=0;top.style.flexShrink=0;top.style.height=Mathf.Clamp(root.resolvedStyle.height*TacNarrowPitchShare,TacNarrowPitchMin,TacNarrowPitchMax);tacticsBody.Add(top);CreateTacticalPitch(top,withBall,allowPlacement);var fitted=top;top.RegisterCallback<GeometryChangedEvent>(_=>FitTacticalPitch(fitted));}
                var scroll=Scroll(tacticsBody);tacticsOuter=scroll;
                var below=new VisualElement();below.AddToClassList("tactics-bench");below.AddToClassList("tac-side");scroll.Add(below);return below;
            }
            var ws=new VisualElement();ws.AddToClassList("tactics-workspace");ws.AddToClassList("tac-workspace");tacticsBody.Add(ws);
            if(withPitch){var holder=new VisualElement();holder.AddToClassList("tac-pitch-holder");ws.Add(holder);CreateTacticalPitch(holder,withBall,allowPlacement);holder.RegisterCallback<GeometryChangedEvent>(_=>FitTacticalPitch(holder));}
            var side=Scroll(ws);side.AddToClassList("tactics-bench");side.AddToClassList("tac-side");tacticsOuter=side;return side;
        }

        // Plié : le terrain garde une hauteur proportionnelle à l'écran ; le terrain est fixe et le panneau dessous défile.
        const float TacNarrowPitchShare=.36f,TacNarrowPitchMin=250f,TacNarrowPitchMax=430f; // part de la hauteur de l'écran, puis bornes (dp)

        // Le terrain remplit la zone disponible en gardant ses proportions : jamais coupé.
        void FitTacticalPitch(VisualElement holder)
        {
            var pitch=tacticalPitch;if(pitch==null||pitch.parent!=holder)return;float w=holder.contentRect.width,h=holder.contentRect.height;if(w<=1||h<=1)return;
            float pw=Mathf.Min(w,h*(root.ClassListContains("narrow")?TacPitchMaxAspectNarrow:root.ClassListContains("short-wide")?TacPitchMaxAspectLow:TacPitchMaxAspect)),ph=Mathf.Min(h,pw/TacPitchAspect);
            if(Mathf.Abs(pitch.resolvedStyle.width-pw)>.5f||Mathf.Abs(pitch.resolvedStyle.height-ph)>.5f){pitch.style.width=pw;pitch.style.height=ph;}
            ScaleTacticalChips(pw,ph);
        }
        // Ronds et noms suivent la taille du terrain : lisibles sur un grand écran, sans déborder sur un petit.
        const float TacDotHeightShare=.095f,TacFieldInsetYLow=26f,TacDotShare=.105f,TacDotMin=30f,TacDotMax=60f,TacNameShare=.036f,TacNameMin=12f,TacNameMax=17f,TacChipWidthFactor=2.8f; // part de la largeur du terrain ; bornes (unités UI) ; largeur du nom en diamètres de rond
        // La largeur d'un nom est bornée par la distance au voisin de la même ligne : calcul d'après les positions des postes,
        // sans attendre la mise en page, donc sans chevauchement dès la première image.
        const float TacGlyphWidth=.64f,TacLabelPadding=12f,TacLabelGap=3f,TacLabelMinWidth=28f,TacLabelLineHeight=1.5f,TacFieldInsetX=32f,TacFieldInsetXNarrow=24f,TacFieldInsetY=56f; // unités UI ; marges du terrain reprises de .tac-field
        Slot[] tacticalPitchSlots;
        // Entre deux voisins d'une même ligne, le nom court garde sa largeur et le long prend le reste :
        // les deux moitiés ne dépassent jamais l'écart entre les postes.
        float TacticalLabelRoom(int index,float fieldWidth,float fieldHeight,float fontSize,float widest,float[] needs,float inset)
        {
            if(tacticalPitchSlots==null||index>=tacticalPitchSlots.Length)return widest;
            var own=tacticalPitchSlots[index];
            // Un nom ne sort pas du terrain : la place est aussi bornée par la distance au bord le plus proche.
            float room=Mathf.Min(widest,2*(Mathf.Min(own.x,100-own.x)*fieldWidth/100f+inset));
            for(int i=0;i<tacticalPitchSlots.Length;i++){var other=tacticalPitchSlots[i];if(i==index||Mathf.Abs(other.y-own.y)*fieldHeight/100f>=fontSize*TacLabelLineHeight)continue;
                float gap=Mathf.Abs(other.x-own.x)*fieldWidth/100f-TacLabelGap;
                room=Mathf.Min(room,needs[index]<=needs[i]?gap:2*gap-Mathf.Min(needs[i],gap));}
            return Mathf.Max(TacLabelMinWidth,room);
        }
        void ScaleTacticalChips(float pitchWidth,float pitchHeight)
        {
            bool low=root.ClassListContains("short-wide");
            float inset=(root.ClassListContains("narrow")?TacFieldInsetXNarrow:TacFieldInsetX)/2;
            float fieldWidth=pitchWidth-2*inset,fieldHeight=pitchHeight-(low?TacFieldInsetYLow:TacFieldInsetY);
            // Le rond suit aussi la hauteur : sur un terrain bas, deux lignes de postes ne se recouvrent pas.
            float dot=Mathf.Clamp(Mathf.Min(pitchWidth*TacDotShare,pitchHeight*TacDotHeightShare),TacDotMin,TacDotMax),font=Mathf.Clamp(pitchWidth*TacNameShare,TacNameMin,low?TacNameMin:TacNameMax);
            var labels=tacticalTokens.Select(c=>c?.Q<Label>(className:"tac-name")).ToArray();
            var needs=labels.Select(l=>l==null?0:l.text.Length*font*TacGlyphWidth+TacLabelPadding).ToArray();
            for(int index=0;index<tacticalTokens.Length;index++){var chip=tacticalTokens[index];if(chip==null)continue;chip.style.width=dot*TacChipWidthFactor;
                var d=chip.Q(className:"tac-dot");if(d!=null){d.style.width=dot;d.style.height=dot;d.style.borderTopLeftRadius=d.style.borderTopRightRadius=d.style.borderBottomLeftRadius=d.style.borderBottomRightRadius=dot/2;}
                var n=chip.Q<Label>(className:"tac-number");if(n!=null)n.style.fontSize=dot*.42f;
                var l=labels[index];if(l!=null){float room=TacticalLabelRoom(index,fieldWidth,fieldHeight,font,dot*TacChipWidthFactor,needs,inset);
                    // Un nom long rétrécit (jamais sous la taille minimale) avant d'être abrégé.
                    l.style.fontSize=Mathf.Clamp((room-TacLabelPadding)/(Mathf.Max(1,l.text.Length)*TacGlyphWidth),TacNameMin,font);l.style.maxWidth=room;}}
        }
        void CreateTacticalPitch(VisualElement parent,bool withBall,bool allowPlacement)
        {
            tacticalPitch=new VisualElement{name="tactical-pitch"};tacticalPitch.AddToClassList("pitch");tacticalPitch.AddToClassList("tactics-board");tacticalPitch.AddToClassList("tac-pitch");parent.Add(tacticalPitch);PitchLines(tacticalPitch);
            tacticalField=new VisualElement{pickingMode=PickingMode.Ignore};tacticalField.AddToClassList("tac-field");tacticalPitch.Add(tacticalField);var slots=withBall?Career.tactic.withBall:pitchDefensiveView&&Career.tactic.defensiveSlots!=null&&Career.tactic.defensiveSlots.Length==11?Career.tactic.defensiveSlots:Career.tactic.withoutBall;tacticalPitchSlots=slots;
            for(int i=0;i<11;i++){
                int index=i;var p=Database.Find(Lineup[i]);float condition=PlayerFitness(p);
                var chip=new VisualElement{name="tactical-slot-"+i,focusable=true,tooltip="N° "+p.number+" · "+p.name+" · "+FrenchFootballPositions.Short(slots[i].role)+" · note "+Mathf.RoundToInt(p.rating)+" · "+condition.ToString("0")+" %"};chip.AddToClassList("tac-chip");chip.EnableInClassList("selected-player",i==selectedSlot);tacticalField.Add(chip);tacticalTokens[i]=chip;Position(chip,slots[i]);
                var dot=new VisualElement();dot.AddToClassList("tac-dot");dot.AddToClassList(condition>=TacConditionGood?"tac-cond-good":condition>=TacConditionMid?"tac-cond-mid":"tac-cond-low");chip.Add(dot);Text(dot,Mathf.RoundToInt(p.rating).ToString(),"tac-number");Text(chip,MatchPlayerLabels.Surname(p.name,p.nationality),"tac-name").name="tactical-label-"+i;
                // Repère sur le rond : indisponible, sinon condition faible.
                if(!Career.Available(p.id))Text(dot,"!","tac-flag").AddToClassList("tac-flag-out");else if(condition<TacConditionGood)Text(dot,condition.ToString("0")+" %","tac-flag");
                foreach(var part in chip.Query<VisualElement>().ToList())if(part!=chip)part.pickingMode=PickingMode.Ignore;
                bool excluded=Career.match?.actors[i].sentOff==true;chip.EnableInClassList("unavailable-player",excluded||!Career.Available(p.id));
                AttachTacticalDrag(chip,p.id,index,allowPlacement);chip.RegisterCallback<NavigationSubmitEvent>(e=>{SelectSlot(index);e.StopPropagation();});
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
            Button(facts,"Rôle : "+TacticalRoles.Find(slot.playerRole).label,()=>SwitchTacticsTab("Rôles")).AddToClassList("tac-pill");
            Text(facts,"Familiarité : "+TacFamiliarity(selected,position),"tac-fact");
            Text(card,"Mission","tac-label");var duties=new[]{"defend","support","attack"};string current=Career.tactic.withBall[selectedSlot].duty;
            var duty=Choice(card,"Mission",new[]{"Défense","Soutien","Attaque"},Math.Max(0,Array.IndexOf(duties,current)),i=>{Career.tactic.withBall[selectedSlot].duty=duties[i];SaveSoon();},"tactics-player-duty");duty.SetEnabled(selectedSlot!=0);
            Text(card,"Consigne individuelle","tac-label");string instruction=slot.instruction??"";
            var individual=Choice(card,"Consigne",PlayerInstructions.All.Select(PlayerInstructions.Label).ToList(),Mathf.Max(0,Array.IndexOf(PlayerInstructions.All,instruction)),i=>{PlayerInstructions.Set(Career.tactic,selectedSlot,PlayerInstructions.All[i]);SaveSoon();RefreshTactics();},"tactics-player-instruction");individual.SetEnabled(selectedSlot!=0);
            if(selectedSlot!=0)Text(card,PlayerInstructions.Tradeoff(instruction),"muted");
        }

        void TacticalInstructions()
        {
            bool narrow=root.ClassListContains("narrow");
            bool with=tacticalTab=="Avec ballon";var tools=Row(tacticsBody,"tactics-tools");tools.AddToClassList("tac-tools");Text(tools,with?"Organisation en possession":"Organisation défensive","section-title");
            var move=new Toggle("Déplacer les postes"){value=placement};tools.Add(move);move.RegisterValueChangedCallback(e=>{placement=e.newValue;RefreshTactics();});
            if(narrow){var preview=Button(tools,phasePitchVisible?"Masquer le terrain":"Voir le terrain",()=>{phasePitchVisible=!phasePitchVisible;RefreshTactics();});preview.name="phase-pitch-preview";preview.SetEnabled(!placement);}
            pitchDefensiveView=!with&&!placement;
            var side=TacticsWorkspace(!narrow||placement||phasePitchVisible,with,placement);
            Text(side,placement?"Glissez un poste vers sa nouvelle zone. Seule cette phase est modifiée.":"Activez Déplacer les postes pour ajuster la structure. Les permutations se font dans Composition.","muted");
            if(with){TacticsMentality(side);DeliveryInstructions(side);}else DefensiveShapeCard(side);
            if(with){InstructionChoice(side,"Largeur offensive",new[]{"Étroite","Resserrée","Normale","Large","Très large"},Career.tactic.width,v=>Career.tactic.width=v,"Écarte les joueurs pour ouvrir les couloirs, au prix de soutiens plus éloignés.");InstructionChoice(side,"Rythme",new[]{"Très patient","Patient","Normal","Rapide","Très rapide"},Career.tactic.tempo,v=>Career.tactic.tempo=v,"Accélère la circulation et les décisions ; exige plus de qualité technique.");InstructionChoice(side,"Longueur des passes",new[]{"Très courtes","Courtes","Mixtes","Directes","Très directes"},Career.tactic.directness,v=>Career.tactic.directness=v,"Privilégie les relais proches ou des transmissions plus longues.");InstructionToggle(side,"Dernier tiers","Construire dans la surface",Career.tactic.workIntoBox,v=>Career.tactic.workIntoBox=v,"Cherche une meilleure position avant de tirer ; réduit les tentatives lointaines.");}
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
