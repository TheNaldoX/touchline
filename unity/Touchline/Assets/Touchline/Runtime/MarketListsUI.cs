using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine.UIElements;

namespace Touchline
{
    // Recrutement > Listes : joueurs à vendre et en prêt de tous les clubs (IA et club géré), mouvements conclus de la saison,
    // prêts et listes du club géré. Règles et filtres : Core/MarketBoard.cs, Core/LoanClauses.cs. Aucun nombre à saisir :
    // les filtres sont des choix fixes, un prêt se demande aux conditions affichées en une touche.
    public sealed partial class TouchlineApp
    {
        const string MarketListMoves="Mouvements",MarketListMine="Mes prêts";
        const int MarketListPage=40;       // lignes affichées avant « Afficher plus »
        const float MarketListButtonHeight=52;   // boutons pleine largeur de bas de liste (cible tactile d'au moins 48)
        string marketListView=MarketBoardFilter.Sales,marketMoveScope=MarketBoardFilter.All,marketMoveKind=MarketBoardFilter.All;
        int marketListLimit=MarketListPage;
        readonly MarketBoardFilter marketListFilter=new MarketBoardFilter();

        void OpenMarketLists(string view){marketListView=view;marketListLimit=MarketListPage;recruitmentTab=RecruitmentViews.Lists;Navigate("Recrutement");}
        void MarketListsView(VisualElement nav,VisualElement zone)
        {
            var counts=Career.MarketBoardCounts();int mine=Career.LoanBook(Database).Count+counts.mine;
            TabStrip(nav,new[]{(MarketBoardFilter.Sales,"À vendre ("+counts.sales+")","market-lists-tab-sales"),(MarketBoardFilter.Loans,"En prêt ("+counts.loans+")","market-lists-tab-loans"),
                (MarketListMoves,"Mouvements","market-lists-tab-moves"),(MarketListMine,mine>0?"Mes prêts et listes ("+mine+")":"Mes prêts et listes","market-lists-tab-mine")},
                marketListView,v=>{marketListView=v;marketListLimit=MarketListPage;RefreshRecruitZone();}).name="market-lists-tabs";
            if(marketListView==MarketListMoves){MarketMovesPanel(zone);return;}
            if(marketListView==MarketListMine){var mineBody=Scroll(zone);mineBody.name="market-lists-mine";MarketMinePanel(mineBody);return;}
            marketListFilter.kind=marketListView;bool loans=marketListView==MarketBoardFilter.Loans;
            var tools=Row(zone,"mk-tools");tools.name="market-lists-tools";
            var search=Row(tools,"mk-search");var field=new TextField{value=marketListFilter.search,name="market-lists-search",tooltip="Rechercher un joueur ou un club"};field.textEdition.placeholder="Joueur ou club";search.Add(field);
            Button filters=null;filters=Button(tools,"Filtres",()=>MarketListFilterSheet(loans));filters.name="market-lists-filters";filters.tooltip="Poste, âge, prix, championnat et motif";
            var order=new DropdownField(MarketBoardFilter.Orders.ToList(),Math.Max(0,Array.IndexOf(MarketBoardFilter.Orders,marketListFilter.order))){name="market-lists-order",tooltip="Ordre de la liste"};tools.Add(order);
            var summary=Text(zone,"","mk-summary");summary.name="market-lists-summary";
            var body=Scroll(zone);body.name="market-lists-rows";
            void Fill()
            {
                body.Clear();var rows=Career.MarketBoard(Database,marketListFilter,marketListLimit,out int total);int active=marketListFilter.ActiveCount-(string.IsNullOrWhiteSpace(marketListFilter.search)?0:1);
                filters.text=active>0?"Filtres ("+active+")":"Filtres";filters.EnableInClassList("mk-on",active>0);
                summary.text=total+(loans?" joueur(s) proposé(s) en prêt":" joueur(s) à vendre")+" · enveloppe de transferts "+Money(Career.TransferBudget)+(Career.WindowOpen?"":" · mercato fermé : les offres partent à l’ouverture");
                if(rows.Count==0){
                    bool filtered=marketListFilter.ActiveCount>0;
                    var empty=KitEmpty(body,filtered?"Aucun joueur ne correspond":"Aucun joueur sur cette liste",filtered?"Élargissez les filtres ou effacez la recherche.":"Les clubs remplissent leurs listes à l’ouverture de chaque mercato (15 juin et 1er janvier), puis à mi-mercato et dans la dernière semaine.",filtered?"Réinitialiser les filtres":null,filtered?()=>{marketListFilter.Reset();RefreshRecruitZone();}:(Action)null);
                    empty.name="market-lists-empty";return;
                }
                foreach(var r in rows){
                    string id=r.player.id;
                    string tag=loans?r.listing.wagePercent+" % du salaire":Money(r.price);
                    var item=ListItem(body,r.player.name,r.player.age+" ans · "+FrenchFootballPositions.Label(r.player.positions?.FirstOrDefault()??r.player.position)+" · "+r.clubName,()=>MarketListingSheet(id),
                        r.mine?ToneBlue:r.affordable?ToneLime:ToneOrange,null,r.mine?"Votre joueur":tag,r.mine?ToneBlue:r.affordable?ToneLime:ToneOrange,"market-list-row-"+id);
                    var copy=item.Q(className:"tl-item-copy");
                    if(copy!=null){var line=Text(copy,(loans?r.terms+" · ":"")+r.reason,"tl-row-sub");line.pickingMode=PickingMode.Ignore;line.style.whiteSpace=WhiteSpace.Normal;}
                }
                if(total>rows.Count){var wide=Button(body,"Afficher "+Math.Min(MarketListPage,total-rows.Count)+" joueurs de plus",()=>{marketListLimit+=MarketListPage;Fill();});wide.name="market-lists-more";wide.style.minHeight=MarketListButtonHeight;}
            }
            IVisualElementScheduledItem pending=null;
            field.RegisterValueChangedCallback(e=>{marketListFilter.search=e.newValue;marketListLimit=MarketListPage;pending?.Pause();pending=field.schedule.Execute(Fill).StartingIn(120);});
            order.RegisterValueChangedCallback(e=>{marketListFilter.order=e.newValue;Fill();});Fill();
        }
        // Feuille de filtres : uniquement des listes de choix, appliquées tout de suite.
        void MarketListFilterSheet(bool loans)
        {
            var panel=Modal("Filtres");panel.name="market-lists-filter-panel";panel.AddToClassList("mk-sheet");
            var (body,actions)=KitScreen(panel,"market-lists-filter-sheet");var fields=Row(body,"scout-form");var f=marketListFilter;
            DropdownField Pick(string label,List<string> choices,string current,string name,Action<string> set,Func<string,string> format=null)
            {
                var d=new DropdownField(label,choices,Math.Max(0,choices.IndexOf(current))){name=name};if(format!=null){d.formatListItemCallback=format;d.formatSelectedValueCallback=format;}
                d.RegisterValueChangedCallback(e=>{set(e.newValue);marketListLimit=MarketListPage;});fields.Add(d);return d;
            }
            Pick("Poste",MarketBoardFilter.Groups.ToList(),f.group,"market-lists-group",v=>f.group=v);
            Pick("Âge",MarketBoardFilter.Ages.ToList(),f.age,"market-lists-age",v=>f.age=v);
            Pick(loans?"Frais de prêt":"Prix demandé",MarketBoardFilter.Prices.ToList(),f.price,"market-lists-price",v=>f.price=v);
            var leagues=new List<string>{MarketBoardFilter.All,MarketBoardFilter.MyLeague};leagues.AddRange(Career.MarketBoardLeagues(Database));
            Pick("Championnat du club",leagues,f.league,"market-lists-league",v=>f.league=v,v=>v==MarketBoardFilter.All||v==MarketBoardFilter.MyLeague?v:Career.CompetitionName(Database,v));
            var reasons=new List<int>{0};reasons.AddRange(loans?new[]{TransferListRules.ReasonYouth,TransferListRules.ReasonRhythm,TransferListRules.ReasonDepth,TransferListRules.ReasonHuman}:new[]{TransferListRules.ReasonFinance,TransferListRules.ReasonContract,TransferListRules.ReasonSurplus,TransferListRules.ReasonVeteran,TransferListRules.ReasonUnhappy,TransferListRules.ReasonOverpaid,TransferListRules.ReasonHuman});
            var labels=reasons.Select(r=>r==0?MarketBoardFilter.All:TransferListRules.ReasonLabel(r)).ToList();
            Pick("Motif de la mise en liste",labels,labels[Math.Max(0,reasons.IndexOf(f.reason))],"market-lists-reason",v=>f.reason=reasons[Math.Max(0,labels.IndexOf(v))]);
            Text(body,"« Dans mon budget » compare le prix demandé à votre enveloppe de transferts du jour.","footnote");
            Button(actions,"Réinitialiser",()=>{string keep=f.search;f.Reset();f.search=keep;CloseModal();RefreshRecruitZone();}).name="market-lists-filter-reset";
            var done=Button(actions,"Voir la liste",()=>{CloseModal();RefreshRecruitZone();});done.name="market-lists-filter-done";done.AddToClassList("primary");
        }
        // Fiche d'un dossier : conditions affichées par le club, puis l'action qui convient (offre, prêt aux conditions, retrait).
        void MarketListingSheet(string id)
        {
            var p=Database.Find(id);var l=Career.ListingFor(id);if(p==null||l==null){Message("Ce joueur n’est plus sur une liste.");RefreshRecruitZone();return;}
            var panel=Modal(p.name);panel.name="market-listing-sheet";panel.AddToClassList("mk-sheet");var (body,actions)=KitScreen(panel,"market-listing");
            bool mine=l.club==Career.club;
            KeyValue(body,"Club",ClubName(l.club));KeyValue(body,"Âge et poste",p.age+" ans · "+FrenchFootballPositions.Label(p.positions?.FirstOrDefault()??p.position));
            KeyValue(body,"Motif",TransferListRules.ReasonLabel(l.reason));
            if(!l.loan){
                KeyValue(body,"Prix demandé",Money(l.asking),l.asking<=Career.TransferBudget?ToneLime:ToneOrange,"market-listing-price");
                if(l.cuts>0)KeyValue(body,"Baisses de prix",l.cuts.ToString());
            }else{
                KeyValue(body,"Fin du prêt",Core.Career.Epoch.AddDays(l.loanEndDay).ToString("dd MMM yyyy",French));
                KeyValue(body,"Part du salaire à payer",l.wagePercent+" % · "+Money(Core.Career.MonthlySalary(p.wage*l.wagePercent/100))+" / mois");
                KeyValue(body,"Frais de prêt",l.asking>0?Money(l.asking):"Aucun");
                KeyValue(body,l.obligationFee>0?"Obligation d’achat":"Option d’achat",l.obligationFee>0?Money(l.obligationFee):l.optionFee>0?Money(l.optionFee):"Aucune");
                KeyValue(body,"Temps de jeu attendu",LoanClauses.Label(l.minutes),name:"market-listing-minutes");
                if(l.minutes>0&&!mine)Text(body,"Le club prêteur suit ce temps de jeu : il vous avertit si le joueur joue trop peu, puis peut le rappeler au mercato d’hiver.","footnote");
            }
            KeyValue(body,"Votre enveloppe de transferts",Money(Career.TransferBudget));
            if(mine){
                Button(actions,"Retirer de la liste",()=>RunDecision(()=>{CloseModal();Career.UnlistMyPlayer(Database,id);})).name="market-listing-unlist";
            }else if(l.loan){
                var ask=PlayerManagementButton(actions,"Demander ce prêt",()=>Confirm("Demander le prêt de "+p.name+" ?",ClubName(l.club)+" reçoit votre demande aux conditions affichées. Réponse sous deux jours, puis sept jours pour signer dans Dossiers.",()=>RunDecision(()=>Career.RequestListedLoan(Database,id))));
                ask.name="market-listing-loan";ask.AddToClassList("primary");ask.SetEnabled(PlayerManagementAvailable&&Career.WindowOpen);
                Button(actions,"Négocier d’autres conditions",()=>{CloseModal();TransferDialog(id);}).name="market-listing-negotiate";
            }else{
                var offer=Button(actions,"Faire une offre",()=>{CloseModal();TransferDialog(id);});offer.name="market-listing-offer";offer.AddToClassList("primary");
            }
            if(!mine)Button(actions,Career.shortlist.Contains(id)?"Ne plus suivre":"Suivre",()=>{Career.ToggleShortlist(id);SaveSoon();CloseModal();RefreshRecruitZone();}).name="market-listing-follow";
            Button(actions,"Fiche du joueur",()=>{CloseModal();PlayerProfile(id);}).name="market-listing-profile";
        }
        // Mouvements de la saison : transferts entre clubs, les vôtres d'abord, et prêts en cours.
        void MarketMovesPanel(VisualElement zone)
        {
            var tools=Row(zone,"scout-form");tools.name="market-moves-tools";
            var scope=new DropdownField("Clubs",MarketBoardFilter.MoveScopes.ToList(),Math.Max(0,Array.IndexOf(MarketBoardFilter.MoveScopes,marketMoveScope))){name="market-moves-scope"};tools.Add(scope);
            var kind=new DropdownField("Type",MarketBoardFilter.MoveKinds.ToList(),Math.Max(0,Array.IndexOf(MarketBoardFilter.MoveKinds,marketMoveKind))){name="market-moves-kind"};tools.Add(kind);
            var summary=Text(zone,"","mk-summary");summary.name="market-moves-summary";var body=Scroll(zone);body.name="market-moves-rows";
            void Fill()
            {
                body.Clear();var moves=Career.MarketMoves(Database,marketMoveScope,marketMoveKind,marketListLimit,out int total);
                summary.text=total+" mouvement(s) cette saison";
                if(moves.Count==0){KitEmpty(body,"Aucun mouvement","Les transferts et les prêts conclus pendant la saison apparaissent ici, ceux de votre club en premier.").name="market-moves-empty";return;}
                foreach(var m in moves){
                    string id=m.player;
                    string detail=ClubName(m.from)+" → "+ClubName(m.to)+(m.loan?" · prêt jusqu’au "+Core.Career.Epoch.AddDays(m.until).ToString("dd MMM yyyy",French):m.day>0?" · "+Core.Career.Epoch.AddDays(m.day).ToString("dd MMM",French):"")+(m.swap!=null?" · échangé contre "+m.swap:"");
                    ListItem(body,m.name,detail,()=>PlayerProfile(id),m.mine?ToneBlue:m.loan?ToneViolet:ToneLime,null,m.loan?"Prêt":m.swap!=null?"Échange":m.fee>0?Money(m.fee):"Libre",m.loan?ToneViolet:m.swap!=null?ToneOrange:ToneLime,"market-move-"+id);
                }
                if(total>moves.Count){var wide=Button(body,"Afficher "+Math.Min(MarketListPage,total-moves.Count)+" mouvements de plus",()=>{marketListLimit+=MarketListPage;Fill();});wide.name="market-moves-more";wide.style.minHeight=MarketListButtonHeight;}
            }
            scope.RegisterValueChangedCallback(e=>{marketMoveScope=e.newValue;marketListLimit=MarketListPage;Fill();});
            kind.RegisterValueChangedCallback(e=>{marketMoveKind=e.newValue;marketListLimit=MarketListPage;Fill();});Fill();
        }
        // Prêts du club (entrants et sortants), joueurs que vous avez listés, conseils de l'adjoint.
        void MarketMinePanel(VisualElement parent)
        {
            var book=Career.LoanBook(Database);
            var loansCard=SectionCard(parent,"Prêts en cours",name:"market-mine-loans");
            if(book.Count==0)Text(loansCard,"Aucun prêt en cours. Empruntez un joueur depuis « En prêt », ou proposez un des vôtres depuis sa fiche.","muted");
            foreach(var r in book){
                var row=r;string id=r.player.id;var c=r.contract;
                var card=SectionCard(loansCard,r.player.name,name:"market-loan-"+id);
                Text(card,(r.incoming?"Emprunté à ":"Prêté à ")+ClubName(r.otherClub)+" · jusqu’au "+Core.Career.Epoch.AddDays(c.loanUntil).ToString("dd MMM yyyy",French),"muted");
                KeyValue(card,r.incoming?"Part du salaire que vous payez":"Part payée par le club d’accueil",(c.terms?.loanWagePercent??100)+" %");
                KeyValue(card,c.terms?.obligationFee>0?"Obligation d’achat":"Option d’achat",c.terms?.obligationFee>0?Money(c.terms.obligationFee):c.terms?.optionFee>0?Money(c.terms.optionFee):"Aucune");
                KeyValue(card,"Clause de rappel",c.terms?.recall==true?(r.incoming?"Le prêteur peut le rappeler":"Vous pouvez le rappeler pendant un mercato"):"Aucune");
                KeyValue(card,"Temps de jeu",r.clause,r.clauseBroken?ToneOrange:null,"market-loan-clause-"+id);
                var actions=Row(card,"grp-actions");
                if(r.canBuy)PlayerManagementButton(actions,"Lever l’option · "+Money(c.terms.optionFee),()=>Confirm("Lever l’option ?",ClubName(c.parent)+" reçoit "+Money(c.terms.optionFee)+". Vous payez ensuite tout le salaire de "+row.player.name+".",()=>RunDecision(()=>Career.ExerciseLoanOption(Database,id)))).name="market-loan-buy-"+id;
                if(!r.incoming&&c.terms?.recall==true){
                    var recall=PlayerManagementButton(actions,"Rappeler",()=>Confirm("Rappeler "+row.player.name+" ?","Le prêt prend fin aujourd’hui et le joueur revient dans votre effectif.",()=>RunDecision(()=>Career.RecallLoan(Database,id))));
                    recall.name="market-loan-recall-"+id;recall.SetEnabled(PlayerManagementAvailable&&r.canRecall);if(!r.canRecall)recall.tooltip="Possible pendant un mercato";
                }
                Button(actions,"Fiche",()=>PlayerProfile(id)).name="market-loan-profile-"+id;
            }
            var listed=Career.ActiveListings().Where(l=>l.club==Career.club).ToList();
            var mineCard=SectionCard(parent,"Vos joueurs sur les listes",name:"market-mine-listed");
            if(listed.Count==0)Text(mineCard,"Aucun de vos joueurs n’est proposé. Les clubs intéressés se manifestent chaque semaine de mercato ; rien n’est signé sans votre accord.","muted");
            foreach(var l in listed){var p=Database.Find(l.player);if(p==null)continue;string id=p.id;
                ListItem(mineCard,p.name,(l.loan?"Prêt · ":"Transfert · ")+Core.Career.MarketBoardTerms(l),()=>MarketListingSheet(id),ToneBlue,null,"Retirer",ToneOrange,"market-mine-listed-"+id);}
            var advice=Career.TransferListSuggestions(Database).Where(s=>Career.ListingFor(s.player)==null).ToList();
            if(advice.Count>0){
                var adviceCard=SectionCard(parent,"Conseils de l’adjoint",name:"market-mine-advice");
                Text(adviceCard,"Joueurs que les règles des autres clubs mettraient sur une liste. Aucun titulaire clé n’est proposé.","muted");
                foreach(var s in advice){var p=Database.Find(s.player);if(p==null)continue;string id=p.id;bool loan=s.loan;
                    ListItem(adviceCard,p.name,(loan?"Prêt":"Transfert · "+Money(s.asking))+" · "+s.reasonLabel,()=>Confirm((loan?"Proposer en prêt ":"Mettre en vente ")+p.name+" ?",loan?"Les clubs d’accueil adaptés feront une demande pendant le mercato.":"Prix demandé : "+Money(s.asking)+". Les offres arrivent pendant le mercato.",()=>RunDecision(()=>Career.ListMyPlayer(Database,id,loan))),ToneOrange,null,loan?"Prêter":"Vendre",ToneLime,"market-mine-advice-"+id);}
            }
            {var wide=Button(parent,"Offres et accords à signer : Dossiers",()=>SwitchRecruitTab(RecruitmentViews.Negotiations));wide.name="market-mine-dossiers";wide.style.minHeight=MarketListButtonHeight;}
        }
    }
}
