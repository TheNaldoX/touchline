using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        readonly List<string> backPages=new List<string>(),forwardPages=new List<string>(),recentPages=new List<string>();
        string builtPage,builtScrollKey,builtScrollFormat,historyClub;bool historyTravel;
        string ScrollPageKey=>page+"/"+(page switch{"Tactique"=>tacticalTab,"Recrutement"=>recruitmentTab,"Calendrier"=>calendarTab,"Finances"=>financeTab,"Direction"=>directionTab,"Vestiaire"=>lockerTab,"Staff et délégation"=>staffTab,"Sélection"=>nationalTab,"Données"=>dataSection,_=>""});
        static string PageLabel(string id)=>Core.MenuCatalog.Label(id);
        public static bool DirectoryMatches(string label,string query)=>French.CompareInfo.IndexOf(label??"",query??"",System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0;
        bool MotionEnabled=>PlayerPrefs.GetInt("reduce-motion",0)==0;
        const long ReflowRetryMs=60;
        public int InterfaceAnimationCount {get;private set;}
        void ReflowInterface()
        {
            // Jamais de reconstruction sous le doigt : le pli, le dépli ou la rotation attendent la fin du geste.
            if(Input.touchCount>0||Input.GetMouseButton(0)){root.schedule.Execute(ReflowInterface).StartingIn(ReflowRetryMs);return;}
            // Keep the actual controls: rebuilding a negotiation would discard its unsent offer.
            var retained=modal;
            var focused=root.focusController?.focusedElement as VisualElement;
            bool restoreFocus=retained!=null&&focused!=null&&retained.Contains(focused);
            var scrolls=retained?.Query<ScrollView>().ToList();
            var positions=scrolls?.Select(s=>s.scrollOffset).ToArray();
            retained?.RemoveFromHierarchy();
            Build();
            if(retained==null)return;
            if(modal!=null)return;
            modal=retained;root.Add(retained);if(!launchMenuVisible&&Career?.life!=null)ShowManagerNotifications();
            retained.schedule.Execute(()=>{if(modal!=retained)return;for(int i=0;i<scrolls.Count;i++)scrolls[i].scrollOffset=positions[i];if(restoreFocus)focused.Focus();}).StartingIn(35);
        }
        void RememberPage()
        {
            if(historyClub!=Career.club){lineupUndo=null;backPages.Clear();forwardPages.Clear();recentPages.Clear();scrollMemory.Clear();foldMemory.Clear();scrollPending.Clear();builtPage=null;builtScrollKey=null;historyClub=Career.club;}
            if(content!=null&&builtScrollKey!=null)RememberScrolls(builtScrollKey,builtScrollFormat);
        }
        void RecordNavigation(string destination)
        {
            RememberPage();if(destination==page)return;
            if(!historyTravel){backPages.Add(page);if(backPages.Count>40)backPages.RemoveAt(0);forwardPages.Clear();}
            recentPages.Remove(destination);recentPages.Insert(0,destination);if(recentPages.Count>4)recentPages.RemoveAt(4);
        }
        void HistoryStep(bool forward)
        {
            var source=forward?forwardPages:backPages;var target=forward?backPages:forwardPages;if(source.Count==0)return;
            string destination=source[source.Count-1];source.RemoveAt(source.Count-1);target.Add(page);historyTravel=true;
            try{Navigate(destination);}finally{historyTravel=false;}
        }
        void FinishPage()
        {
            bool changed=builtPage!=page;builtPage=page;builtScrollKey=ScrollPageKey;builtScrollFormat=ScrollFormat;var current=content;
            HideRepeatedTitle();RestoreScrolls(builtScrollKey);
            if(changed&&page!="Match")AnimateEntry(current);
        }
        void AnimateEntry(VisualElement element,bool drawer=false)
        {
            if(!MotionEnabled)return;InterfaceAnimationCount++;float started=Time.realtimeSinceStartup;var duration=drawer?.2f:.15f;
            // Keep hit targets stationary between pointer down and up. Entry is a fade,
            // not a translation that can move an edge away from a resting finger.
            element.style.opacity=.35f;
            IVisualElementScheduledItem animation=null;
            animation=element.schedule.Execute(()=>{float t=Mathf.Clamp01((Time.realtimeSinceStartup-started)/duration),ease=1-Mathf.Pow(1-t,3);element.style.opacity=Mathf.Lerp(.35f,1,ease);if(t>=1)animation?.Pause();}).Every(16);
        }
        void ClubDirectory()
        {
            var panel=Modal("Tous les menus");panel.AddToClassList("club-directory");var search=new TextField("Rechercher un joueur, un club ou un menu"){name="directory-search"};panel.Add(search);
            if(shellPlan.shortHeight){search.label="";search.textEdition.placeholder="Rechercher un joueur, un club ou un menu";search.AddToClassList("directory-search-inline");panel[0].Insert(1,search);}
            var list=Scroll(panel);list.name="directory-results";
            // Sans recherche : les pages de la barre de navigation ne sont pas répétées. Une recherche parcourt tout.
            var every=Core.MenuCatalog.Groups.Select(g=>(title:g.title.ToUpper(French),g.items)).ToArray();
            var trimmed=Core.MenuCatalog.MenuGroups(shellPlan.rail?Core.MenuCatalog.RailTabs:Core.MenuCatalog.BottomTabs).Select(g=>(title:g.title.ToUpper(French),g.items)).ToArray();
            void Entry(VisualElement parent,string id){var button=Button(parent,PageLabel(id),()=>Navigate(id));button.AddToClassList("directory-entry");button.tooltip=DirectoryHint(id);if(id==page)button.AddToClassList("active");}
            void Populate(){list.Clear();string query=search.value.Trim();int count=0;var groups=query.Length==0?trimmed:every;
                if(query.Length==0&&recentPages.Count>0){Text(list,"ACCÈS RÉCENTS","directory-caption");var recent=Row(list,"directory-grid");foreach(var id in recentPages)Entry(recent,id);}
                foreach(var group in groups){var matches=group.items.Where(id=>DirectoryMatches(PageLabel(id),query)||DirectoryMatches(DirectoryHint(id),query)).ToArray();if(matches.Length==0)continue;Text(list,group.title,"directory-caption");var row=Row(list,"directory-grid");foreach(var id in matches){Entry(row,id);count++;}}
                int before=list.childCount;AppendEntityResults(list,query,CloseModal);count+=list.childCount-before;
                if(count==0)Text(list,"Aucun résultat. Essayez un nom de joueur ou de club, « contrat », « stade » ou « entraînement ».","empty-state");}
            search.RegisterValueChangedCallback(_=>Populate());Populate();KeepMenuScroll(list,()=>search.value.Trim().Length>0);var bottom=Row(panel);Button(bottom,"Menu principal",()=>{CloseModal();ReturnToLaunchMenu();}).name="manager-main-menu";ReportButton(bottom);AnimateEntry(panel,true);
        }
        static string DirectoryHint(string id)=>id switch{
            "Histoire du club"=>"Trophées, records et légendes, saisons et cérémonies, palmarès de l’entraîneur",
            "Sélection"=>"Sélection nationale : poste, liste de 23, matchs, qualifications et tournois",
            "Réseaux"=>"Réseaux : réactions des supporters, des journalistes, des consultants et de la tribune adverse (comptes fictifs), humeur des tribunes",
            "Succès"=>"Succès à débloquer, progression et défis de carrière",
            "Équipes"=>"Première équipe, réserve et U19 : effectifs, championnats simulés, statistiques estimées et mouvements de joueurs",
            "Fins de contrat"=>"Précontrats étrangers (Bosman), joueurs à approcher, marché des joueurs libres et reconversions d’anciens joueurs",
            "Vie du match"=>"Rapport d’adversaire, inscriptions des joueurs, jour de clôture du mercato, journalistes et rumeurs",
            "Vestiaire"=>"Bureau du coach (téléphone, journal, agenda, consultants), planning d’entraînement, progression, humeur, promesses, conférences de presse et contrats",
            "Recrutement"=>"Transferts, prêts, contrats, agents et recruteurs", "Finances"=>"Budget, sponsors, billetterie et naming", "Statistiques"=>"Buteurs, passeurs et meilleures notes du club", "Données"=>"Centre des données : xG, pressing, tirs, chaleur et réseau de passes de l’équipe", "Direction"=>"Conseil, stade, supporteurs, boutique, fondation et légendes", "Staff et délégation"=>"Entraînement, adjoint, déléguer les responsabilités", "Santé"=>"Blessures et soins médicaux", "Infrastructures"=>"Stade, installations et projets", "Formation"=>"Centre de formation et jeunes", "Tactique"=>"Composition, onze et consignes", "Calendrier"=>"Compétitions, préparation et amicaux", "Réglages"=>"Graphismes, animations, son et taille", _=>PageLabel(id)};
        void MatchOptions()
        {
            arena.Paused=true;VisualElement panel;using(QaProbe.Stage("options.modal"))panel=Modal("Régie du match");panel.name="match-options";panel.AddToClassList("match-options");var settings=Scroll(panel);settings.name="match-settings";settings.AddToClassList("match-settings");Text(settings,"La rencontre est en pause pendant vos réglages.","muted");Text(settings,"Sur le terrain, pincez avec deux doigts pour zoomer. Touchez un joueur pour ouvrir sa fiche.","muted");
            var cameraMode=new DropdownField("Caméra",new List<string>{"Vue TV","Vue tactique"},arena.TacticalCamera?1:0){name="match-camera-choice"};settings.Add(cameraMode);
            cameraMode.RegisterValueChangedCallback(_=>{if((cameraMode.index==1)!=arena.TacticalCamera)arena.CameraMode();arena.ReframeCamera();});
            var camera=Row(settings);Button(camera,"Éloigner",()=>{arena.Zoom(.1f);arena.ReframeCamera();}).name="match-zoom-out";Button(camera,"Rapprocher",()=>{arena.Zoom(-.1f);arena.ReframeCamera();}).name="match-zoom-in";
            var speed=new DropdownField("Vitesse des actions en 3D",new List<string>{"×1 · vitesse naturelle","×2 · accélérée","×3 · rapide","×5 · très rapide","×10 · express"},Math.Max(0,Array.IndexOf(MatchArena.LiveSpeeds,arena.Speed))){name="match-live-speed"};settings.Add(speed);speed.RegisterValueChangedCallback(_=>arena.SetLiveSpeed(MatchArena.LiveSpeeds[speed.index]));
            var names=new DropdownField("Noms sur le terrain",new List<string>{"Désactivés","Autour du ballon · 6 maximum","Tous · masquage des chevauchements"},(int)arena.NameDisplay){name="match-player-names"};settings.Add(names);names.RegisterValueChangedCallback(_=>arena.SetNameDisplay((MatchNameDisplay)names.index));
            var ballModes=new[]{MatchBallDisplay.Natural,MatchBallDisplay.Discreet,MatchBallDisplay.Enhanced,MatchBallDisplay.Off};
            var ballLocator=new DropdownField("Visibilité du ballon",new List<string>{"Naturelle · sans repère","Cercle discret","Cercle renforcé","Aucune aide"},Math.Max(0,Array.IndexOf(ballModes,arena.BallDisplay))){name="match-ball-locator"};settings.Add(ballLocator);ballLocator.RegisterValueChangedCallback(_=>arena.SetBallDisplay(ballModes[Mathf.Clamp(ballLocator.index,0,ballModes.Length-1)]));
            Text(settings,"Seuls les noms de famille sont affichés. Les noms trop proches sont masqués ; touchez le joueur pour ouvrir sa fiche.","muted");
            var overlay=new Toggle("Afficher les repères tactiques"){value=arena.TacticalOverlayVisible,name="match-tactical-overlay"};settings.Add(overlay);overlay.RegisterValueChangedCallback(e=>{if(e.newValue!=arena.TacticalOverlayVisible)arena.ToggleTacticalOverlay();});
            var viewingModes=new[]{MatchViewingMode.KeyMoments,MatchViewingMode.Highlights,MatchViewingMode.Extended,MatchViewingMode.Full};
            var mode=new DropdownField("Visionnage",new List<string>(Array.ConvertAll(viewingModes,MatchBroadcast.ModeName)),Array.IndexOf(viewingModes,arena.Broadcast.Mode)){name="match-viewing-mode"};settings.Add(mode);
            var modeHelp=Text(settings,MatchBroadcast.ModeDescription(arena.Broadcast.Mode),"muted");modeHelp.name="match-viewing-description";
            mode.RegisterValueChangedCallback(_=>{SetBroadcastMode(viewingModes[mode.index]);modeHelp.text=MatchBroadcast.ModeDescription(arena.Broadcast.Mode);});
            bool fullClock=Career.match.HalfDuration==2700;int[] rates=fullClock?new[]{24,60,120}:new[]{8,12,24};var pacing=new DropdownField("Chrono pendant les périodes calmes",new List<string>{"×"+rates[0]+" · plus de temps pour analyser","×"+rates[1]+" · équilibré","×"+rates[2]+" · rapide"},Math.Max(0,Array.IndexOf(rates,arena.Broadcast.QuietSpeed)));settings.Add(pacing);pacing.RegisterValueChangedCallback(e=>{arena.Broadcast.QuietSpeed=rates[pacing.index];PlayerPrefs.SetInt(fullClock?"match-quiet-speed-full":"match-quiet-speed",arena.Broadcast.QuietSpeed);});
            pacing.SetEnabled(arena.Broadcast.Enabled);mode.RegisterValueChangedCallback(_=>pacing.SetEnabled(arena.Broadcast.Enabled));
            Text(settings,"Chaque action reste simulée. Les moments dangereux reviennent automatiquement en 3D. Les fiches et la tactique mettent la rencontre en pause.","muted");
            Button(settings,"Fluidité du match",MatchPerformance);
            Button(settings,"Déléguer la fin",()=>Confirm("Confier la fin à l’adjoint ?","Le résultat sera enregistré dans votre carrière.",()=>DelegateMatch(arena.Simulation)));
            var footer=Row(panel,"match-options-footer");Button(footer,"Signaler un problème",ReportProblem).name="match-report-problem"; // hors du défilement : toujours visible
            var resume=Button(footer,"Reprendre le match",()=>{CloseModal();if(Career.match.halfTime)arena.Simulation.ResumeHalf();arena.Paused=Career.match.finished;});resume.name="match-options-resume";resume.AddToClassList("primary");
        }
    }
}
