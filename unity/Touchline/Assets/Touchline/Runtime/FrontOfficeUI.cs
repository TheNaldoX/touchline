using System;
using System.Linq;
using Touchline.Core;
using UnityEngine.UIElements;

namespace Touchline
{
    // Écran « Direction » : hub du Front Office (conseil, stade, supporteurs, revenus, vie du club, légendes).
    public sealed partial class TouchlineApp
    {
        string directionTab="Conseil";
        // Quatre onglets (clé, libellé) : revenus avec le stade ; vie du club, légendes et réseau sous « Club ».
        static readonly (string key,string label)[] DirectionTabs={("Conseil","Conseil"),("Stade","Stade et revenus"),("Supporteurs","Supporteurs"),("Club","Club")};

        void DirectionPage()
        {
            Heading(content,"Direction");
            var fo=Career.EnsureFrontOffice(Database);
            ScrollView s=null;VisualElement strip=null;
            void Fill(){
                s.Clear();
                if(fo==null){Text(s,"Le Front Office s’ouvre avec une carrière en cours.","empty-state");return;}
                switch(directionTab){
                    case "Stade":DirectionRevenue(DirectionFold(s,"revenue","Revenus, réseaux et boutique"),fo);DirectionStadium(s,fo);break;
                    case "Supporteurs":DirectionFans(s,fo);break;
                    case "Club":DirectionLegends(DirectionFold(s,"legends","Légendes"),fo);DirectionNetwork(DirectionFold(s,"network","Clubs satellites et élections"),fo);DirectionClubLife(s,fo);break;
                    default:DirectionBoard(s,fo);break;
                }
            }
            // Changer d'onglet ne reconstruit que la zone : positions et volets repris avec la même mémoire que Build().
            var tabs=TabStrip(content,DirectionTabs.Select(t=>(t.key,t.label,"direction-tab-"+t.key)).ToArray(),directionTab,key=>{
                if(key==directionTab)return;RememberPage();directionTab=key;
                foreach(var b in strip.Query<Button>().ToList())b.EnableInClassList("active",b.name=="direction-tab-"+key);
                Fill();builtScrollKey=ScrollPageKey;RestoreScrolls(builtScrollKey);});
            tabs.name="direction-tabs";strip=tabs;
            s=Scroll(content);s.name="direction-workspace";s.AddToClassList("direction-body");Fill();
        }
        static VisualElement DirectionFold(VisualElement parent,string name,string title)
        {
            var fold=new Foldout{text=title,value=false,name="direction-fold-"+name};parent.Add(fold);return fold;
        }

        static string VerdictText(StadiumOption o)=>FrontOfficeStadium.VerdictLabel(o.verdict)+" · "+o.reason;

        void DirectionOption(VisualElement parent,StadiumOption o,string detail,string action,Action run)
        {
            var card=Card(parent);card.name="direction-option-"+o.id;
            Text(card,o.label,"section-title");if(!string.IsNullOrEmpty(detail))Text(card,detail);
            Text(card,VerdictText(o),o.verdict==Verdict.Blocked?"notice":"muted");
            var b=Button(card,action,()=>Confirm(o.label,VerdictText(o),()=>RunDecision(run)));b.SetEnabled(o.verdict!=Verdict.Blocked);
        }

