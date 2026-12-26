using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Coquille commune : rail latéral (déplié, paysage) ou barre du bas (plié, téléphone), en-tête compact et zone de contenu.
    // Les écrans existants continuent d'écrire dans `content` : ils profitent de la coquille sans être réécrits.
    public sealed partial class TouchlineApp
    {
        LayoutPlan shellPlan;VisualElement shellMain;
        LayoutPlan CurrentPlan(){float scale=document.panelSettings.scale;return LayoutPlan.For(viewportWidth/scale,viewportHeight/scale);}
        void InstallShell()
        {
            var sheet=Resources.Load<StyleSheet>("UI/Kit");if(sheet!=null)root.styleSheets.Add(sheet);
            var career=Resources.Load<StyleSheet>("UI/Career");if(career!=null)root.styleSheets.Add(career);
            // Pli, dépli, rotation, taille d'interface : la coquille ne se reconstruit que si son plan change réellement.
            root.RegisterCallback<GeometryChangedEvent>(_=>{if(!launchMenuVisible&&content!=null&&!CurrentPlan().Equals(shellPlan))root.schedule.Execute(()=>{if(!launchMenuVisible&&!CurrentPlan().Equals(shellPlan))ReflowInterface();});});
        }
        void BuildShell()
        {
            shellPlan=CurrentPlan();bool live=page=="Match"&&Career.match!=null;
            root.Clear();modal=null;root.EnableInClassList("reduce-motion",!MotionEnabled);root.EnableInClassList("live-match",live);root.EnableInClassList("manager-shell",!live);root.EnableInClassList("compact",compact);
            root.EnableInClassList("short-wide",root.resolvedStyle.width>=InterfaceViewport.WideLayoutMinWidth&&root.resolvedStyle.height<InterfaceViewport.WideLayoutMinHeight);
            root.AddToClassList("tl-shell");root.EnableInClassList("kit-rail",shellPlan.rail);root.EnableInClassList("kit-bottom",!shellPlan.rail);root.EnableInClassList("kit-short",shellPlan.shortHeight);
            var shell=new VisualElement();shell.AddToClassList("kit-workspace");root.Add(shell);
            shellMain=new VisualElement();shellMain.AddToClassList("kit-main");
            var nav=new VisualElement();nav.AddToClassList("kit-nav");
            if(shellPlan.rail){shell.Add(nav);shell.Add(shellMain);}else{shell.Add(shellMain);shell.Add(nav);}
            var header=new VisualElement();header.AddToClassList("kit-header");shellMain.Add(header);ShellHeader(header);
            // Cibles de 48 dp en plié et en paysage (Kit.uss). La Tactique et le direct gardent leurs tailles propres.
            root.EnableInClassList("big-touch",!live&&page!="Tactique");
            content=new VisualElement();content.AddToClassList("content");shellMain.Add(content);
            ShellNavigation(nav);
        }
        void ShellNavigation(VisualElement nav)
        {
            if(shellPlan.rail&&!shellPlan.shortHeight){var logo=ClubLogo(Career.club);if(logo!=null){var crest=new Image{image=logo,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};crest.AddToClassList("kit-nav-crest");nav.Add(crest);}}
            var tabs=shellPlan.rail?MenuCatalog.RailTabs:MenuCatalog.BottomTabs;string active=!shellPlan.rail&&page=="Messages"?null:MenuCatalog.ActiveTab(page,tabs); // plié : les messages sont dans l’en-tête
            foreach(var item in tabs){var id=item;var b=Button(nav,"",()=>{if(id==MenuCatalog.More)MoreMenu();else Navigate(id);});b.name="manager-nav-"+id;b.AddToClassList("kit-nav-item");b.EnableInClassList("active",id==active);b.tooltip=id==MenuCatalog.More?"Tous les menus et recherche":DirectoryHint(id);
                b.Add(new KitIcon(id));Text(b,MenuCatalog.TabLabel(id),"kit-nav-label").pickingMode=PickingMode.Ignore;
                int count=id==MenuCatalog.More?NavigationBadge("Santé"):NavigationBadge(id);if(id=="Messages")b.EnableInClassList("unread-nav",count>0);KitCount(b,count);}
        }
        void ShellHeader(VisualElement header)
        {
            var back=KitIconButton(header,"back",()=>HistoryStep(false),"history-back","Écran précédent");back.SetEnabled(backPages.Count>0);
            if(shellPlan.rail){var forward=KitIconButton(header,"forward",()=>HistoryStep(true),"history-forward","Écran suivant");forward.SetEnabled(forwardPages.Count>0);}
            var copy=new VisualElement();copy.AddToClassList("kit-title");header.Add(copy);
            var title=Text(copy,MenuCatalog.Label(page),"kit-title-text");title.name="page-title";FitTitle(title);
            Text(copy,!shellPlan.rail?Career.Date.ToString("ddd d MMM",French):page=="Club"?HomeDateLine(Career.NextFixture()):Career.Date.ToString("dddd d MMMM yyyy",French)+" · "+Own.name,"kit-title-meta").AddToClassList("date-label");
            if(shellPlan.rail&&shellPlan.shortHeight&&page!="Tactique"&&page!="Match"){
                var slot=new VisualElement();slot.AddToClassList("kit-header-tabs");header.Add(slot);
                header.schedule.Execute(()=>HoistTabs(slot,copy)).Every(50);
            }
            KitIconButton(header,"search",GlobalSearch,"header-search","Chercher un joueur, un club ou un menu");
            if(!shellPlan.rail){int unread=Career.life.messages.Count(m=>!m.read);var inbox=KitIconButton(header,"Messages",()=>Navigate("Messages"),"manager-nav-Messages",unread+" message(s) non lu(s)");inbox.EnableInClassList("active",page=="Messages");inbox.EnableInClassList("unread-nav",unread>0);KitCount(inbox,unread);}
            // L'action principale dit ce qu'elle fait : un jour de match, « Continuer » ne pouvait que refuser d'avancer.
            var (label,action)=NextStep();var go=Button(header,label,action);go.AddToClassList("primary");go.AddToClassList("kit-continue");go.name="manager-continue";go.tooltip="Avancer d’un jour, ou ouvrir la rencontre à disputer aujourd’hui.";
        }
        // Écrans bas : le premier bandeau d'onglets de la page remplace le titre dans l'en-tête (le menu latéral dit déjà où l'on est).
        // Une page qui reconstruit ses onglets dans le contenu les voit remonter à la place des anciens.
        void HoistTabs(VisualElement slot,VisualElement title)
        {
            if(content==null||slot.panel==null)return;
            var strip=content.Query<VisualElement>().Where(IsTabStrip).First();if(strip==null)return;
            // Un sous-niveau d'onglets ne remplace pas le niveau déjà remonté : seul le même bandeau reconstruit le fait.
            if(slot.childCount>0&&slot[0].Q<Button>()?.text!=strip.Q<Button>()?.text)return;
            slot.Clear();slot.Add(strip);title.style.display=DisplayStyle.None;
        }
        static bool IsTabStrip(VisualElement e)=>e.ClassListContains("tl-tabs")||e.ClassListContains("lk-tabs")||e.ClassListContains("nat-tabs")||e.ClassListContains("sq-contract-tabs")||e.ClassListContains("ac-teams-bar")||e.name=="data-tabs"||e.name=="matchlife-tab-scroll"||e.name=="stats-seasons";
        const string ContinueLabel="Continuer  →";
        const float MinTitleSize=13f; // unités UI : au-dessus du texte minimal de 12
        // Titre d'écran jamais coupé : il passe à la ligne entre les mots, et rétrécit si un mot seul dépasse la place.
        static void FitTitle(Label title)
        {
            title.RegisterCallback<GeometryChangedEvent>(_=>{
                float width=title.contentRect.width,size=title.resolvedStyle.fontSize;if(width<1||size<=MinTitleSize)return;
                float longest=title.text.Split(' ').Max(word=>title.MeasureTextSize(word,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x);
                if(longest>width)title.style.fontSize=Mathf.Max(MinTitleSize,Mathf.Floor(size*width/longest));
            });
        }
        (string label,Action action) NextStep()
        {
            bool employed=Career.world==null||Career.world.managerStatus=="employed";
            if(!employed||page=="Match")return (ContinueLabel,ContinueDay);
            if(Career.match!=null&&!Career.match.finished)return ("Au match  →",()=>Navigate("Match"));
            if(Career.match==null&&Career.life.day>=Career.life.nextFixture)return ("Au match  →",()=>Navigate("Match"));
            return (ContinueLabel,ContinueDay);
        }
        // Recherche accessible partout : le menu complet s'ouvre avec le champ actif (joueurs, clubs, menus).
        void GlobalSearch(){MoreMenu();var field=modal?.Q<TextField>("directory-search");field?.schedule.Execute(()=>field.Focus()).StartingIn(60);}
        // Titre déjà affiché par la coquille : on libère la ligne en tête de contenu.
        void HideRepeatedTitle()
        {
            var header=shellMain?.Q(className:"kit-header");var slot=header?.Q(className:"kit-header-tabs");if(slot!=null)HoistTabs(slot,header.Q(className:"kit-title"));
            var heading=content.Q<Label>(className:"heading");if(heading==null||page=="Match"||!PageTitles.Repeats(MenuCatalog.Label(page),heading.text))return;
            heading.style.display=DisplayStyle.None;var row=heading.parent;
            if(row!=null&&row!=content&&row.ClassListContains("row")&&row.childCount==1)row.style.display=DisplayStyle.None;
        }
        // Pages sans emploi, ou rappel ponctuel : le bandeau fait partie de la page, il ne recouvre plus la liste.
        VisualElement NotificationHost=>shellMain!=null&&shellMain.panel!=null?shellMain:root;
        // Vitrine des composants, ouverte par le harnais de captures seulement (film/ui-refonte-*).
        void KitGallery()
        {
            content.Clear();var (body,actions)=KitScreen(content,"kit-gallery");
            var icons=Row(body);foreach(var i in new[]{"Club","Messages","Effectif","Tactique","Match","Recrutement","Plus","search","back","forward"})KitIconButton(icons,i,()=>{},"kit-gallery-"+i,i);
            var (list,detail)=KitMasterDetail(body,"kit-gallery-panes");KitTask(list,"Avis médical attendu","1 dossier sans protocole choisi",true,ToneRed,()=>{},"kit-gallery-urgent");KitTask(list,"Conférence de presse","Avant la prochaine rencontre",false,ToneBlue,()=>{},"kit-gallery-task");
            KitEmpty(detail??list,"Aucun joueur suivi","Ajoutez des cibles depuis le marché pour les retrouver ici.","Ouvrir le marché",()=>{});
            Button(actions,"Annuler",()=>{});Button(actions,"Valider l’offre",()=>{}).AddToClassList("primary");ToastUndo("Joueur retiré des favoris",()=>{});
        }
    }
}
