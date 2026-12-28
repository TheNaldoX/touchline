using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine.UIElements;

namespace Touchline
{
    // Finances > Groupe : clubs détenus (bilan, jeunes placés, transferts internes, apport, revente), satellites affiliés
    // et clubs à racheter ou à affilier. Aucun nombre à saisir : les montants sont fixés par les règles (Core/FrontOffice/ClubGroup.cs),
    // chaque achat ou vente passe par une fenêtre de confirmation. Styles grp-* dans TouchlineTheme.uss.
    public sealed partial class TouchlineApp
    {
        string groupScope=Core.Career.GroupScopeHome;
        const int GroupCandidateCount=9;    // clubs proposés dans « Agrandir le groupe »
        const int GroupPickerRows=30;       // joueurs listés dans une fenêtre de choix

        void GroupWorkspace(VisualElement s)
        {
            var fo=Career.EnsureFrontOffice(Database);if(fo==null){KitEmpty(s,"Groupe indisponible","Le groupe se gère une fois la carrière lancée.");return;}
            var (main,aside)=SplitColumns(s,"group-columns");
            var summary=SectionCard(main,"Votre groupe",name:"group-summary");var tiles=Row(summary,"tl-tile-grid");
            var forecasts=Career.GroupClubs.ToDictionary(o=>o.club,o=>Career.GroupAnnualForecast(Database,o.club));
            long net=Career.GroupClubs.Sum(o=>forecasts[o.club].Net-(o.instalmentsLeft>0?o.instalment:0));
            // Tuiles sans sous-titre : le sous-titre commun des tuiles passe sous 12 sp en plié.
            Tile(tiles,"Clubs détenus",Career.GroupClubs.Count+" / "+ClubGroup.MaxOwned);
            Tile(tiles,"Satellites affiliés",fo.satellites.Count+" / "+FrontOfficeSatellites.MaxSatellites);
            Tile(tiles,"Solde prévu en fin de saison",Money(net),warning:net<0);
            Tile(tiles,"Jeunes placés",Career.GroupClubs.Sum(o=>Career.GroupPlaced(Database,o.club).Count).ToString());
            if(Career.GroupClubs.Count==0&&fo.satellites.Count==0)
                Text(summary,"Rachetez un club plus petit pour y placer vos jeunes, recruter sans négocier et toucher une part de ses résultats. Un satellite affilié coûte moins cher mais peut refuser vos prêts.","muted").name="group-intro";
            foreach(var owned in Career.GroupClubs)GroupOwnedCard(main,owned,forecasts[owned.club]);
            if(fo.satellites.Count>0){
                var sats=SectionCard(main,"Satellites affiliés",name:"group-satellites");
                foreach(var sat in fo.satellites)
                    ListItem(sats,ClubName(sat.club),"Bonne volonté "+sat.willingness.ToString("0")+" / 100 · "+sat.loaned.Count+" prêté(s)",()=>{directionTab="Club";Navigate("Direction");},ToneBlue,name:"group-satellite-"+sat.club);
                Text(sats,"Prêts et apports aux satellites : Direction, onglet Club.","footnote");
            }
            GroupTargets(aside,fo);
        }