        void DirectionBoard(VisualElement s,FrontOfficeState fo)
        {
            var life=Career.life;var w=Career.world;
            var metrics=Row(s,"metric-grid");
            Metric(metrics,"CONFIANCE",life.boardTrust.ToString("0")+" / 100","Licenciement sous "+FrontOfficeBoard.DismissalThreshold(fo.stakePercent).ToString("0"));
            Metric(metrics,"PRÉSIDENT",fo.chairman,fo.sellWill>=FrontOfficeBoard.SellThreshold?"Prêt à vendre":"Ne souhaite pas vendre");
            Metric(metrics,"VOTRE PART",fo.stakePercent.ToString("0.#")+" %","Fortune : "+Money(fo.personalFortune));
            var ctx=Career.BoardContextNow();
            var review=Card(s);review.name="direction-board-review";Text(review,"Ce que le conseil examine","section-title");
            Text(review,"Trésorerie "+Money(ctx.cash)+" · dette "+Money(ctx.debt)+" · investissements non réglés "+Money(ctx.unpaidInvestments),"muted");
            var probe=FrontOfficeBoard.Review(BoardProjectKind.Facilities,Career.ProjectCost("training"),ctx);
            Text(review,probe.approved?"Un projet courant serait soutenu aujourd’hui.":probe.Summary,probe.approved?"muted":"notice");
            var request=Card(s);request.name="direction-budget";Text(request,"Demande de budget","section-title");
            Text(request,"Le conseil verse un montant fixe ; la moitié devient une dette envers le propriétaire. Une demande tous les "+Core.Career.FoBudgetCooldownDays+" jours.","muted");
            var row=Row(request,"inbox-thread-actions");
            foreach(int m in FrontOfficeBoard.BudgetMultiples){int mult=m;long amount=FrontOfficeBoard.BudgetRequestAmount(life.revenue,mult);
                Button(row,Money(amount),()=>Confirm("Demander "+Money(amount)+" ?","Le conseil examine trésorerie, dette et investissements non réglés.",()=>{BoardVerdict verdict=null;RunDecision(()=>verdict=Career.RequestBudget(Database,mult));if(verdict!=null&&!verdict.approved)Message(verdict.Summary);})).name="direction-budget-"+mult;}
            var last=fo.boardRequests.LastOrDefault();if(last!=null)Text(request,"Dernière demande : "+last.kind+" · "+(last.status=="approved"?"accordée":"refusée")+(string.IsNullOrEmpty(last.reason)?"":" : "+last.reason),"footnote");
            var stake=Card(s);stake.name="direction-stake";Text(stake,"Prendre des parts du club","section-title");
            Text(stake,"Valeur du club : "+Money(FrontOfficeBoard.ClubValuation(life.revenue,w.debt))+". Votre fortune croît chaque mois d’une part de votre salaire. Majorité à "+FrontOfficeBoard.MajorityStake.ToString("0")+" %, au-delà de "+FrontOfficeBoard.MaxStakeWithoutSale.ToString("0")+" % le président doit vouloir vendre.","muted");
            var sr=Row(stake,"inbox-thread-actions");
            foreach(float pct in new[]{1f,5f,10f}){float p=pct;long price=FrontOfficeBoard.StakePrice(life.revenue,w.debt,p,fo.sellWill);string blocker=FrontOfficeBoard.StakeBlocker(fo,life.revenue,w.debt,p);
                var b=Button(sr,p.ToString("0")+" % · "+Money(price),()=>Confirm("Acheter "+p.ToString("0")+" % ?","Prix : "+Money(price),()=>RunDecision(()=>Career.BuyStake(Database,p))));b.name="direction-stake-"+p.ToString("0");b.tooltip=blocker??"";b.SetEnabled(blocker==null);}
            Text(stake,"Dès 10 % : seuils du conseil allégés ; dès 25 % : licenciement quasi impossible ; à 51 % : vous dirigez le club.","footnote");
        }

