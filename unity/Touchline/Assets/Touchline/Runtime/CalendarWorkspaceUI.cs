using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        DateTime calendarMonth;int calendarSelectedDay;bool calendarCentre;string calendarClub,calendarTab="Calendrier",calendarStatus="Tous";
        string CalendarDate(int day,string format="dd MMM yyyy")=>Core.Career.Epoch.AddDays(day).ToString(format,French);
        bool CalendarOwn(Fixture f)=>f.home==Career.club||f.away==Career.club;
        string CampName(string kind)=>kind=="local"?"Centre du club":kind=="altitude"?"Altitude":"Tournée";
        bool CalendarCanPlan=>Career.world?.managerStatus=="employed"&&Career.Preseason&&Career.life.managerBanUntil<=Career.life.day&&!(Career.match!=null&&!Career.match.finished);
        List<Fixture> CalendarFixtures()=>Career.world.fixtures.Concat(Career.world.history).GroupBy(f=>f.id).Select(g=>g.First()).Where(f=>calendarCompetition=="Mon club"?CalendarOwn(f):f.league==calendarCompetition).Where(f=>calendarStatus=="Tous"||calendarStatus=="À venir"&&!f.played||calendarStatus=="Joués"&&f.played).OrderBy(f=>f.day).ThenBy(f=>f.id).ToList();
        // Prochain match, bilan joué et rencontres restantes.
        void CalendarOverviewStrip(VisualElement parent)
        {
            var own=Career.world.fixtures.Concat(Career.world.history).GroupBy(f=>f.id).Select(g=>g.First()).Where(CalendarOwn).ToList();
            var played=own.Where(f=>f.played).ToList();var next=own.Where(f=>!f.played&&f.day>=Career.life.day).OrderBy(f=>f.day).FirstOrDefault();
            int won=played.Count(f=>f.home==Career.club?f.hg>f.ag:f.ag>f.hg),lost=played.Count(f=>f.home==Career.club?f.hg<f.ag:f.ag<f.hg);
            string nextText=next==null?"—":(next.day==Career.life.day?"Jour J":"J-"+(next.day-Career.life.day));
            StatStrip(parent,"calendar-overview",("prochain match",nextText,next!=null&&next.day-Career.life.day<=1?ToneOrange:ToneLime),("victoires",won.ToString(),null),("nuls",(played.Count-won-lost).ToString(),null),("défaites",lost.ToString(),lost>won?ToneRed:null),("à jouer",own.Count(f=>!f.played).ToString(),null));
        }
        // Liste des rencontres centrée sur aujourd'hui ; mois, détail du jour et préparation à côté (ou en onglets sur écran étroit).
        void CalendarWorkspace()
        {
            if(Career.world==null)return;
            UseMatchDayStyles();
            if(calendarClub!=Career.club||calendarMonth==default){calendarClub=Career.club;calendarMonth=new DateTime(Career.Date.Year,Career.Date.Month,1);calendarSelectedDay=Career.life.day;calendarCentre=true;}
            bool two=shellPlan.twoPane;if(two&&calendarTab=="Mois"||calendarTab!="Mois"&&calendarTab!="Préparation")calendarTab="Calendrier";
            var page=new VisualElement{name="calendar-workspace"};page.AddToClassList("md-page");content.Add(page);
            var bar=Row(page,"md-bar");VisualElement rencontres=null,side=null,prep=null;VisualElement tabs=null;
            Button campAction=null,friendlyAction=null;VisualElement filters=null,actions=null;
            void Show()
            {
                foreach(var b in tabs.Query<Button>().ToList())b.EnableInClassList("active",b.name==(calendarTab=="Préparation"?"calendar-tab-preparation":calendarTab=="Mois"?"calendar-tab-grid":"calendar-tab-month"));
                void Visible(VisualElement e,bool on){if(e!=null)e.style.display=on?DisplayStyle.Flex:DisplayStyle.None;}
                bool preparation=calendarTab=="Préparation";Visible(prep,preparation);
                if(two)Visible(page.Q("calendar-columns"),!preparation);else{Visible(rencontres,calendarTab=="Calendrier");Visible(side,calendarTab=="Mois");Visible(page.Q("calendar-columns"),!preparation);}
                // Plié, onglet Rencontres : les deux actions rejoignent la ligne des filtres (une barre de moins).
                if(!two&&root.ClassListContains("narrow")&&filters!=null){
                    bool merged=calendarTab=="Calendrier";var host=merged?filters:actions;host.Add(campAction);host.Add(friendlyAction);Visible(actions,!merged);
                    campAction.text=merged?"Stage":campAction.tooltip;friendlyAction.text=merged?"Amical":friendlyAction.tooltip;
                }
            }
            var keys=two?new[]{("Calendrier","Rencontres","calendar-tab-month"),("Préparation","Préparation","calendar-tab-preparation")}:new[]{("Calendrier","Rencontres","calendar-tab-month"),("Mois","Mois","calendar-tab-grid"),("Préparation","Préparation","calendar-tab-preparation")};
            tabs=TabStrip(bar,keys,calendarTab,tab=>{calendarTab=tab;Show();});tabs.name="calendar-tabs";tabs.AddToClassList("md-tabs");
            actions=two?bar:Row(page,"md-bar");bool hasCamp=Career.camps.Any(c=>(c.club==null||c.club==Career.club)&&Core.Career.CampYear(c)==Career.PreparationYear&&c.status!="cancelled");
            campAction=Button(actions,hasCamp?"Suivre mon stage":"Organiser un stage",()=>{if(hasCamp){calendarTab="Préparation";Show();}else CalendarCampDialog();});campAction.name="calendar-camp";campAction.tooltip=campAction.text;campAction.AddToClassList("md-action");campAction.SetEnabled(hasCamp||CalendarCanPlan);
            friendlyAction=Button(actions,"Proposer un amical",CalendarFriendlyDialog);friendlyAction.name="calendar-friendly";friendlyAction.tooltip=friendlyAction.text;friendlyAction.AddToClassList("md-action");friendlyAction.SetEnabled(CalendarCanPlan);
            var (listPane,detailPane)=KitMasterDetail(page,"calendar-columns");listPane.parent.AddToClassList("md-panes");
            rencontres=new VisualElement();rencontres.AddToClassList("md-fill");listPane.Add(rencontres);
            var sideScroll=Scroll(detailPane??listPane);sideScroll.name="calendar-side";sideScroll.AddToClassList("md-fill");side=sideScroll;
            if(root.ClassListContains("narrow"))sideScroll.verticalScrollerVisibility=ScrollerVisibility.Hidden; // la barre prendrait la largeur d'une case
            var prepScroll=Scroll(page);prepScroll.name="calendar-prep";prepScroll.AddToClassList("md-fill");prep=prepScroll;CalendarPreparation(prepScroll);

            filters=Row(rencontres,"md-filters");var choices=new List<string>{"Mon club"};choices.AddRange(Career.world.divisions.Select(d=>d.id));choices.AddRange(Career.world.cups.Select(c=>c.id));choices=choices.Distinct().ToList();if(!choices.Contains(calendarCompetition))calendarCompetition="Mon club";
            var competition=new DropdownField(choices,choices.IndexOf(calendarCompetition)){name="calendar-competition",tooltip="Compétition affichée"};competition.formatSelectedValueCallback=id=>id=="Mon club"?ClubName(Career.club):Career.CompetitionName(Database,id);competition.formatListItemCallback=id=>id=="Mon club"?"Mon club":Career.CompetitionName(Database,id);filters.Add(competition);
            var statuses=new List<string>{"Tous","À venir","Joués"};var status=new DropdownField(statuses,Math.Max(0,statuses.IndexOf(calendarStatus))){name="calendar-status",tooltip="Rencontres affichées"};filters.Add(status);
            var formRow=Row(rencontres,"calendar-form");formRow.name="calendar-own-form";var ownForm=CalendarForm(Career.club);
            Text(formRow,"Notre forme","tl-kv-label");if(ownForm.Length==0)Text(formRow,"aucun match joué","muted");else{FormChips(formRow,ownForm);Text(formRow,FormGuide.Summary(ownForm),"muted");}
            var list=CalendarList(rencontres);

            var month=Card(side,"calendar-month");month.AddToClassList("tl-card");var agenda=Card(side,"calendar-agenda");agenda.AddToClassList("tl-card");
            var standings=new VisualElement();side.Add(standings);
            void Refresh(){month.Clear();agenda.Clear();CalendarMonthGrid(month,Refresh,()=>{if(!two)sideScroll.schedule.Execute(()=>sideScroll.ScrollTo(agenda));},()=>{calendarCentre=true;CalendarCentre(list);});CalendarDayAgenda(agenda);}
            void Filtered(){CalendarFill(list);calendarCentre=true;CalendarCentre(list);Refresh();standings.Clear();if(calendarCompetition!="Mon club")CalendarStandings(standings);}
            Refresh();if(calendarCompetition!="Mon club")CalendarStandings(standings);
            competition.RegisterValueChangedCallback(e=>{calendarCompetition=e.newValue;Filtered();});status.RegisterValueChangedCallback(e=>{calendarStatus=e.newValue;Filtered();});
            CalendarOverviewStrip(side);CupDrawSection(side);
            if(!CalendarCanPlan)Text(side,Career.Preseason?"Les réservations reprennent lorsque vos décisions de manager sont disponibles.":"Les stages et invitations seront disponibles à la prochaine préparation estivale. Les rendez-vous déjà confirmés restent visibles.","footnote");
            Text(side,"Difficulté : niveau des quatorze meilleurs joueurs de chaque club, avantage du terrain compris. Forme adverse : cinq derniers matchs.","tl-hint");
            Text(side,"Naviguer dans les dates ne fait pas avancer la carrière. Seul Continuer fait passer une journée.","footnote");
            Show();CalendarCentre(list);
        }
        const float CalendarRowHeight=76;
        ListView CalendarList(VisualElement parent)
        {
            var list=new ListView{name="calendar-upcoming",fixedItemHeight=CalendarRowHeight,selectionType=SelectionType.None,virtualizationMethod=CollectionVirtualizationMethod.FixedHeight};
            list.AddToClassList("md-list");parent.Add(list);
            list.makeItem=()=>{var e=new VisualElement();e.AddToClassList("md-slot");return e;};
            list.bindItem=(e,i)=>{e.Clear();var f=(Fixture)list.itemsSource[i];
                if(f==null){var marker=Text(e,"Aujourd’hui · "+Career.Date.ToString("dddd d MMMM",French),"md-today");marker.name="calendar-today-marker";return;}
                CalendarRow(e,f);};
            CalendarFill(list);return list;
        }
        // Une entrée nulle marque « aujourd'hui » entre le passé et l'avenir.
        void CalendarFill(ListView list)
        {
            var all=CalendarFixtures();var rows=new List<Fixture>(all.Where(f=>f.day<Career.life.day||f.played));
            rows.Add(null);rows.AddRange(all.Where(f=>f.day>=Career.life.day&&!f.played));
            list.itemsSource=rows;list.Rebuild();
        }
        // Premier affichage, nouveau filtre ou « Aujourd'hui » : le dernier résultat puis les matchs à venir.
        void CalendarCentre(ListView list)
        {
            if(!calendarCentre)return;
            list.schedule.Execute(()=>{
                var scroll=list.Q<ScrollView>();if(scroll==null||scroll.contentViewport.layout.height<=0)return;
                calendarCentre=false;CancelScrollRestore();int today=list.itemsSource.IndexOf(null);
                scroll.scrollOffset=new Vector2(0,Math.Max(0,today-1)*CalendarRowHeight);
            }).StartingIn(30).Every(60).Until(()=>!calendarCentre||list.panel==null);
        }
        void CalendarRow(VisualElement parent,Fixture f)
        {
            bool ownMode=calendarCompetition=="Mon club",own=CalendarOwn(f),home=f.home==Career.club;string opponent=home?f.away:f.home;
            var row=Button(parent,"",()=>CalendarFixtureDialog(f));row.AddToClassList("md-row");row.EnableInClassList("md-row-own",own&&!ownMode);row.name=(f.played?"calendar-past-":"calendar-next-")+f.id;row.tooltip="Voir le rendez-vous";
            var date=new VisualElement{pickingMode=PickingMode.Ignore};date.AddToClassList("md-date");row.Add(date);
            Text(date,CalendarDate(f.day,"ddd d"),"md-date-day").pickingMode=PickingMode.Ignore;Text(date,CalendarDate(f.day,"MMM"),"md-date-month").pickingMode=PickingMode.Ignore;
            var copy=new VisualElement{pickingMode=PickingMode.Ignore};copy.AddToClassList("md-copy");row.Add(copy);
            Text(copy,ownMode?ClubName(opponent):ClubName(f.home)+" – "+ClubName(f.away),"md-title").pickingMode=PickingMode.Ignore;
            Text(copy,(ownMode?(home?"Domicile · ":"Extérieur · "):"")+Career.CompetitionName(Database,f.league)+(f.published||f.played?"":" · date estimée"),"md-sub").pickingMode=PickingMode.Ignore;
            if(!f.played&&ownMode){var form=CalendarForm(opponent);if(form.Length>0){FormChips(copy,form);copy.Query<VisualElement>().ForEach(e=>e.pickingMode=PickingMode.Ignore);}}
            if(f.played){string score=f.hg+" – "+f.ag;string letter=own?FormGuide.Letter(home,f.hg,f.ag):null;
                Badge(row,letter==null?score:letter+"  "+score,letter==FormGuide.Win?ToneLime:letter==FormGuide.Loss?ToneRed:ToneNeutral);}
            else if(own){int difficulty=FixtureOutlook.Difficulty(CalendarClubLevel(Career.club),CalendarClubLevel(opponent),home);
                Badge(row,FixtureOutlook.Label(difficulty),difficulty==FixtureOutlook.Hard?ToneRed:difficulty==FixtureOutlook.Easy?ToneLime:ToneBlue);}
        }
        // Niveau d'un club (moyenne de ses meilleurs joueurs), mis en cache le temps d'un affichage.
        Dictionary<string,float> calendarLevels;int calendarLevelsDay=-1;
        float CalendarClubLevel(string club)
        {
            if(calendarLevels==null||calendarLevelsDay!=Career.life.day){calendarLevels=new Dictionary<string,float>();calendarLevelsDay=Career.life.day;}
            if(!calendarLevels.TryGetValue(club,out var level)){level=FixtureOutlook.TeamLevel(Database.players.Where(p=>p.team==club).Select(p=>(float)p.rating));calendarLevels[club]=level;}
            return level;
        }
        // Cinq derniers résultats d'un club, du plus ancien au plus récent.
        string[] CalendarForm(string club)=>Career.world.history.Concat(Career.world.fixtures).Where(f=>f.played&&(f.home==club||f.away==club)).GroupBy(f=>f.id).Select(g=>g.First()).OrderByDescending(f=>f.day).Take(5).Reverse().Select(f=>FormGuide.Letter(f.home==club,f.hg,f.ag)).ToArray();
        void CalendarMonthGrid(VisualElement parent,Action refresh,Action daySelected=null,Action todayPicked=null)
        {
            var nav=Row(parent,"calendar-month-nav");var previous=Button(nav,"‹",()=>{calendarMonth=calendarMonth.AddMonths(-1);calendarSelectedDay=(calendarMonth-Core.Career.Epoch).Days;refresh();});previous.name="calendar-previous";previous.tooltip="Mois précédent";
            var title=Text(nav,calendarMonth.ToString("MMMM yyyy",French),"calendar-month-title");title.name="calendar-month-title";
            var next=Button(nav,"›",()=>{calendarMonth=calendarMonth.AddMonths(1);calendarSelectedDay=(calendarMonth-Core.Career.Epoch).Days;refresh();});next.name="calendar-next";next.tooltip="Mois suivant";
            Button(nav,"Aujourd’hui",()=>{calendarMonth=new DateTime(Career.Date.Year,Career.Date.Month,1);calendarSelectedDay=Career.life.day;refresh();todayPicked?.Invoke();}).name="calendar-today";
            var days=Row(parent,"calendar-weekdays");foreach(var day in new[]{"Lun","Mar","Mer","Jeu","Ven","Sam","Dim"})Text(days,day);
            var grid=Row(parent,"calendar-grid");grid.name="calendar-grid";var fixtures=CalendarFixtures().GroupBy(f=>f.day).ToDictionary(g=>g.Key,g=>g.ToArray());
            int offset=((int)calendarMonth.DayOfWeek+6)%7;int count=DateTime.DaysInMonth(calendarMonth.Year,calendarMonth.Month);
            for(int cell=0;cell<((offset+count+6)/7)*7;cell++){
                int number=cell-offset+1;if(number<1||number>count){var empty=new VisualElement();empty.AddToClassList("calendar-day-empty");grid.Add(empty);continue;}
                int day=(calendarMonth.AddDays(number-1)-Core.Career.Epoch).Days;fixtures.TryGetValue(day,out var matches);
                bool own=calendarCompetition=="Mon club";bool camp=own&&Career.camps.Any(c=>(c.club==null||c.club==Career.club)&&c.status!="cancelled"&&day>=c.start&&day<c.end);
                bool pending=own&&Career.friendlies.Any(i=>(i.club==null||i.club==Career.club)&&i.status=="pending"&&i.day==day);
                string detail=matches?.Length>0?(matches.Length>1?matches.Length+" matchs":matches[0].league=="friendly"?"Amical":"Match"):camp?"Stage":pending?"Invitation":"";
                var button=Button(grid,number+"\n"+detail,()=>{calendarSelectedDay=day;refresh();daySelected?.Invoke();});button.AddToClassList("calendar-day");button.name="calendar-day-"+day;
                button.EnableInClassList("calendar-day-selected",day==calendarSelectedDay);button.EnableInClassList("calendar-day-today",day==Career.life.day);button.EnableInClassList("calendar-day-match",matches?.Length>0);button.EnableInClassList("calendar-day-camp",camp);button.tooltip=CalendarDate(day,"dddd dd MMMM")+(camp?" · stage":"")+(pending?" · invitation à confirmer":"");
            }
            Text(parent,"Vert : rencontre · Or : stage · Invitation : réponse attendue","calendar-legend");
        }
        void CalendarDayAgenda(VisualElement parent)
        {
            parent.name="calendar-day-agenda";Text(parent,CalendarDate(calendarSelectedDay,"dddd dd MMMM yyyy"),"tl-section-title");
            if(calendarSelectedDay==Career.life.day)Text(parent,"Aujourd’hui dans votre carrière","eyebrow");
            var fixtures=CalendarFixtures().Where(f=>f.day==calendarSelectedDay).ToArray();
            foreach(var f in fixtures){var fixture=f;var summary=Career.SummaryFor(f);var row=ListItem(parent,ClubName(f.home)+"  "+(f.played?f.hg+" – "+f.ag:"—")+"  "+ClubName(f.away),Career.CompetitionName(Database,f.league)+(summary!=null?" · "+MatchSummaryLine(summary):""),()=>CalendarFixtureDialog(fixture),dotTone:CalendarOwn(f)?ToneLime:ToneBlue,tag:f.played?"Jouée":f.published?"Date publiée":"Date simulée / tour conditionnel",tagTone:f.played?ToneNeutral:f.published?ToneBlue:ToneOrange);row.AddToClassList("calendar-event");row.tooltip="Détails";}
            bool own=calendarCompetition=="Mon club";
            var camps=Career.camps.Where(c=>own&&(c.club==null||c.club==Career.club)&&c.status!="cancelled"&&calendarSelectedDay>=c.start&&calendarSelectedDay<c.end).ToArray();
            foreach(var camp in camps)ListItem(parent,"Stage · "+CampName(camp.kind),CalendarDate(camp.start)+" → "+CalendarDate(camp.end)+" · "+Money(camp.cost)+" déjà réservé",null,dotTone:ToneOrange);
            var invites=Career.friendlies.Where(i=>own&&(i.club==null||i.club==Career.club)&&i.day==calendarSelectedDay&&i.status=="pending").ToArray();
            foreach(var i in invites)ListItem(parent,"Invitation · "+ClubName(i.opponent),"Réponse attendue le "+CalendarDate(i.answerDay)+" · garantie conditionnelle "+Money(i.guarantee),null,dotTone:ToneBlue,tag:"Réponse attendue",tagTone:ToneOrange);
            if(fixtures.Length+camps.Length+invites.Length==0)Text(parent,"Aucun rendez-vous enregistré avec ces filtres.","muted");
            if(own){var previous=Career.world.fixtures.Where(CalendarOwn).Where(f=>f.day<calendarSelectedDay).OrderByDescending(f=>f.day).FirstOrDefault();var next=Career.world.fixtures.Where(CalendarOwn).Where(f=>f.day>calendarSelectedDay).OrderBy(f=>f.day).FirstOrDefault();if(previous!=null)Text(parent,(calendarSelectedDay-previous.day)+" jour(s) après la rencontre précédente","footnote");if(next!=null)Text(parent,(next.day-calendarSelectedDay)+" jour(s) avant la rencontre suivante","footnote");}
        }
        void CalendarFixtureDialog(Fixture f)
        {
            var panel=Modal("Le rendez-vous");panel.name="calendar-fixture";var body=Scroll(panel);
            Text(body,CalendarDate(f.day,"dddd dd MMMM yyyy"),"eyebrow");Heading(body,ClubName(f.home)+" — "+ClubName(f.away));Text(body,Career.CompetitionName(Database,f.league),"section-title");
            if(f.played)Text(body,"Résultat : "+f.hg+" – "+f.ag,"display-title");if(f.penHome>0||f.penAway>0)Text(body,"Tirs au but : "+f.penHome+" – "+f.penAway);
            var fixtureSummary=Career.SummaryFor(f);if(fixtureSummary!=null)MatchSummaryCard(body,fixtureSummary,false);
            Text(body,"Lieu : "+(string.IsNullOrEmpty(f.venue)?"Non renseigné":f.venue),"muted");Text(body,f.published?"Date publiée":"Date simulée / tour conditionnel","muted");if(!string.IsNullOrEmpty(f.source))Text(body,f.source,"footnote");
            var actions=Row(panel,"calendar-actions");Button(actions,"Club à domicile",()=>ClubProfile(f.home));Button(actions,"Club visiteur",()=>ClubProfile(f.away));
            if(CalendarOwn(f)&&!f.played&&Career.NextFixture()?.id==f.id)Button(actions,"Préparer le match",()=>{CloseModal();Navigate("Match");}).AddToClassList("primary");
            if(CalendarOwn(f)&&f.league=="friendly"&&!f.played&&f.day-Career.life.day>=3)Button(actions,"Annuler cet amical",()=>Confirm("Annuler l’amical ?","La garantie déjà versée reste acquise à l’adversaire.",()=>RunDecision(()=>Career.CancelFriendly(f.id))));
        }
        void CalendarStandings(VisualElement parent)
        {
            if(!Career.world.divisions.Any(d=>d.id==calendarCompetition)&&!Career.world.cups.Any(c=>c.id==calendarCompetition&&c.european))return;
            var table=Career.Table(calendarCompetition);if(table.Count==0)return;
            var foldout=new Foldout{text="Classement · "+Career.CompetitionName(Database,calendarCompetition),value=false};foldout.AddToClassList("calendar-standings");parent.Add(foldout);
            var head=Row(foldout,"tl-table-row");Text(head,"Club","tl-cell-grow");Text(head,"MJ","tl-cell");Text(head,"DIFF","tl-cell");Text(head,"POINTS","tl-cell");
            for(int i=0;i<table.Count;i++){var t=table[i];var row=Button(foldout,"",()=>ClubProfile(t.club));row.AddToClassList("tl-table-row");row.AddToClassList("calendar-table-row");row.EnableInClassList("tl-own",t.club==Career.club);row.tooltip="Club";
                foreach(var (text,cls) in new[]{((i+1)+". "+ClubName(t.club),"tl-cell-grow"),(t.played.ToString(),"tl-cell"),((t.gf-t.ga).ToString("+0;-0;0"),"tl-cell"),(t.points.ToString(),"tl-cell")})Text(row,text,cls).pickingMode=PickingMode.Ignore;}
        }
    }
}
