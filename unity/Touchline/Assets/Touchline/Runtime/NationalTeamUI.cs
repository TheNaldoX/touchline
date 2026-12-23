using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Écran « Sélection » : poste de sélectionneur, liste de 23, calendrier et matchs, classements, tableau des tournois, actualités (Core/International/*).
    // Deux colonnes en déplié et paysage, une seule en plié ; seule la zone sous les onglets est reconstruite. Les matchs de sélection joués « au moteur » tournent sans arène 3D (résultat et buteurs seulement).
    public sealed partial class TouchlineApp
    {
        bool tacticNational;string xiPick;
        string nationalTab="Poste",nationalSquadGroup="Tous",nationalComp,nationalSelected,nationalDraftNation;
        List<string> nationalSquadDraft;VisualElement nationalHost;StyleSheet nationalStyles;
        static readonly string[] NationalTabs={"Poste","Liste","Calendrier","Classements","Tournoi","Actualités"};
        static readonly string[] SquadGroups={"Tous","Gardiens","Défenseurs","Milieux","Attaquants"};
        const int NationalRowHeight=76,NationalJobsShown=10,NationalRankingShown=20,NationalFixturesShown=8,NationalNewsShown=30,NationalReputationMargin=15;
        static string NationalDate(int day)=>Core.Career.Epoch.AddDays(day).ToString("dd MMM yyyy",French);

        void NationalPage()
        {
            if(nationalStyles==null)nationalStyles=Resources.Load<StyleSheet>("UI/National");
            if(nationalStyles!=null&&!root.styleSheets.Contains(nationalStyles))root.styleSheets.Add(nationalStyles);
            var tabs=new VisualElement{name="national-tabs"};tabs.AddToClassList("nat-tabs");content.Add(tabs);
            foreach(var tab in NationalTabs){var captured=tab;var b=Button(tabs,tab,()=>ShowNationalTab(captured));b.name="national-tab-"+tab;b.EnableInClassList("active",nationalTab==tab);}
            nationalHost=new VisualElement{name="national-host"};nationalHost.AddToClassList("nat-body");content.Add(nationalHost);
            FillNationalTab();
        }
        // Changer d'onglet ne reconstruit que la zone sous les onglets ; chaque onglet garde sa position.
        void ShowNationalTab(string tab)
        {
            if(tab==nationalTab)return;
            RememberScrolls(ScrollPageKey,ScrollFormat);nationalTab=tab;xiPick=null;
            foreach(var b in content.Q("national-tabs").Query<Button>().ToList())b.EnableInClassList("active",b.name=="national-tab-"+tab);
            FillNationalTab();builtScrollKey=ScrollPageKey;RestoreScrolls(builtScrollKey);
        }
        // Même onglet, autre contenu de la zone : la position est gardée.
        void RefreshNationalTab(){RememberScrolls(ScrollPageKey,ScrollFormat);FillNationalTab();RestoreScrolls(ScrollPageKey);}
        void FillNationalTab()
        {
            nationalHost.Clear();
            if(Career.world==null){NationalEmpty("Pas de calendrier","Les sélections nationales demandent une carrière avec calendrier.");return;}
            if(!Career.ManagesNation&&(nationalTab=="Liste"||nationalTab=="Calendrier")){
                NationalEmpty("Aucune sélection dirigée",nationalTab=="Liste"?"Dirigez une sélection pour composer la liste de 23.":"Dirigez une sélection pour suivre ses rencontres.","Voir les postes",()=>ShowNationalTab("Poste"));return;}
            switch(nationalTab){case "Liste":NationalSquadTab();break;case "Calendrier":NationalCalendarTab();break;case "Classements":NationalTablesTab();break;case "Tournoi":NationalTournamentTab();break;case "Actualités":NationalNewsTab();break;default:NationalPostTab();break;}
        }
        void NationalEmpty(string title,string text,string action=null,Action open=null)=>KitEmpty(NationalScroll(nationalHost,"national-workspace"),title,text,action,open);
        static ScrollView NationalScroll(VisualElement parent,string name){var s=Scroll(parent);s.name=name;s.AddToClassList("nat-scroll");return s;}
        // Deux colonnes défilantes quand la place le permet, sinon une seule à la suite.
        (ScrollView main,ScrollView side) NationalColumns(VisualElement parent,string name)
        {
            if(!shellPlan.twoPane){var only=NationalScroll(parent,"national-workspace");return (only,only);}
            var (left,right)=KitMasterDetail(parent,name);return (NationalScroll(left,"national-workspace"),NationalScroll(right,"national-side"));
        }

        // Écran Tactique : choisir si l'on règle les consignes du club ou celles de la sélection (échange réversible, voir Career.SetTacticContext).
        void TacticContextRow()
        {
            if(!Career.ManagesNation)return;var row=Row(content,"manager-card-actions");
            var club=Button(row,"Club",()=>{tacticNational=false;Build();});club.name="tactic-context-club";club.EnableInClassList("active",!tacticNational);
            var nation=Button(row,"Sélection · "+Core.Career.NationLabel(Career.ManagedNation),()=>{tacticNational=true;Build();});nation.name="tactic-context-national";nation.EnableInClassList("active",tacticNational);
            if(tacticNational)Text(content,"Consignes de la sélection : formation, mentalité, rôles. Le onze se choisit dans Sélection > Calendrier ; le club n’est pas modifié.","footnote");
        }

        void NationalPostTab()
        {
            var n=Career.NationalStateView;
            if(Career.ManagesNation){
                string nation=Career.ManagedNation;var card=Card(NationalScroll(nationalHost,"national-workspace"),"nat-card");Text(card,Core.Career.NationLabel(nation),"display-title");
                Text(card,Career.NationalRank(nation)+"e au classement mondial · Elo "+Career.Elo(nation).ToString("0")+" · "+(n.alone?"vous dirigez la sélection seul":"en parallèle de votre club"));
                Text(card,"Confiance de la fédération : "+n.federationTrust.ToString("0")+" %","section-title");Text(card,Career.NationalObjectiveText(),"muted");
                Text(card,"Un licenciement intervient sous "+Core.Career.FederationDismissalThreshold.ToString("0")+" % de confiance, après "+Core.Career.FederationGraceDays+" jours de mandat.","footnote");
                var actions=Row(card,"nat-actions");
                Button(actions,"Liste de 23",()=>ShowNationalTab("Liste")).name="national-open-squad";
                Button(actions,"Calendrier",()=>ShowNationalTab("Calendrier")).name="national-open-calendar";
                Button(actions,"Démissionner de la sélection",()=>Confirm("Démissionner de la sélection ?","Vous quittez la sélection de "+Core.Career.NationLabel(nation)+". La fédération choisira un autre sélectionneur.",()=>RunDecision(()=>Career.ResignNationalJob()))).name="national-resign";
                return;
            }
            var (main,side)=NationalColumns(nationalHost,"national-post");
            Text(main,"Aucune sélection dirigée. Vous pouvez cumuler ce poste avec votre club ou le prendre seul.","muted");
            foreach(var j in n.jobs.Where(j=>j.status=="open"&&j.until>=Career.life.day)){
                var card=Card(main,"nat-card");Text(card,"Offre · "+Core.Career.NationLabel(j.nation),"section-title");Text(card,Career.NationalRank(j.nation)+"e au classement · réponse avant le "+NationalDate(j.until),"muted");
                var nationCopy=j.nation;var accept=Button(card,"Accepter le poste",()=>RunDecision(()=>Career.AcceptNationalJob(Database,nationCopy)));accept.AddToClassList("primary");accept.name="national-accept-"+nationCopy;
            }
            var pending=n.jobs.FirstOrDefault(j=>j.status=="pending");
            if(pending!=null){Text(main,"Candidature envoyée à "+Core.Career.NationLabel(pending.nation)+" : réponse le "+NationalDate(pending.until)+".","muted");return;}
            Text(side,"Postuler","section-title");Text(side,"Réputation "+Career.life.reputation.ToString("0")+" : la fédération attend un niveau proche de l’exigence affichée.","footnote");
            foreach(var r in Career.NationalRanking().Where(r=>Core.Career.NationConfederation(r.nation)!="").Where(r=>Career.NationalRequirement(r.nation)<=Career.life.reputation+NationalReputationMargin).Take(NationalJobsShown)){
                var nationCopy=r.nation;int requirement=Career.NationalRequirement(nationCopy);
                var b=Button(side,Core.Career.NationLabel(nationCopy)+" · "+Career.NationalRank(nationCopy)+"e · exigence "+requirement,()=>RunDecision(()=>Career.ApplyForNationalJob(Database,nationCopy)));
                b.name="national-apply-"+nationCopy;b.AddToClassList("nat-choice");b.SetEnabled(Career.life.reputation>=requirement-NationalReputationMargin);
            }
        }

        static string NationalGroupName(PlayerData p){var g=PlayerStats.Group(p.position);return g=="GK"?"Gardien":g=="DF"?"Défenseur":g=="MF"?"Milieu":"Attaquant";}
        HashSet<string> NationalUnavailable()=>new HashSet<string>(Career.life.players.Where(p=>Career.Injury(p.id)!=null).Select(p=>p.id).Concat(Career.world.aiDepth.injuries.Select(i=>i.player)));
        sealed class NationalRow:VisualElement
        {
            public string player;public readonly Button open,pick;public readonly Label title,facts,club;
            public NationalRow(Action<string> tap,Action<string> toggle)
            {
                AddToClassList("nat-row");AddToClassList("no-name-link");
                open=new Button(()=>tap(player));open.AddToClassList("nat-open");Add(open);
                title=Text(open,"","nat-name");facts=Text(open,"","nat-line");club=Text(open,"","nat-line");
                pick=new Button(()=>toggle(player));pick.AddToClassList("nat-pick");Add(pick);
            }
        }
        void NationalSquadTab()
        {
            string nation=Career.ManagedNation;
            if(nationalDraftNation!=nation){nationalSquadDraft=null;nationalDraftNation=nation;}
            nationalSquadDraft??=Career.NationalSquadIds(Database).ToList();nationalSquadDraft.RemoveAll(id=>Database.Find(id)==null);
            var chips=new VisualElement{name="national-squad-filter"};chips.AddToClassList("nat-chips");nationalHost.Add(chips);
            var next=Career.InternationalWindowStarts().Where(d=>d>=Career.life.day).Cast<int?>().FirstOrDefault();
            Text(nationalHost,next.HasValue?"Prochaine fenêtre le "+NationalDate(next.Value)+" : les convoqués quittent leur club pendant "+Core.Career.InternationalWindowDays+" jours.":"Plus de fenêtre cette saison.","nat-info");
            var (host,detail)=KitMasterDetail(nationalHost,"national-panes");
            var list=new ListView{name="national-squad",fixedItemHeight=NationalRowHeight,selectionType=SelectionType.None,virtualizationMethod=CollectionVirtualizationMethod.FixedHeight};list.AddToClassList("nat-list");host.Add(list);
            list.Q<ScrollView>().name="national-squad-scroll";
            var bar=new VisualElement{name="national-squad-actions"};bar.AddToClassList("kit-action-bar");bar.AddToClassList("nat-bar");nationalHost.Add(bar);
            var count=Text(bar,"","nat-count");count.name="national-squad-count";
            var injured=NationalUnavailable();var pool=new List<PlayerData>();var side=detail==null?null:NationalScroll(detail,"national-side");
            void Update()
            {
                var saved=Career.NationalSquadIds(Database);bool changed=!new HashSet<string>(saved).SetEquals(nationalSquadDraft);
                count.text=nationalSquadDraft.Count+" / "+Core.Career.NationalSquadSize+(changed?"\nà valider":"\nvalidée");
                list.RefreshItems();
                if(side==null)return;side.Clear();var chosen=pool.FirstOrDefault(p=>p.id==nationalSelected)??pool.FirstOrDefault();
                if(chosen!=null){nationalSelected=chosen.id;NationalPlayerCard(side,chosen,injured,Toggle);}
            }
            void Toggle(string id)
            {
                if(!nationalSquadDraft.Remove(id)){
                    if(nationalSquadDraft.Count>=Core.Career.NationalSquadSize){Message("La liste compte déjà "+Core.Career.NationalSquadSize+" joueurs.");return;}
                    nationalSquadDraft.Add(id);}
                Update();
            }
            void Tap(string id)
            {
                nationalSelected=id;
                if(side!=null){Update();return;}
                var panel=Modal("Joueur");panel.name="national-player-sheet";var body=new VisualElement();panel.Add(body);
                void Fill(){body.Clear();NationalPlayerCard(body,Database.Find(id),injured,x=>{Toggle(x);if(body.panel!=null&&modal!=null&&modal.Contains(body))Fill();});}
                Fill();
            }
            list.makeItem=()=>new NationalRow(Tap,Toggle);
            list.bindItem=(element,index)=>{
                var row=(NationalRow)element;var p=pool[index];row.player=p.id;row.name="national-row-"+p.id;bool picked=nationalSquadDraft.Contains(p.id);
                row.title.text=p.name;row.facts.text=NationalGroupName(p)+" · note "+Mathf.RoundToInt(p.rating+p.development)+" · "+p.age+" ans · "+p.caps+" sél.";
                row.club.text=ClubName(p.team)+(injured.Contains(p.id)?" · blessé":"");
                row.open.name="national-open-"+p.id;row.pick.name="national-pick-"+p.id;row.pick.text=picked?"Retirer":"Retenir";
                row.EnableInClassList("nat-picked",picked);row.EnableInClassList("nat-selected",side!=null&&p.id==nationalSelected);
            };
            void Requery(bool top)
            {
                pool.Clear();pool.AddRange(Career.NationPool(Database,nation).Where(p=>nationalSquadGroup=="Tous"||NationalGroupName(p)+"s"==nationalSquadGroup));
                if(top)ListToTop(list);list.itemsSource=pool;list.Rebuild();Update();
            }
            foreach(var group in SquadGroups){var captured=group;var chip=Button(chips,group,()=>{
                    nationalSquadGroup=captured;foreach(var b in chips.Query<Button>().ToList())b.EnableInClassList("active",b.name=="national-group-"+captured);Requery(true);});
                chip.name="national-group-"+group;chip.EnableInClassList("active",nationalSquadGroup==group);}
            var auto=Button(bar,"Liste automatique",()=>{
                var before=nationalSquadDraft.ToList();nationalSquadDraft=Career.SuggestNationalSquad(Database);Update();
                ToastUndo("Liste automatique proposée",()=>{nationalSquadDraft=before;if(nationalTab=="Liste")Update();});});auto.name="national-squad-auto";
            var save=Button(bar,"Valider la liste",()=>RunDecision(()=>{Career.SetNationalSquad(Database,nationalSquadDraft);nationalSquadDraft=null;}));save.AddToClassList("primary");save.name="national-squad-save";
            Requery(false);
        }
        void NationalPlayerCard(VisualElement parent,PlayerData p,HashSet<string> injured,Action<string> toggle)
        {
            var card=Card(parent,"nat-card");card.AddToClassList("no-name-link");Text(card,p.name,"section-title");
            // Actions sous le nom : visibles sans défiler, même en paysage.
            var actions=Row(card,"nat-actions");
            var pick=Button(actions,nationalSquadDraft.Contains(p.id)?"Retirer de la liste":"Retenir",()=>toggle(p.id));pick.name="national-detail-pick";
            Button(actions,"Fiche",()=>PlayerProfile(p.id)).name="national-detail-profile";
            KeyValue(card,"Poste",NationalGroupName(p));KeyValue(card,"Note",Mathf.RoundToInt(p.rating+p.development).ToString());KeyValue(card,"Âge",p.age+" ans");
            KeyValue(card,"Sélections",p.caps.ToString());KeyValue(card,"Club",ClubName(p.team));KeyValue(card,"État",injured.Contains(p.id)?"Blessé":"Disponible",injured.Contains(p.id)?ToneOrange:null);
        }

        string NationalFixtureLine(NationalFixture f)
        {
            var comps=Career.NationalStateView.comps;
            return NationalDate(f.day)+" · "+(f.comp=="FR"?"Amical":f.comp.StartsWith("Q")?"Qualifications":Core.Career.TournamentLabel(comps.FirstOrDefault(c=>c.id==f.comp)?.kind))+" · "+Core.Career.NationLabel(f.home)+(f.played?"  "+f.hg+" – "+f.ag+(f.penHome+f.penAway>0?" ("+f.penHome+"-"+f.penAway+" tab)":"")+"  ":"  –  ")+Core.Career.NationLabel(f.away);
        }
        void NationalCalendarTab()
        {
            string nation=Career.ManagedNation;var n=Career.NationalStateView;var today=Career.PendingNationalFixture();
            var (main,side)=NationalColumns(nationalHost,"national-calendar");
            if(today!=null){
                var card=Card(main,"nat-card");Text(card,"Match du jour","section-title");Text(card,NationalFixtureLine(today));
                Text(card,"Consignes : écran Tactique, bouton Sélection. La 3D utilise les couleurs des pays ; sans arène, seul le résultat est montré.","footnote");
                NationalLineupPicker(side);
                var bar=new VisualElement{name="national-match-actions"};bar.AddToClassList("kit-action-bar");bar.AddToClassList("nat-bar");nationalHost.Add(bar);
                Button(bar,"Simuler le match",()=>RunDecision(()=>Career.SimulateManagedNational(Database))).name="national-simulate";
                Button(bar,"Jouer sans arène",PlayNationalEngine).name="national-play-fast";
                var arenaButton=Button(bar,"Jouer en 3D",PlayNationalArena);arenaButton.AddToClassList("primary");arenaButton.name="national-play-3d";
            }
            Text(main,"À venir","section-title");
            foreach(var f in n.fixtures.Where(f=>!f.played&&f!=today&&(f.home==nation||f.away==nation)).OrderBy(f=>f.day).Take(NationalFixturesShown))Text(main,NationalFixtureLine(f));
            var results=today!=null?main:side;Text(results,"Résultats","section-title");
            var played=n.fixtures.Where(f=>f.played&&(f.home==nation||f.away==nation)).OrderByDescending(f=>f.day).Take(NationalFixturesShown).ToList();
            foreach(var f in played)Text(results,NationalFixtureLine(f)+(f.viaEngine?" · moteur":""));
            if(played.Count==0)Text(results,"Aucun match joué.","muted");
        }
        void NationalLineupPicker(VisualElement parent)
        {
            try{
                var xi=Career.NationalLineup(Database).ToList();var bench=Career.NationalSquadIds(Database).Where(id=>!xi.Contains(id)).ToList();
                var card=Card(parent,"nat-card");card.name="national-lineup";card.AddToClassList("no-name-link");
                Text(card,xiPick==null?"Onze : touchez un titulaire puis un remplaçant":"Remplacer "+Database.Find(xiPick).name+" : touchez un remplaçant","section-title");
                void Entry(string id,bool starter){var p=Database.Find(id);var b=Button(card,p.name+" · "+NationalGroupName(p)+" · "+Mathf.RoundToInt(p.rating+p.development),()=>{
                    if(starter){xiPick=xiPick==id?null:id;RefreshNationalTab();return;}
                    if(xiPick==null){Message("Choisissez d’abord le titulaire à remplacer.");return;}
                    var next=xi.ToList();next[next.IndexOf(xiPick)]=id;xiPick=null;RunDecision(()=>Career.SetNationalLineup(Database,next));});
                    b.name=(starter?"national-xi-":"national-bench-")+id;b.AddToClassList("nat-choice");b.EnableInClassList("primary",xiPick==id);}
                Text(card,"Titulaires","eyebrow");foreach(var id in xi)Entry(id,true);
                Text(card,"Remplaçants","eyebrow");foreach(var id in bench)Entry(id,false);
            }catch(Exception e){Text(parent,FriendlyError(e),"status-warning");}
        }
        void PlayNationalArena()
        {
            try{
                CloseFinishedMatch();Career.SetTacticContext(false,Database);var sim=Career.StartNationalArenaMatch(Database,unchecked((uint)DateTime.UtcNow.Ticks));
                deferNextSave=true;var loading=Modal("Préparation du match");Text(loading,"Mise en place du stade et des joueurs…","muted");
                StartCoroutine(CreateArenaSteps(sim,()=>{CloseModal();page="Match";arena.Paused=true;presentationPending=false;Build();QueuePreferenceSave();}));
            }catch(Exception e){Career.match=null;Message(FriendlyError(e));}
        }
        void PlayNationalEngine()
        {
            try{
                var sim=Career.PrepareNationalMatch(Database,unchecked((uint)DateTime.UtcNow.Ticks));var loading=Modal("Match de sélection");var label=Text(loading,"Coup d’envoi…","muted");StartCoroutine(NationalMatchSteps(sim,label));
            }catch(Exception e){Message(FriendlyError(e));}
        }
        IEnumerator NationalMatchSteps(MatchSimulation sim,Label label)
        {
            const double StepSeconds=90;   // secondes de jeu simulées par image : l'interface reste fluide
            while(!sim.State.finished){
                sim.Advance(StepSeconds);if(sim.State.halfTime)sim.ResumeHalf();
                label.text=Core.Career.NationLabel(sim.State.home)+" "+sim.State.score[0]+" – "+sim.State.score[1]+" "+Core.Career.NationLabel(sim.State.away)+" · "+Mathf.Min(90,sim.State.Minute)+"'";
                yield return null;
            }
            CloseModal();
            try{Career.RecordNationalMatch(Database,sim.State);SaveSoon();Build();var last=Career.NationalStateView.fixtures.Where(f=>f.played&&f.viaEngine).OrderByDescending(f=>f.day).First();Message(Core.Career.NationLabel(last.home)+" "+last.hg+" – "+last.ag+" "+Core.Career.NationLabel(last.away)+(last.penHome+last.penAway>0?" ("+last.penHome+"-"+last.penAway+" tab)":""));}
            catch(Exception e){Message(FriendlyError(e));}
        }

        List<NationalCompetition> NationalCompsOf(string nation)=>Career.NationalStateView.comps.Where(c=>c.field.Contains(nation)).OrderByDescending(c=>c.year).ThenBy(c=>c.qualifying?0:1).ToList();
        static void NationalLine(VisualElement parent,string left,string right,bool own)
        {
            var row=Row(parent,"nat-line-row");Text(row,left,own?"section-title":"body-text").AddToClassList("nat-grow");Text(row,right,"muted");
        }
        void GroupTable(VisualElement parent,NationalCompetition c,NationalGroup g,string highlight)
        {
            var card=Card(parent,"nat-card");Text(card,"Groupe "+g.name,"section-title");int rank=1;
            foreach(var t in Career.NationalTable(c.id,g.name))NationalLine(card,rank+++". "+Core.Career.NationLabel(t.club),t.played+" j · "+t.points+" pts · "+(t.gf-t.ga>0?"+":"")+(t.gf-t.ga),t.club==highlight);
        }
        void NationalPicker(string name,string label,List<NationalCompetition> comps,List<string> labels,int index)
        {
            var pick=new DropdownField(label,labels,index){name=name};pick.AddToClassList("nat-picker");nationalHost.Add(pick);
            // Autre compétition : la zone se relit depuis le début.
            pick.RegisterValueChangedCallback(_=>{nationalComp=comps[pick.index].id;FillNationalTab();});
        }
        void NationalTablesTab()
        {
            string nation=Career.ManagedNation;List<NationalCompetition> comps=null;int index=0;
            if(Career.ManagesNation){
                comps=NationalCompsOf(nation).Where(c=>c.groups.Count>0).ToList();
                if(comps.Count>0){
                    var labels=comps.Select(c=>(c.qualifying?"Qualifications ":"")+Core.Career.TournamentLabel(c.kind)+" "+c.year+(c.qualifying?" ("+c.confed+")":"")).ToList();index=Math.Max(0,comps.FindIndex(c=>c.id==nationalComp));
                    NationalPicker("national-comp","Compétition",comps,labels,index);
                }
            }
            ScrollView main,side;
            if(comps!=null&&comps.Count>0){
                (main,side)=NationalColumns(nationalHost,"national-tables");
                var comp=comps[index];var own=comp.groups.FirstOrDefault(g=>g.nations.Contains(nation));
                if(own!=null)GroupTable(main,comp,own,nation);
                foreach(var g in comp.groups.Where(g=>g!=own))GroupTable(main,comp,g,nation);
            }else{
                main=side=NationalScroll(nationalHost,"national-workspace");
                if(Career.ManagesNation)Text(main,"Aucun groupe de qualification pour votre sélection cette saison.","muted");
            }
            var card=Card(side,"nat-card");Text(card,"Classement mondial (Elo)","section-title");int rank=1;
            foreach(var r in Career.NationalRanking().Take(NationalRankingShown))NationalLine(card,rank+++". "+Core.Career.NationLabel(r.nation),r.elo.ToString("0"),r.nation==nation);
            if(Career.ManagesNation){int ownRank=Career.NationalRank(nation);if(ownRank>NationalRankingShown)NationalLine(card,ownRank+". "+Core.Career.NationLabel(nation),Career.Elo(nation).ToString("0"),true);}
            Text(card,"Elo graine d’après la note moyenne des 18 meilleurs joueurs de chaque nation, puis mis à jour par les résultats.","footnote");
        }

        void NationalTournamentTab()
        {
            var finals=Career.NationalStateView.comps.Where(c=>!c.qualifying).OrderByDescending(c=>c.year).ToList();
            if(finals.Count==0){int year=Career.Date.Month>=6&&Career.Date.Day>7||Career.Date.Month>=7?Career.Date.Year+1:Career.Date.Year;
                NationalEmpty("Pas encore de tableau","Le tirage a lieu deux semaines avant le premier match du tournoi. Prochain événement : "+string.Join(" / ",Core.Career.TournamentKinds(year).Select(Core.Career.TournamentLabel))+" "+year+".");return;}
            var labels=finals.Select(c=>Core.Career.TournamentLabel(c.kind)+" "+c.year).ToList();int index=Math.Max(0,finals.FindIndex(c=>c.id==nationalComp));
            NationalPicker("national-tournament","Tournoi",finals,labels,index);
            var comp=finals[index];string nation=Career.ManagedNation;
            var (main,side)=NationalColumns(nationalHost,"national-bracket");
            Text(main,comp.finished?"Vainqueur : "+Core.Career.NationLabel(comp.champion):comp.stage==0?"Phase de groupes":"Phase à élimination directe","section-title");
            if(Career.ManagesNation&&comp.field.Contains(nation))Text(main,"Votre parcours : "+Core.Career.StageLabel(Career.NationalStageReached(comp,nation)),"muted");
            var rounds=Career.NationalStateView.fixtures.Where(f=>f.comp==comp.id&&f.knockout).GroupBy(f=>f.round).OrderByDescending(g=>g.Key);
            foreach(var round in rounds){
                int teams=comp.slots>>(round.Key-1);Text(main,teams==2?"Finale":teams==4?"Demi-finales":teams==8?"Quarts de finale":"Huitièmes de finale","section-title");
                foreach(var f in round.OrderBy(f=>f.tie))NationalLine(main,Core.Career.NationLabel(f.home)+(f.played?"  "+f.hg+" – "+f.ag+"  ":"  –  ")+Core.Career.NationLabel(f.away),f.played&&f.penHome+f.penAway>0?"tab "+f.penHome+"-"+f.penAway:"",f.home==nation||f.away==nation);
            }
            Text(side,"Phase de groupes","section-title");foreach(var g in comp.groups)GroupTable(side,comp,g,nation);
        }

        void NationalNewsTab()
        {
            var s=NationalScroll(nationalHost,"national-workspace");Text(s,"Actualités des sélections","section-title");
            foreach(var item in Career.NationalNewsFeed().Take(NationalNewsShown))Text(s,NationalDate(item.day)+" · "+item.text,"nat-news");
            if(!Career.NationalNewsFeed().Any())Text(s,"Rien à signaler pour l’instant.","muted");
        }
    }
}