        void DirectionStadium(VisualElement s,FrontOfficeState fo)
        {
            var w=Career.world;var metrics=Row(s,"metric-grid");
            Metric(metrics,"CAPACITÉ",w.capacity.ToString("N0"),!string.IsNullOrEmpty(fo.stadiumName)?fo.stadiumName+" (naming)":fo.ownsGround?"Stade du club":"Stade loué");
            Metric(metrics,"VILLE",fo.cityGoodwill.ToString("0")+" / 100","Bonne volonté de la municipalité");
            Metric(metrics,"BUDGET VILLE",Money(FrontOfficeStadium.CouncilRemaining(fo,w.year,Career.life.revenue)),"Restant sur le mandat ("+FrontOfficeStadium.CouncilTermYears+" ans)");
            if(fo.works.kind!="none"){
                var card=Card(s);card.name="direction-works";Text(card,fo.works.kind=="new"?"Chantier du nouveau stade":"Travaux d’agrandissement","section-title");
                Text(card,"Avancement "+FrontOfficeStadium.Progress(fo.works)+" % · "+fo.works.paidMonths+" / "+fo.works.totalMonths+" mensualités de "+Money(fo.works.installment)+(fo.works.suspendedMonths>0?" · "+fo.works.suspendedMonths+" mois suspendu(s)":""));
                Text(card,"Capacité visée : "+fo.works.seatsAfter.ToString("N0")+" places.","muted");
            }
            Text(s,"AGRANDIR","eyebrow");
            foreach(var o in Career.StadiumExpansions(Database))DirectionOption(s,o,"Coût "+Money(o.cost)+" · ville "+Money(o.council)+" · club "+Money(o.clubShare)+" · "+o.months+" mois","Lancer les travaux",()=>Career.StartStadiumWorks(Database,o.id));
            Text(s,"NOUVEAU STADE","eyebrow");
            var n=Career.NewStadiumOption(Database);DirectionOption(s,n,"Coût "+Money(n.cost)+" · ville "+Money(n.council)+" · "+Money(n.installment)+" par mois pendant "+n.months+" mois","Lancer le chantier",()=>Career.StartStadiumWorks(Database,"new"));
            if(!fo.ownsGround){Text(s,"LOUER UN STADE","eyebrow");foreach(var o in Career.StadiumRentals(Database)){var r=o;DirectionOption(s,r,"Loyer "+Money(-r.annualIncome)+" par an","Signer le bail",()=>Career.RentStadium(Database,r.seats));}}
            Text(s,"NAMING DU STADE","eyebrow");
            foreach(var o in Career.NamingOptions(Database)){var nm=o;DirectionOption(s,nm,Money(nm.annualIncome)+" par an · prime de signature "+Money(nm.upfront),"Vendre le naming",()=>Career.SignNaming(Database,nm.years));}
        }

        void DirectionFans(VisualElement s,FrontOfficeState fo)
        {
            var w=Career.world;var metrics=Row(s,"metric-grid");
            Metric(metrics,"HUMEUR",fo.fanMood.ToString("0")+" / 100","Moyenne des groupes");
            Metric(metrics,"AFFLUENCE",fo.lastAttendance.ToString("N0"),"Dernier match · remplissage "+(Career.Occupancy*100).ToString("0")+" %");
            Metric(metrics,"PRIX",w.ticket+" €","Prix actuel de la place");
            foreach(var g in fo.groups){
                var card=Card(s);card.name="direction-group-"+g.id;Text(card,g.name+" · "+(g.share*100).ToString("0")+" %","section-title");Text(card,"Humeur "+g.mood.ToString("0")+" / 100","metric-value");
                Text(card,"Goûts : prix "+Sensitivity(g.priceSensitivity)+" · résultats "+Sensitivity(g.resultSensitivity)+" · tradition "+Sensitivity(g.traditionSensitivity),"muted");
            }
            Text(s,"Le prix des places se règle dans Finances > Billetterie ; chaque hausse froisse surtout les groupes sensibles au prix.","footnote");
            Button(s,"Billetterie",()=>{financeTab="Billetterie";Navigate("Finances");});
        }
        static string Sensitivity(float v)=>v>=1.4f?"forte":v>=.8f?"moyenne":"faible";