        void GroupOwnedCard(VisualElement parent,OwnedClub o,GroupAnnual forecast)
        {
            string id=o.club,name=ClubName(id);var data=Database.clubs.First(c=>c.id==id);
            var card=SectionCard(parent,name,name:"group-club-"+id);
            Text(card,Career.CompetitionName(Database,data.league)+" · dans le groupe depuis "+o.sinceYear,"muted");
            long resale=Career.OwnedResalePrice(Database,id);
            KeyValue(card,"Valeur de revente",Money(resale),name:"group-resale-"+id);
            KeyValue(card,"Bilan prévu en fin de saison",Money(forecast.Net),forecast.Net<0?ToneRed:ToneLime,"group-forecast-"+id);
            if(o.instalmentsLeft>0)KeyValue(card,"Annuités du rachat",o.instalmentsLeft+" × "+Money(o.instalment),ToneOrange);
            var detail=new Foldout{text="Détail du bilan",value=false,name="group-detail-"+id};card.Add(detail);
            KeyValue(detail,"Résultat attendu du club",Money(forecast.operating));
            KeyValue(detail,"Part remontée à votre club",Money(forecast.dividend));
            KeyValue(detail,"Sponsors et boutique communs",Money(forecast.synergy));
            KeyValue(detail,"Frais de structure",Money(-forecast.structure));
            if(forecast.cover>0)KeyValue(detail,"Déficit à couvrir",Money(-forecast.cover),ToneRed);
            KeyValue(detail,"Prix payé",Money(o.price));KeyValue(detail,"Remontées cumulées",Money(o.dividends));
            if(o.covered>0)KeyValue(detail,"Déficits couverts",Money(o.covered));if(o.invested>0)KeyValue(detail,"Apports en capital",Money(o.invested));
            if(o.lastNetYear>=0)KeyValue(detail,"Dernier bilan ("+o.lastNetYear+")",Money(o.lastNet));
            Text(detail,"Un déficit couvert compte dans le fair-play financier de la saison.","footnote");

            var placed=Career.GroupPlaced(Database,id);
            Text(card,"JEUNES PLACÉS · "+placed.Count+" / "+ClubGroup.MaxPlaced,"eyebrow");
            if(placed.Count==0)Text(card,"Aucun jeune placé. Un joueur de "+ClubGroup.PlacedMinAge+" à "+ClubGroup.PlacedMaxAge+" ans y joue presque tous les matchs et progresse plus vite qu’en prêt ordinaire.","muted");
            foreach(var p in placed){var player=p;
                ListItem(card,p.name,p.age+" ans · note "+p.rating.ToString("0")+" · potentiel "+p.potential.ToString("0"),()=>GroupRecall(player,name),ToneLime,tag:"Rappeler",tagTone:ToneBlue,name:"group-placed-"+p.id);}

            var actions=Row(card,"grp-actions");actions.name="group-actions-"+id;
            Button(actions,"Placer un jeune",()=>GroupPlacePicker(id,name)).name="group-place-"+id;
            Button(actions,"Recruter dans ce club",()=>GroupBuyPicker(id,name)).name="group-buy-"+id;
            Button(actions,"Lui céder un joueur",()=>GroupSalePicker(id,name)).name="group-sale-"+id;
            long capital=ClubGroup.CapitalAmount(data.annualRevenue);
            Button(actions,"Apport en capital",()=>Confirm("Apporter "+Money(capital)+" ?",name+" rembourse sa dette en priorité, puis renforce sa trésorerie et son recrutement. Votre trésorerie passe à "+Money(Career.life.cash-capital)+".",()=>RunDecision(()=>Career.InjectCapital(Database,id)))).name="group-capital-"+id;
            long due=o.instalment*o.instalmentsLeft;
            Button(actions,"Revendre le club",()=>Confirm("Revendre "+name+" ?","Vous recevez "+Money(resale)+(due>0?", dont "+Money(due)+" soldent le rachat":"")+" (prix payé : "+Money(o.price)+"). Les joueurs placés terminent leur prêt. Cette vente est définitive.",()=>RunDecision(()=>Career.SellOwnedClub(Database,id)))).name="group-sell-"+id;
            Text(card,"Transferts internes restants cette saison : "+Career.GroupMovesLeft(id)+" / "+ClubGroup.MaxMovesPerSeason+". Si ce club rejoint votre championnat, sa cession est imposée avec une décote.","footnote");
        }

        void GroupRecall(PlayerData p,string clubName)
            =>Confirm("Rappeler "+p.name+" ?","Il quitte "+clubName+" et revient dans votre effectif. Possible pendant les mercatos.",()=>RunDecision(()=>Career.RecallFromGroup(Database,p.id)));

        // Fenêtre de choix d'un joueur : seuls les joueurs possibles sont listés ; sinon la règle qui bloque est donnée.
        void GroupPicker(string title,string name,string intro,List<PlayerData> players,Func<PlayerData,string> line,Action<PlayerData> pick,string emptyTitle,string emptyText)
        {
            var panel=Modal(title);panel.name=name;panel.AddToClassList("mk-sheet");var body=Scroll(panel);body.name=name+"-list";
            if(players.Count==0){KitEmpty(body,emptyTitle,emptyText);return;}
            Text(body,intro,"muted");
            foreach(var p in players.Take(GroupPickerRows)){var player=p;ListItem(body,p.name,line(p),()=>pick(player),avatar:Initials(p.name),name:name+"-"+p.id);}
        }
        static string GroupPlayerLine(PlayerData p)=>FrenchFootballPositions.Label(p.positions?.FirstOrDefault()??p.position)+" · "+p.age+" ans · note "+p.rating.ToString("0");
        string GroupWindowNote=>Career.WindowOpen?"":" Le mercato est fermé : ouverture du 15 juin au 1er septembre et en janvier.";

