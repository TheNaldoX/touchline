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
        static readonly string[] DataSections={"Équipe","Joueur","Santé","Adversaire","Après-match","Recrutement","Remplacer","Marché","Saison","Tendances","Export"};string dataPlayerId,dataMatchKey,dataScoutId,dataScoutGroup="",dataScoutSort="gap",dataCompareA,dataCompareB;int dataScoutAge;long dataScoutValue;

        StyleSheet dataStyles;VisualElement dataPage,dataLine,dataBody;List<int> dataSeasons;
        const float DataChartShare=.46f; // le graphique principal prend au moins 45 % de la hauteur de l'écran
        void UseDataStyles(){if(dataStyles==null)dataStyles=Resources.Load<StyleSheet>("UI/Data");if(dataStyles!=null&&!root.styleSheets.Contains(dataStyles))root.styleSheets.Add(dataStyles);}

        void DataCenterPage()
        {
            UseDataStyles();
            if(Career.world==null){Text(content,"Le Centre des données s’ouvre avec une carrière en cours.","empty-state");return;}
            dataPage=new VisualElement{name="data-page"};dataPage.AddToClassList("dc-page");content.Add(dataPage);
            var tabs=new VisualElement{name="data-tabs"};tabs.AddToClassList("dc-tabs");dataPage.Add(tabs);
            foreach(var section in DataSections){var k=section;var b=Button(tabs,k,()=>DataSwitch(k));b.name="data-section-"+k;b.EnableInClassList("active",k==dataSection);}
            dataLine=new VisualElement{name="data-subject"};dataLine.AddToClassList("dc-line");dataPage.Add(dataLine);
            dataBody=new VisualElement{name="data-workspace"};dataBody.AddToClassList("dc-body");dataPage.Add(dataBody);
            var page=dataPage;page.RegisterCallback<GeometryChangedEvent>(_=>SizeDataCharts(page));
            FillData();
        }
        // Autre sujet : seuls la ligne et le panneau changent. La position de chaque section est retrouvée au retour.
        void DataSwitch(string section)
        {
            if(section==dataSection)return;
            RememberScrolls(ScrollPageKey,ScrollFormat);dataSection=section;
            foreach(var b in root.Q("data-tabs").Query<Button>().ToList())b.EnableInClassList("active",b.name=="data-section-"+section);
            FillData();builtScrollKey=ScrollPageKey;builtScrollFormat=ScrollFormat;RestoreScrolls(builtScrollKey);
        }
        // Même sujet mis à jour (bascule, suivi, comparateur) : on reste où on lisait.
        void DataRefresh(){RememberScrolls(ScrollPageKey,ScrollFormat);FillData();RestoreScrolls(ScrollPageKey);}
        // Nouveau filtre ou nouveau joueur, match : on lit depuis le début.
        void DataRestart(){CancelScrollRestore();FillData();}

        void FillData()
        {
            dataLine.Clear();dataBody.Clear();
            var state=Career.DataState();dataSeasons=state.matches.Select(r=>r.season).Distinct().OrderByDescending(x=>x).ToList();
            if(!dataSeasons.Contains(Career.world.year))dataSeasons.Insert(0,Career.world.year);
            if(dataSeason<0||!dataSeasons.Contains(dataSeason))dataSeason=Career.world.year;
            if(dataSection=="Recrutement")DataRecruitment(dataBody);
            else{
                var s=Scroll(dataBody);s.name="data-scroll";s.AddToClassList("dc-scroll");
                var records=TeamAnalytics.Filter(state.matches,dataSeason,dataComp,dataLast,Career.IsLeagueCompetitionId);
                switch(dataSection){
                    case "Remplacer":DataReplace(s);break;
                    case "Marché":DataMarket(s);break;
                    case "Saison":DataSeason(s);break;
                    case "Santé":DataHealth(s);break;
                    case "Adversaire":DataOpponent(s);break;
                    case "Tendances":DataTrends(s,state);break;
                    case "Export":DataFilters();DataExport(s,state);break;
                    case "Après-match":DataPostMatch(s,state);break;
                    case "Joueur":DataPlayers(s);break;
                    default:DataFilters();
                        if(records.Count==0)Text(s,"Aucun match analysé pour ces filtres. Les données s’enregistrent à chaque match officiel joué.","empty-state").name="data-empty";
                        else DataTeam(s,records,state);
                        break;
                }
            }
            dataLine.style.display=dataLine.childCount>0?DisplayStyle.Flex:DisplayStyle.None;
            SizeDataCharts(dataPage);
        }
        void SizeDataCharts(VisualElement page)
        {
            float height=root.layout.height;if(float.IsNaN(height)||height<=0)return;
            float wanted=Mathf.Ceil(height*DataChartShare);
            // Posé sans lire la hauteur actuelle : un graphique neuf n’en a pas encore.
            page.Query<VisualElement>(className:"dc-chart").ForEach(c=>c.style.height=wanted);
            float pitchWidth=Mathf.Floor(height*PitchScreenShare*105f/68f);page.Query<VisualElement>(className:"dc-pitch").ForEach(c=>c.style.maxWidth=pitchWidth);
        }
        // Carte d'un graphique : le dessin (grand si c'est le principal), sa phrase de lecture, puis sa légende.
        static VisualElement DataChartCard(VisualElement parent,string title,string name)=>SectionCard(parent,title,name:name);
        static void DataMainChart(VisualElement chart){chart.AddToClassList("dc-chart");chart.style.flexShrink=0;}
        static void DataSentence(VisualElement card,string sentence)=>Text(card,sentence,"dc-reading").name=card.name+"-reading";
        static void DataLegend(VisualElement card,params (Color color,string label)[] items)
        {
            var row=new VisualElement();row.AddToClassList("dc-legend");card.Add(row);
            foreach(var (color,label) in items){var item=new VisualElement();item.AddToClassList("dc-legend-item");row.Add(item);var mark=new VisualElement();mark.AddToClassList("dc-legend-mark");mark.style.backgroundColor=color;item.Add(mark);Text(item,label);}
        }
        // Feuille de choix : liste longue dans une fenêtre, à la place de rangées de puces au-dessus du graphique.
        ScrollView DataSheet(string title,string name)
        {
            var panel=Modal(title);panel.name=name;panel.AddToClassList("dc-sheet");var s=Scroll(panel);s.name=name+"-list";return s;
        }

        static VisualElement DataChipRow(VisualElement parent,string name){var row=new VisualElement();row.AddToClassList("dc-filters");row.name=name;parent.Add(row);return row;}
        static Button DataChip(VisualElement row,string text,bool active,Action pick,string name){var b=Button(row,text,pick);b.AddToClassList("dc-chip");b.EnableInClassList("active",active);b.name=name;return b;}
        static readonly (string label,string key,string id)[] DataComps={("Toutes compétitions","","all"),("Championnat","L","L"),("Coupes","C","C")};
        static string SeasonLabel(int y)=>y+"–"+(y+1);

        // Ligne des filtres : la période en une touche, saison et compétition dans une feuille.
        void DataFilters()
        {
            foreach(var (label,n) in new[]{("Saison",0),("10 derniers",10),("5 derniers",5)}){var nn=n;var b=Button(dataLine,label,()=>{dataLast=nn;DataRestart();});b.name="data-last-"+n;b.EnableInClassList("active",dataLast==n);}
            string current=shellPlan.rail?SeasonLabel(dataSeason)+" · "+DataComps.First(c=>c.key==dataComp).label:"Filtres";
            var open=Button(dataLine,current+" ▾",DataFilterSheet);open.name="data-filters-open";open.AddToClassList("dc-wide");
        }
        void DataFilterSheet()
        {
            var body=DataSheet("Saison et compétition","data-filter-sheet");
            void Fill()
            {
                body.Clear();
                Text(body,"Saison","dc-compare-title");var row=DataChipRow(body,"data-filters");
                foreach(var y in dataSeasons.Take(5)){var yy=y;DataChip(row,SeasonLabel(y),dataSeason==y,()=>{dataSeason=yy;DataRestart();Fill();},"data-season-"+y);}
                if(dataSection!="Joueur"){
                    Text(body,"Compétition","dc-compare-title");var comps=DataChipRow(body,"data-filters-2");
                    foreach(var (label,key,id) in DataComps){var k=key;DataChip(comps,label,dataComp==key,()=>{dataComp=k;DataRestart();Fill();},"data-comp-"+id);}
                }
                Button(body,"Voir les résultats",CloseModal).name="data-filters-apply";
            }
            Fill();
        }
        // Sujet précédent, choix dans une liste, sujet suivant : une ligne.
        void DataStepper(string name,string label,int index,int count,Action<int> go,Action open)
        {
            var prev=Button(dataLine,"‹",()=>go(index-1));prev.name=name+"-prev";prev.SetEnabled(index>0);
            var pick=Button(dataLine,label+" ▾",open);pick.name=name+"-pick";pick.AddToClassList("dc-wide");
            var next=Button(dataLine,"›",()=>go(index+1));next.name=name+"-next";next.SetEnabled(index<count-1);
        }
        static string F1(float v)=>v.ToString("0.0",French);
        static string F2(float v)=>v.ToString("0.00",French);

        void DataTeam(VisualElement s,List<DataMatchRecord> records,DataCenterState state)
        {
            var t=TeamAnalytics.Aggregate(records);
            var window=records.Skip(Math.Max(0,records.Count-20)).ToList();var diffs=window.Select(r=>r.xgF-r.xgA).ToList();
            var trend=DataChartCard(s,"xG pour moins xG contre, match par match","data-trend");
            DataMainChart(BarChart(trend,"data-trend-chart",diffs,window.Select((r,i)=>(i+1).ToString()).ToList()));
            DataSentence(trend,DataReading.Trend(diffs));
            DataLegend(trend,(new Color(.78f,.96f,.20f),"Plus de danger créé"),(new Color(1f,.35f,.35f),"Plus de danger concédé"));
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
                var chips=DataChipRow(shots,"data-shot-chips");DataChip(chips,"Nos tirs",!dataShowTheirShots,()=>{dataShowTheirShots=false;DataRefresh();},"data-shots-ours");DataChip(chips,"Tirs adverses",dataShowTheirShots,()=>{dataShowTheirShots=true;DataRefresh();},"data-shots-theirs");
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
            Text(s,ClubName(Career.club)+" · matchs officiels analysés par le moteur ; amicaux exclus. Les autres clubs ne sont pas joués par le moteur, leurs données détaillées n’existent pas. 20 derniers matchs du filtre au plus sur le graphique, du plus ancien au plus récent.","dc-help");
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
            var net=MatchInsights.Network(MatchInsights.SeasonSpots(Career.DataState().players,dataSeason),MatchInsights.SeasonLinks(records));
            if(net.nodes.Count>1&&net.edges.Count>0){DataNetworkPitch(card,net,"data-network-map");DataSentence(card,MatchInsights.NetworkReading(net,DataName));Text(card,"Ronds : position moyenne de la saison des "+MatchInsights.NetworkPlayers+" joueurs les plus présents. Traits : passes réussies échangées sur les matchs du filtre, d’autant plus épais qu’elles sont nombreuses.","dc-help");}
            foreach(var kv in totals.OrderByDescending(k=>k.Value).Take(8)){
                string a=kv.Key.Item1,b=kv.Key.Item2;var pa=Database.Find(a);var pb=Database.Find(b);
                var row=Row(card,"tl-kv");row.AddToClassList("dc-duo");var from=Button(row,pa?.name??a,()=>PlayerProfile(a,()=>Navigate("Données"),"Retour aux données"));from.AddToClassList("dc-chip");from.name="data-link-from-"+a+"-"+b;
                Text(row,"→","tl-kv-label");var to=Button(row,pb?.name??b,()=>PlayerProfile(b,()=>Navigate("Données"),"Retour aux données"));to.AddToClassList("dc-chip");to.name="data-link-to-"+a+"-"+b;Text(row,kv.Value.ToString(),"tl-kv-value");
            }
            Text(card,"Les 8 duos qui s’échangent le plus de passes réussies (de → vers). Touchez un nom pour ouvrir la fiche.","dc-help");
        }

        // ---- Section Joueur ----
        void DataPlayers(VisualElement s)
        {
            var lines=(Career.playerStats??new List<PlayerStatLine>()).Where(l=>l.club==Career.club&&l.season==dataSeason).OrderByDescending(l=>l.minutes).ToList();
            if(lines.Count==0){DataSeasonButton();Text(s,"Aucun joueur n’a encore de statistiques pour cette saison.","empty-state").name="data-empty";return;}
            if(!lines.Any(l=>l.id==dataPlayerId))dataPlayerId=lines[0].id;
            int index=lines.FindIndex(l=>l.id==dataPlayerId);var p=Database.Find(dataPlayerId);
            DataStepper("data-player",lines[index].name+(p==null||!shellPlan.rail?"":" · "+p.position),index,lines.Count,i=>{dataPlayerId=lines[i].id;DataRestart();},()=>DataPlayerSheet(lines));
            DataSeasonButton();
            var card=Career.BuildPlayerDataCard(Database,dataPlayerId,dataSeason);
            if(card==null||p==null){Text(s,"Données indisponibles pour ce joueur.","empty-state");return;}
            var form=DataChartCard(s,"Notes match par match","data-player-form");
            var last=card.ratings.Skip(Math.Max(0,card.ratings.Count-15)).ToList();
            if(last.Count>0)DataMainChart(BarChart(form,"data-player-ratings",last,last.Select(r=>F1(r)).ToList(),6f));
            DataSentence(form,DataReading.Ratings(last));
            if(last.Count>0)DataLegend(form,(new Color(.78f,.96f,.20f),"Au-dessus de 6"),(new Color(1f,.35f,.35f),"En dessous de 6"));
            KeyValue(form,"Régularité des notes",PlayerAnalytics.SpreadLabel(card.spread)+(card.spread>=0?" (écart "+F2(card.spread)+")":""));
            KeyValue(form,"Minutes sur "+PlayerAnalytics.LoadWindowDays+" jours",card.recentMinutes+" · "+PlayerAnalytics.LoadLabel(card.recentMinutes));
            Text(form,"15 derniers matchs au plus. La hauteur d’une barre est son écart à 6. Écart faible = notes proches les unes des autres.","dc-help");
            var (main,aside)=SplitColumns(s,"data-columns");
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
            var money=SectionCard(main,"Valeur marchande et rendement",name:"data-player-value");
            KeyValue(money,"Valeur marchande",p.value>0?(p.value/1000000f).ToString("0.0",French)+" M€":"n.d.");
            KeyValue(money,"Rapport qualité / prix",PlayerAnalytics.ValueGapLabel(card.valueGap),float.IsNaN(card.valueGap)?null:card.valueGap>=PlayerAnalytics.ValueGapGood?ToneLime:card.valueGap<=-PlayerAnalytics.ValueGapGood?ToneOrange:null);
            if(!float.IsNaN(card.valueGap))KeyValue(money,"Écart rendement - prix (points de percentile)",(card.valueGap>=0?"+":"")+Mathf.RoundToInt(card.valueGap));
            Text(money,"Compare le rang de la note du joueur au rang de sa valeur marchande parmi les joueurs du même poste du championnat.","dc-help");
            var sim=SectionCard(aside,"Joueurs similaires",name:"data-player-similar");
            foreach(var r in card.similar){var id=r.id;var q=Database.Find(id);ListItem(sim,r.name??id,(q==null?"":ClubName(q.team)+" · ")+r.minutes+" min"+(r.estimated?" (est.)":""),()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données"),null,null,F1(r.rating),ToneBlue);}
            if(card.similar.Count==0)Text(sim,"Pas assez de joueurs comparables.","muted");
            Text(sim,"Profils les plus proches en buts, passes, passes clés, tacles et note par 90 minutes, au même poste.","dc-help");
            DataPlayerHeat(aside,Career.DataState());
        }
        void DataSeasonButton()
        {
            if(dataSeasons.Count<2)return;
            var b=Button(dataLine,SeasonLabel(dataSeason)+" ▾",DataFilterSheet);b.name="data-filters-open";
        }
        void DataPlayerSheet(List<PlayerStatLine> lines)
        {
            var body=DataSheet("Choisir un joueur","data-player-sheet");body.name="data-player-list";Button current=null;
            foreach(var l in lines){var id=l.id;var row=ListItem(body,l.name,l.apps+" matchs · "+l.minutes+" min",()=>{dataPlayerId=id;CloseModal();DataRestart();},id==dataPlayerId?ToneLime:null,tag:l.apps>0?StatRating(l):null,tagTone:ToneBlue,name:"data-player-"+l.id);if(id==dataPlayerId)current=row;}
            if(current!=null)body.schedule.Execute(()=>body.ScrollTo(current)).StartingIn(30);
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
            StatStrip(s,"data-health-stats",("Blessés",h.injured.ToString(),h.injured>0?ToneOrange:null),("À ménager",h.toRest.ToString(),h.toRest>0?ToneOrange:null),("Frais",h.fresh.ToString(),ToneLime),("Condition moyenne",Mathf.RoundToInt(h.averageFitness)+" %",null),("Bilan séances",(h.weekBalance>=0?"+":"")+F1(h.weekBalance),h.weekBalance>=0?ToneLime:ToneOrange));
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
            Text(help,"Bilan séances : effet attendu sur la condition de la semaine de travail planifiée (Calendrier).","dc-help");
        }

        // ---- Section Adversaire ----
        void DataOpponent(VisualElement s)
        {
            var r=Career.BuildOppositionReport(Database);
            if(r==null){Text(s,"Aucune rencontre à préparer pour l’instant.","empty-state").name="data-empty";return;}
            Text(dataLine,"Prochain adversaire : "+r.clubName+" · "+Core.Career.Epoch.AddDays(r.fixture.day).ToString("dd/MM/yyyy"));
            var qualities=new[]{("Jeu aérien",r.aerial,r.ownAerial),("Vitesse",r.pace,r.ownPace),("Coups de pied arrêtés",r.setPieces,r.ownSetPieces),("Discipline",r.discipline,r.ownDiscipline)};
            var traits=DataChartCard(s,"Qualités comparées","data-opp-traits");
            DataCompareChart(traits,"data-opp-chart",qualities);
            DataSentence(traits,DataReading.Traits(qualities));
            DataLegend(traits,(LineChartElement.Them,"Eux"),(LineChartElement.Us,"Nous"));
            var (main,aside)=SplitColumns(s,"data-columns");
            var head=SectionCard(main,"Profil",name:"data-opp-head");
            KeyValue(head,"Système probable",r.formation);KeyValue(head,"Style",r.style);KeyValue(head,"Forme",r.formSummary);KeyValue(head,"Fiabilité du rapport",r.Reliability);
            Text(head,"Plus votre adjoint (tactique) et votre recruteur (jugement) sont bons, plus ces chiffres sont justes.","dc-help");
            var notes=SectionCard(main,"Forces et faiblesses",name:"data-opp-notes");
            foreach(var t in r.strengths)Text(notes,"+ "+t);foreach(var t in r.weaknesses)Text(notes,"- "+t,"muted");
            Text(notes,"Qualités sur une échelle de 0 à 100, estimées par le staff.","dc-help");
            DataOpponentNumbers(main,r);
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

        // Deux barres par qualité (eux, nous), sur 100.
        static void DataCompareChart(VisualElement card,string name,(string label,float they,float us)[] rows)
        {
            var chart=new VisualElement{name=name};chart.AddToClassList("dc-compare");card.Add(chart);DataMainChart(chart);
            foreach(var (label,they,us) in rows){
                var group=new VisualElement();group.AddToClassList("dc-compare-group");chart.Add(group);Text(group,label,"dc-compare-title");
                foreach(var (who,value,tone) in new[]{("Eux",they,ToneOrange),("Nous",us,ToneLime)}){var row=new VisualElement();row.AddToClassList("dc-compare-row");group.Add(row);Text(row,who+" "+Mathf.RoundToInt(value));MeterTrack(row,value/100f,tone);}
            }
        }

        // ---- Section Après-match ----
        void DataPostMatch(VisualElement s,DataCenterState state)
        {
            var all=state.matches.OrderByDescending(x=>x.season).ThenByDescending(x=>x.day).Take(10).ToList();
            if(all.Count==0){Text(s,"Aucun match analysé pour l’instant. Le rapport apparaît après un match officiel.","empty-state").name="data-empty";return;}
            string Key(DataMatchRecord x)=>x.season+"|"+x.day+"|"+x.opponent;
            var rec=all.FirstOrDefault(x=>Key(x)==dataMatchKey)??all[0];dataMatchKey=Key(rec);
            string Label(DataMatchRecord x)=>x.Result+" "+x.gf+"-"+x.ga+" · "+ClubName(x.opponent);
            void Sheet()
            {
                var body=DataSheet("Choisir un match","data-match-sheet");
                foreach(var x in all){var k=Key(x);DataChip(body,Label(x),k==dataMatchKey,()=>{dataMatchKey=k;CloseModal();DataRestart();},"data-match-"+x.day);}
            }
            // Du plus ancien au plus récent : « ‹ » remonte le temps.
            int at=all.Count-1-all.IndexOf(rec);
            DataStepper("data-match",Label(rec),at,all.Count,i=>{dataMatchKey=Key(all[all.Count-1-i]);DataRestart();},Sheet);
            var shots=DataCenter.ParseShots(rec.shots);
            if(DataMatchViews(s,rec,shots))return;
            var curveCard=DataChartCard(s,"xG cumulé au fil du match","data-post-curve");VisualElement moments=null;
            if(shots.Count==0)Text(curveCard,"Le détail des tirs de ce match n’est plus conservé (2 saisons).","muted");
            else{
                var c=MatchReports.Curve(shots);float max=Mathf.Max(c.us[XgCurve.Minutes],c.them[XgCurve.Minutes])*1.1f;
                var chart=new LineChartElement();chart.name="data-post-curve-chart";chart.SetSeries(max,(c.us,LineChartElement.Us),(c.them,LineChartElement.Them));curveCard.Add(chart);DataMainChart(chart);
                DataSentence(curveCard,DataReading.Curve(c.us[XgCurve.Minutes],c.them[XgCurve.Minutes]));
                DataLegend(curveCard,(LineChartElement.Us,"Votre équipe"),(LineChartElement.Them,ClubName(rec.opponent)));
                Text(curveCard,"De la 0e à la 90e minute, échelle jusqu’à "+F1(max)+" xG.","dc-help");
            }
            var (main,aside)=SplitColumns(s,"data-columns");
            var head=SectionCard(main,ClubName(Career.club)+" "+rec.gf+"-"+rec.ga+" "+ClubName(rec.opponent),name:"data-post-head");
            KeyValue(head,Core.Career.Epoch.AddDays(rec.day).ToString("dd/MM/yyyy")+(rec.home?" · domicile":" · extérieur"),Career.CompetitionName(Database,rec.comp));
            KeyValue(head,"xG pour / contre",F2(rec.xgF)+" / "+F2(rec.xgA),rec.xgF>=rec.xgA?ToneLime:ToneOrange);KeyValue(head,"Points attendus",F1(TeamAnalytics.ExpectedPoints(rec.xgF,rec.xgA))+" pour "+rec.Points+" obtenus");
            if(shots.Count>0){
                moments=SectionCard(main,"Temps forts",name:"data-post-moments");
                foreach(var m in MatchReports.KeyMoments(shots)){var id=m.player;var who=Database.Find(id);
                    ListItem(moments,m.minute+"′ · "+(m.outcome=='G'?"But":"Grosse occasion")+(m.side==0?" pour nous":" adverse"),(who?.name??"")+" · "+F2(m.xg)+" xG",who==null?null:(System.Action)(()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données")),m.side==0?ToneLime:ToneOrange);}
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
        ScoutRow[] dataScoutRows;VisualElement dataScoutDetail;
        static readonly (string label,string key)[] ScoutGroups={("Tous postes",""),("Gardiens","GK"),("Défenseurs","DF"),("Milieux","MF"),("Attaquants","FW")};
        static readonly (string label,int age)[] ScoutAges={("Tout âge",0),("23 ans max",23),("27 ans max",27)};
        static readonly (string label,long value)[] ScoutValues={("Tout budget",0L),("5 M€ max",5000000L),("20 M€ max",20000000L)};
        static readonly (string label,string key)[] ScoutSorts={("Rendement / prix","gap"),("Note ajustée","rating"),("Buts / 90","goals"),("Passes clés / 90","keyPasses"),("Tacles / 90","tackles")};

        void DataRecruitment(VisualElement zone)
        {
            dataScoutRows=Career.BuildScoutBoard(Database,new ScoutFilter{group=dataScoutGroup,maxAge=dataScoutAge,maxValue=dataScoutValue,sort=dataScoutSort}).ToArray();
            int active=(dataScoutGroup!=""?1:0)+(dataScoutAge!=0?1:0)+(dataScoutValue!=0?1:0);
            var filters=Button(dataLine,"Filtres"+(active>0?" ("+active+")":"")+" ▾",DataScoutSheet);filters.name="data-scout-filters";
            Text(dataLine,dataScoutRows.Length+" joueurs · "+ScoutSorts.First(x=>x.key==dataScoutSort).label);
            Button(dataLine,shellPlan.rail?"Ouvrir le mercato":"Mercato",()=>Navigate("Recrutement")).name="data-open-market";
            var (listPane,detailPane)=KitMasterDetail(zone,"data-scout-panes");listPane.parent.AddToClassList("dc-panes");
            var s=Scroll(listPane);s.name="data-scout-scroll";s.AddToClassList("dc-scroll");
            var list=SectionCard(s,"Classement data",name:"data-scout-list");
            foreach(var r in dataScoutRows){var id=r.rates.id;ListItem(list,r.rates.name+" · "+r.age+" ans",ClubName(r.club)+" · "+(r.value>0?(r.value/1000000f).ToString("0.0",French)+" M€":"valeur n.d.")+" · note "+F1(r.adjusted)+" ajustée",()=>DataScoutPick(id),null,null,(r.gap>=0?"+":"")+Mathf.RoundToInt(r.gap),r.gap>=PlayerAnalytics.ValueGapGood?ToneLime:r.gap<=-PlayerAnalytics.ValueGapGood?ToneOrange:ToneBlue,"data-scout-"+id);}
            if(dataScoutRows.Length==0)Text(list,"Aucun joueur ne correspond : élargissez les filtres. Seuls les joueurs avec au moins "+PlayerAnalytics.MinMinutesForPercentile+" minutes sont classés.","muted");
            Text(list,"Pastille : écart entre le rang de la note ajustée et le rang de la valeur marchande parmi les joueurs du même poste (positif = rend plus qu’il ne coûte). Note ajustée : l’écart à 6 est pondéré par le niveau du championnat du joueur comparé au vôtre (de 0,7 à 1,3). Statistiques des autres clubs estimées à partir des scores, pas du moteur.","dc-help");
            dataScoutDetail=null;
            if(detailPane!=null){var d=Scroll(detailPane);d.name="data-scout-side";d.AddToClassList("dc-scroll");dataScoutDetail=d;DataScoutDetail();}
        }
        // Choisir un joueur ne reconstruit que sa fiche : la liste reste où elle est.
        void DataScoutPick(string id)
        {
            dataScoutId=id;
            foreach(var row in dataBody.Query<Button>(className:"tl-item").ToList())row.EnableInClassList("active",row.name=="data-scout-"+id);
            if(dataScoutDetail!=null&&dataScoutDetail.panel!=null&&shellPlan.twoPane){dataScoutDetail.Clear();DataScoutDetail();return;}
            dataScoutDetail=DataSheet("Joueur observé","data-scout-sheet");DataScoutDetail();
        }
        void DataScoutDetail()
        {
            var zone=dataScoutDetail;var rows=dataScoutRows;
            void Redraw(){zone.Clear();DataScoutDetail();}
            var sel=rows.FirstOrDefault(r=>r.rates.id==dataScoutId);
            if(sel==null)Text(zone,"Touchez un joueur du classement pour voir sa fiche.","muted");
            else{
                var id=sel.rates.id;var p=Database.Find(id);var card=SectionCard(zone,sel.rates.name,name:"data-scout-detail");
                var actions=DataChipRow(card,"data-scout-actions");
                DataChip(actions,"Ouvrir la fiche",false,()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données"),"data-scout-open");
                DataChip(actions,Career.IsFavourite(id)?"Ne plus suivre":"Suivre",false,()=>{Career.ToggleFavourite(id);SaveSoon();Redraw();},"data-scout-follow");
                DataChip(actions,"Ajouter au comparateur",false,()=>{if(dataCompareA==null||dataCompareB!=null){dataCompareA=id;dataCompareB=null;}else if(dataCompareA!=id)dataCompareB=id;Redraw();},"data-scout-add");
                KeyValue(card,"Poste · âge",(p==null?sel.rates.group:p.position)+" · "+sel.age+" ans");KeyValue(card,"Rang de la note / de la valeur","P"+Mathf.RoundToInt(sel.ratingPct)+" / P"+Mathf.RoundToInt(sel.valuePct));
                foreach(var m in PlayerAnalytics.Metrics(sel.rates.group).Where(m=>!m.measuredOnly))KeyValue(card,m.label,m.key=="cleanSheets"?Mathf.RoundToInt(PlayerAnalytics.Value(sel.rates,m.key)*100)+" %":F2(PlayerAnalytics.Value(sel.rates,m.key)));
            }
            var a1=rows.FirstOrDefault(r=>r.rates.id==dataCompareA);var b1=rows.FirstOrDefault(r=>r.rates.id==dataCompareB);
            var cmp=SectionCard(zone,"Comparateur",name:"data-scout-compare");
            if(a1==null)Text(cmp,"Choisissez un joueur puis « Ajouter au comparateur », deux fois, pour les voir côte à côte.","muted");
            else if(b1==null)Text(cmp,a1.rates.name+" ajouté. Choisissez un second joueur.","muted");
            else{
                var head=Row(cmp,"tl-kv");Text(head,"","tl-kv-label");Text(head,a1.rates.name,"tl-kv-value");Text(head,b1.rates.name,"tl-kv-value");
                void Pair(string label,string x,string y,bool? firstBetter){var row=Row(cmp,"tl-kv");Text(row,label,"tl-kv-label");var l=Text(row,x,"tl-kv-value");var r=Text(row,y,"tl-kv-value");if(firstBetter==true)l.AddToClassList("tl-text-lime");else if(firstBetter==false)r.AddToClassList("tl-text-lime");}
                Pair("Âge",a1.age.ToString(),b1.age.ToString(),a1.age<b1.age?(bool?)true:a1.age>b1.age?(bool?)false:null);
                Pair("Valeur (M€)",(a1.value/1000000f).ToString("0.0",French),(b1.value/1000000f).ToString("0.0",French),a1.value<b1.value?(bool?)true:a1.value>b1.value?(bool?)false:null);
                Pair("Note ajustée",F1(a1.adjusted),F1(b1.adjusted),a1.adjusted>b1.adjusted?(bool?)true:a1.adjusted<b1.adjusted?(bool?)false:null);
                foreach(var m in PlayerAnalytics.Metrics(a1.rates.group).Where(m=>!m.measuredOnly&&m.key!="rating")){float x=PlayerAnalytics.Value(a1.rates,m.key),y=PlayerAnalytics.Value(b1.rates,m.key);Pair(m.label,F2(x),F2(y),x>y?(bool?)true:x<y?(bool?)false:null);}
                Pair("Rang rendement / prix",(a1.gap>=0?"+":"")+Mathf.RoundToInt(a1.gap),(b1.gap>=0?"+":"")+Mathf.RoundToInt(b1.gap),a1.gap>b1.gap?(bool?)true:a1.gap<b1.gap?(bool?)false:null);
                DataChip(DataChipRow(cmp,"data-scout-compare-actions"),"Vider le comparateur",false,()=>{dataCompareA=null;dataCompareB=null;Redraw();},"data-scout-clear");
                Text(cmp,"En vert : la meilleure valeur de chaque ligne (pour l’âge et la valeur, la plus basse).","dc-help");
            }
        }
        void DataScoutSheet()
        {
            var body=DataSheet("Filtres et classement","data-scout-filter-sheet");
            void Fill()
            {
                body.Clear();
                void Group<T>(string title,string name,(string label,T key)[] options,T current,Action<T> set,Func<T,string> id)
                {
                    Text(body,title,"dc-compare-title");var row=DataChipRow(body,name);
                    foreach(var (label,key) in options){var k=key;DataChip(row,label,EqualityComparer<T>.Default.Equals(current,key),()=>{set(k);DataRestart();Fill();},id(key));}
                }
                Group("Poste","data-scout-group",ScoutGroups,dataScoutGroup,v=>dataScoutGroup=v,k=>"data-scout-g-"+(k==""?"all":k));
                Group("Âge","data-scout-ages",ScoutAges,dataScoutAge,v=>dataScoutAge=v,k=>"data-scout-age-"+k);
                Group("Valeur","data-scout-values",ScoutValues,dataScoutValue,v=>dataScoutValue=v,k=>"data-scout-val-"+k);
                Group("Classer par","data-scout-sort",ScoutSorts,dataScoutSort,v=>dataScoutSort=v,k=>"data-scout-s-"+k);
                Button(body,"Voir les résultats",CloseModal).name="data-filters-apply";
            }
            Fill();
        }

        // ---- Sections Tendances et Export ----
        void DataTrends(VisualElement s,DataCenterState state)
        {
            var proj=Career.BuildSeasonProjection();
            var league=TeamAnalytics.Filter(state.matches,Career.world.year,"L",0,Career.IsLeagueCompetitionId);
            var t=league.Count==0?null:SeasonTrends.Cumulative(league);
            if(t!=null){
                var pts=DataChartCard(s,"Points cumulés et points attendus","data-trend-points");
                var c1=new LineChartElement();c1.name="data-trend-points-chart";float top=Mathf.Max(t.points[t.matches],t.expected[t.matches])*1.1f+1;c1.SetSeries(top,(t.points,LineChartElement.Us),(t.expected,LineChartElement.Them));pts.Add(c1);DataMainChart(c1);
                DataSentence(pts,DataReading.Points(t.points[t.matches],t.expected[t.matches]));
                DataLegend(pts,(LineChartElement.Us,"Points obtenus"),(LineChartElement.Them,"Points que valaient vos occasions"));
                Text(pts,"Échelle de 0 à "+F1(top)+" points, championnat de la saison en cours.","dc-help");
                KeyValue(pts,"Réel moins attendu",(t.points[t.matches]-t.expected[t.matches]>=0?"+":"")+F1(t.points[t.matches]-t.expected[t.matches])+" pts",t.points[t.matches]>=t.expected[t.matches]?ToneLime:ToneOrange);
            }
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
            if(t==null){Text(s,"Aucun match de championnat analysé cette saison pour les courbes.","empty-state").name="data-trend-empty";return;}
            var (main,aside)=SplitColumns(s,"data-columns");
            var xg=DataChartCard(main,"Danger créé moins danger concédé, cumulé","data-trend-xg");
            var c2=new LineChartElement();c2.name="data-trend-xg-chart";float lo=Mathf.Min(0,t.xgDiff.Min()),hi=Mathf.Max(.5f,t.xgDiff.Max());c2.SetSeries(hi-lo,(t.xgDiff.Select(v=>v-lo).ToArray(),LineChartElement.Us));xg.Add(c2);
            DataSentence(xg,DataReading.XgTotal(t.xgDiff));
            Text(xg,"Somme des xG pour moins xG contre, match après match (échelle de "+F1(lo)+" à "+F1(hi)+").","dc-help");
            var ha=SectionCard(aside,"Domicile et extérieur",name:"data-trend-split");
            foreach(var home in new[]{true,false}){var sp=SeasonTrends.Split(league,home);
                KeyValue(ha,home?"Domicile":"Extérieur",sp.matches==0?"aucun match":F2(sp.Ppg)+" pts/match");
                if(sp.matches>0)Text(ha,"Attendu "+F2(sp.XPpg)+" pts/match · xG "+F2(sp.xgF/sp.matches)+" pour, "+F2(sp.xgA/sp.matches)+" contre","dc-help");}
            Text(ha,"Points par match réels, puis attendus, puis xG pour et contre moyens.","dc-help");
        }

        void DataExport(VisualElement s,DataCenterState state)
        {
            var records=TeamAnalytics.Filter(state.matches,dataSeason,dataComp,dataLast,Career.IsLeagueCompetitionId);
            var card=SectionCard(s,"Exporter vos données",name:"data-export");
            Text(card,records.Count+" match(s) selon les filtres choisis.","dc-help").name="data-export-count";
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