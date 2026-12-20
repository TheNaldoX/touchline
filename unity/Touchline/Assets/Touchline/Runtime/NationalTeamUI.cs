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
    // Une colonne, téléphone plié ou déplié. Les matchs de sélection joués « au moteur » tournent sans arène 3D (résultat et buteurs seulement).
    public sealed partial class TouchlineApp
    {
        bool tacticNational;string xiPick;
        string nationalTab="Poste",nationalSquadGroup="Tous",nationalComp,nationalGroup;
        List<string> nationalSquadDraft;int nationalSquadShown=40;
        static readonly string[] NationalTabs={"Poste","Liste","Calendrier","Classements","Tournoi","Actualités"};
        static readonly string[] SquadGroups={"Tous","Gardiens","Défenseurs","Milieux","Attaquants"};
        static string NationalDate(int day)=>Core.Career.Epoch.AddDays(day).ToString("dd MMM yyyy",French);

        void NationalPage()
        {
            Heading(content,"Sélection nationale");
            var tabsScroll=new ScrollView(ScrollViewMode.Horizontal){name="national-tab-scroll"};tabsScroll.AddToClassList("direction-tabs");tabsScroll.horizontalScrollerVisibility=ScrollerVisibility.Hidden;content.Add(tabsScroll);var tabs=tabsScroll.contentContainer;tabs.style.flexDirection=FlexDirection.Row;
            foreach(var tab in NationalTabs){var captured=tab;var b=Button(tabs,tab,()=>{nationalTab=captured;Build();});b.name="national-tab-"+tab;b.EnableInClassList("active",nationalTab==tab);}
            var s=Scroll(content);s.name="national-workspace";s.AddToClassList("direction-body");
            if(Career.world==null){Text(s,"Les sélections nationales demandent une carrière avec calendrier.","muted");return;}
            switch(nationalTab){case "Liste":NationalSquadTab(s);break;case "Calendrier":NationalCalendarTab(s);break;case "Classements":NationalTablesTab(s);break;case "Tournoi":NationalTournamentTab(s);break;case "Actualités":NationalNewsTab(s);break;default:NationalPostTab(s);break;}
        }

        // Écran Tactique : choisir si l'on règle les consignes du club ou celles de la sélection (échange réversible, voir Career.SetTacticContext).
        void TacticContextRow()
        {
            if(!Career.ManagesNation)return;var row=Row(content,"manager-card-actions");
            var club=Button(row,"Club",()=>{tacticNational=false;Build();});club.name="tactic-context-club";club.EnableInClassList("active",!tacticNational);
            var nation=Button(row,"Sélection · "+Core.Career.NationLabel(Career.ManagedNation),()=>{tacticNational=true;Build();});nation.name="tactic-context-national";nation.EnableInClassList("active",tacticNational);
            if(tacticNational)Text(content,"Consignes de la sélection : formation, mentalité, rôles. Le onze se choisit dans Sélection > Calendrier ; le club n’est pas modifié.","footnote");
        }

        void NationalPostTab(VisualElement s)
        {
            var n=Career.NationalStateView;
            if(Career.ManagesNation){
                string nation=Career.ManagedNation;var card=Card(s);Text(card,Core.Career.NationLabel(nation),"display-title");
                Text(card,Career.NationalRank(nation)+"e au classement mondial · Elo "+Career.Elo(nation).ToString("0")+" · "+(n.alone?"vous dirigez la sélection seul":"en parallèle de votre club"));
                Text(card,"Confiance de la fédération : "+n.federationTrust.ToString("0")+" %","section-title");Text(card,Career.NationalObjectiveText(),"muted");
                Text(card,"Un licenciement intervient sous "+Core.Career.FederationDismissalThreshold.ToString("0")+" % de confiance, après "+Core.Career.FederationGraceDays+" jours de mandat.","footnote");
                Button(card,"Démissionner de la sélection",()=>RunDecision(()=>Career.ResignNationalJob())).name="national-resign";
                return;
            }
            Text(s,"Aucune sélection dirigée. Vous pouvez cumuler ce poste avec votre club ou le prendre seul.","muted");
            foreach(var j in n.jobs.Where(j=>j.status=="open"&&j.until>=Career.life.day)){
                var card=Card(s);Text(card,"Offre · "+Core.Career.NationLabel(j.nation),"section-title");Text(card,Career.NationalRank(j.nation)+"e au classement · réponse avant le "+NationalDate(j.until),"muted");
                var nationCopy=j.nation;Button(card,"Accepter le poste",()=>RunDecision(()=>Career.AcceptNationalJob(Database,nationCopy))).AddToClassList("primary");
            }
            var pending=n.jobs.FirstOrDefault(j=>j.status=="pending");
            if(pending!=null){Text(s,"Candidature envoyée à "+Core.Career.NationLabel(pending.nation)+" : réponse le "+NationalDate(pending.until)+".","muted");return;}
            Text(s,"Postuler","section-title");Text(s,"Réputation "+Career.life.reputation.ToString("0")+" : la fédération attend un niveau proche de l’exigence affichée.","footnote");
            foreach(var r in Career.NationalRanking().Where(r=>Core.Career.NationConfederation(r.nation)!="").Where(r=>Career.NationalRequirement(r.nation)<=Career.life.reputation+15).Take(10)){
                var nationCopy=r.nation;int requirement=Career.NationalRequirement(nationCopy);
                var b=Button(s,Core.Career.NationLabel(nationCopy)+" · "+Career.NationalRank(nationCopy)+"e · exigence "+requirement,()=>RunDecision(()=>Career.ApplyForNationalJob(Database,nationCopy)));b.SetEnabled(Career.life.reputation>=requirement-15);
            }
        }

        void NationalSquadTab(VisualElement s)
        {
            if(!Career.ManagesNation){Text(s,"Dirigez une sélection pour composer la liste de 23.","muted");return;}
            string nation=Career.ManagedNation;nationalSquadDraft??=Career.NationalSquadIds(Database).ToList();nationalSquadDraft.RemoveAll(id=>Database.Find(id)==null);
            var next=Career.InternationalWindowStarts().Where(d=>d>=Career.life.day).Cast<int?>().FirstOrDefault();
            Text(s,"Liste de "+Core.Career.NationLabel(nation)+" : "+nationalSquadDraft.Count+" / "+Core.Career.NationalSquadSize,"section-title");
            Text(s,next.HasValue?"Prochaine fenêtre le "+NationalDate(next.Value)+" : les convoqués quittent leur club pendant "+Core.Career.InternationalWindowDays+" jours.":"Plus de fenêtre cette saison.","muted");
            var actions=Row(s,"manager-card-actions");
            var save=Button(actions,"Valider la liste",()=>RunDecision(()=>{Career.SetNationalSquad(Database,nationalSquadDraft);nationalSquadDraft=null;}));save.AddToClassList("primary");save.name="national-squad-save";
            Button(actions,"Liste automatique",()=>{nationalSquadDraft=null;Career.NationalStateView.squad.Clear();nationalSquadDraft=Career.NationalSquadIds(Database).ToList();Build();});
            var filter=new DropdownField("Poste",SquadGroups.ToList(),Math.Max(0,Array.IndexOf(SquadGroups,nationalSquadGroup))){name="national-squad-filter"};s.Add(filter);filter.RegisterValueChangedCallback(_=>{nationalSquadGroup=filter.value;nationalSquadShown=40;Build();});
            var injured=new HashSet<string>(Career.life.players.Where(p=>Career.Injury(p.id)!=null).Select(p=>p.id).Concat(Career.world.aiDepth.injuries.Select(i=>i.player)));
            string Wanted(PlayerData p){var g=PlayerStats.Group(p.position);return g=="GK"?"Gardiens":g=="DF"?"Défenseurs":g=="MF"?"Milieux":"Attaquants";}
            var pool=Career.NationPool(Database,nation).Where(p=>nationalSquadGroup=="Tous"||Wanted(p)==nationalSquadGroup).ToList();
            foreach(var p in pool.Take(nationalSquadShown)){
                var captured=p;bool picked=nationalSquadDraft.Contains(p.id);var row=Card(s);var line=Row(row);
                Text(line,p.name,"section-title");Text(line,Wanted(p)+" · "+Mathf.RoundToInt(p.rating+p.development),"muted");
                Text(row,ClubName(p.team)+" · "+p.age+" ans · "+p.caps+" sél."+(injured.Contains(p.id)?" · blessé":""),"muted");
                var b=Button(row,picked?"Retirer de la liste":"Retenir",()=>{if(nationalSquadDraft.Contains(captured.id))nationalSquadDraft.Remove(captured.id);else if(nationalSquadDraft.Count<Core.Career.NationalSquadSize)nationalSquadDraft.Add(captured.id);else{Message("La liste compte déjà "+Core.Career.NationalSquadSize+" joueurs.");return;}Build();});
                if(picked)b.AddToClassList("primary");
            }
            if(pool.Count>nationalSquadShown)Button(s,"Afficher plus ("+(pool.Count-nationalSquadShown)+")",()=>{nationalSquadShown+=40;Build();});
        }

        void NationalCalendarTab(VisualElement s)
        {
            if(!Career.ManagesNation){Text(s,"Dirigez une sélection pour suivre ses rencontres.","muted");return;}
            string nation=Career.ManagedNation;var n=Career.NationalStateView;var today=Career.PendingNationalFixture();
            string Line(NationalFixture f)=>NationalDate(f.day)+" · "+(f.comp=="FR"?"Amical":f.comp.StartsWith("Q")?"Qualifications":Core.Career.TournamentLabel(n.comps.FirstOrDefault(c=>c.id==f.comp)?.kind))+" · "+Core.Career.NationLabel(f.home)+(f.played?"  "+f.hg+" – "+f.ag+(f.penHome+f.penAway>0?" ("+f.penHome+"-"+f.penAway+" tab)":"")+"  ":"  –  ")+Core.Career.NationLabel(f.away);
            if(today!=null){
                var card=Card(s);Text(card,"Match du jour","section-title");Text(card,Line(today));
                try{var xi=Career.NationalLineup(Database).Select(id=>Database.Find(id).name.Split(' ').Last());Text(card,"Onze : "+string.Join(", ",xi),"muted");}catch(Exception e){Text(card,FriendlyError(e),"status-warning");}
                Text(card,"Consignes de la sélection (écran Tactique > Sélection). La 3D utilise les couleurs des pays ; le mode rapide ne montre que le résultat.","footnote");
                Button(card,"Jouer en 3D",PlayNationalArena).AddToClassList("primary");
                Button(card,"Jouer sans arène (rapide)",PlayNationalEngine);
                Button(card,"Simuler le match",()=>RunDecision(()=>Career.SimulateManagedNational(Database)));
                NationalLineupPicker(card);
            }
            Text(s,"À venir","section-title");
            foreach(var f in n.fixtures.Where(f=>!f.played&&(f.home==nation||f.away==nation)).OrderBy(f=>f.day).Take(8))Text(s,Line(f));
            Text(s,"Résultats","section-title");
            foreach(var f in n.fixtures.Where(f=>f.played&&(f.home==nation||f.away==nation)).OrderByDescending(f=>f.day).Take(8))Text(s,Line(f)+(f.viaEngine?" · moteur":""));
        }
        void NationalLineupPicker(VisualElement card)
        {
            try{
                var xi=Career.NationalLineup(Database).ToList();var bench=Career.NationalSquadIds(Database).Where(id=>!xi.Contains(id)).ToList();Text(card,"Onze (touchez un titulaire puis un remplaçant)","section-title");
                void Entry(string id,bool starter){var p=Database.Find(id);var b=Button(card,(xi.Contains(id)?"":"· ")+p.name+" · "+PlayerStats.Group(p.position)+" · "+Mathf.RoundToInt(p.rating+p.development),()=>{
                    if(starter){xiPick=xiPick==id?null:id;Build();return;}
                    if(xiPick==null){Message("Choisissez d’abord le titulaire à remplacer.");return;}
                    var next=xi.ToList();next[next.IndexOf(xiPick)]=id;xiPick=null;RunDecision(()=>Career.SetNationalLineup(Database,next));});
                    if(xiPick==id)b.AddToClassList("primary");}
                foreach(var id in xi)Entry(id,true);foreach(var id in bench)Entry(id,false);
            }catch(Exception e){Text(card,FriendlyError(e),"status-warning");}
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
        void GroupTable(VisualElement parent,NationalCompetition c,NationalGroup g,string highlight)
        {
            var card=Card(parent);Text(card,"Groupe "+g.name,"section-title");int rank=1;
            foreach(var t in Career.NationalTable(c.id,g.name)){
                var row=Row(card);Text(row,rank+++". "+Core.Career.NationLabel(t.club),t.club==highlight?"section-title":"body-text");Text(row,t.played+" j · "+t.points+" pts · "+(t.gf-t.ga>0?"+":"")+(t.gf-t.ga),"muted");
            }
        }
        void NationalTablesTab(VisualElement s)
        {
            string nation=Career.ManagedNation;
            if(Career.ManagesNation){
                var comps=NationalCompsOf(nation).Where(c=>c.groups.Count>0).ToList();
                if(comps.Count>0){
                    var labels=comps.Select(c=>(c.qualifying?"Qualifications ":"")+Core.Career.TournamentLabel(c.kind)+" "+c.year+(c.qualifying?" ("+c.confed+")":"")).ToList();int index=Math.Max(0,comps.FindIndex(c=>c.id==nationalComp));
                    var pick=new DropdownField("Compétition",labels,index){name="national-comp"};s.Add(pick);pick.RegisterValueChangedCallback(_=>{nationalComp=comps[pick.index].id;Build();});
                    var comp=comps[index];var own=comp.groups.FirstOrDefault(g=>g.nations.Contains(nation));
                    if(own!=null)GroupTable(s,comp,own,nation);
                    foreach(var g in comp.groups.Where(g=>g!=own))GroupTable(s,comp,g,nation);
                }else Text(s,"Aucun groupe de qualification pour votre sélection cette saison.","muted");
            }
            Text(s,"Classement mondial (Elo)","section-title");int rank=1;
            foreach(var r in Career.NationalRanking().Take(20)){var row=Row(s);Text(row,rank+++". "+Core.Career.NationLabel(r.nation),r.nation==nation?"section-title":"body-text");Text(row,r.elo.ToString("0"),"muted");}
            if(Career.ManagesNation){int own=Career.NationalRank(nation);if(own>20)Text(s,own+". "+Core.Career.NationLabel(nation)+" · "+Career.Elo(nation).ToString("0"),"section-title");}
            Text(s,"Elo graine d’après la note moyenne des 18 meilleurs joueurs de chaque nation, puis mis à jour par les résultats.","footnote");
        }

        void NationalTournamentTab(VisualElement s)
        {
            var finals=Career.NationalStateView.comps.Where(c=>!c.qualifying).OrderByDescending(c=>c.year).ToList();
            if(finals.Count==0){Text(s,"Le tirage a lieu deux semaines avant le premier match du tournoi. Prochain événement : "+string.Join(" / ",Core.Career.TournamentKinds(Career.Date.Month>=6&&Career.Date.Day>7||Career.Date.Month>=7?Career.Date.Year+1:Career.Date.Year).Select(Core.Career.TournamentLabel))+" "+(Career.Date.Month>=6&&Career.Date.Day>7||Career.Date.Month>=7?Career.Date.Year+1:Career.Date.Year)+".","muted");return;}
            var labels=finals.Select(c=>Core.Career.TournamentLabel(c.kind)+" "+c.year).ToList();int index=Math.Max(0,finals.FindIndex(c=>c.id==nationalComp));
            var pick=new DropdownField("Tournoi",labels,index){name="national-tournament"};s.Add(pick);pick.RegisterValueChangedCallback(_=>{nationalComp=finals[pick.index].id;Build();});
            var comp=finals[index];string nation=Career.ManagedNation;
            Text(s,comp.finished?"Vainqueur : "+Core.Career.NationLabel(comp.champion):comp.stage==0?"Phase de groupes":"Phase à élimination directe","section-title");
            if(Career.ManagesNation&&comp.field.Contains(nation))Text(s,"Votre parcours : "+Core.Career.StageLabel(Career.NationalStageReached(comp,nation)),"muted");
            var rounds=Career.NationalStateView.fixtures.Where(f=>f.comp==comp.id&&f.knockout).GroupBy(f=>f.round).OrderByDescending(g=>g.Key);
            foreach(var round in rounds){
                int teams=comp.slots>>(round.Key-1);Text(s,teams==2?"Finale":teams==4?"Demi-finales":teams==8?"Quarts de finale":"Huitièmes de finale","section-title");
                foreach(var f in round.OrderBy(f=>f.tie)){var row=Row(s);Text(row,Core.Career.NationLabel(f.home)+(f.played?"  "+f.hg+" – "+f.ag+"  ":"  –  ")+Core.Career.NationLabel(f.away),f.home==nation||f.away==nation?"section-title":"body-text");if(f.played&&f.penHome+f.penAway>0)Text(row,"tab "+f.penHome+"-"+f.penAway,"muted");}
            }
            Text(s,"Phase de groupes","section-title");foreach(var g in comp.groups)GroupTable(s,comp,g,nation);
        }

        void NationalNewsTab(VisualElement s)
        {
            Text(s,"Actualités des sélections","section-title");
            foreach(var item in Career.NationalNewsFeed().Take(30))Text(s,NationalDate(item.day)+" · "+item.text);
            if(!Career.NationalNewsFeed().Any())Text(s,"Rien à signaler pour l’instant.","muted");
        }
    }
}