        void DirectionRevenue(VisualElement s,FrontOfficeState fo)
        {
            var metrics=Row(s,"metric-grid");Metric(metrics,"ABONNÉS",fo.followers.ToString("N0"),"Réseaux sociaux");Metric(metrics,"BOUTIQUE",Money(fo.shop.revenue),fo.shop.active?fo.shop.stock.ToString("N0")+" maillots en stock":"Aucune collection active");
            var social=Card(s);social.name="direction-social";Text(social,"Campagne sur les réseaux","section-title");Text(social,"Coût "+Money((long)(Career.life.revenue*FrontOfficeFans.SocialCampaignShare))+" · +"+(FrontOfficeFans.SocialCampaignGain*100).ToString("0.#")+" % d’abonnés · une par mois.","muted");
            Button(social,"Lancer la campagne",()=>RunDecision(()=>Career.RunSocialCampaign(Database))).name="direction-social-run";
            var shop=Card(s);shop.name="direction-shop";Text(shop,"Collection de maillots","section-title");
            if(fo.shop.active||fo.shop.sold>0&&fo.shop.year==Career.world.year)Text(shop,FrontOfficeFans.StyleLabel(fo.shop.style)+" · "+fo.shop.sold.ToString("N0")+" vendus · "+fo.shop.stock.ToString("N0")+" en stock · recettes "+Money(fo.shop.revenue));
            else{
                int units=FrontOfficeFans.SuggestedUnits(fo.followers);Text(shop,"Production suggérée : "+units.ToString("N0")+" maillots à "+Money(units*FrontOfficeFans.ShirtCost)+". Les ventes suivent une courbe mensuelle ; le solde de fin de saison se fait à moitié prix.","muted");
                var row=Row(shop,"inbox-thread-actions");foreach(var style in new[]{"classique","moderne","retro"}){var st=style;Button(row,FrontOfficeFans.StyleLabel(st),()=>Confirm("Collection "+FrontOfficeFans.StyleLabel(st),Money(units*FrontOfficeFans.ShirtCost)+" de production.",()=>RunDecision(()=>Career.LaunchShirtCollection(Database,st,units)))).name="direction-shop-"+st;}
            }
            Text(s,"OBJECTIFS DES SPONSORS","eyebrow");
            var open=fo.sponsorObjectives.Where(o=>o.season>=Career.world.year-1).ToList();
            if(open.Count==0)Text(s,"Aucun partenaire sous contrat avec objectif cette saison.","empty-state");
            foreach(var o in open){var card=Card(s);Text(card,o.deal,"section-title");Text(card,o.label);Text(card,(o.status=="open"?"En cours":o.status=="achieved"?"Atteint":"Manqué")+" · bonus "+Money(o.bonus),"muted");}
        }

        void DirectionClubLife(VisualElement s,FrontOfficeState fo)
        {
            Text(s,"TOURNÉE DE PRÉ-SAISON","eyebrow");
            if(fo.tour.status!="none"&&fo.tour.year==Career.PreparationYear){var t=Card(s);Text(t,fo.tour.destination,"section-title");Text(t,fo.tour.played+" / "+fo.tour.fixtureIds.Count+" matchs joués · recettes "+Money(fo.tour.revenue)+" · frais "+Money(fo.tour.cost));}
            foreach(var o in FrontOfficeClubLife.Tours(Career.life.revenue,fo.followers,Career.Preseason,fo.tour.status!="none"&&fo.tour.year==Career.PreparationYear,Career.life.reputation)){var tour=o;
                var card=Card(s);card.name="direction-tour-"+tour.id;Text(card,tour.label,"section-title");Text(card,tour.reason,tour.available?"muted":"notice");
                Button(card,"Réserver",()=>Confirm(tour.label,"Frais de "+Money(tour.cost)+".",()=>RunDecision(()=>Career.BookTour(Database,tour.id)))).SetEnabled(tour.available);}
            Text(s,"FONDATION DU CLUB","eyebrow");
            var f=Card(s);f.name="direction-foundation";Text(f,"Fonds : "+Money(fo.foundation.fund),"section-title");Text(f,"Niveau "+fo.foundation.level+" · "+fo.foundation.projects+" projet(s) · "+Money(fo.foundation.totalGiven)+" distribués. Le fonds est séparé de la trésorerie du club.","muted");
            Text(f,"Contribution mensuelle du club (part des recettes) :","muted");var cr=Row(f,"inbox-thread-actions");
            foreach(float pct in FrontOfficeClubLife.ContributionChoices){float p=pct;var b=Button(cr,p.ToString("0.#")+" %",()=>RunDecision(()=>Career.SetFoundationContribution(Database,p)));b.EnableInClassList("active",Math.Abs(fo.foundation.contributionPercent-p)<.01f);}
            foreach(var p in FrontOfficeClubLife.FoundationProjects(Career.life.revenue)){var proj=p;var c=Card(s);Text(c,proj.label,"section-title");Text(c,"Coût "+Money(proj.cost)+" payé par la fondation","muted");Button(c,"Financer",()=>RunDecision(()=>Career.RunFoundationProject(Database,proj.id))).SetEnabled(fo.foundation.fund>=proj.cost);}
            Text(s,"UN GESTE POUR LA VILLE (UN PAR MOIS)","eyebrow");
            bool done=fo.lastGestureMonth==FrontOfficeClubLife.MonthIndex(Career.life.day);
            foreach(var g in FrontOfficeClubLife.Gestures(Career.life.revenue)){var ge=g;var c=Card(s);c.name="direction-gesture-"+ge.id;Text(c,ge.label,"section-title");Text(c,ge.effect+" Coût "+Money(ge.cost)+".","muted");Button(c,"Organiser",()=>RunDecision(()=>Career.DoCityGesture(Database,ge.id))).SetEnabled(!done);}
            if(done)Text(s,"Geste du mois : "+fo.lastGesture+".","footnote");
        }

