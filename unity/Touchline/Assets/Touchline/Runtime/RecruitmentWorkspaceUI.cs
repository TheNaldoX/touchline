using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        string recruitmentTab=RecruitmentViews.Market,recruitObservation=RecruitmentViews.Missions,recruitOrder="Valeur",recruitNationality="Tous",recruitCountry="Tous",recruitLeague="Tous";
        int recruitMinAge=RecruitmentViews.MinAge,recruitMaxAge=RecruitmentViews.MaxAge;long recruitMaxFee,recruitMaxMonthly;
        // Marché affiché : relance la requête après un filtre, rafraîchit les lignes après une action, nombre de résultats.
        Action recruitRequery,recruitRowsRefresh;int recruitResultCount;bool recruitTwoPane;
        string recruitSelected;Action<string> recruitSelect; // joueur montré dans la fiche (deux volets) ou ouvert en fenêtre
        void ResetRecruitmentCriteria()
        {
            recruitSearch="";recruitRole=marketFilter=recruitNationality=recruitCountry=recruitLeague="Tous";
            recruitOrder="Valeur";recruitMinAge=RecruitmentViews.MinAge;recruitMaxAge=RecruitmentViews.MaxAge;recruitMaxFee=recruitMaxMonthly=0;
        }
        int RecruitmentFilterCount()=>RecruitmentViews.ActiveFilters(recruitRole,marketFilter,recruitNationality,recruitCountry,recruitLeague,recruitMinAge,recruitMaxAge,recruitMaxFee,recruitMaxMonthly);
        void RecruitmentWorkspace()
        {
            content.AddToClassList("recruit-workspace");if(Career.world==null)return;
            var nav=new VisualElement{name="recruit-nav"};nav.AddToClassList("mk-nav");content.Add(nav);
            var zone=new VisualElement{name="recruit-zone"};zone.AddToClassList("mk-zone");content.Add(zone);
            RenderRecruitZone(nav,zone);
        }
        // Onglet ou filtre d'une vue : seule la zone du Mercato est reconstruite, les positions de défilement sont relues.
        void SwitchRecruitTab(string view)
        {
            var nav=content.Q("recruit-nav");var zone=content.Q("recruit-zone");if(nav==null||zone==null){recruitmentTab=view;Build();return;}
            if(builtScrollKey!=null)RememberScrolls(builtScrollKey,builtScrollFormat);
            recruitmentTab=view;RenderRecruitZone(nav,zone);
            builtScrollKey=ScrollPageKey;builtScrollFormat=ScrollFormat;RestoreScrolls(builtScrollKey);
        }
        void RefreshRecruitZone()=>SwitchRecruitTab(recruitmentTab);
        void RenderRecruitZone(VisualElement nav,VisualElement zone)
        {
            nav.Clear();zone.Clear();recruitSelect=null;recruitRequery=recruitRowsRefresh=null;
            if(RecruitmentViews.IsFold(recruitmentTab)){recruitFoldsOpen.Add(recruitmentTab==RecruitmentViews.Hub?"recruit-fold-synthese":"recruit-fold-analyse");recruitmentTab=RecruitmentViews.Open(RecruitmentViews.Observation,recruitObservation);}
            var group=RecruitmentViews.Group(recruitmentTab);if(group==RecruitmentViews.Observation)recruitObservation=recruitmentTab;
            var activeOffers=Career.world.offers.Count(o=>(o.destination==null||o.destination==Career.club)&&(o.status=="pending"||o.status=="counter"||o.status=="accepted"||o.status=="sale"||o.status=="sale-pending"));
            TabStrip(nav,RecruitmentViews.Groups.Select(g=>(g,g==RecruitmentViews.Tracking&&Career.shortlist.Count>0?g+" ("+Career.shortlist.Count+")":g==RecruitmentViews.Files&&activeOffers>0?g+" ("+activeOffers+")":g,
                "recruit-tab-"+(g==RecruitmentViews.Files?RecruitmentViews.Negotiations:g))).ToArray(),group,g=>SwitchRecruitTab(RecruitmentViews.Open(g,recruitObservation))).name="recruit-tabs";
            if(group==RecruitmentViews.Market){MarketView(zone);return;}
            if(group==RecruitmentViews.Lists){MarketListsView(nav,zone);return;}
            if(group==RecruitmentViews.Tracking){ShortlistTrackingPanel(Scroll(zone));return;}
            if(group==RecruitmentViews.Files){RecruitmentDossiers(Scroll(zone));return;}
            TabStrip(nav,RecruitmentViews.ObservationViews.Select(v=>(v,v,"recruit-tab-"+v)).ToArray(),recruitmentTab,SwitchRecruitTab).name="recruit-observation-tabs";
            var body=Scroll(zone);body.name="recruit-observation";
            RecruitLazyFold(body,"recruit-fold-synthese","Synthèse du recrutement",RecruitmentHub);
            RecruitLazyFold(body,"recruit-fold-analyse","Analyse des joueurs observés",AnalysisPanel);
            var view=new VisualElement();body.Add(view);
            if(recruitmentTab==RecruitmentViews.Detection)DetectionPanel(view);else if(recruitmentTab==RecruitmentViews.Reports)ScoutingReports(view);else ScoutingMissions(view);
        }
        // Carte repliable : son contenu n'est calculé qu'à la première ouverture.
        void RecruitLazyFold(VisualElement parent,string name,string title,Action<VisualElement> fill)
        {
            var fold=(Foldout)RecruitFold(parent,name,title,null,null);var box=new VisualElement();fold.Add(box);
            if(fold.value)fill(box);
            fold.RegisterValueChangedCallback(e=>{if(e.target==fold&&e.newValue&&box.childCount==0)fill(box);});
        }

        // Deux volets : liste à gauche, fiche à droite. Un volet : la fiche s'ouvre en fenêtre.
        void MarketView(VisualElement zone)
        {
            var (host,detail)=KitMasterDetail(zone,"recruit-market-split");detail?.AddToClassList("recruit-detail");recruitTwoPane=detail!=null;
            var tools=Row(host,"mk-tools");
            var search=Row(tools,"mk-search");var field=new TextField{value=recruitSearch,name="recruit-search",tooltip="Rechercher un joueur par son nom"};field.textEdition.placeholder="Nom du joueur";search.Add(field);
            var clear=Button(search,"×",()=>{field.value="";});clear.name="recruit-clear";clear.tooltip="Effacer la recherche";clear.AddToClassList("mk-clear");
            clear.style.display=string.IsNullOrEmpty(recruitSearch)?DisplayStyle.None:DisplayStyle.Flex;
            var filters=Button(tools,"Filtres",RecruitmentFilterSheet);filters.name="recruit-advanced-button";filters.tooltip="Postes, marché, pays, championnat, nationalité, âge et budgets";
            var order=new DropdownField(new List<string>{"Valeur","Salaire","Âge","Nom","Note","Potentiel"},recruitOrder){name="recruit-order",tooltip="Ordre de recherche"};tools.Add(order);
            var summary=Text(host,"","mk-summary");summary.name="recruit-summary";
            var emptyBox=new VisualElement();emptyBox.AddToClassList("kit-empty");host.Add(emptyBox);
            var empty=Text(emptyBox,"","kit-empty-text");empty.name="recruit-empty";
            Button(emptyBox,"Réinitialiser les filtres",()=>{ResetRecruitmentCriteria();RefreshMarketFromStart();}).name="recruit-empty-reset";
            var list=new ListView{name="recruit-list",fixedItemHeight=root.ClassListContains("narrow")?104:76,selectionType=SelectionType.None,virtualizationMethod=CollectionVirtualizationMethod.FixedHeight};list.AddToClassList("mk-list");host.Add(list);
            portraits??=gameObject.AddComponent<PortraitStore>();var visible=new List<PlayerData>();
            void ShowDetail(){if(detail==null)return;detail.Clear();var chosen=Database.Find(recruitSelected??"");if(chosen==null||!visible.Contains(chosen))chosen=visible.FirstOrDefault();recruitSelected=chosen?.id;RecruitmentDetailCard(detail,chosen,()=>{list.RefreshItems();ShowDetail();});}
            list.makeItem=()=>new RecruitmentRow(this,()=>{if(marketFilter=="Ma sélection")Populate();else{list.RefreshItems();ShowDetail();}});
            recruitSelect=id=>{if(detail==null){RecruitmentPlayerSheet(id);return;}recruitSelected=id;list.RefreshItems();ShowDetail();};
            list.bindItem=(element,index)=>BindRecruitmentRow((RecruitmentRow)element,visible[index],index);
            list.unbindItem=(element,index)=>((RecruitmentRow)element).Release();
            void Populate()
            {
                var clubs=new HashSet<string>(ScoutingGeography.ClubIds(Database,recruitCountry,recruitLeague));
                var rows=Database.players.Where(p=>p.team!=Career.club&&p.team!="retired"&&!string.IsNullOrEmpty(p.team)&&!p.team.StartsWith("academy-")&&Core.FootballPositions.Matches(p,recruitRole)&&French.CompareInfo.IndexOf(p.name,recruitSearch,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0&&p.age>=recruitMinAge&&p.age<=recruitMaxAge&&(recruitNationality=="Tous"||p.nationality==recruitNationality)&&(recruitMaxFee<=0||p.team=="free"||p.value<=recruitMaxFee)&&(recruitMaxMonthly<=0||Core.Career.MonthlySalary(p.wage)<=recruitMaxMonthly));
                if(recruitCountry!="Tous"||recruitLeague!="Tous")rows=rows.Where(p=>clubs.Contains(p.team));
                if(marketFilter=="Libres")rows=rows.Where(p=>p.team=="free");else if(marketFilter=="Bientôt libres")rows=rows.Where(p=>Career.AnnouncedFreeAgentRelease(Database,p.id)!=null);else if(marketFilter=="Fin de contrat ≤ 6 mois")rows=rows.Where(p=>Career.CanPrecontract(Database,p.id));else if(marketFilter=="Liste des transferts")rows=rows.Where(p=>Career.IsTransferListed(p.id));else if(marketFilter=="Disponibles au prêt")rows=rows.Where(p=>Career.IsLoanListed(p.id));else if(marketFilter=="Ma sélection")rows=rows.Where(p=>Career.shortlist.Contains(p.id));else if(marketFilter=="Favoris")rows=rows.Where(p=>Career.IsFavourite(p.id));else if(marketFilter=="Observés")rows=rows.Where(p=>Career.Knowledge(p.id)>=40);else if(marketFilter=="Pépites"){var gems=new HashSet<string>(Career.Gems(Database,200).Select(g=>g.player.id));rows=rows.Where(p=>gems.Contains(p.id));}
                visible=recruitOrder=="Potentiel"?rows.Select(p=>(p,potential:Career.Knowledge(p.id)>=65?Career.AssessedLevel(Database,p.id,true):-1f)).OrderByDescending(x=>x.potential).ThenBy(x=>x.p.age).ThenBy(x=>x.p.name).Select(x=>x.p).ToList():recruitOrder=="Note"?rows.Select(p=>(p,card:Career.Knowledge(p.id)>=40?Career.ScoutReportCard(Database,p.id,CachedRecruitmentOverview()):null)).OrderBy(x=>GradeRank(x.card?.grade)).ThenByDescending(x=>x.p.value).ThenBy(x=>x.p.name).Select(x=>x.p).ToList():recruitOrder=="Salaire"?rows.OrderBy(p=>p.wage).ThenBy(p=>p.name).ToList():recruitOrder=="Âge"?rows.OrderBy(p=>p.age).ThenBy(p=>p.name).ToList():recruitOrder=="Nom"?rows.OrderBy(p=>p.name).ToList():rows.OrderByDescending(p=>p.value).ThenBy(p=>p.name).ToList();
                recruitResultCount=visible.Count;int active=RecruitmentFilterCount();filters.text=active>0?"Filtres ("+active+")":"Filtres";filters.EnableInClassList("mk-on",active>0);
                summary.text=visible.Count+" joueurs · Transferts "+Money(Career.TransferBudget)+" · Salaires "+Money(Core.Career.MonthlySalary(Career.WageBudget))+" / mois · "+Career.shortlist.Count+(Career.shortlist.Count>1?" suivis":" suivi")+(Career.ActiveObservations>0?" · "+Career.ActiveObservations+" en observation":"");
                summary.EnableInClassList("tl-text-orange",Career.TransferBudget<=0);
                empty.text=marketFilter=="Libres"&&(recruitCountry!="Tous"||recruitLeague!="Tous")?"Les filtres de pays ou de championnat portent sur le club actuel : ils masquent les joueurs libres. Choisissez Tous dans ces critères.":"Aucun joueur trouvé. Modifiez la recherche ou les filtres.";
                emptyBox.style.display=visible.Count==0?DisplayStyle.Flex:DisplayStyle.None;list.style.display=visible.Count==0?DisplayStyle.None:DisplayStyle.Flex;list.itemsSource=visible;list.Rebuild();ShowDetail();
            }
            void Requery(){ListToTop(list);Populate();}
            recruitRequery=Requery;recruitRowsRefresh=()=>{if(marketFilter=="Ma sélection")Populate();else list.RefreshItems();ShowDetail();};
            IVisualElementScheduledItem pending=null;
            field.RegisterValueChangedCallback(e=>{recruitSearch=e.newValue;clear.style.display=string.IsNullOrEmpty(e.newValue)?DisplayStyle.None:DisplayStyle.Flex;pending?.Pause();pending=field.schedule.Execute(Requery).StartingIn(120);});
            order.RegisterValueChangedCallback(e=>{recruitOrder=e.newValue;Requery();});Populate();
        }
        // Remise à zéro : la zone repart avec les critères d'origine, en haut de la liste.
        void RefreshMarketFromStart()
        {
            var nav=content.Q("recruit-nav");var zone=content.Q("recruit-zone");if(nav==null||zone==null){Build();return;}
            CancelScrollRestore();RenderRecruitZone(nav,zone);
        }
        // Feuille « Filtres » : chaque choix s'applique tout de suite à la liste derrière la fenêtre.
        void RecruitmentFilterSheet()
        {
            var panel=Modal("Filtres");panel.name="recruit-filters-panel";panel.AddToClassList("mk-sheet");
            var (body,actions)=KitScreen(panel,"recruit-filter-sheet");var fields=Row(body,"scout-form");
            var role=new DropdownField("Poste",ScoutingRoles(),recruitRole){name="recruit-role",formatListItemCallback=FrenchFootballPositions.Label,formatSelectedValueCallback=FrenchFootballPositions.Label};fields.Add(role);
            var markets=new List<string>{"Tous","Libres","Bientôt libres","Fin de contrat ≤ 6 mois","Liste des transferts","Disponibles au prêt","Ma sélection","Favoris","Observés","Pépites"};
            string MarketLabel(string v)=>v=="Liste des transferts"?"À vendre":v=="Disponibles au prêt"?"Prêts":v;
            var market=new DropdownField("Marché",markets,marketFilter){name="recruit-market",formatListItemCallback=MarketLabel,formatSelectedValueCallback=MarketLabel};fields.Add(market);
            List<string> Leagues()=>new[]{"Tous"}.Concat(Database.leagues.Where(l=>recruitCountry=="Tous"||l.country==recruitCountry).Select(l=>l.name).Distinct().OrderBy(l=>l)).ToList();
            var country=new DropdownField("Pays du club",ScoutingTerritories(),recruitCountry){name="recruit-country"};fields.Add(country);
            var leagueChoices=Leagues();if(!leagueChoices.Contains(recruitLeague))recruitLeague="Tous";
            var league=new DropdownField("Championnat",leagueChoices,recruitLeague){name="recruit-league"};fields.Add(league);
            var nationality=new DropdownField("Nationalité",ScoutingNationalities(),recruitNationality){name="recruit-nationality",formatListItemCallback=Core.Career.NationLabel,formatSelectedValueCallback=Core.Career.NationLabel};fields.Add(nationality);
            var numbers=Row(body,"scout-form");
            var minAge=new NumberField("Âge minimum",NumberSpec.Count(16,45,"ans")){value=recruitMinAge,name="recruit-min-age"};numbers.Add(minAge);var maxAge=new NumberField("Âge maximum",NumberSpec.Count(16,45,"ans")){value=recruitMaxAge,name="recruit-max-age"};numbers.Add(maxAge);
            var fee=new NumberField("Valeur maximale du joueur",NumberSpec.Euro(0,200000000).Zero("Sans plafond").Preset("5 M€",5000000).Preset("20 M€",20000000).Preset("50 M€",50000000).NoRelative().NoMax()){value=recruitMaxFee,name="recruit-max-fee"};numbers.Add(fee);
            var salary=new NumberField("Salaire maximal par mois",NumberSpec.Euro(0,2000000).Zero("Sans plafond").Preset("50 k€",50000).Preset("200 k€",200000).Preset("500 k€",500000).NoRelative().NoMax()){value=recruitMaxMonthly,name="recruit-max-salary"};numbers.Add(salary);
            var hint=Text(body,"« Sans plafond » désactive le filtre. Pays et championnat filtrent le club actuel ; choisissez Tous pour les joueurs libres. Valeurs et salaires sont des estimations, à confirmer avec l’agent.","footnote");hint.name="recruit-criteria-hint";
            Button(actions,"Réinitialiser",()=>{ResetRecruitmentCriteria();RefreshMarketFromStart();RecruitmentFilterSheet();}).name="recruit-reset";
            var apply=Button(actions,"",CloseModal);apply.name="recruit-filters-apply";apply.AddToClassList("primary");
            void Count()=>apply.text=recruitResultCount==1?"Voir 1 joueur":"Voir "+recruitResultCount+" joueurs";
            void Changed(){recruitRequery?.Invoke();Count();}
            Count();
            role.RegisterValueChangedCallback(e=>{recruitRole=e.newValue;Changed();});market.RegisterValueChangedCallback(e=>{marketFilter=e.newValue;Changed();});
            country.RegisterValueChangedCallback(e=>{recruitCountry=e.newValue;league.choices=Leagues();if(!league.choices.Contains(recruitLeague)){recruitLeague="Tous";league.SetValueWithoutNotify("Tous");}Changed();});
            league.RegisterValueChangedCallback(e=>{recruitLeague=e.newValue;Changed();});nationality.RegisterValueChangedCallback(e=>{recruitNationality=e.newValue;Changed();});
            minAge.RegisterValueChangedCallback(e=>{recruitMinAge=(int)Math.Max(16,Math.Min(45,e.newValue));recruitMaxAge=Math.Max(recruitMinAge,recruitMaxAge);minAge.SetValueWithoutNotify(recruitMinAge);maxAge.SetValueWithoutNotify(recruitMaxAge);Changed();});
            maxAge.RegisterValueChangedCallback(e=>{recruitMaxAge=(int)Math.Max(16,Math.Min(45,e.newValue));recruitMinAge=Math.Min(recruitMaxAge,recruitMinAge);minAge.SetValueWithoutNotify(recruitMinAge);maxAge.SetValueWithoutNotify(recruitMaxAge);Changed();});
            fee.RegisterValueChangedCallback(e=>{recruitMaxFee=Math.Max(0,e.newValue);fee.SetValueWithoutNotify(recruitMaxFee);Changed();});salary.RegisterValueChangedCallback(e=>{recruitMaxMonthly=Math.Max(0,e.newValue);salary.SetValueWithoutNotify(recruitMaxMonthly);Changed();});
        }
        // Un seul volet : la même fiche, en fenêtre, avec ses actions en bas.
        void RecruitmentPlayerSheet(string id)
        {
            var p=Database.Find(id);if(p==null)return;
            var panel=Modal("Joueur");panel.name="recruit-player-sheet";panel.AddToClassList("mk-sheet");
            var host=new VisualElement();host.AddToClassList("mk-sheet-body");host.AddToClassList("recruit-detail");panel.Add(host);
            void Fill(){host.Clear();RecruitmentDetailCard(host,p,()=>{recruitRowsRefresh?.Invoke();Fill();});}
            Fill();
        }

        // Ligne : la zone portrait et identité est un bouton (sélection ou fiche), puis l'étoile et « Offre ».
        sealed class RecruitmentRow:VisualElement
        {
            public string player;public int version;public Image photo;public Label initials,identity,detail,market;public Button open,agent,shortlist;
            public RecruitmentRow(TouchlineApp app,Action refresh)
            {
                AddToClassList("mk-row");AddToClassList("recruit-player-row");
                open=Button(this,"",()=>{if(player!=null)app.recruitSelect?.Invoke(player);});open.AddToClassList("mk-open");
                var portrait=new VisualElement{pickingMode=PickingMode.Ignore};portrait.AddToClassList("mk-portrait");open.Add(portrait);initials=Text(portrait,"","squad-row-initials");photo=new Image{scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};photo.AddToClassList("mk-photo");portrait.Add(photo);
                var copy=new VisualElement{pickingMode=PickingMode.Ignore};copy.AddToClassList("mk-copy");copy.AddToClassList("recruit-copy");open.Add(copy);
                identity=Text(copy,"","mk-name");identity.AddToClassList("recruit-player-name");detail=Text(copy,"","mk-line");market=Text(copy,"","mk-line");market.AddToClassList("mk-value");
                shortlist=Button(this,"☆",()=>{if(player==null)return;app.Career.ToggleShortlist(player);app.SaveSoon();refresh();});shortlist.AddToClassList("mk-star");
                agent=Button(this,"Offre",()=>{if(player!=null)app.TransferDialog(player);});agent.AddToClassList("mk-offer");
                RegisterCallback<DetachFromPanelEvent>(_=>Release());
            }
            public void Release(){version++;player=null;photo.image=null;photo.style.display=DisplayStyle.None;initials.style.display=DisplayStyle.Flex;}
        }
        void BindRecruitmentRow(RecruitmentRow row,PlayerData p,int index)
        {
            row.Release();row.player=p.id;row.name="recruit-row-"+p.id;row.EnableInClassList("recruit-even",index%2==0);row.EnableInClassList("recruit-selected",recruitTwoPane&&p.id==recruitSelected);
            row.identity.text=p.name;
            row.detail.text=FrenchFootballPositions.PlayerLabel(p)+" · "+p.age+" ans · "+ClubName(p.team)+(GeneratedWorld.IsGenerated(p.team)?" (fictif)":"");
            int knowledge=Career.Knowledge(p.id);var departure=Career.AnnouncedFreeAgentRelease(Database,p.id);var listing=Career.ListingShort(p.id);
            string extra=recruitOrder=="Salaire"?" · "+Money(Core.Career.MonthlySalary(p.wage))+" / mois":"";
            if(recruitOrder=="Note"||recruitOrder=="Potentiel"){var card=knowledge>=40?Career.ScoutReportCard(Database,p.id,CachedRecruitmentOverview()):null;
                if(card!=null&&recruitOrder=="Note")extra=" · note "+card.grade;else if(card!=null&&card.potential.known)extra=" · potentiel "+ClubRatingScale.Range(card.potential,ClubRatingBaseline());}
            if(listing!=null)extra+=" · "+listing;
            else if(departure!=null)extra+=string.IsNullOrEmpty(departure.contractEndsOn)?" · libération annoncée":" · fin annoncée "+DateTime.Parse(departure.contractEndsOn).ToString("dd MMM",French);
            row.market.text=Money(p.value)+" · connu "+knowledge+" %"+extra.Replace(" k€","\u00a0k€").Replace(" M€","\u00a0M€");
            row.initials.text=string.Concat(p.name.Split(' ').Where(s=>s.Length>0).Take(2).Select(s=>s.Substring(0,1)));
            row.open.name="recruit-open-"+p.id;row.agent.name="recruit-agent-"+p.id;row.shortlist.name="recruit-shortlist-"+p.id;
            bool followed=Career.shortlist.Contains(p.id);row.shortlist.text=followed?"★":"☆";row.shortlist.tooltip=followed?"Retirer de ma sélection":"Ajouter à ma sélection";
            int version=row.version;portraits.Load(p.id,texture=>{if(row.player!=p.id||row.version!=version||texture==null)return;row.photo.image=texture;row.photo.style.display=DisplayStyle.Flex;row.initials.style.display=DisplayStyle.None;});
        }
        // Fiche compacte du marché : identité, valeur, salaire, rapport, puis les actions principales.
        void RecruitmentDetailCard(VisualElement parent,PlayerData p,Action refresh)
        {
            var card=SectionCard(parent,p==null?"Fiche du joueur":p.name,name:"recruit-detail");if(p==null){Text(card,"Touchez un joueur de la liste pour afficher sa fiche.","muted");return;}
            int knowledge=Career.Knowledge(p.id);var report=knowledge>=40?Career.ScoutReportCard(Database,p.id,CachedRecruitmentOverview()):null;bool followed=Career.shortlist.Contains(p.id);bool known=report!=null&&report.ability.known;
            // Les informations défilent, les actions restent visibles : sur peu de hauteur, la carte écrasait ses lignes les unes sur les autres.
            card.AddToClassList("kit-detail-card");var actionsHost=card;card=Scroll(actionsHost);card.name="recruit-detail-scroll";card.AddToClassList("kit-detail-body");
            var head=Row(card,"tl-detail-head");var avatar=new VisualElement();avatar.AddToClassList("tl-avatar");avatar.AddToClassList("tl-avatar-photo");head.Add(avatar);Text(avatar,string.Concat(p.name.Split(' ').Where(x=>x.Length>0).Take(2).Select(x=>x.Substring(0,1))),"tl-avatar-initials");
            var avatarPhoto=new Image{scaleMode=ScaleMode.ScaleAndCrop};avatarPhoto.AddToClassList("tl-avatar-image");avatarPhoto.style.display=DisplayStyle.None;avatar.Add(avatarPhoto);
            portraits??=gameObject.AddComponent<PortraitStore>();portraits.Load(p.id,texture=>{if(texture==null||avatar.panel==null)return;avatarPhoto.image=texture;avatarPhoto.style.display=DisplayStyle.Flex;avatar.Q<Label>().style.display=DisplayStyle.None;});
            var who=new VisualElement();who.AddToClassList("tl-item-copy");head.Add(who);Text(who,p.age+" ans · "+FrenchFootballPositions.PlayerLabel(p),"tl-row-title");Text(who,ClubName(p.team)+(GeneratedWorld.IsGenerated(p.team)?" (fictif)":"")+" · "+Core.Career.NationLabel(p.nationality),"tl-row-sub");
            Badge(actionsHost.Q(className:"tl-section-head"),known?"Note "+report.grade:knowledge>=40?"Partiel":"À observer",known?ToneLime:knowledge>=40?ToneBlue:ToneNeutral);
            Meter(card,"Connaissance",knowledge/100f,knowledge+" %",knowledge>=90?ToneLime:knowledge>=40?ToneBlue:ToneOrange);
            KeyValue(card,"Valeur estimée",Money(p.value));KeyValue(card,"Salaire / mois",Money(Core.Career.MonthlySalary(p.wage)));
            if(known)KeyValue(card,"Niveau",ClubRatingScale.Range(report.ability,ClubRatingBaseline()));
            if(report!=null&&report.potential.known)KeyValue(card,"Potentiel",ClubRatingScale.Range(report.potential,ClubRatingBaseline()));
            if(report!=null&&!string.IsNullOrEmpty(report.fit))KeyValue(card,"Adaptation",report.fit);
            {var listingText=Career.ListingLabel(p.id);if(listingText!=null){var tag=Text(card,listingText+" · "+Career.ListingReasonLabel(p.id),"tl-text-orange");tag.name="recruit-detail-listing";tag.style.whiteSpace=WhiteSpace.Normal;}}
            var departure=Career.AnnouncedFreeAgentRelease(Database,p.id);if(departure!=null)KeyValue(card,"Marché",string.IsNullOrEmpty(departure.contractEndsOn)?"libération annoncée":"fin annoncée "+DateTime.Parse(departure.contractEndsOn).ToString("dd MMM",French),ToneOrange);
            var actions=Row(actionsHost,"tl-actions");
            var offer=Button(actions,"Faire une offre",()=>TransferDialog(p.id));offer.name="recruit-detail-offer";offer.AddToClassList("primary");
            bool pending=Career.ReportFor(p.id)?.confidence<90;var observe=Button(actions,pending?"En cours":knowledge>=90?"Observé":Career.ReportFor(p.id)!=null?"Actualiser":"Observer",()=>{try{Career.Scout(Database,p.id);SaveSoon();refresh();}catch(Exception e){Message(FriendlyError(e));}});observe.name="recruit-detail-observe";observe.SetEnabled(!pending&&knowledge<90);
            Button(actions,followed?"★ Suivi":"☆ Suivre",()=>{Career.ToggleShortlist(p.id);SaveSoon();refresh();}).name="recruit-detail-shortlist";
            Button(actions,"Fiche",()=>PlayerProfile(p.id)).name="recruit-detail-open";
        }
        void RecruitmentDossiers(VisualElement parent)
        {
            ActiveLoansPanel(parent);Heading(parent,"Négociations");
            var offers=Career.world.offers.Where(o=>o.destination==null||o.destination==Career.club).TakeLast(30).Reverse().ToArray();
            if(offers.Length==0)Text(parent,"Aucune négociation. Ouvrez une fiche ou contactez un agent depuis Marché.","empty-state");
            foreach(var o in offers){var p=Database.Find(o.player);if(p==null)continue;var card=Card(parent,"recruit-dossier");card.AddToClassList("tl-card");var dossierHead=Row(card,"tl-section-head");Text(dossierHead,p.name,"tl-section-title");Badge(dossierHead,OfferStatus(o.status),OfferTone(o.status));bool sale=o.status.StartsWith("sale",StringComparison.Ordinal)||o.status=="sold"||o.saleInitialFee>0;Text(card,sale?Money(o.fee)+(string.IsNullOrEmpty(o.exchange)?"":" et "+(Database.Find(o.exchange)?.name??"un joueur")+" en échange,")+" proposés par "+ClubName(o.seller):Money(o.fee)+" d’indemnité · "+Money(Core.Career.MonthlySalary(o.wage))+" / mois","muted");var actions=Row(card,"recruit-dossier-actions");Button(actions,"Fiche",()=>PlayerProfile(p.id));
                if(p.team=="retired"||Career.PlayerRetirementEffective(p.id)){Text(card,"Retraite effective · dossier historique", "muted");continue;}
                bool decision=Career.RecruitmentOfferNeedsDecision(Database,o);
                if(Career.HasActiveLoan(o.player)&&(o.status=="accepted"||o.status=="counter"))Button(actions,"Consulter le prêt",()=>ActiveLoanContractDialog(o.player));
                if(decision&&o.status=="accepted")Button(actions,"Signer l’accord",()=>RunDecision(()=>Career.SignTransfer(Database,o.player))).AddToClassList("primary");
                if(decision&&o.status=="counter")Button(actions,"Reprendre la négociation",()=>TransferDialog(o.player));
                if(decision&&o.status=="sale")Button(actions,"Négocier la vente · "+ClubName(o.seller),()=>SaleNegotiationDialog(o)).name="sale-open-"+p.id;
                if(o.status=="sale-pending")Text(card,"Demande : "+Money(o.saleAsking)+" · réponse le "+Core.Career.Epoch.AddDays(o.saleResponseDay).ToString("dd MMM",French),"muted");
                if(o.status=="pending"||o.status=="accepted")Button(actions,"Retirer l’offre",()=>RunDecision(()=>Career.RejectOffer(o.player)));
            }
        }
        void SaleNegotiationDialog(TransferOffer offer)
        {
            var p=Database.Find(offer.player);if(p==null)return;var panel=Modal("Vente · "+p.name);panel.name="sale-negotiation";panel.AddToClassList("mk-sheet");var (body,actions)=KitScreen(panel,"sale-form");
            Heading(body,ClubName(offer.seller));Text(body,"Offre actuelle : "+Money(offer.fee),"section-title");Text(body,"Valable jusqu’au "+Core.Career.Epoch.AddDays(offer.due).ToString("dd MMM",French)+" · versement à la signature.","muted");
            Text(body,"Salaire libéré après le départ : "+Money(Core.Career.MonthlySalary(p.wage))+" / mois. Le joueur reste dans votre effectif jusqu’à confirmation.","muted");
            if(!string.IsNullOrEmpty(offer.saleReason))Text(body,"Projet du club : "+offer.saleReason,"muted").name="sale-buyer-project";
            var given=string.IsNullOrEmpty(offer.exchange)?null:Database.Find(offer.exchange);
            if(given!=null){
                var swapCard=SectionCard(body,"Joueur proposé en échange",name:"sale-exchange");
                KeyValue(swapCard,given.name,given.age+" ans · "+FrenchFootballPositions.Label(given.positions?.FirstOrDefault()??given.position));
                KeyValue(swapCard,"Valeur reconnue",Money(offer.exchangeCredit));KeyValue(swapCard,"Complément en argent",Money(offer.fee));KeyValue(swapCard,"Son salaire, à votre charge",Money(Core.Career.MonthlySalary(given.wage))+" / mois");
                var swapActions=Row(swapCard,"grp-actions");Button(swapActions,"Fiche du joueur proposé",()=>{CloseModal();PlayerProfile(given.id);}).name="sale-exchange-profile";
                PlayerManagementButton(swapActions,"Demander une offre tout en argent",()=>RunDecision(()=>{Career.RequestCashSale(Database,offer);CloseModal();})).name="sale-exchange-cash";
            }
            var amount=new NumberField("Votre prix demandé",NumberSpec.Euro(0,NumberStepping.NiceCeiling(Math.Max(1000000L,Math.Max(offer.fee,p.value)*3))).Recommend(offer.fee+offer.fee/10,"+10 % sur l’offre").Preset("Offre actuelle",offer.fee).Preset("Valeur du joueur",p.value).NoRelative()){value=offer.fee+offer.fee/10,name="sale-asking"};body.Add(amount);
            void AskingHint(){long gap=amount.value-offer.fee;amount.SetHint(gap<=0?"Au plus égal à l’offre actuelle : le club acheteur devrait accepter.":"Soit "+Money(gap)+" de plus que l’offre ("+Money(offer.fee)+"). Trois contre-propositions au plus.",gap<=0?"ok":null);}
            amount.RegisterValueChangedCallback(_=>AskingHint());AskingHint();
            Text(body,"Trois contre-propositions maximum. La réponse arrive le lendemain ; négocier ne prolonge pas l’offre.","muted");
            var counter=PlayerManagementButton(actions,"Transmettre ce prix",()=>RunDecision(()=>{Career.CounterSale(Database,offer,amount.value);CloseModal();}));counter.name="sale-counter";counter.AddToClassList("primary");counter.SetEnabled(PlayerManagementAvailable&&offer.attempts<3&&offer.due>Career.life.day);
            var accept=PlayerManagementButton(actions,"Accepter "+Money(offer.fee),()=>Confirm("Confirmer la vente ?",p.name+" rejoindra "+ClubName(offer.seller)+" pour "+Money(offer.fee)+(given==null?"":" et "+given.name+" en échange")+".",()=>RunDecision(()=>Career.AcceptSale(Database,offer))));accept.name="sale-accept";accept.SetEnabled(PlayerManagementAvailable&&Career.WindowOpen);
            if(!Career.WindowOpen)Text(body,"Signature disponible à l’ouverture du mercato.","muted");
            PlayerManagementButton(actions,"Refuser l’offre",()=>RunDecision(()=>{Career.RejectSale(Database,offer);CloseModal();})).name="sale-reject";
        }
        static string OfferTone(string status)=>status switch{"accepted"=>ToneLime,"signed"=>ToneLime,"sold"=>ToneLime,"scheduled"=>ToneLime,"counter"=>ToneOrange,"sale"=>ToneOrange,"pending"=>ToneBlue,"sale-pending"=>ToneBlue,"declined"=>ToneRed,"sale-rejected"=>ToneRed,_=>ToneNeutral};
        static string OfferStatus(string status)=>status switch{"pending"=>"Réponse attendue","accepted"=>"Accord de principe","counter"=>"Contre-proposition","sale"=>"Offre de vente","sale-pending"=>"Réponse du club attendue","sale-rejected"=>"Vente refusée","sold"=>"Vendu","signed"=>"Signé","scheduled"=>"Arrivée programmée","withdrawn"=>"Retiré","expired"=>"Expiré","declined"=>"Refusé",_=>status};
    }
}
