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
        string recruitmentTab="Synthèse",recruitOrder="Valeur",recruitNationality="Tous",recruitCountry="Tous",recruitLeague="Tous";
        bool recruitAdvanced;
        int recruitMinAge=16,recruitMaxAge=45;long recruitMaxFee,recruitMaxMonthly;
        void ResetRecruitmentFilters()
        {
            ResetRecruitmentCriteria();Build();
        }
        void ResetRecruitmentCriteria()
        {
            recruitSearch="";recruitRole=marketFilter=recruitNationality=recruitCountry=recruitLeague="Tous";
            recruitOrder="Valeur";recruitMinAge=16;recruitMaxAge=45;recruitMaxFee=recruitMaxMonthly=0;recruitAdvanced=false;
        }
        void RecruitmentWorkspace()
        {
            content.AddToClassList("recruit-workspace");var title=Row(content,"recruit-titlebar");Heading(title,"Recrutement");if(Career.world==null)return;
            var activeOffers=Career.world.offers.Count(o=>(o.destination==null||o.destination==Career.club)&&(o.status=="pending"||o.status=="counter"||o.status=="accepted"||o.status=="sale"||o.status=="sale-pending"));
            StatStrip(content,"recruit-overview",("transferts",Money(Career.TransferBudget),Career.TransferBudget<=0?ToneOrange:ToneLime),("plafond salarial / mois",Money(Core.Career.MonthlySalary(Career.WageBudget)),null),
                ("suivis",Career.shortlist.Count.ToString(),null),("dossiers ouverts",activeOffers.ToString(),activeOffers>0?ToneBlue:null));
            TabStrip(content,new[]{"Synthèse","Marché","Suivis","Missions","Rapports","Détection","Analyse","Négociations et prêts"}.Select(tab=>(tab,tab=="Négociations et prêts"?"Dossiers":tab,"recruit-tab-"+tab)).ToArray(),recruitmentTab,tab=>{recruitmentTab=tab;Build();}).name="recruit-tabs";
            if(recruitmentTab=="Synthèse"){RecruitmentHub(Scroll(content));return;}
            if(recruitmentTab=="Suivis"){ShortlistTrackingPanel(Scroll(content));return;}if(recruitmentTab=="Détection"){DetectionPanel(Scroll(content));return;}if(recruitmentTab=="Analyse"){AnalysisPanel(Scroll(content));return;}if(recruitmentTab=="Missions"){ScoutingMissions(Scroll(content));return;}if(recruitmentTab=="Rapports"){ScoutingReports(Scroll(content));return;}if(recruitmentTab!="Marché"){RecruitmentDossiers(Scroll(content));return;}
            // Déplié : recherche et liste à gauche, fiche compacte du joueur touché à droite. Plié : une colonne, la fiche s'ouvre en fenêtre.
            VisualElement host=content,detail=null;
            if(!compact){var (main,aside)=SplitColumns(content,"recruit-market");main.parent.AddToClassList("recruit-market-split");host=main;detail=aside;detail.AddToClassList("recruit-detail");}
            var toolbar=Row(host,"recruit-toolbar");var searchTools=Row(toolbar,"recruit-search-tools");var field=new TextField{value=recruitSearch,name="recruit-search",tooltip="Rechercher un joueur par son nom"};field.textEdition.placeholder="Rechercher un joueur par son nom";searchTools.Add(field);
            var clear=Button(searchTools,"Effacer",()=>{field.value="";});clear.name="recruit-clear";
            Button(searchTools,"Réinitialiser",ResetRecruitmentFilters).name="recruit-reset";
            var filters=Row(toolbar,"recruit-filters");
            var roles=ScoutingRoles();var role=new DropdownField(roles,recruitRole){name="recruit-role",tooltip="Filtrer les postes",formatListItemCallback=FrenchFootballPositions.Label,formatSelectedValueCallback=position=>position=="Tous"?"Postes":FrenchFootballPositions.Short(position)};filters.Add(role);
            var markets=new List<string>{"Tous","Libres","Bientôt libres","Fin de contrat ≤ 6 mois","Liste des transferts","Disponibles au prêt","Ma sélection","Favoris","Observés","Pépites"};var market=new DropdownField(markets,marketFilter){name="recruit-market",tooltip="Marché et sélection",formatSelectedValueCallback=selection=>selection=="Liste des transferts"?"À vendre":selection=="Disponibles au prêt"?"Prêts":root.ClassListContains("narrow")?(selection switch{"Tous"=>"Marché","Bientôt libres"=>"À libérer","Fin de contrat ≤ 6 mois"=>"≤ 6 mois","Ma sélection"=>"Suivis",_=>selection}):selection};filters.Add(market);
            var order=new DropdownField(new List<string>{"Valeur","Salaire","Âge","Nom","Note","Potentiel"},recruitOrder){name="recruit-order",tooltip="Ordre de recherche"};filters.Add(order);
            var advancedButton=Button(toolbar,recruitAdvanced?"Fermer les filtres":"Filtres +",()=>{});advancedButton.name="recruit-advanced-button";advancedButton.AddToClassList("recruit-advanced-button");advancedButton.tooltip="Pays, championnat, nationalité, âge et budgets";
            var summary=Text(host,"","recruit-results");summary.name="recruit-summary";
            var advanced=new Foldout{text="Filtres avancés",tooltip="Pays, championnat, nationalité, âge et budgets",value=recruitAdvanced,name="recruit-advanced"};advanced.AddToClassList("recruit-advanced");advanced.RegisterValueChangedCallback(e=>{recruitAdvanced=e.newValue;advancedButton.text=e.newValue?"Fermer les filtres":"Filtres +";advancedButton.EnableInClassList("active",e.newValue);});advancedButton.clicked+=()=>advanced.value=!advanced.value;advancedButton.EnableInClassList("active",recruitAdvanced);host.Add(advanced);var criteria=Scroll(advanced);criteria.name="recruit-criteria-scroll";criteria.AddToClassList("recruit-criteria-scroll");var advancedRow=Row(criteria,"recruit-advanced-row");
            var country=new DropdownField("Pays du club",ScoutingTerritories(),recruitCountry){name="recruit-country"};advancedRow.Add(country);
            var leagueChoices=new[]{"Tous"}.Concat(Database.leagues.Where(l=>recruitCountry=="Tous"||l.country==recruitCountry).Select(l=>l.name).Distinct().OrderBy(l=>l)).ToList();
            if(!leagueChoices.Contains(recruitLeague))recruitLeague="Tous";
            var league=new DropdownField("Championnat",leagueChoices,recruitLeague){name="recruit-league"};advancedRow.Add(league);
            var nationality=new DropdownField("Nationalité",ScoutingNationalities(),recruitNationality){name="recruit-nationality"};advancedRow.Add(nationality);
            var minAge=new NumberField("Âge minimum",NumberSpec.Count(16,45,"ans")){value=recruitMinAge,name="recruit-min-age"};advancedRow.Add(minAge);var maxAge=new NumberField("Âge maximum",NumberSpec.Count(16,45,"ans")){value=recruitMaxAge,name="recruit-max-age"};advancedRow.Add(maxAge);
            var fee=new NumberField("Valeur maximale du joueur",NumberSpec.Euro(0,200000000).Zero("Sans plafond").Preset("5 M€",5000000).Preset("20 M€",20000000).Preset("50 M€",50000000).NoRelative().NoMax()){value=recruitMaxFee,name="recruit-max-fee"};advancedRow.Add(fee);var salary=new NumberField("Salaire maximal par mois",NumberSpec.Euro(0,2000000).Zero("Sans plafond").Preset("50 k€",50000).Preset("200 k€",200000).Preset("500 k€",500000).NoRelative().NoMax()){value=recruitMaxMonthly,name="recruit-max-salary"};advancedRow.Add(salary);var criteriaHint=Text(criteria,"« Sans plafond » désactive le filtre. Pays et championnat filtrent le club actuel ; utilisez Tous pour les joueurs libres. Les valeurs et salaires sont des estimations de carrière, à confirmer avec l’agent.","footnote");criteriaHint.name="recruit-criteria-hint";criteriaHint.AddToClassList("recruit-criteria-hint");
            var empty=Text(host,"Aucun joueur trouvé. Modifiez la recherche ou les filtres.","empty-state");empty.name="recruit-empty";
            // Wide rows allow wrapped club/salary and observation details without overlap.
            var list=new ListView{name="recruit-list",fixedItemHeight=root.ClassListContains("narrow")?144:104,selectionType=SelectionType.None,virtualizationMethod=CollectionVirtualizationMethod.FixedHeight};list.AddToClassList("recruit-list");host.Add(list);
            portraits??=gameObject.AddComponent<PortraitStore>();var visible=new List<PlayerData>();
            list.makeItem=()=>new RecruitmentRow(this,()=>{if(marketFilter=="Ma sélection")Populate();else{list.RefreshItems();ShowDetail();}});
            void ShowDetail(){if(detail==null)return;detail.Clear();var chosen=Database.Find(recruitSelected??"");if(chosen==null||!visible.Contains(chosen))chosen=visible.FirstOrDefault();recruitSelected=chosen?.id;RecruitmentDetailCard(detail,chosen,()=>{list.RefreshItems();ShowDetail();});}
            recruitSelect=detail==null?null:(Action<string>)(id=>{recruitSelected=id;list.RefreshItems();ShowDetail();});
            list.bindItem=(element,index)=>BindRecruitmentRow((RecruitmentRow)element,visible[index],index);
            list.unbindItem=(element,index)=>((RecruitmentRow)element).Release();
            void Populate()
            {
                var clubs=new HashSet<string>(ScoutingGeography.ClubIds(Database,recruitCountry,recruitLeague));

                var rows=Database.players.Where(p=>p.team!=Career.club&&p.team!="retired"&&!string.IsNullOrEmpty(p.team)&&!p.team.StartsWith("academy-")&&Core.FootballPositions.Matches(p,recruitRole)&&French.CompareInfo.IndexOf(p.name,recruitSearch,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0&&p.age>=recruitMinAge&&p.age<=recruitMaxAge&&(recruitNationality=="Tous"||p.nationality==recruitNationality)&&(recruitMaxFee<=0||p.team=="free"||p.value<=recruitMaxFee)&&(recruitMaxMonthly<=0||Core.Career.MonthlySalary(p.wage)<=recruitMaxMonthly));
                if(recruitCountry!="Tous"||recruitLeague!="Tous")rows=rows.Where(p=>clubs.Contains(p.team));
                if(marketFilter=="Libres")rows=rows.Where(p=>p.team=="free");else if(marketFilter=="Bientôt libres")rows=rows.Where(p=>Career.AnnouncedFreeAgentRelease(Database,p.id)!=null);else if(marketFilter=="Fin de contrat ≤ 6 mois")rows=rows.Where(p=>Career.CanPrecontract(Database,p.id));else if(marketFilter=="Liste des transferts")rows=rows.Where(p=>Career.IsTransferListed(p.id));else if(marketFilter=="Disponibles au prêt")rows=rows.Where(p=>Career.IsLoanListed(p.id));else if(marketFilter=="Ma sélection")rows=rows.Where(p=>Career.shortlist.Contains(p.id));else if(marketFilter=="Favoris")rows=rows.Where(p=>Career.IsFavourite(p.id));else if(marketFilter=="Observés")rows=rows.Where(p=>Career.Knowledge(p.id)>=40);else if(marketFilter=="Pépites"){var gems=new HashSet<string>(Career.Gems(Database,200).Select(g=>g.player.id));rows=rows.Where(p=>gems.Contains(p.id));}
                visible=recruitOrder=="Potentiel"?rows.Select(p=>(p,potential:Career.Knowledge(p.id)>=65?Career.AssessedLevel(Database,p.id,true):-1f)).OrderByDescending(x=>x.potential).ThenBy(x=>x.p.age).ThenBy(x=>x.p.name).Select(x=>x.p).ToList():recruitOrder=="Note"?rows.Select(p=>(p,card:Career.Knowledge(p.id)>=40?Career.ScoutReportCard(Database,p.id,CachedRecruitmentOverview()):null)).OrderBy(x=>GradeRank(x.card?.grade)).ThenByDescending(x=>x.p.value).ThenBy(x=>x.p.name).Select(x=>x.p).ToList():recruitOrder=="Salaire"?rows.OrderBy(p=>p.wage).ThenBy(p=>p.name).ToList():recruitOrder=="Âge"?rows.OrderBy(p=>p.age).ThenBy(p=>p.name).ToList():recruitOrder=="Nom"?rows.OrderBy(p=>p.name).ToList():rows.OrderByDescending(p=>p.value).ThenBy(p=>p.name).ToList();
                int activeFilters=new[]{!string.IsNullOrWhiteSpace(recruitSearch),recruitRole!="Tous",marketFilter!="Tous",recruitNationality!="Tous",recruitCountry!="Tous",recruitLeague!="Tous",recruitMinAge!=16,recruitMaxAge!=45,recruitMaxFee>0,recruitMaxMonthly>0}.Count(active=>active);
                summary.text=visible.Count+" profils · "+activeFilters+" filtre(s) actif(s) · "+Career.shortlist.Count+" suivis · "+Career.ActiveObservations+" observations en cours";
                empty.text=marketFilter=="Libres"&&(recruitCountry!="Tous"||recruitLeague!="Tous")?"Les filtres de pays ou de championnat portent sur le club actuel : ils masquent les joueurs libres. Choisissez Tous dans ces critères, ou utilisez Réinitialiser puis Libres.":"Aucun joueur trouvé. Modifiez la recherche ou utilisez Réinitialiser.";
                empty.style.display=visible.Count==0?DisplayStyle.Flex:DisplayStyle.None;list.style.display=visible.Count==0?DisplayStyle.None:DisplayStyle.Flex;list.itemsSource=visible;list.Rebuild();ShowDetail();
            }
            void Requery(){ListToTop(list);Populate();}
            IVisualElementScheduledItem pending=null;
            country.RegisterValueChangedCallback(e=>{recruitCountry=e.newValue;league.choices=new[]{"Tous"}.Concat(Database.leagues.Where(l=>recruitCountry=="Tous"||l.country==recruitCountry).Select(l=>l.name).Distinct().OrderBy(l=>l)).ToList();if(!league.choices.Contains(recruitLeague)){recruitLeague="Tous";league.SetValueWithoutNotify("Tous");}Requery();});league.RegisterValueChangedCallback(e=>{recruitLeague=e.newValue;Requery();});
            field.RegisterValueChangedCallback(e=>{recruitSearch=e.newValue;pending?.Pause();pending=field.schedule.Execute(Requery).StartingIn(120);});
            role.RegisterValueChangedCallback(e=>{recruitRole=e.newValue;Requery();});market.RegisterValueChangedCallback(e=>{marketFilter=e.newValue;Requery();});order.RegisterValueChangedCallback(e=>{recruitOrder=e.newValue;Requery();});nationality.RegisterValueChangedCallback(e=>{recruitNationality=e.newValue;Requery();});
            minAge.RegisterValueChangedCallback(e=>{recruitMinAge=(int)Math.Max(16,Math.Min(45,e.newValue));recruitMaxAge=Math.Max(recruitMinAge,recruitMaxAge);minAge.SetValueWithoutNotify(recruitMinAge);maxAge.SetValueWithoutNotify(recruitMaxAge);Requery();});
            maxAge.RegisterValueChangedCallback(e=>{recruitMaxAge=(int)Math.Max(16,Math.Min(45,e.newValue));recruitMinAge=Math.Min(recruitMaxAge,recruitMinAge);minAge.SetValueWithoutNotify(recruitMinAge);maxAge.SetValueWithoutNotify(recruitMaxAge);Requery();});
            fee.RegisterValueChangedCallback(e=>{recruitMaxFee=Math.Max(0,e.newValue);fee.SetValueWithoutNotify(recruitMaxFee);Requery();});salary.RegisterValueChangedCallback(e=>{recruitMaxMonthly=Math.Max(0,e.newValue);salary.SetValueWithoutNotify(recruitMaxMonthly);Requery();});Populate();
        }

        sealed class RecruitmentRow:VisualElement
        {
            public string player;public int version;public Image photo;public Label initials,identity,detail;public Button open,observe,agent,shortlist;
            public RecruitmentRow(TouchlineApp app,Action refresh)
            {
                AddToClassList("recruit-player-row");var portrait=new VisualElement();portrait.AddToClassList("recruit-portrait");Add(portrait);initials=Text(portrait,"","squad-row-initials");photo=new Image{scaleMode=ScaleMode.ScaleToFit};photo.AddToClassList("recruit-photo");portrait.Add(photo);
                var copy=new VisualElement();copy.AddToClassList("recruit-copy");Add(copy);copy.RegisterCallback<ClickEvent>(_=>{if(player!=null)app.recruitSelect?.Invoke(player);});identity=Text(copy,"","recruit-player-name");detail=Text(copy,"","recruit-player-detail");var actions=Row(this,"recruit-player-actions");
                open=Button(actions,"Fiche",()=>{if(player!=null)app.PlayerProfile(player);});
                observe=Button(actions,"Observer",()=>{if(player==null)return;try{app.Career.Scout(app.Database,player);app.SaveSoon();refresh();}catch(Exception e){app.Message(FriendlyError(e));}});
                agent=Button(actions,"Agent / offre",()=>{if(player!=null)app.TransferDialog(player);});
                shortlist=Button(actions,"☆",()=>{if(player==null)return;app.Career.ToggleShortlist(player);app.SaveSoon();refresh();});shortlist.AddToClassList("recruit-star");
                RegisterCallback<DetachFromPanelEvent>(_=>Release());
            }
            public void Release(){version++;player=null;photo.image=null;photo.style.display=DisplayStyle.None;initials.style.display=DisplayStyle.Flex;}
        }
        void BindRecruitmentRow(RecruitmentRow row,PlayerData p,int index)
        {
            row.Release();row.player=p.id;row.name="recruit-row-"+p.id;row.EnableInClassList("recruit-even",index%2==0);row.EnableInClassList("recruit-selected",recruitSelect!=null&&p.id==recruitSelected);row.identity.text=p.name+" · "+p.age+" ans · "+FrenchFootballPositions.PlayerLabel(p);
            int knowledge=Career.Knowledge(p.id);var departure=Career.AnnouncedFreeAgentRelease(Database,p.id);string marketStatus=departure!=null?(string.IsNullOrEmpty(departure.contractEndsOn)?" · libération annoncée, échéance non vérifiée":" · fin annoncée "+DateTime.Parse(departure.contractEndsOn).ToString("dd MMM",French)):"";var assessment=knowledge>=40?Career.ScoutReportCard(Database,p.id,CachedRecruitmentOverview()):null;row.detail.text=ClubName(p.team)+(GeneratedWorld.IsGenerated(p.team)?" (fictif)":"")+" · "+Money(p.value)+" · "+Money(Core.Career.MonthlySalary(p.wage))+" / mois\n"+(assessment!=null&&assessment.ability.known?"Note "+assessment.grade+" · niveau "+ClubRatingScale.Range(assessment.ability,ClubRatingBaseline())+(assessment.potential.known?" · potentiel "+ClubRatingScale.Range(assessment.potential,ClubRatingBaseline()):""): "Niveau à observer")+" · connaissance "+knowledge+" %"+marketStatus+(Career.ListingShort(p.id)!=null?" · "+Career.ListingShort(p.id):"");
            row.identity.tooltip=p.name+" · "+FrenchFootballPositions.PlayerList(p);row.detail.tooltip=row.detail.text;
            row.initials.text=string.Concat(p.name.Split(' ').Where(s=>s.Length>0).Take(2).Select(s=>s.Substring(0,1)));
            row.open.name="recruit-open-"+p.id;row.agent.name="recruit-agent-"+p.id;row.shortlist.name="recruit-shortlist-"+p.id;row.observe.name="recruit-observe-"+p.id;
            bool pending=Career.ReportFor(p.id)?.confidence<90;row.observe.text=pending?"En cours":knowledge>=90?"Observé":Career.ReportFor(p.id)!=null?"Actualiser":"Observer";row.observe.SetEnabled(!pending&&knowledge<90);row.observe.tooltip=pending?"Le rapport progresse pendant les prochains jours":"Mandater un recruteur";
            row.shortlist.text=Career.shortlist.Contains(p.id)?"★":"☆";row.shortlist.tooltip=Career.shortlist.Contains(p.id)?"Retirer de ma sélection":"Ajouter à ma sélection";
            int version=row.version;portraits.Load(p.id,texture=>{if(row.player!=p.id||row.version!=version||texture==null)return;row.photo.image=texture;row.photo.style.display=DisplayStyle.Flex;row.initials.style.display=DisplayStyle.None;});
        }
        string recruitSelected;Action<string> recruitSelect; // joueur montré dans la fiche compacte (déplié) et sélection depuis une ligne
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
            var actions=Row(actionsHost,"tl-actions");Button(actions,"Fiche complète",()=>PlayerProfile(p.id)).name="recruit-detail-open";
            var offer=Button(actions,"Agent / offre",()=>TransferDialog(p.id));offer.name="recruit-detail-offer";offer.AddToClassList("primary");
            bool pending=Career.ReportFor(p.id)?.confidence<90;var observe=Button(actions,pending?"En cours":knowledge>=90?"Observé":Career.ReportFor(p.id)!=null?"Actualiser":"Observer",()=>{try{Career.Scout(Database,p.id);SaveSoon();refresh();}catch(Exception e){Message(FriendlyError(e));}});observe.name="recruit-detail-observe";observe.SetEnabled(!pending&&knowledge<90);
            Button(actions,followed?"★ Suivi":"☆ Suivre",()=>{Career.ToggleShortlist(p.id);SaveSoon();refresh();}).name="recruit-detail-shortlist";
        }
        void RecruitmentDossiers(VisualElement parent)
        {
            ActiveLoansPanel(parent);Heading(parent,"Négociations");
            var offers=Career.world.offers.Where(o=>o.destination==null||o.destination==Career.club).TakeLast(30).Reverse().ToArray();
            if(offers.Length==0)Text(parent,"Aucune négociation. Ouvrez une fiche ou contactez un agent depuis Marché.","empty-state");
            foreach(var o in offers){var p=Database.Find(o.player);if(p==null)continue;var card=Card(parent,"recruit-dossier");card.AddToClassList("tl-card");var dossierHead=Row(card,"tl-section-head");Text(dossierHead,p.name,"tl-section-title");Badge(dossierHead,OfferStatus(o.status),OfferTone(o.status));bool sale=o.status.StartsWith("sale",StringComparison.Ordinal)||o.status=="sold"||o.saleInitialFee>0;Text(card,sale?Money(o.fee)+" proposés par "+ClubName(o.seller):Money(o.fee)+" d’indemnité · "+Money(Core.Career.MonthlySalary(o.wage))+" / mois","muted");var actions=Row(card,"recruit-dossier-actions");Button(actions,"Fiche",()=>PlayerProfile(p.id));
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
            var p=Database.Find(offer.player);if(p==null)return;var panel=Modal("Vente · "+p.name);panel.name="sale-negotiation";var body=Scroll(panel);
            Heading(body,ClubName(offer.seller));Text(body,"Offre actuelle : "+Money(offer.fee),"section-title");Text(body,"Valable jusqu’au "+Core.Career.Epoch.AddDays(offer.due).ToString("dd MMM",French)+" · versement à la signature.","muted");
            Text(body,"Salaire libéré après le départ : "+Money(Core.Career.MonthlySalary(p.wage))+" / mois. Le joueur reste dans votre effectif jusqu’à confirmation.","muted");
            if(!string.IsNullOrEmpty(offer.saleReason))Text(body,"Projet du club : "+offer.saleReason,"muted").name="sale-buyer-project";
            var amount=new NumberField("Votre prix demandé",NumberSpec.Euro(0,NumberStepping.NiceCeiling(Math.Max(1000000L,Math.Max(offer.fee,p.value)*3))).Recommend(offer.fee+offer.fee/10,"+10 % sur l’offre").Preset("Offre actuelle",offer.fee).Preset("Valeur du joueur",p.value).NoRelative()){value=offer.fee+offer.fee/10,name="sale-asking"};body.Add(amount);
            void AskingHint(){long gap=amount.value-offer.fee;amount.SetHint(gap<=0?"Au plus égal à l’offre actuelle : le club acheteur devrait accepter.":"Soit "+Money(gap)+" de plus que l’offre ("+Money(offer.fee)+"). Trois contre-propositions au plus.",gap<=0?"ok":null);}
            amount.RegisterValueChangedCallback(_=>AskingHint());AskingHint();
            Text(body,"Trois contre-propositions maximum. La réponse arrive le lendemain ; négocier ne prolonge pas l’offre.","muted");
            var counter=PlayerManagementButton(body,"Transmettre ce prix",()=>RunDecision(()=>{Career.CounterSale(Database,offer,amount.value);CloseModal();}));counter.name="sale-counter";counter.SetEnabled(PlayerManagementAvailable&&offer.attempts<3&&offer.due>Career.life.day);
            var accept=PlayerManagementButton(body,"Accepter "+Money(offer.fee),()=>Confirm("Confirmer la vente ?",p.name+" rejoindra "+ClubName(offer.seller)+" pour "+Money(offer.fee)+".",()=>RunDecision(()=>Career.AcceptSale(Database,offer))));accept.name="sale-accept";accept.SetEnabled(PlayerManagementAvailable&&Career.WindowOpen);
            if(!Career.WindowOpen)Text(body,"Signature disponible à l’ouverture du mercato.","muted");
            PlayerManagementButton(body,"Refuser l’offre",()=>RunDecision(()=>{Career.RejectSale(Database,offer);CloseModal();})).name="sale-reject";
        }
        static string OfferTone(string status)=>status switch{"accepted"=>ToneLime,"signed"=>ToneLime,"sold"=>ToneLime,"scheduled"=>ToneLime,"counter"=>ToneOrange,"sale"=>ToneOrange,"pending"=>ToneBlue,"sale-pending"=>ToneBlue,"declined"=>ToneRed,"sale-rejected"=>ToneRed,_=>ToneNeutral};
        static string OfferStatus(string status)=>status switch{"pending"=>"Réponse attendue","accepted"=>"Accord de principe","counter"=>"Contre-proposition","sale"=>"Offre de vente","sale-pending"=>"Réponse du club attendue","sale-rejected"=>"Vente refusée","sold"=>"Vendu","signed"=>"Signé","scheduled"=>"Arrivée programmée","withdrawn"=>"Retiré","expired"=>"Expiré","declined"=>"Refusé",_=>status};
    }
}