        void DirectionLegends(VisualElement s,FrontOfficeState fo)
        {
            Text(s,"PODIUM DES LÉGENDES","eyebrow");var podium=FrontOfficeLegends.Podium(fo.legends);
            if(podium.Count==0)Text(s,"Les légendes s’écrivent match après match : aucune statistique enregistrée.","empty-state");
            for(int i=0;i<podium.Count;i++){var r=podium[i];var c=Card(s);c.name="direction-podium-"+(i+1);Text(c,(i+1)+". "+r.name,"section-title");Text(c,r.apps+" matchs · "+r.goals+" buts · "+r.assists+" PD · "+r.titles+" titre(s) · score "+FrontOfficeLegends.Score(r),"muted");}
            Text(s,"ONZE DE TOUS LES TEMPS","eyebrow");
            foreach(var r in FrontOfficeLegends.AllTimeXI(fo.legends)){var c=Card(s);Text(c,r.group+" · "+r.name,"section-title");Text(c,r.apps+" matchs · "+r.goals+" buts · "+r.assists+" PD"+(r.ratedApps>0?" · note "+(r.ratingSum/r.ratedApps).ToString("0.0",French):"")+" · "+r.firstYear+"–"+r.lastYear,"muted");}
            Text(s,"TEMPLE DE LA RENOMMÉE","eyebrow");
            var hall=fo.legends.Where(r=>r.hallOfFame).OrderBy(r=>r.inductedYear).ToList();
            if(hall.Count==0)Text(s,"Score d’entrée : "+FrontOfficeLegends.HallOfFameThreshold+". Personne n’est encore intronisé.","empty-state");
            foreach(var r in hall)Text(s,r.name+" · intronisé en "+r.inductedYear,"body-text");
        }
        void DirectionNetwork(VisualElement s,FrontOfficeState fo)
        {
            Text(s,"CLUBS SATELLITES","eyebrow");
            Text(s,"Un satellite accueille vos jeunes en prêt. Vous gardez une part du salaire ; il peut décliner s’il n’est pas bien disposé.","muted");
            foreach(var sat in fo.satellites){var sc=sat;string name=Database.clubs.FirstOrDefault(c=>c.id==sc.club)?.name??sc.club;
                var card=Card(s);card.name="direction-satellite-"+sc.club;Text(card,name,"section-title");
                Text(card,"Bonne volonté "+sc.willingness.ToString("0")+" / 100 · "+sc.loaned.Count+" prêté(s) · injecté "+Money(sc.injected)+" · part de salaire payée par le club : "+sc.clubSharePercent+" %","muted");
                var shares=Row(card,"inbox-thread-actions");foreach(int pct in FrontOfficeSatellites.ShareChoices){int p=pct;var b=Button(shares,p+" %",()=>RunDecision(()=>Career.SetSatelliteShare(Database,sc.club,p)));b.EnableInClassList("active",sc.clubSharePercent==p);}
                var actions=Row(card,"inbox-thread-actions");long amount=Math.Max(10000,Career.life.revenue/200);
                Button(actions,"Injecter "+Money(amount),()=>Confirm("Injecter des fonds ?",Money(amount)+" versés à "+name+".",()=>RunDecision(()=>Career.InjectIntoSatellite(Database,sc.club,amount))));
                var squad=Database.Squad(Career.club).Where(pl=>!sc.loaned.Contains(pl.id)).OrderBy(pl=>pl.rating).Take(25).ToList();
                if(squad.Count>0){
                    var picker=new DropdownField("Joueur à prêter",squad.Select(pl=>pl.name+" · "+(int)pl.rating).ToList(),0){name="direction-loan-picker-"+sc.club};card.Add(picker);
                    Button(card,"Prêter au club satellite",()=>{var chosen=squad[Math.Max(0,picker.index)];string refusal=null;RunDecision(()=>refusal=Career.LoanToSatellite(Database,chosen.id,sc.club));if(refusal!=null)Message(name+" : "+refusal);else Message(name+" étudie la proposition pour "+chosen.name+" : réponse sous deux jours.");}).name="direction-loan-"+sc.club;
                }
                Text(card,"Le satellite peut décliner : le motif s’affiche alors à l’écran. Injecter des fonds ou payer une plus grande part du salaire augmente ses chances.","footnote");}
            if(fo.satellites.Count<FrontOfficeSatellites.MaxSatellites){
                Text(s,"S’AFFILIER","eyebrow");var own=Career.life.revenue;
                foreach(var candidate in Database.clubs.Where(k=>k.id!=Career.club&&k.playable&&!k.reserve&&FrontOfficeSatellites.EligibilityBlocker(own,k.annualRevenue,fo.satellites.Count,fo.satellites.Any(x=>x.club==k.id),false)==null).OrderByDescending(k=>k.annualRevenue).Take(6)){var target=candidate;
                    var card=Card(s);card.name="direction-affiliate-"+target.id;Text(card,target.name,"section-title");Text(card,"Droit d’affiliation "+Money(FrontOfficeSatellites.AffiliationFee(target.annualRevenue)),"muted");
                    Button(card,"Devenir satellite",()=>Confirm("Affiliation",target.name,()=>RunDecision(()=>Career.AffiliateSatellite(Database,target.id))));}
            }
            Text(s,"ÉLECTIONS DES MEMBRES","eyebrow");var e=fo.election;
            if(!e.membersClub){Text(s,"Le club n’est pas une association de membres : pas d’élection du président (club simulé).","empty-state");return;}
            var el=Card(s);el.name="direction-election";Text(el,"Prochaine élection : "+e.nextYear,"section-title");
            Text(el,"Soutien actuel estimé : "+FrontOfficeElections.Support(fo.fanMood,Career.life.boardTrust,e.promises.Count(p=>FrontOfficeElections.IsKept(p.id,p.baseline,Career.ElectionSnapshot())),e.promises.Count(p=>!FrontOfficeElections.IsKept(p.id,p.baseline,Career.ElectionSnapshot()))).ToString("0")+" %"+(string.IsNullOrEmpty(e.lastOutcome)?"":" · dernière élection : "+e.lastOutcome+" ("+e.lastSupport.ToString("0")+" %)"),"muted");
            foreach(var pr in e.promises)Text(el,"• "+FrontOfficeElections.Label(pr.id)+(FrontOfficeElections.IsKept(pr.id,pr.baseline,Career.ElectionSnapshot())?" · tenue à ce jour":" · à tenir"),"body-text");
            if(!e.committed){
                var row=Card(s);Text(row,"Programme de promesses (trois au plus)","section-title");
                foreach(var id in FrontOfficeElections.PromiseIds){var pid=id;bool blocked=FrontOfficeElections.CommitBlocker(e,pid)!=null;Button(row,FrontOfficeElections.Label(pid),()=>RunDecision(()=>Career.CommitPromise(Database,pid))).SetEnabled(!blocked);}
                Button(row,"Déposer le programme",()=>RunDecision(()=>Career.LockElectionProgramme(Database))).SetEnabled(e.promises.Count>0);
            }else Text(el,"Programme déposé : il sera jugé à l’élection.","footnote");
        }
    }
}
