using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Centre des données : écran « Données » du menu Équipe. Lot 1 : section Équipe (xG, points attendus, pressing, inclinaison, tirs, phases arrêtées, chaleur, passes).
    // Tout est calculé depuis DataMatchRecord / DataPlayerSeason (voir docs/CENTRE_DONNEES.md) ; aucun chiffre n'est inventé.
    public sealed partial class TouchlineApp
    {
        string dataSection="Équipe",dataComp="";int dataSeason=-1,dataLast;bool dataShowTheirShots;
        static readonly string[] DataSections={"Équipe","Joueur","Santé","Adversaire","Après-match","Recrutement","Tendances","Export"};string dataPlayerId,dataMatchKey,dataScoutId,dataScoutGroup="",dataScoutSort="gap",dataCompareA,dataCompareB;int dataScoutAge;long dataScoutValue;

        void DataCenterPage()
        {
            var s=Scroll(content);s.name="data-workspace";Heading(s,"Centre des données");
            if(Career.world==null){Text(s,"Le Centre des données s’ouvre avec une carrière en cours.","empty-state");return;}
            var state=Career.DataState();var seasons=state.matches.Select(r=>r.season).Distinct().OrderByDescending(x=>x).ToList();
            if(!seasons.Contains(Career.world.year))seasons.Insert(0,Career.world.year);
            if(dataSeason<0||!seasons.Contains(dataSeason))dataSeason=Career.world.year;
            Text(s,ClubName(Career.club)+" · matchs officiels analysés par le moteur ; amicaux exclus. Les autres clubs ne sont pas joués par le moteur, leurs données détaillées n’existent pas.","dc-help");
            TabStrip(s,DataSections,dataSection,k=>{dataSection=k;Build();},"data-section-");
            if(dataSection=="Santé"){DataHealth(s);return;}
            if(dataSection=="Adversaire"){DataOpponent(s);return;}
            if(dataSection=="Recrutement"){DataRecruitment(s);return;}
            if(dataSection=="Tendances"){DataTrends(s,state);return;}
            if(dataSection=="Export"){DataExport(s,state);return;}
            if(dataSection=="Après-match"){DataPostMatch(s,state);return;}
            DataFilters(s,seasons);
            var records=TeamAnalytics.Filter(state.matches,dataSeason,dataComp,dataLast,Career.IsLeagueCompetitionId);
            if(dataSection=="Joueur"){DataPlayers(s,records);return;}
            if(records.Count==0){Text(s,"Aucun match analysé pour ces filtres. Les données s’enregistrent à chaque match officiel joué.","empty-state").name="data-empty";return;}
            DataTeam(s,records,state);
        }

        VisualElement DataChipRow(VisualElement parent,string name){var row=new VisualElement();row.AddToClassList("dc-filters");row.name=name;parent.Add(row);return row;}
        void DataChip(VisualElement row,string text,bool active,Action pick,string name){var b=Button(row,text,()=>{pick();Build();});b.AddToClassList("dc-chip");b.EnableInClassList("active",active);b.name=name;}
        void DataFilters(VisualElement s,List<int> seasons)
        {
            var row=DataChipRow(s,"data-filters");
            foreach(var y in seasons.Take(5)){var yy=y;DataChip(row,y+"–"+(y+1),dataSeason==y,()=>dataSeason=yy,"data-season-"+y);}
            var row2=DataChipRow(s,"data-filters-2");
            foreach(var (label,key) in new[]{("Toutes compétitions",""),("Championnat","L"),("Coupes","C")}){var k=key;DataChip(row2,label,dataComp==key,()=>dataComp=k,"data-comp-"+(key==""?"all":key));}
            foreach(var (label,n) in new[]{("Saison",0),("10 derniers",10),("5 derniers",5)}){var nn=n;DataChip(row2,label,dataLast==n,()=>dataLast=nn,"data-last-"+n);}
        }
        static string F1(float v)=>v.ToString("0.0",French);
        static string F2(float v)=>v.ToString("0.00",French);

        void DataTeam(VisualElement s,List<DataMatchRecord> records,DataCenterState state)
        {
            var t=TeamAnalytics.Aggregate(records);
            StatStrip(s,"data-team-stats",("Matchs",t.matches.ToString(),null),("Points",t.points+" ("+F1(t.xPoints)+" att.)",t.LuckPoints>=0?ToneLime:ToneOrange),("xG pour",F2(t.xgF/t.matches),ToneLime),("xG contre",F2(t.xgA/t.matches),ToneBlue),("Possession",Mathf.RoundToInt(t.possession)+" %",null));
            if(t.matches<TeamAnalytics.MinMatchesForRate)Text(s,"Moins de "+TeamAnalytics.MinMatchesForRate+" matchs : ces moyennes bougent beaucoup d’un match à l’autre.","dc-help");
            var (main,aside)=SplitColumns(s,"data-columns");

            var form=SectionCard(main,"Forme et chance",name:"data-form");
            FormChips(form,TeamAnalytics.FormLetters(records,TeamAnalytics.FormShort));
            KeyValue(form,"Sur 5 matchs",FormGuide.Summary(TeamAnalytics.FormLetters(records,TeamAnalytics.FormShort)));KeyValue(form,"Sur 10 matchs",FormGuide.Summary(TeamAnalytics.FormLetters(records,TeamAnalytics.FormLong)));
            KeyValue(form,"Points réels / attendus",t.points+" / "+F1(t.xPoints),t.LuckPoints>=0?ToneLime:ToneOrange);
            KeyValue(form,"Chance (points)",(t.LuckPoints>=0?"+":"")+F1(t.LuckPoints),t.LuckPoints>=0?ToneLime:ToneOrange);
            KeyValue(form,"Buts marqués / encaissés",t.gf+" / "+t.ga);KeyValue(form,"xG pour / contre",F1(t.xgF)+" / "+F1(t.xgA));
            Text(form,"Points attendus : ce que les occasions créées et concédées valaient sur chaque match. Un écart positif veut dire que l’équipe a eu de la réussite, négatif qu’elle en a manqué ; il tend à s’effacer avec le temps.","dc-help");

            var trend=SectionCard(main,"xG pour moins xG contre, match par match",name:"data-trend");
            var window=records.Skip(Math.Max(0,records.Count-20)).ToList();
            BarChart(trend,"data-trend-chart",window.Select(r=>r.xgF-r.xgA).ToList(),window.Select((r,i)=>(i+1).ToString()).ToList());
            Text(trend,"Une barre verte : l’équipe a créé plus de danger qu’elle n’en a concédé. Rouge : l’inverse. 20 derniers matchs du filtre, du plus ancien au plus récent.","dc-help");

            var press=SectionCard(main,"Pressing et territoire",name:"data-press");
            KeyValue(press,"PPDA (notre pressing)",t.hasPpdaF?F1(t.ppdaF):"n.d.");KeyValue(press,"PPDA adverse (leur pressing)",t.hasPpdaA?F1(t.ppdaA):"n.d.");
            KeyValue(press,"Inclinaison du terrain",t.hasTilt?Mathf.RoundToInt(t.tilt*100)+" %":"n.d.");KeyValue(press,"Récupérations hautes / match",F1(t.highRecF));KeyValue(press,"Passes progressives / match",F1(t.progressiveF));
            KeyValue(press,"Hauteur du bloc depuis notre but",t.lineF>0?F1(t.lineF)+" m":"n.d.");
            Text(press,"PPDA : passes réussies que l’adversaire enchaîne dans ses 60 % de terrain pour chacune de nos actions défensives dans cette zone. Plus il est bas, plus le pressing est intense. Inclinaison : part des passes réussies dans le dernier tiers, 50 % = équilibre.","dc-help");

            var shots=SectionCard(main,"Tirs et qualité des occasions",name:"data-shots");
            KeyValue(shots,"Tirs / cadrés (pour)",F1(t.shotsF)+" / "+F1(t.sotF));KeyValue(shots,"Tirs / cadrés (contre)",F1(t.shotsA)+" / "+F1(t.sotA));
            KeyValue(shots,"xG par tir (pour)",t.shotsF>0?F2(t.xgF/t.matches/t.shotsF):"n.d.");
            var ours=TeamAnalytics.Shots(records,0);var theirs=TeamAnalytics.Shots(records,1);
            if(ours.Count==0&&theirs.Count==0)Text(shots,"Le détail des tirs est conservé pour les "+DataCenter.ShotDetailSeasons+" dernières saisons.","dc-help");
            else{
                var chips=DataChipRow(shots,"data-shot-chips");DataChip(chips,"Nos tirs",!dataShowTheirShots,()=>dataShowTheirShots=false,"data-shots-ours");DataChip(chips,"Tirs adverses",dataShowTheirShots,()=>dataShowTheirShots=true,"data-shots-theirs");
                var list=dataShowTheirShots?theirs:ours;DataShotMap(shots,list);
                var zones=TeamAnalytics.ZoneStats(list);for(int i=0;i<zones.Length;i++)if(zones[i].shots>0)KeyValue(shots,TeamAnalytics.ZoneLabels[i],zones[i].shots+" tirs · "+F2(zones[i].xg)+" xG · "+zones[i].goals+" buts");
            }

            var sp=SectionCard(aside,"Phases arrêtées",name:"data-setpieces");
            KeyValue(sp,"Corners pour / contre",records.Sum(r=>r.cornersF)+" / "+records.Sum(r=>r.cornersA));
            KeyValue(sp,"Danger créé (xG, corner, coup franc, touche)",F2(records.Sum(r=>r.spXgF))+" xG · "+records.Sum(r=>r.spShotsF)+" tirs",ToneLime);
            KeyValue(sp,"Danger concédé",F2(records.Sum(r=>r.spXgA))+" xG · "+records.Sum(r=>r.spShotsA)+" tirs",ToneOrange);
            Text(sp,"Tirs pris dans les 12 secondes qui suivent un corner, un coup franc ou une touche ; penalties exclus.","dc-help");

            var tr=SectionCard(aside,"Transitions et jeu direct",name:"data-transitions");
            KeyValue(tr,"Ballons récupérés en mode contre-attaque (nous) / match",F1(t.countersF));KeyValue(tr,"Ballons récupérés en mode contre-attaque (eux) / match",F1(t.countersA));
            KeyValue(tr,"Centres (pour / contre)",records.Sum(r=>r.crossesF)+" / "+records.Sum(r=>r.crossesA));KeyValue(tr,"Passes en profondeur (pour / contre)",records.Sum(r=>r.throughF)+" / "+records.Sum(r=>r.throughA));
            KeyValue(tr,"Fautes (pour / contre)",records.Sum(r=>r.foulsF)+" / "+records.Sum(r=>r.foulsA));KeyValue(tr,"Hors-jeu (pour / contre)",records.Sum(r=>r.offsidesF)+" / "+records.Sum(r=>r.offsidesA));
            Text(tr,"Mode contre-attaque : récupérations d’une équipe dont la consigne de contre-attaque est active (le compteur du moteur ne vérifie pas que le bloc adverse est dépassé). Une passe en profondeur vise l’espace derrière la défense.","dc-help");

            DataHeat(aside,state);DataNetwork(aside,records);
        }

        void DataShotMap(VisualElement parent,List<ShotRow> list)
        {
            var pitch=MapPitch(parent,"data-shot-map");
            foreach(var sh in list){
                var dot=new VisualElement{pickingMode=PickingMode.Ignore};dot.AddToClassList("map-shot");dot.AddToClassList(dataShowTheirShots?"map-shot-theirs":"map-shot-ours");
                dot.AddToClassList("map-shot-"+(sh.outcome=='G'?"goal":sh.outcome=='S'?"save":sh.outcome=='W'?"post":"miss"));
                float size=10+Mathf.Clamp(sh.xg,0,.8f)*30f;dot.style.width=size;dot.style.height=size;dot.style.borderTopLeftRadius=size/2;dot.style.borderTopRightRadius=size/2;dot.style.borderBottomLeftRadius=size/2;dot.style.borderBottomRightRadius=size/2;
                dot.style.left=Length.Percent(sh.u*100);dot.style.top=Length.Percent(sh.v*100);dot.style.translate=new Translate(Length.Percent(-50),Length.Percent(-50));pitch.Add(dot);
            }
            Text(parent,list.Count+" tirs. Attaque vers la droite. Plein : but · anneau : arrêté ou poteau · pâle : non cadré ou contré. La taille suit le xG de l’occasion.","dc-help");
        }

        void DataHeat(VisualElement parent,DataCenterState state)
        {
            var card=SectionCard(parent,"Carte de chaleur de l’équipe",name:"data-heat");
            var cells=new int[MatchDataCapture.Cells];int matches=0;
            foreach(var p in state.players.Where(p=>p.season==dataSeason)){for(int i=0;i<cells.Length;i++)cells[i]+=p.cells[i];matches=Math.Max(matches,p.matches);}
            int peak=cells.Length==0?0:cells.Max();
            if(peak<=0){Text(card,"Pas encore de positions relevées pour cette saison.","muted");return;}
            var pitch=MapPitch(card,"data-heat-map");
            for(int row=0;row<MatchDataCapture.Rows;row++)for(int col=0;col<MatchDataCapture.Cols;col++){
                int v=cells[row*MatchDataCapture.Cols+col];if(v*10<peak)continue;
                var cell=new VisualElement{pickingMode=PickingMode.Ignore};cell.AddToClassList("map-heat");
                cell.style.left=Length.Percent(col*100f/MatchDataCapture.Cols);cell.style.top=Length.Percent(row*100f/MatchDataCapture.Rows);cell.style.width=Length.Percent(100f/MatchDataCapture.Cols);cell.style.height=Length.Percent(100f/MatchDataCapture.Rows);
                cell.style.backgroundColor=new Color(.95f,.55f,.25f,.12f+.6f*Mathf.Pow((float)v/peak,1.4f));pitch.Add(cell);
            }
            Text(card,"Où les joueurs se tiennent, ballon en jeu (un relevé par seconde). Attaque vers la droite. Saison entière, tous les matchs analysés.","dc-help");
        }

        void DataNetwork(VisualElement parent,List<DataMatchRecord> records)
        {
            var card=SectionCard(parent,"Réseau de passes",name:"data-network");
            var totals=new Dictionary<(string,string),int>();
            foreach(var r in records)foreach(var l in DataCenter.ParseLinks(r.links)){var key=(l.from,l.to);totals.TryGetValue(key,out int c);totals[key]=c+l.count;}
            if(totals.Count==0){Text(card,"Le réseau de passes est conservé pour les "+DataCenter.ShotDetailSeasons+" dernières saisons.","muted");return;}
            foreach(var kv in totals.OrderByDescending(k=>k.Value).Take(8)){
                string a=kv.Key.Item1,b=kv.Key.Item2;var pa=Database.Find(a);var pb=Database.Find(b);
                var row=Row(card,"tl-kv");var from=Button(row,pa?.name??a,()=>PlayerProfile(a,()=>Navigate("Données"),"Retour aux données"));from.AddToClassList("dc-chip");
                Text(row,"→","tl-kv-label");var to=Button(row,pb?.name??b,()=>PlayerProfile(b,()=>Navigate("Données"),"Retour aux données"));to.AddToClassList("dc-chip");Text(row,kv.Value.ToString(),"tl-kv-value");
            }
            Text(card,"Les 8 duos qui s’échangent le plus de passes réussies (de → vers). Touchez un nom pour ouvrir la fiche.","dc-help");
        }

        // ---- Section Joueur ----
        void DataPlayers(VisualElement s,List<DataMatchRecord> records)
        {
            var lines=(Career.playerStats??new List<PlayerStatLine>()).Where(l=>l.club==Career.club&&l.season==dataSeason).OrderByDescending(l=>l.minutes).ToList();
            if(lines.Count==0){Text(s,"Aucun joueur n’a encore de statistiques pour cette saison.","empty-state").name="data-empty";return;}
            if(!lines.Any(l=>l.id==dataPlayerId))dataPlayerId=lines[0].id;
            var (main,aside)=SplitColumns(s,"data-columns");
            var list=SectionCard(aside,"Effectif · "+lines.Count+" joueurs",name:"data-player-list");
            foreach(var l in lines){var id=l.id;ListItem(list,l.name,l.apps+" matchs · "+l.minutes+" min",()=>{dataPlayerId=id;Build();},id==dataPlayerId?ToneLime:null,tag:l.apps>0?StatRating(l):null,tagTone:ToneBlue,name:"data-player-"+l.id);}
            var card=Career.BuildPlayerDataCard(Database,dataPlayerId,dataSeason);var p=Database.Find(dataPlayerId);
            if(card==null||p==null){Text(main,"Données indisponibles pour ce joueur.","empty-state");return;}
            var head=SectionCard(main,p.name+" · "+p.position+" · "+p.age+" ans",name:"data-player-head");
            KeyValue(head,"Matchs / minutes",card.rates.apps+" / "+card.rates.minutes);KeyValue(head,"Note moyenne",card.rates.apps>0?F1(card.rates.rating):"n.d.");
            KeyValue(head,"Condition actuelle",Mathf.RoundToInt(p.fitness)+" %");
            Button(head,"Ouvrir la fiche",()=>PlayerProfile(dataPlayerId,()=>Navigate("Données"),"Retour aux données")).AddToClassList("dc-chip");
            bool enough=card.rates.minutes>=PlayerAnalytics.MinMinutesForPercentile;
            var per=SectionCard(main,"Rendement par 90 minutes",name:"data-player-rates");
            foreach(var row in card.rows){
                if(!row.available){KeyValue(per,row.def.label,"non mesuré (joueur arrivé ou lignes estimées)");continue;}
                string pct=(row.leaguePct>=0?"Championnat P"+Mathf.RoundToInt(row.leaguePct):"")+(row.leaguePct>=0&&row.squadPct>=0?" · ":"")+(row.squadPct>=0?"Effectif P"+Mathf.RoundToInt(row.squadPct):"");
                float shown=row.leaguePct>=0?row.leaguePct:row.squadPct;
                string v=row.def.key=="cleanSheets"?Mathf.RoundToInt(row.value*100)+" %":F2(row.value);
                Meter(per,row.def.label+" : "+v,shown>=0?shown/100f:0f,pct.Length>0?pct:"n.d.",shown>=66?ToneLime:shown>=33?ToneBlue:ToneOrange);
                Text(per,row.def.help,"dc-help");
            }
            Text(per,enough?"P72 : le joueur fait mieux que 72 % des joueurs du même poste. Championnat : lignes en grande partie estimées à partir des scores (pas du moteur) ; seul votre club est mesuré par le moteur.":"Moins de "+PlayerAnalytics.MinMinutesForPercentile+" minutes : pas de comparaison, les moyennes par 90 minutes sont trop instables.","dc-help");
            if(card.leaguePool>0)Text(per,"Comparés : "+card.leaguePool+" joueurs du championnat au même poste, "+card.squadPool+" dans l’effectif.","dc-help");
            var form=SectionCard(main,"Régularité et charge",name:"data-player-form");
            if(card.ratings.Count>0){var last=card.ratings.Skip(Math.Max(0,card.ratings.Count-15)).ToList();BarChart(form,"data-player-ratings",last,last.Select((r,i)=>F1(r)).ToList(),6f);}
            KeyValue(form,"Régularité des notes",PlayerAnalytics.SpreadLabel(card.spread)+(card.spread>=0?" (écart "+F2(card.spread)+")":""));
            KeyValue(form,"Minutes sur "+PlayerAnalytics.LoadWindowDays+" jours",card.recentMinutes+" · "+PlayerAnalytics.LoadLabel(card.recentMinutes));
            Text(form,"Barres : notes des 15 derniers matchs, vert au-dessus de 6, rouge en dessous. Écart faible = notes proches les unes des autres.","dc-help");
            var money=SectionCard(main,"Valeur marchande et rendement",name:"data-player-value");
            KeyValue(money,"Valeur marchande",p.value>0?(p.value/1000000f).ToString("0.0",French)+" M€":"n.d.");
            KeyValue(money,"Rapport qualité / prix",PlayerAnalytics.ValueGapLabel(card.valueGap),float.IsNaN(card.valueGap)?null:card.valueGap>=PlayerAnalytics.ValueGapGood?ToneLime:card.valueGap<=-PlayerAnalytics.ValueGapGood?ToneOrange:null);
            if(!float.IsNaN(card.valueGap))KeyValue(money,"Écart rendement - prix (points de percentile)",(card.valueGap>=0?"+":"")+Mathf.RoundToInt(card.valueGap));
            Text(money,"Compare le rang de la note du joueur au rang de sa valeur marchande parmi les joueurs du même poste du championnat.","dc-help");
            var sim=SectionCard(aside,"Joueurs similaires",name:"data-player-similar");
            foreach(var r in card.similar){var id=r.id;var q=Database.Find(id);ListItem(sim,r.name??id,(q==null?"":ClubName(q.team)+" · ")+r.minutes+" min"+(r.estimated?" (est.)":""),()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données"),null,null,F1(r.rating),ToneBlue);}
            if(card.similar.Count==0)Text(sim,"Pas assez de joueurs comparables.","muted");
            Text(sim,"Profils les plus proches en buts, passes, passes clés, tacles et note par 90 minutes, au même poste.","dc-help");
            DataPlayerHeat(aside,records.Count>=0?Career.DataState():null);
        }
        void DataPlayerHeat(VisualElement parent,DataCenterState state)
        {
            var card=SectionCard(parent,"Chaleur du joueur",name:"data-player-heat");
            var d=state?.players.FirstOrDefault(x=>x.id==dataPlayerId&&x.season==dataSeason);int peak=d==null?0:d.cells.Max();
            if(peak<=0){Text(card,"Pas de positions relevées (joueur sans match analysé par le moteur).","muted");return;}
            var pitch=MapPitch(card,"data-player-heat-map");
            for(int row=0;row<MatchDataCapture.Rows;row++)for(int col=0;col<MatchDataCapture.Cols;col++){
                int v=d.cells[row*MatchDataCapture.Cols+col];if(v*10<peak)continue;
                var cell=new VisualElement{pickingMode=PickingMode.Ignore};cell.AddToClassList("map-heat");
                cell.style.left=Length.Percent(col*100f/MatchDataCapture.Cols);cell.style.top=Length.Percent(row*100f/MatchDataCapture.Rows);cell.style.width=Length.Percent(100f/MatchDataCapture.Cols);cell.style.height=Length.Percent(100f/MatchDataCapture.Rows);
                cell.style.backgroundColor=new Color(.95f,.55f,.25f,.12f+.6f*Mathf.Pow((float)v/peak,1.4f));pitch.Add(cell);
            }
            Text(card,"Positions relevées ballon en jeu, attaque vers la droite, "+d.matches+" matchs.","dc-help");
        }

        // ---- Section Santé et préparation physique ----
        void DataHealth(VisualElement s)
        {
            var h=Career.BuildHealth(Database);
            StatStrip(s,"data-health-stats",("Blessés",h.injured.ToString(),h.injured>0?ToneOrange:null),("À ménager",h.toRest.ToString(),h.toRest>0?ToneOrange:null),("Frais",h.fresh.ToString(),ToneLime),("Condition moyenne",Mathf.RoundToInt(h.averageFitness)+" %",null),("Bilan entraînement",(h.weekBalance>=0?"+":"")+F1(h.weekBalance),h.weekBalance>=0?ToneLime:ToneOrange));
            var (main,aside)=SplitColumns(s,"data-columns");
            var card=SectionCard(main,"Charge, fatigue et risque par joueur",name:"data-health-list");
            foreach(var r in h.rows){var id=r.id;
                string sub=r.injured?"Blessé · "+r.injuryDays+" j estimés":"Condition "+Mathf.RoundToInt(r.fitness)+" % · risque "+F1(r.riskPct)+" % · "+r.minutes28+" min sur 28 j"+(r.acwr>=0?" · charge x"+F2(r.acwr):"")+(r.restDays>=0?" · "+r.restDays+" j de repos":"");
                ListItem(card,r.name+" · "+r.position,sub,()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données"),null,null,r.advice,r.tone=="red"?ToneRed:r.tone=="orange"?ToneOrange:r.tone=="lime"?ToneLime:ToneBlue,"data-health-"+id);}
            if(h.rows.Count==0)Text(card,"Aucun joueur dans l’effectif.","muted");
            var rot=SectionCard(aside,"Conseils de rotation",name:"data-health-rotation");
            foreach(var r in h.rows.Where(r=>!r.injured&&(r.tone=="red"||r.tone=="orange")).Take(5))KeyValue(rot,"Ménager : "+r.name,r.advice,r.tone=="red"?ToneRed:ToneOrange);
            foreach(var r in h.rows.Where(r=>r.tone=="lime").Take(3))KeyValue(rot,"Peut jouer plus : "+r.name,Mathf.RoundToInt(r.fitness)+" % · "+r.minutes28+" min",ToneLime);
            if(h.toRest==0&&h.fresh==0&&h.rows.All(r=>r.tone!="orange"))Text(rot,"Aucun conseil de rotation particulier pour l’instant.","muted");
            var help=SectionCard(aside,"Comment lire ces chiffres",name:"data-health-help");
            Text(help,"Risque : probabilité estimée qu’un joueur se blesse après un match, d’après la règle du jeu (base 0,9 % pour un joueur frais, majorée par le manque de condition, la fragilité du joueur et une blessure récente). Ce n’est pas un diagnostic médical.","dc-help");
            Text(help,"Charge x1,0 : la semaine récente est à l’image des quatre dernières semaines ; au-dessus de 1,5 elle est brutale. Minutes comptées sur les matchs officiels ; les amicaux et l’entraînement ne sont pas dans ce compte.","dc-help");
            Text(help,"Bilan entraînement : effet attendu sur la condition de la semaine de travail planifiée (Calendrier).","dc-help");
        }

        // ---- Section Adversaire ----
        void DataOpponent(VisualElement s)
        {
            var r=Career.BuildOppositionReport(Database);
            if(r==null){Text(s,"Aucune rencontre à préparer pour l’instant.","empty-state").name="data-empty";return;}
            var (main,aside)=SplitColumns(s,"data-columns");
            var head=SectionCard(main,r.clubName+" · "+Core.Career.Epoch.AddDays(r.fixture.day).ToString("dd/MM/yyyy"),name:"data-opp-head");
            KeyValue(head,"Système probable",r.formation);KeyValue(head,"Style",r.style);KeyValue(head,"Forme",r.formSummary);KeyValue(head,"Fiabilité du rapport",r.Reliability);
            Text(head,"Plus votre adjoint (tactique) et votre recruteur (jugement) sont bons, plus ces chiffres sont justes.","dc-help");
            var traits=SectionCard(main,"Forces et faiblesses comparées",name:"data-opp-traits");
            void Trait(string label,float they,float us){KeyValue(traits,label,"Eux "+Mathf.RoundToInt(they)+" · Nous "+Mathf.RoundToInt(us),they>us+5?ToneOrange:us>they+5?ToneLime:null);}
            Trait("Jeu aérien",r.aerial,r.ownAerial);Trait("Vitesse",r.pace,r.ownPace);Trait("Coups de pied arrêtés",r.setPieces,r.ownSetPieces);Trait("Discipline",r.discipline,r.ownDiscipline);
            foreach(var t in r.strengths)Text(traits,"+ "+t);foreach(var t in r.weaknesses)Text(traits,"- "+t,"muted");
            Text(traits,"Échelle 0-100, estimée par le staff. Orange : l’adversaire a l’avantage, vert : vous l’avez.","dc-help");
            var keys=SectionCard(main,"Joueurs clés",name:"data-opp-keys");
            foreach(var p in r.keyPlayers){var id=p.id;ListItem(keys,p.name+" · "+FrenchFootballPositions.Short(p.position),p.note,()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données"),null,null,Mathf.RoundToInt(p.rating).ToString(),ToneBlue);}
            if(r.keyPlayers.Count==0)Text(keys,"Aucun joueur clé identifié.","muted");
            var h=Career.HeadToHeadWith(r.club);var h2h=SectionCard(aside,"Historique des confrontations",name:"data-opp-h2h");
            if(h.meetings.Count==0)Text(h2h,"Aucune confrontation officielle enregistrée avec ce club depuis votre arrivée.","muted");
            else{
                KeyValue(h2h,"Bilan",h.Won+"V "+h.Drawn+"N "+h.Lost+"D · "+h.GoalsFor+"-"+h.GoalsAgainst);
                foreach(var m in h.meetings.Take(MatchReports.MaxMeetingsShown))KeyValue(h2h,Core.Career.Epoch.AddDays(m.day).ToString("dd/MM/yyyy")+(m.home?" · domicile":" · extérieur")+" · "+Career.CompetitionName(Database,m.comp),m.gf+"-"+m.ga+" "+m.Result+(m.hasXg?" · xG "+F1(m.xgF)+"-"+F1(m.xgA):""),m.gf>m.ga?ToneLime:m.gf<m.ga?ToneRed:null);
                var recs=Career.DataState().matches.Where(x=>x.opponent==r.club).ToList();
                if(recs.Count>0)Text(h2h,"Sur "+recs.Count+" match(s) analysé(s) : "+F2(recs.Average(x=>x.xgF))+" xG créés et "+F2(recs.Average(x=>x.xgA))+" concédés par match ; coups de pied arrêtés : "+F2(recs.Sum(x=>x.spXgF))+" xG pour, "+F2(recs.Sum(x=>x.spXgA))+" contre.","dc-help");
            }
            var tac=SectionCard(aside,"Suggestion tactique",name:"data-opp-advice");
            foreach(var a in r.advice){var advice=a;Text(tac,advice.text);Button(tac,"Appliquer · "+advice.Label,()=>RunDecision(()=>{Career.ApplyReportAdvice(advice);Message("Consigne appliquée : "+advice.Label+".");})).AddToClassList("dc-chip");}
            if(r.advice.Count==0)Text(tac,"Aucune consigne particulière : vos réglages actuels conviennent à ce profil.","muted");
        }

        // ---- Section Après-match ----
        void DataPostMatch(VisualElement s,DataCenterState state)
        {
            var all=state.matches.OrderByDescending(x=>x.season).ThenByDescending(x=>x.day).Take(10).ToList();
            if(all.Count==0){Text(s,"Aucun match analysé pour l’instant. Le rapport apparaît après un match officiel.","empty-state").name="data-empty";return;}
            string Key(DataMatchRecord x)=>x.season+"|"+x.day+"|"+x.opponent;
            var rec=all.FirstOrDefault(x=>Key(x)==dataMatchKey)??all[0];dataMatchKey=Key(rec);
            var list=DataChipRow(s,"data-match-chips");
            foreach(var x in all){var k=Key(x);DataChip(list,x.Result+" "+x.gf+"-"+x.ga+" · "+ClubName(x.opponent),k==dataMatchKey,()=>dataMatchKey=k,"data-match-"+x.day);}
            var shots=DataCenter.ParseShots(rec.shots);var (main,aside)=SplitColumns(s,"data-columns");
            var head=SectionCard(main,ClubName(Career.club)+" "+rec.gf+"-"+rec.ga+" "+ClubName(rec.opponent),name:"data-post-head");
            KeyValue(head,Core.Career.Epoch.AddDays(rec.day).ToString("dd/MM/yyyy")+(rec.home?" · domicile":" · extérieur"),Career.CompetitionName(Database,rec.comp));
            KeyValue(head,"xG pour / contre",F2(rec.xgF)+" / "+F2(rec.xgA),rec.xgF>=rec.xgA?ToneLime:ToneOrange);KeyValue(head,"Points attendus",F1(TeamAnalytics.ExpectedPoints(rec.xgF,rec.xgA))+" pour "+rec.Points+" obtenus");
            var curveCard=SectionCard(main,"xG cumulé au fil du match",name:"data-post-curve");
            if(shots.Count==0)Text(curveCard,"Le détail des tirs de ce match n’est plus conservé (2 saisons).","muted");
            else{
                var c=MatchReports.Curve(shots);float max=Mathf.Max(c.us[XgCurve.Minutes],c.them[XgCurve.Minutes])*1.1f;
                var chart=new LineChartElement();chart.name="data-post-curve-chart";chart.SetSeries(max,(c.us,LineChartElement.Us),(c.them,LineChartElement.Them));curveCard.Add(chart);
                Text(curveCard,"Vert : votre équipe · orange : "+ClubName(rec.opponent)+". De la 0e à la 90e minute, échelle jusqu’à "+F1(max)+" xG.","dc-help");
                foreach(var m in MatchReports.KeyMoments(shots)){var id=m.player;var who=Database.Find(id);
                    var row=ListItem(curveCard,m.minute+"′ · "+(m.outcome=='G'?"But":"Grosse occasion")+(m.side==0?" pour nous":" adverse"),(who?.name??"")+" · "+F2(m.xg)+" xG",who==null?null:(System.Action)(()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données")),m.side==0?ToneLime:ToneOrange);}
            }
            var cmp=SectionCard(aside,"Comparé à la moyenne de la saison",name:"data-post-compare");
            var others=state.matches.Where(x=>x.season==rec.season).ToList();
            foreach(var row in MatchReports.Compare(rec,others)){
                string fmt=row.decimals==2?"0.00":"0.0";string season=row.hasSeason?row.season.ToString(fmt,French):"n.d.";
                KeyValue(cmp,row.label,row.match.ToString(fmt,French)+" · saison "+season,!row.hasSeason?null:row.Better?ToneLime:ToneOrange);}
            Text(cmp,"Vert : mieux que votre moyenne des autres matchs de la saison, orange : moins bien.","dc-help");
            var top=SectionCard(aside,"Joueurs marquants",name:"data-post-players");
            foreach(var n in Career.MatchDayNotes(rec.day,rec.season).Take(5)){var id=n.id;var p=Database.Find(id);ListItem(top,p?.name??id,n.minutes+" min"+(n.goals>0?" · "+n.goals+" but(s)":"")+(n.assists>0?" · "+n.assists+" passe(s) D":""),()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données"),null,null,F1(n.rating),ToneBlue);}
            var phases=SectionCard(aside,"Phases dominantes",name:"data-post-phases");
            KeyValue(phases,"Possession",rec.possF+" %");KeyValue(phases,"Inclinaison du terrain",(rec.finalThirdF+rec.finalThirdA>0?Mathf.RoundToInt(100f*TeamAnalytics.FieldTilt(rec.finalThirdF,rec.finalThirdA))+" %":"n.d."));
            KeyValue(phases,"Corners pour / contre",rec.cornersF+" / "+rec.cornersA);KeyValue(phases,"Danger sur coups de pied arrêtés",F2(rec.spXgF)+" / "+F2(rec.spXgA)+" xG");KeyValue(phases,"Récupérations hautes",rec.highRecF+" / "+rec.highRecA);
        }

        // ---- Section Recrutement ----
        void DataRecruitment(VisualElement s)
        {
            var g=DataChipRow(s,"data-scout-group");
            foreach(var (label,key) in new[]{("Tous postes",""),("Gardiens","GK"),("Défenseurs","DF"),("Milieux","MF"),("Attaquants","FW")}){var k=key;DataChip(g,label,dataScoutGroup==key,()=>dataScoutGroup=k,"data-scout-g-"+(key==""?"all":key));}
            var f2=DataChipRow(s,"data-scout-limits");
            foreach(var (label,age) in new[]{("Tout âge",0),("23 ans max",23),("27 ans max",27)}){var a=age;DataChip(f2,label,dataScoutAge==age,()=>dataScoutAge=a,"data-scout-age-"+age);}
            foreach(var (label,v) in new[]{("Tout budget",0L),("5 M€ max",5000000L),("20 M€ max",20000000L)}){var vv=v;DataChip(f2,label,dataScoutValue==v,()=>dataScoutValue=vv,"data-scout-val-"+v);}
            var f3=DataChipRow(s,"data-scout-sort");
            foreach(var (label,key) in new[]{("Rendement / prix","gap"),("Note ajustée","rating"),("Buts / 90","goals"),("Passes clés / 90","keyPasses"),("Tacles / 90","tackles")}){var k=key;DataChip(f3,label,dataScoutSort==key,()=>dataScoutSort=k,"data-scout-s-"+key);}
            var rows=Career.BuildScoutBoard(Database,new ScoutFilter{group=dataScoutGroup,maxAge=dataScoutAge,maxValue=dataScoutValue,sort=dataScoutSort});
            var (main,aside)=SplitColumns(s,"data-columns");
            var list=SectionCard(main,"Classement data · "+rows.Count+" joueurs",name:"data-scout-list");
            Button(list,"Ouvrir le mercato",()=>Navigate("Recrutement")).AddToClassList("dc-chip");
            foreach(var r in rows){var id=r.rates.id;ListItem(list,r.rates.name+" · "+r.age+" ans",ClubName(r.club)+" · "+(r.value>0?(r.value/1000000f).ToString("0.0",French)+" M€":"valeur n.d.")+" · note "+F1(r.adjusted)+" ajustée",()=>{dataScoutId=id;Build();},id==dataScoutId?ToneLime:null,null,(r.gap>=0?"+":"")+Mathf.RoundToInt(r.gap),r.gap>=PlayerAnalytics.ValueGapGood?ToneLime:r.gap<=-PlayerAnalytics.ValueGapGood?ToneOrange:ToneBlue,"data-scout-"+id);}
            if(rows.Count==0)Text(list,"Aucun joueur ne correspond : élargissez les filtres. Seuls les joueurs avec au moins "+PlayerAnalytics.MinMinutesForPercentile+" minutes sont classés.","muted");
            Text(list,"Pastille : écart entre le rang de la note ajustée et le rang de la valeur marchande parmi les joueurs du même poste (positif = rend plus qu’il ne coûte). Note ajustée : l’écart à 6 est pondéré par le niveau du championnat du joueur comparé au vôtre (de 0,7 à 1,3). Statistiques des autres clubs estimées à partir des scores, pas du moteur.","dc-help");
            var sel=rows.FirstOrDefault(r=>r.rates.id==dataScoutId);
            if(sel!=null){
                var id=sel.rates.id;var p=Database.Find(id);var card=SectionCard(aside,sel.rates.name,name:"data-scout-detail");
                KeyValue(card,"Poste · âge",(p==null?sel.rates.group:p.position)+" · "+sel.age+" ans");KeyValue(card,"Rang de la note / de la valeur","P"+Mathf.RoundToInt(sel.ratingPct)+" / P"+Mathf.RoundToInt(sel.valuePct));
                foreach(var m in PlayerAnalytics.Metrics(sel.rates.group).Where(m=>!m.measuredOnly))KeyValue(card,m.label,m.key=="cleanSheets"?Mathf.RoundToInt(PlayerAnalytics.Value(sel.rates,m.key)*100)+" %":F2(PlayerAnalytics.Value(sel.rates,m.key)));
                Button(card,"Ouvrir la fiche",()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données")).AddToClassList("dc-chip");
                bool fav=Career.IsFavourite(id);Button(card,fav?"Ne plus suivre":"Suivre",()=>{Career.ToggleFavourite(id);SaveSoon();Build();}).AddToClassList("dc-chip");
                Button(card,"Ajouter au comparateur",()=>{if(dataCompareA==null||dataCompareB!=null){dataCompareA=id;dataCompareB=null;}else if(dataCompareA!=id)dataCompareB=id;Build();}).AddToClassList("dc-chip");
            }
            var a1=rows.FirstOrDefault(r=>r.rates.id==dataCompareA);var b1=rows.FirstOrDefault(r=>r.rates.id==dataCompareB);
            var cmp=SectionCard(aside,"Comparateur",name:"data-scout-compare");
            if(a1==null)Text(cmp,"Sélectionnez un joueur puis « Ajouter au comparateur », deux fois, pour les voir côte à côte.","muted");
            else if(b1==null)Text(cmp,a1.rates.name+" ajouté. Choisissez un second joueur.","muted");
            else{
                var head=Row(cmp,"tl-kv");Text(head,"","tl-kv-label");Text(head,a1.rates.name,"tl-kv-value");Text(head,b1.rates.name,"tl-kv-value");
                void Pair(string label,string x,string y,bool? firstBetter){var row=Row(cmp,"tl-kv");Text(row,label,"tl-kv-label");var l=Text(row,x,"tl-kv-value");var r=Text(row,y,"tl-kv-value");if(firstBetter==true)l.AddToClassList("tl-text-lime");else if(firstBetter==false)r.AddToClassList("tl-text-lime");}
                Pair("Âge",a1.age.ToString(),b1.age.ToString(),a1.age<b1.age?(bool?)true:a1.age>b1.age?(bool?)false:null);
                Pair("Valeur (M€)",(a1.value/1000000f).ToString("0.0",French),(b1.value/1000000f).ToString("0.0",French),a1.value<b1.value?(bool?)true:a1.value>b1.value?(bool?)false:null);
                Pair("Note ajustée",F1(a1.adjusted),F1(b1.adjusted),a1.adjusted>b1.adjusted?(bool?)true:a1.adjusted<b1.adjusted?(bool?)false:null);
                foreach(var m in PlayerAnalytics.Metrics(a1.rates.group).Where(m=>!m.measuredOnly&&m.key!="rating")){float x=PlayerAnalytics.Value(a1.rates,m.key),y=PlayerAnalytics.Value(b1.rates,m.key);Pair(m.label,F2(x),F2(y),x>y?(bool?)true:x<y?(bool?)false:null);}
                Pair("Rang rendement / prix",(a1.gap>=0?"+":"")+Mathf.RoundToInt(a1.gap),(b1.gap>=0?"+":"")+Mathf.RoundToInt(b1.gap),a1.gap>b1.gap?(bool?)true:a1.gap<b1.gap?(bool?)false:null);
                Button(cmp,"Vider le comparateur",()=>{dataCompareA=null;dataCompareB=null;Build();}).AddToClassList("dc-chip");
                Text(cmp,"En vert : la meilleure valeur de chaque ligne (pour l’âge et la valeur, la plus basse).","dc-help");
            }
        }

        // ---- Sections Tendances et Export ----
        void DataTrends(VisualElement s,DataCenterState state)
        {
            var proj=Career.BuildSeasonProjection();
            var league=TeamAnalytics.Filter(state.matches,Career.world.year,"L",0,Career.IsLeagueCompetitionId);
            var card=SectionCard(s,"Projection de fin de saison",name:"data-projection");
            if(!proj.available)Text(card,"Aucun match de championnat joué cette saison : la projection apparaît après la première journée.","empty-state").name="data-empty";
            else{
                KeyValue(card,"Classement actuel",proj.rank+"e · "+proj.points+" pts en "+proj.played+" matchs");
                KeyValue(card,"Rythme retenu",F2(proj.rate)+" pts par match"+(proj.usesExpected?" (réel "+F2(proj.ppg)+", attendu "+F2(proj.xPpg)+")":" (réel seul, trop peu de matchs analysés)"));
                KeyValue(card,"Total projeté",Mathf.RoundToInt(proj.projected)+" pts ("+Mathf.RoundToInt(proj.low)+" à "+Mathf.RoundToInt(proj.high)+")",ToneLime);
                KeyValue(card,"Matchs restants",proj.remaining.ToString());
                if(proj.targetRank>0){
                    KeyValue(card,"Objectif du conseil",proj.targetRank+"e place");
                    if(proj.targetPace>=0){bool ahead=proj.projected>=proj.targetPace;KeyValue(card,"Club classé à l’objectif, au rythme actuel",Mathf.RoundToInt(proj.targetPace)+" pts",ahead?ToneLime:ToneOrange);
                        Text(card,ahead?"Au rythme actuel, vous finissez devant le total du club classé à votre objectif.":"Au rythme actuel, vous finissez derrière le total du club classé à votre objectif.","dc-help");}
                }
                Text(card,"Total projeté : points actuels plus matchs restants fois le rythme retenu. Rythme : moyenne des points réels et des points attendus par match (dès 5 matchs analysés). Fourchette : 80 % des cas si les points par match varient comme sur vos matchs (écart-type "+F2(proj.sd)+"). Les résultats des autres clubs ne sont pas simulés.","dc-help");
            }
            if(league.Count==0){Text(s,"Aucun match de championnat analysé cette saison pour les courbes.","empty-state").name="data-trend-empty";return;}
            var t=SeasonTrends.Cumulative(league);var (main,aside)=SplitColumns(s,"data-columns");
            var pts=SectionCard(main,"Points cumulés et points attendus",name:"data-trend-points");
            var c1=new LineChartElement();c1.name="data-trend-points-chart";c1.SetSeries(Mathf.Max(t.points[t.matches],t.expected[t.matches])*1.1f+1,(t.points,LineChartElement.Us),(t.expected,LineChartElement.Them));pts.Add(c1);
            Text(pts,"Vert : points obtenus. Orange : points que valaient vos occasions. Si le vert passe au-dessus de l’orange, l’équipe a eu de la réussite et le rythme risque de baisser.","dc-help");
            KeyValue(pts,"Réel moins attendu",(t.points[t.matches]-t.expected[t.matches]>=0?"+":"")+F1(t.points[t.matches]-t.expected[t.matches])+" pts",t.points[t.matches]>=t.expected[t.matches]?ToneLime:ToneOrange);
            var xg=SectionCard(main,"Danger créé moins danger concédé, cumulé",name:"data-trend-xg");
            var c2=new LineChartElement();c2.name="data-trend-xg-chart";float lo=Mathf.Min(0,t.xgDiff.Min()),hi=Mathf.Max(.5f,t.xgDiff.Max());c2.SetSeries(hi-lo,(t.xgDiff.Select(v=>v-lo).ToArray(),LineChartElement.Us));xg.Add(c2);
            Text(xg,"Somme des xG pour moins xG contre, match après match (échelle de "+F1(lo)+" à "+F1(hi)+"). Une courbe qui monte : l’équipe domine le jeu même si le score ne suit pas.","dc-help");
            var ha=SectionCard(aside,"Domicile et extérieur",name:"data-trend-split");
            foreach(var home in new[]{true,false}){var sp=SeasonTrends.Split(league,home);
                KeyValue(ha,home?"Domicile":"Extérieur",sp.matches==0?"aucun match":F2(sp.Ppg)+" pts/match");
                if(sp.matches>0)Text(ha,"Attendu "+F2(sp.XPpg)+" pts/match · xG "+F2(sp.xgF/sp.matches)+" pour, "+F2(sp.xgA/sp.matches)+" contre","dc-help");}
            Text(ha,"Points par match réels, puis attendus, puis xG pour et contre moyens.","dc-help");
        }

        void DataExport(VisualElement s,DataCenterState state)
        {
            var records=TeamAnalytics.Filter(state.matches,dataSeason,dataComp,dataLast,Career.IsLeagueCompetitionId);
            DataFilters(s,state.matches.Select(r=>r.season).Distinct().Concat(new[]{Career.world.year}).Distinct().OrderByDescending(x=>x).ToList());
            var card=SectionCard(s,"Exporter vos données",name:"data-export");
            Text(card,records.Count+" match(s) selon les filtres ci-dessus.","dc-help").name="data-export-count";
            if(records.Count==0){Text(card,"Rien à exporter pour ces filtres.","empty-state");return;}
            Button(card,"Partager le bilan en image",()=>DataShareImage(records)).name="data-export-image";
            Button(card,"Copier le tableau (CSV)",()=>{GUIUtility.systemCopyBuffer=DataCsv(records);Message("Tableau copié ("+records.Count+" lignes).");}).name="data-export-copy";
            Button(card,"Enregistrer le fichier CSV",()=>{try{var dir=System.IO.Path.Combine(Application.persistentDataPath,"partages");System.IO.Directory.CreateDirectory(dir);var path=System.IO.Path.Combine(dir,"donnees-"+Career.world.year+".csv");System.IO.File.WriteAllText(path,DataCsv(records),new System.Text.UTF8Encoding(true));Message("Fichier enregistré : "+path);}catch(Exception e){Message("Enregistrement impossible : "+e.Message);}}).name="data-export-file";
            Text(card,"CSV : un match par ligne, séparateur point-virgule, décimale virgule, encodage UTF-8 avec marque : il s’ouvre directement dans un tableur en français. Colonnes : "+string.Join(", ",SeasonTrends.CsvColumns)+".","dc-help");
        }
        string DataCsv(List<DataMatchRecord> records)=>SeasonTrends.MatchesCsv(records,id=>ClubName(id),id=>Career.CompetitionName(Database,id));
        void DataShareImage(List<DataMatchRecord> records)
        {
            var t=TeamAnalytics.Aggregate(records);string club=ClubName(Career.club);var form=TeamAnalytics.FormLetters(records,TeamAnalytics.FormShort);
            ShareCard("donnees-"+Career.world.year,club+" · bilan data",root=>{
                var frame=ShareFrame(root,"Centre des données · "+records.Count+" matchs",club);
                var main=SharePanel(frame);ShareText(main,"Points réels / attendus",34,ShareImage.Muted);ShareText(main,t.points+" / "+F1(t.xPoints),120,ShareImage.Accent,true);
                ShareStat(main,"Bilan",t.won+" V · "+t.drawn+" N · "+t.lost+" D");ShareStat(main,"Buts",t.gf+" – "+t.ga);ShareStat(main,"xG pour / contre",F1(t.xgF)+" / "+F1(t.xgA));
                var style=SharePanel(frame);ShareText(style,"Style de jeu",34,ShareImage.Muted);
                ShareStat(style,"Possession",Mathf.RoundToInt(t.possession)+" %");ShareStat(style,"PPDA",t.hasPpdaF?F1(t.ppdaF):"n.d.");ShareStat(style,"Inclinaison du terrain",t.hasTilt?Mathf.RoundToInt(t.tilt*100)+" %":"n.d.");
                ShareStat(style,"Tirs / cadrés par match",F1(t.shotsF)+" / "+F1(t.sotF));
                var f=SharePanel(frame);ShareText(f,"Cinq derniers matchs",34,ShareImage.Muted);ShareText(f,string.Join("  ",form),64,ShareImage.Text,true);
                ShareFooter(frame);
            });
        }
    }
}