        void GroupPlacePicker(string id,string name)
        {
            var players=Database.Squad(Career.club).Where(p=>Career.GroupPlacementBlocker(Database,p.id,id)==null).OrderByDescending(p=>p.potential-p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            GroupPicker("Placer un jeune · "+name,"group-place-sheet","Temps de jeu garanti jusqu’à la fin de la saison, salaire partagé à "+ClubGroup.PlacedWagePercent+" %, rappel à chaque mercato.",players,
                p=>GroupPlayerLine(p)+" · potentiel "+p.potential.ToString("0"),
                p=>Confirm("Placer "+p.name+" ?","Il rejoint "+name+" jusqu’à la fin de la saison et quitte votre effectif. "+name+" paie "+ClubGroup.PlacedWagePercent+" % de son salaire.",()=>RunDecision(()=>Career.PlaceInGroup(Database,p.id,id))),
                "Aucun jeune à placer","Il faut un joueur de "+ClubGroup.PlacedMinAge+" à "+ClubGroup.PlacedMaxAge+" ans de votre effectif, d’un niveau proche de celui du club, et "+ClubGroup.MaxPlaced+" placés au plus."+GroupWindowNote);
        }
        void GroupBuyPicker(string id,string name)
        {
            var players=Database.Squad(id).Where(p=>Career.GroupBuyBlocker(Database,p.id)==null).OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            GroupPicker("Recruter · "+name,"group-buy-sheet","Tarif du groupe : "+ClubGroup.GroupFeePercent+" % de la valeur, sans négociation. Contrat de "+ClubGroup.GroupContractYears+" ans au salaire actuel.",players,
                p=>GroupPlayerLine(p)+" · "+Money(Career.GroupFee(Database,p.id)),
                p=>Confirm("Recruter "+p.name+" ?","Indemnité de "+Money(Career.GroupFee(Database,p.id))+" versée à "+name+". Salaire : "+Money(Core.Career.MonthlySalary(p.wage))+" par mois, contrat de "+ClubGroup.GroupContractYears+" ans. Budget de transferts : "+Money(Career.TransferBudget)+".",()=>RunDecision(()=>Career.BuyFromGroup(Database,p.id))),
                "Aucun joueur à recruter","Le budget de transferts ("+Money(Career.TransferBudget)+"), le plafond salarial ou la limite de "+ClubGroup.MaxMovesPerSeason+" transferts internes par saison bloquent tout recrutement dans ce club."+GroupWindowNote);
        }
        void GroupSalePicker(string id,string name)
        {
            var players=Database.Squad(Career.club).Where(p=>Career.GroupSaleBlocker(Database,p.id,id)==null).OrderBy(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            GroupPicker("Céder un joueur · "+name,"group-sale-sheet",name+" paie le tarif du groupe dans la limite de sa trésorerie.",players,
                p=>GroupPlayerLine(p)+" · "+Money(Career.GroupSaleFee(Database,p.id,id)),
                p=>Confirm("Céder "+p.name+" ?",name+" verse "+Money(Career.GroupSaleFee(Database,p.id,id))+". Le transfert est définitif.",()=>RunDecision(()=>Career.SellToGroup(Database,p.id,id))),
                "Aucun joueur à céder",name+" ne prend qu’un joueur utile à son effectif et dans ses moyens salariaux ; votre effectif doit garder "+ClubGroup.MinSquad+" joueurs."+GroupWindowNote);
        }

        void GroupTargets(VisualElement parent,FrontOfficeState fo)
        {
            var card=SectionCard(parent,"Agrandir le groupe",name:"group-targets");
            bool full=Career.GroupClubs.Count>=ClubGroup.MaxOwned&&fo.satellites.Count>=FrontOfficeSatellites.MaxSatellites;
            if(full){Text(card,"Le groupe est complet : "+ClubGroup.MaxOwned+" clubs détenus et "+FrontOfficeSatellites.MaxSatellites+" satellites. Revendez un club pour en viser un autre.","muted");return;}
            Text(card,"Clubs dont les recettes ne dépassent pas la moitié des vôtres, hors de votre championnat.","muted");
            TabStrip(card,new[]{Core.Career.GroupScopeHome,Core.Career.GroupScopeAbroad,Core.Career.GroupScopeAll}.Select(t=>(t,t,"group-scope-"+t)).ToArray(),groupScope,scope=>{groupScope=scope;Build();}).name="group-scopes";
            var offers=Career.GroupCandidates(Database,groupScope,GroupCandidateCount);
            if(offers.Count==0){KitEmpty(card,"Aucun club à viser","Aucun club assez petit dans ce périmètre. Essayez « "+Core.Career.GroupScopeAll+" ».");return;}
            foreach(var o in offers){var offer=o;
                ListItem(card,o.club.name,Career.CompetitionName(Database,o.club.league)+" · rachat "+Money(o.price),()=>GroupTargetSheet(offer.club.id),o.verdict.approved?ToneLime:ToneOrange,tag:o.verdict.approved?"Accord":"Refus",tagTone:o.verdict.approved?ToneLime:ToneOrange,name:"group-target-"+o.club.id);}
            Text(card,"Prix : 1,2 fois les recettes, plus un quart de la valeur de l’effectif, moins la dette, avec une prime de contrôle de "+(ClubGroup.ControlPercent-100)+" %.","footnote");
        }

        // Fiche d'un club visé : prix, ce que dit le conseil, puis les trois façons de l'intégrer.
        void GroupTargetSheet(string id)
        {
            var cash=Career.AcquisitionOffer(Database,id,false);var plan=Career.AcquisitionOffer(Database,id,true);var data=cash.club;var fo=Career.frontOffice;
            var panel=Modal(data.name);panel.name="group-target-sheet";panel.AddToClassList("mk-sheet");var (body,bar)=KitScreen(panel,"group-target");bar.AddToClassList("grp-bar");
            Text(body,Career.CompetitionName(Database,data.league)+(string.IsNullOrEmpty(data.country)?"":" · "+data.country),"muted");
            KeyValue(body,"Recettes annuelles",Money(data.annualRevenue));KeyValue(body,"Valeur du club",Money(cash.valuation));
            KeyValue(body,"Prix comptant",Money(cash.price),ToneViolet,"group-target-price");
            if(plan.verdict.approved)KeyValue(body,"En trois versements",Money(plan.upfront)+" puis "+ClubGroup.InstalmentCount+" × "+Money(plan.instalment));
            KeyValue(body,"Votre trésorerie",Money(Career.life.cash));
            var verdict=cash.verdict.approved?cash.verdict:plan.verdict;
            var board=SectionCard(body,"Avis du conseil",name:"group-target-board");
            if(cash.verdict.approved)Text(board,plan.verdict.approved?"Le conseil accepte ce rachat, comptant ou en trois versements.":"Le conseil accepte ce rachat au comptant. Pas de paiement échelonné : "+string.Join(" ; ",plan.verdict.blockers)+".","body-text");
            else if(plan.verdict.approved)Text(board,"Le conseil n’accepte ce rachat qu’en trois versements : la trésorerie ne couvre pas le prix comptant et la réserve.","body-text");
            else foreach(var blocker in verdict.blockers)Text(board,"Refus : "+blocker+".","status-warning");
            Text(body,"Un club racheté accueille vos jeunes sans pouvoir refuser, vend et achète au tarif du groupe et vous verse la moitié de son résultat. Vous couvrez ses déficits. Deux clubs du groupe ne jouent ni le même championnat ni la même compétition européenne.","muted");
            if(cash.verdict.approved)Button(bar,"Racheter comptant",()=>Confirm("Racheter "+data.name+" ?","Prix : "+Money(cash.price)+", payé aujourd’hui. Trésorerie après l’achat : "+Money(Career.life.cash-cash.price)+".",()=>RunDecision(()=>Career.AcquireClub(Database,id,false)))).name="group-buy-cash";
            if(plan.verdict.approved){var b=Button(bar,"Racheter en 3 fois",()=>Confirm("Racheter "+data.name+" en trois versements ?",Money(plan.upfront)+" aujourd’hui, puis "+Money(plan.instalment)+" à la fin de chacune des "+ClubGroup.InstalmentCount+" prochaines saisons (total "+Money(plan.price)+"). Trésorerie après le premier versement : "+Money(Career.life.cash-plan.upfront)+".",()=>RunDecision(()=>Career.AcquireClub(Database,id,true))));b.name="group-buy-plan";if(!cash.verdict.approved)b.AddToClassList("primary");}
            string blockerSat=FrontOfficeSatellites.EligibilityBlocker(Career.life.revenue,data.annualRevenue,fo.satellites.Count,fo.satellites.Any(x=>x.club==id),id==Career.club);
            long fee=FrontOfficeSatellites.AffiliationFee(data.annualRevenue);
            if(blockerSat==null&&fee<=Career.life.cash)Button(bar,"Affilier",()=>Confirm("Affilier "+data.name+" ?","Droit d’affiliation : "+Money(fee)+". Le club devient satellite : il accueille vos prêts mais peut les refuser, et reste indépendant.",()=>RunDecision(()=>Career.AffiliateSatellite(Database,id)))).name="group-affiliate";
            else Text(body,"Affiliation impossible : "+(blockerSat??"la trésorerie ne couvre pas le droit d’affiliation de "+Money(fee)+"."),"footnote");
            var primary=bar.Q<Button>("group-buy-cash");if(primary!=null)primary.AddToClassList("primary");
        }
    }
}
