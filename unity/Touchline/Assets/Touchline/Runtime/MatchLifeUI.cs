using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Page « Vie du match » : inscriptions des joueurs, jour de clôture du mercato, rapport d'adversaire, médias (Core/MatchLife/*).
    // Colonne unique, boutons larges : lisible sur téléphone plié ou déplié.
    public sealed partial class TouchlineApp
    {
        string matchLifeTab="Adversaire";
        static readonly string[] MatchLifeTabs={"Adversaire","Inscriptions","Clôture","Médias"};

        void MatchLifePage()
        {
            Heading(content,"Vie du match");
            var tabsScroll=new ScrollView(ScrollViewMode.Horizontal){name="matchlife-tab-scroll"};tabsScroll.AddToClassList("direction-tabs");tabsScroll.horizontalScrollerVisibility=ScrollerVisibility.Hidden;content.Add(tabsScroll);var tabs=tabsScroll.contentContainer;
            foreach(var tab in MatchLifeTabs){var captured=tab;var b=Button(tabs,tab,()=>{matchLifeTab=captured;Build();});b.name="matchlife-tab-"+tab;b.EnableInClassList("active",matchLifeTab==tab);}
            var s=Scroll(content);s.name="matchlife-workspace";s.AddToClassList("direction-body");
            if(Career.world==null||Career.life==null||Career.world.managerStatus!="employed"){Text(s,"Cette page s’ouvre avec une carrière en cours dans un club.","empty-state");return;}
            switch(matchLifeTab){
                case "Inscriptions":MatchLifeRegistration(s);break;
                case "Clôture":MatchLifeDeadline(s);break;
                case "Médias":MatchLifeMedia(s);break;
                default:MatchLifeOpposition(s);break;
            }
        }

        // ---- adversaire ----
        void MatchLifeOpposition(VisualElement s)
        {
            var r=Career.BuildOppositionReport(Database);
            if(r==null){Text(s,"Aucune rencontre à préparer.","empty-state");return;}
            Text(s,r.clubName+" · "+Core.Career.Epoch.AddDays(r.fixture.day).ToString("dd/MM/yyyy"),"section-title");
            Text(s,"Rapport "+r.Reliability.ToLowerInvariant()+" · adjoint et recruteur : plus ils sont bons, plus les chiffres sont justes.","muted");
            var metrics=Row(s,"metric-grid");
            Metric(metrics,"SYSTÈME",r.formation,r.style);Metric(metrics,"FORME",r.formSummary,"Derniers résultats");
            var traits=Row(s,"metric-grid");
            Metric(traits,"AÉRIEN",r.aerial.ToString("0"),"Nous : "+r.ownAerial.ToString("0"));Metric(traits,"VITESSE",r.pace.ToString("0"),"Nous : "+r.ownPace.ToString("0"));
            Metric(traits,"COUPS ARRÊTÉS",r.setPieces.ToString("0"),"Nous : "+r.ownSetPieces.ToString("0"));Metric(traits,"DISCIPLINE",r.discipline.ToString("0"),"Nous : "+r.ownDiscipline.ToString("0"));
            Heading(s,"Joueurs clés");
            foreach(var p in r.keyPlayers){var card=Card(s);Text(card,p.name+" · "+FrenchFootballPositions.Short(p.position)+" · "+Mathf.RoundToInt(p.rating),"section-title");Text(card,p.note,"muted");}
            Heading(s,"Points forts");foreach(var t in r.strengths)Text(s,"+ "+t);if(r.strengths.Count==0)Text(s,"Rien de marquant relevé.","muted");
            Heading(s,"Points faibles");foreach(var t in r.weaknesses)Text(s,"- "+t);if(r.weaknesses.Count==0)Text(s,"Aucune faille évidente.","muted");
            Heading(s,"Consignes conseillées par l’adjoint");
            foreach(var a in r.advice){var advice=a;var card=Card(s);Text(card,advice.text);Button(card,"Appliquer · "+advice.Label,()=>RunDecision(()=>{Career.ApplyReportAdvice(advice);Message("Consigne appliquée : "+advice.Label+".");})).name="report-apply-"+advice.instruction;}
        }

        // ---- inscriptions ----
        void MatchLifeRegistration(VisualElement s)
        {
            var keys=Career.RegistrationKeys(Database);
            if(keys.Count==0){Text(s,"Aucune liste n’est demandée pour votre championnat, et votre club ne joue pas de compétition européenne. Tous vos joueurs sont qualifiés.","empty-state");return;}
            Text(s,Career.WindowOpen?"Listes modifiables jusqu’à la clôture du mercato.":"Listes closes : elles rouvrent avec le prochain mercato. Un joueur non inscrit ne joue pas la compétition.","muted");
            foreach(var key in keys){
                var k=key;var check=Career.CheckManagedRegistration(Database,k);var list=Career.world.matchLife.lists.First(l=>l.key==k);
                Heading(s,check.label);var m=Row(s,"metric-grid");
                Metric(m,"INSCRITS",check.count+" / "+(check.max>0?Math.Min(check.max,check.capacity).ToString():"∞"),check.listB+" jeune(s) en liste B");
                Metric(m,"FORMÉS LOCALEMENT",check.homegrown+" / "+check.homegrownRequired,"Dont "+check.clubTrained+" / "+check.clubTrainedRequired+" formés au club");
                foreach(var issue in check.issues)Text(s,"Attention : "+issue,"muted");
                Button(s,"Inscription automatique",()=>RunDecision(()=>Career.AutoRegisterManaged(Database,k))).SetEnabled(Career.WindowOpen);
                foreach(var p in Database.Squad(Career.club).OrderByDescending(p=>p.rating)){
                    var id=p.id;bool exempt=list.exempt.Contains(id),on=list.players.Contains(id);var row=Card(s);row.name="reg-"+k+"-"+id;
                    string badge=exempt?"Liste B":Career.IsClubTrained(Database,p,Career.club)?"Formé au club":Career.IsAssociationTrained(Database,p,Career.club)?"Formé dans la nation":"Non formé localement";
                    Text(row,p.name+" · "+FrenchFootballPositions.Short(p.position)+" · "+Mathf.RoundToInt(p.rating)+" · "+badge,"section-title");
                    var b=Button(row,exempt?"Inscrit d’office":on?"Retirer de la liste":"Inscrire",()=>RunDecision(()=>{if(on)Career.UnregisterPlayer(Database,k,id);else Career.RegisterPlayer(Database,k,id);}));b.SetEnabled(!exempt&&Career.WindowOpen);
                }
            }
        }

        // ---- jour de clôture ----
        void MatchLifeDeadline(VisualElement s)
        {
            var c=Career;
            if(!c.IsDeadlineDay){
                int close=c.CloseDayOfWindow;Text(s,close<0?"Le mercato est fermé. Prochain jour de clôture : 31 janvier ou 1er septembre.":"Clôture du mercato le "+Core.Career.Epoch.AddDays(close).ToString("dd/MM/yyyy")+" à "+Core.Career.DeadlineClosingHour+" h. Le dernier jour, l’horloge avance heure par heure.","muted");
                ShowTicker(s);return;
            }
            var m=Row(s,"metric-grid");int hour=c.DeadlineHourNow;
            Metric(m,"HEURE",c.DeadlineClosed?"Clos":hour.ToString("00")+":00","Fermeture à "+Core.Career.DeadlineClosingHour+":00");
            Metric(m,"OFFRES REÇUES",c.DeadlineState.offers+" / "+Core.Career.DeadlineMaxInbound,"Offres de dernière minute");
            var clock=Row(s);var step=Button(clock,"Avancer d’une heure",()=>RunDecision(()=>c.DeadlineStep(Database)));step.name="deadline-step";step.SetEnabled(!c.DeadlineClosed);
            var rush=Button(clock,"Jusqu’à la clôture",()=>Confirm("Jusqu’à la clôture","Les offres en cours seront traitées heure par heure et le mercato se fermera à "+Core.Career.DeadlineClosingHour+" h.",()=>RunDecision(()=>{while(!c.DeadlineClosed)c.DeadlineStep(Database);})));rush.name="deadline-rush";rush.SetEnabled(!c.DeadlineClosed);
            Text(s,"Vous pouvez négocier jusqu’à la fermeture : les réponses arrivent à l’heure suivante. Signez avant "+Core.Career.DeadlineClosingHour+" h.","muted");
            Button(s,"Ouvrir le recrutement",()=>Navigate("Recrutement")).name="deadline-open-recruitment";
            var sales=c.world.offers.Where(o=>(o.status=="sale"||o.status=="sale-pending")&&o.due>=c.life.day&&Database.Find(o.player)?.team==c.club).ToList();
            if(sales.Count>0)Heading(s,"Offres pour vos joueurs");
            foreach(var o in sales){var offer=o;var p=Database.Find(o.player);var card=Card(s);
                Text(card,p.name+" · "+ClubName(o.seller)+" · "+o.fee.ToString("N0")+" €","section-title");Text(card,o.status=="sale-pending"?"Contre-proposition en cours : réponse à l’heure suivante.":o.saleReason??"","muted");
                var row=Row(card);Button(row,"Accepter",()=>RunDecision(()=>c.AcceptSale(Database,offer))).SetEnabled(o.status=="sale");
                Button(row,"Demander +10 %",()=>RunDecision(()=>c.CounterSale(Database,offer,offer.fee*11/10))).SetEnabled(o.status=="sale"&&o.attempts<3);
                Button(row,"Refuser",()=>RunDecision(()=>c.RejectSale(Database,offer))).SetEnabled(o.status=="sale");}
            ShowTicker(s);
        }
        void ShowTicker(VisualElement s)
        {
            Heading(s,"En direct");var items=Career.DeadlineTicker(30).ToList();
            if(items.Count==0)Text(s,"Le fil s’anime le jour de clôture.","muted");
            foreach(var t in items){var line=Card(s,"ticker-item");Text(line,t.hour.ToString("00")+":00 · "+t.text,t.kind=="deal"?"section-title":"body-text");}
        }

        // ---- médias ----
        void MatchLifeMedia(VisualElement s)
        {
            var c=Career;var media=c.Media();var m=Row(s,"metric-grid");
            Metric(m,"CLIMAT",Core.Career.StanceLabel(c.MediaClimate()),c.MediaClimate().ToString("+0;-0;0")+" · pondéré par la portée");
            Metric(m,"RUMEURS ACTIVES",c.LiveRumours().Count().ToString(),"Joueurs perturbés : "+media.unsettled.Count);
            Text(s,"Vos réponses en conférence de presse changent la position des journalistes : les mesurés aiment la retenue, les sensationnalistes l’ambition et la polémique.","muted");
            Heading(s,"Journalistes");
            foreach(var j in media.journalists){var card=Card(s);Text(card,j.name+" · "+j.outlet,"section-title");Text(card,Core.Career.StanceLabel(j.stance)+" ("+j.stance.ToString("+0;-0;0")+") · portée "+j.reach+"/5 · "+(j.sensational>=.6f?"sensationnaliste":j.sensational<=.3f?"mesuré":"équilibré"),"muted");}
            var live=c.LiveRumours().ToList();
            if(live.Count>0)Heading(s,"Rumeurs de transfert");
            foreach(var r in live){var rumour=r;var p=Database.Find(r.player);var card=Card(s);
                Text(card,(p?.name??r.player)+" · "+ClubName(r.club),"section-title");Text(card,"Source : "+r.journalist+" · crédibilité "+Mathf.RoundToInt(r.strength*100)+" %"+(c.Unsettled(r.player)?" · joueur perturbé":""),"muted");
                Button(card,"Démentir publiquement",()=>RunDecision(()=>c.DenyRumour(Database,rumour.id))).name="rumour-deny-"+r.id;}
            Heading(s,"Fil d’actualité");
            foreach(var f in media.feed.AsEnumerable().Reverse().Take(20)){var card=Card(s);Text(card,f.headline,"section-title");Text(card,Core.Career.Epoch.AddDays(f.day).ToString("dd/MM")+" · "+f.outlet,"footnote");}
            if(media.feed.Count==0)Text(s,"Aucune actualité pour l’instant : la presse réagit à vos conférences, à vos résultats et au mercato.","muted");
        }
    }
}
