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
        static readonly string[] DataSections={"Équipe","Joueur","Santé"};string dataPlayerId;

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
    }
}