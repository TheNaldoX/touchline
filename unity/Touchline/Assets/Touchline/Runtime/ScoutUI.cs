using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Centre des données, section « Remplacer » : recherche d'un remplaçant sur les statistiques de la partie.
    public sealed partial class TouchlineApp
    {
        string scoutReference,scoutSearch="";int scoutMaxAge=ScoutNoAgeLimit,scoutValueStep=-1,scoutMinMinutes=-1;bool? scoutPreviousPick;
        List<ScoutPlayer> scoutCache;bool scoutCachePrevious;VisualElement scoutResults;Label scoutTitle;IVisualElementScheduledItem scoutPending;
        const int ScoutNoAgeLimit=45,ScoutMinutesStep=90,ScoutDefaultMinutes=900,ScoutSearchHits=8;
        static readonly long[] ScoutValueSteps={1000000,2000000,3000000,5000000,7500000,10000000,15000000,20000000,30000000,40000000,50000000,75000000,100000000,150000000};

        // Ouverture depuis la fiche joueur.
        void OpenReplacement(string id)
        {
            scoutReference=id;scoutSearch="";scoutMinMinutes=-1;scoutValueStep=-1;scoutPreviousPick=null;dataSection="Remplacer";
            CloseModal();Navigate("Données");
        }

        void DataReplace(VisualElement s)
        {
            var reference=Database.Find(scoutReference);
            if(reference==null||reference.team=="retired"){
                reference=Database.Squad(Career.club).OrderByDescending(p=>p.rating+p.development).FirstOrDefault();scoutReference=reference?.id;}
            if(reference==null){Text(s,"Aucun joueur à remplacer.","empty-state").name="data-empty";return;}
            var pick=Button(dataLine,"Remplacer "+reference.name+" ▾",ScoutReferenceSheet);pick.name="scout-reference";pick.AddToClassList("dc-wide");

            // Début de saison : trop peu de matchs, la saison précédente est proposée.
            var current=Career.ScoutPlayers(Database,false);var previous=Career.ScoutLines(true).Count>0;
            bool thin=current.Count==0||current.Max(p=>p.Minutes)<ScoutFinder.MinSampleMinutes;
            bool usePrevious=previous&&(scoutPreviousPick??thin);
            scoutCache=usePrevious?Career.ScoutPlayers(Database,true):current;scoutCachePrevious=usePrevious;
            if(previous){
                var seasons=DataChipRow(s,"scout-seasons");
                foreach(var past in new[]{false,true}){var value=past;DataChip(seasons,SeasonLabel(Career.world.year-(past?1:0)),usePrevious==past,()=>{scoutPreviousPick=value;scoutMinMinutes=-1;DataRestart();},past?"scout-season-previous":"scout-season-current");}
                if(usePrevious&&thin&&scoutPreviousPick==null)Text(s,"La saison en cours compte encore trop peu de matchs : voici la saison précédente (âge, club et valeur actuels).","dc-help");
            }
            if(!usePrevious&&thin){
                Text(s,"Pas encore assez de matchs pour comparer les joueurs : il faut au moins "+ScoutFinder.MinSampleMinutes+" minutes (trois matchs complets). Revenez après quelques journées.","empty-state").name="scout-too-early";
                return;
            }
            int most=scoutCache.Count==0?0:scoutCache.Max(p=>p.Minutes);
            int sliderMax=Math.Max(ScoutFinder.MinSampleMinutes,most/ScoutMinutesStep*ScoutMinutesStep);
            if(scoutMinMinutes<0)scoutMinMinutes=Math.Max(ScoutFinder.MinSampleMinutes,Math.Min(ScoutDefaultMinutes,most*6/10/ScoutMinutesStep*ScoutMinutesStep));
            scoutMinMinutes=Mathf.Clamp(scoutMinMinutes,ScoutFinder.MinSampleMinutes,sliderMax);
            if(scoutValueStep<0||scoutValueStep>ScoutValueSteps.Length)scoutValueStep=ScoutValueSteps.Length;

            scoutTitle=Text(s,"","scout-title");scoutTitle.name="scout-title";
            var filters=SectionCard(s,"Filtres",name:"scout-filters");
            var sliders=new VisualElement();sliders.AddToClassList("scout-sliders");filters.Add(sliders);
            ScoutSlider(sliders,"scout-age",16,ScoutNoAgeLimit,scoutMaxAge,v=>v>=ScoutNoAgeLimit?"Âge maximum : tous":"Âge maximum : "+v+" ans",v=>scoutMaxAge=v);
            ScoutSlider(sliders,"scout-value",0,ScoutValueSteps.Length,scoutValueStep,v=>v>=ScoutValueSteps.Length?"Valeur maximum : toutes":"Valeur maximum : "+ScoutFinder.Money(ScoutValueSteps[v]),v=>scoutValueStep=v);
            ScoutSlider(sliders,"scout-minutes",ScoutFinder.MinSampleMinutes/ScoutMinutesStep,sliderMax/ScoutMinutesStep,scoutMinMinutes/ScoutMinutesStep,v=>"Minutes minimum : "+v*ScoutMinutesStep,v=>scoutMinMinutes=v*ScoutMinutesStep);
            var search=new TextField{value=scoutSearch,name="scout-search",tooltip="Trouver un joueur ou un club"};search.textEdition.placeholder="Trouver un joueur ou un club";search.AddToClassList("scout-search");filters.Add(search);
            search.RegisterValueChangedCallback(e=>{scoutSearch=e.newValue;ScoutSchedule();});
            scoutResults=new VisualElement{name="scout-results"};s.Add(scoutResults);
            ScoutFill();
        }
        void ScoutSlider(VisualElement parent,string name,int low,int high,int value,Func<int,string> label,Action<int> set)
        {
            var box=new VisualElement();box.AddToClassList("scout-slider");parent.Add(box);
            var caption=Text(box,label(value),"scout-slider-label");caption.name=name+"-label";
            var slider=new SliderInt(low,Math.Max(low,high)){name=name,value=value};box.Add(slider);
            slider.RegisterValueChangedCallback(e=>{set(e.newValue);caption.text=label(e.newValue);ScoutSchedule();});
        }
        // Pendant un glissement, les résultats ne sont recalculés qu'une fois le doigt ralenti.
        void ScoutSchedule(){scoutPending?.Pause();var zone=scoutResults;scoutPending=zone.schedule.Execute(()=>{if(zone.panel!=null)ScoutFill();}).StartingIn(150);}

        void ScoutFill()
        {
            var zone=scoutResults;zone.Clear();
            var p=Database.Find(scoutReference);if(p==null)return;
            var me=scoutCache.FirstOrDefault(x=>x.id==p.id)??new ScoutPlayer{id=p.id,name=p.name,club=p.team,group=PlayerStats.Group(p.position),age=p.age,value=p.value,line=new ScoutLine{id=p.id}};
            var query=new ScoutQuery{maxAge=scoutMaxAge>=ScoutNoAgeLimit?0:scoutMaxAge,maxValue=scoutValueStep>=ScoutValueSteps.Length?0:ScoutValueSteps[scoutValueStep],minMinutes=scoutMinMinutes,previous=scoutCachePrevious};
            var report=ScoutFinder.Build(scoutCache,me,query);bool keeper=me.group=="GK";
            string many=ScoutFinder.GroupName(me.group,true),season=SeasonLabel(Career.world.year-(scoutCachePrevious?1:0));
            scoutTitle.text=report.title;
            Text(zone,"Saison "+season+". "+report.candidates.Count+" "+many+" avec ces filtres et au moins "+query.minMinutes+" minutes, hors "+me.name+" ("+me.Minutes+" min). "+
                (keeper?"À droite, plus d’arrêts par 90 minutes ; en haut, une meilleure part d’arrêts.":"À droite, plus d’occasions pour lui-même ; en haut, plus d’occasions créées pour les autres."),"dc-help").name="scout-count";
            ScoutSource(zone,me);

            var needle=PlayerListView.Fold(scoutSearch?.Trim());
            var found=needle.Length<2?new List<ScoutPlayer>():report.candidates.Where(x=>PlayerListView.Fold(x.name).Contains(needle)||PlayerListView.Fold(ClubName(x.club)).Contains(needle)).OrderByDescending(x=>keeper?x.SaveShare:x.Threat).ToList();
            if(needle.Length>=2){
                var hits=SectionCard(zone,found.Count==0?"Aucun résultat avec ces filtres":found.Count+" résultat(s)",name:"scout-hits");
                foreach(var x in found.Take(ScoutSearchHits)){var id=x.id;ListItem(hits,x.name+" · "+x.age+" ans",ClubName(x.club)+" · "+ScoutFinder.Money(x.value)+" · "+x.Minutes+" min",()=>ScoutOpen(id),null,null,null,null,"scout-hit-"+id);}
            }

            var named=new HashSet<string>(report.picks.Select(x=>x.player.id).Concat(found.Take(ScoutSearchHits).Select(x=>x.id)));
            var chartCard=SectionCard(zone,keeper?"Arrêts et part d’arrêts":"Danger créé par 90 minutes",name:"scout-cloud");
            var dots=report.candidates.Select(x=>new ScoutScatterElement.Dot{id=x.id,name=x.name,x=keeper?x.Saves:x.Xg,y=keeper?x.SaveShare:x.Xa,kind=named.Contains(x.id)?1:0}).ToList();
            dots.Add(new ScoutScatterElement.Dot{id=me.id,name=me.name,x=keeper?me.Saves:me.Xg,y=keeper?me.SaveShare:me.Xa,kind=2});
            var scatter=new ScoutScatterElement{name="scout-scatter",Picked=ScoutOpen};chartCard.Add(scatter);
            scatter.SetData(dots,keeper?"Arrêts par 90 min":"xG hors penalty par 90 min",keeper?"% d’arrêts":"xA par 90 min");
            DataLegend(chartCard,(ScoutScatterElement.Reference,me.name),(ScoutScatterElement.Pick,needle.Length>=2?"Pistes proches et recherche":"Cinq pistes proches"),(ScoutScatterElement.Other,"Autres "+many));
            Text(chartCard,"Touchez un point pour ouvrir la fiche du joueur.","dc-help");

            ScoutTable(zone,report,keeper);
            ScoutRadars(zone,report,me);
        }
        // Ce que valent les chiffres : la part estimée est toujours annoncée.
        void ScoutSource(VisualElement zone,ScoutPlayer me)
        {
            long minutes=0,estimated=0;foreach(var x in scoutCache){minutes+=x.line.minutes;estimated+=x.line.estimatedMinutes;}
            int share=minutes==0?0:(int)(100*estimated/minutes);
            Text(zone,share==0?"Statistiques mesurées par le moteur de match.":
                "Seuls vos matchs sont joués par le moteur (statistiques mesurées, vous et l’adversaire). Ceux des autres clubs sont estimés à partir du score, du poste, du temps de jeu et des attributs : "+share+" % des minutes comparées, "+
                (me.line.minutes==0?0:100*me.line.estimatedMinutes/me.line.minutes)+" % de celles de "+me.name+".","dc-help").name="scout-source";
        }
        void ScoutOpen(string id){PlayerProfile(id,()=>Navigate("Données"),"Retour aux données");}

        // Nom et club fixes à gauche, chiffres à faire glisser à droite : lisible sur l'écran plié.
        void ScoutTable(VisualElement zone,ScoutFinderReport report,bool keeper)
        {
            var card=SectionCard(zone,keeper?"Les dix meilleurs avec ces filtres":"Les dix plus dangereux avec ces filtres",name:"scout-table");
            Text(card,keeper?"Classés par part d’arrêts.":"Classés par xG hors penalty + xA par 90 minutes.","dc-help");
            if(report.top.Count==0){Text(card,"Aucun joueur ne correspond : élargissez les filtres.","muted");return;}
            var grid=new VisualElement();grid.AddToClassList("scout-grid");card.Add(grid);
            var names=new VisualElement();names.AddToClassList("scout-names");grid.Add(names);
            var scroll=new ScrollView(ScrollViewMode.Horizontal){name="scout-table-scroll"};scroll.verticalScrollerVisibility=ScrollerVisibility.Hidden;scroll.AddToClassList("scout-values");grid.Add(scroll);
            Text(names,"Joueur","scout-head");
            var header=new VisualElement();header.AddToClassList("scout-row");header.AddToClassList("scout-head");scroll.Add(header);
            foreach(var title in keeper?new[]{"Âge","Valeur","Min.","Arrêts","Encaissés","% arrêts","Arrêts/90","Sans but"}:new[]{"Âge","Valeur","Min.","Buts","Passes D.","xG/90","xA/90"})Text(header,title,"scout-cell");
            foreach(var x in report.top){
                var id=x.id;var name=Button(names,x.name+"\n"+ClubName(x.club),()=>ScoutOpen(id));name.AddToClassList("scout-player");name.name="scout-row-"+id;
                var row=new VisualElement();row.AddToClassList("scout-row");scroll.Add(row);var l=x.line;
                var cells=keeper?new[]{x.age.ToString(),ScoutFinder.Money(x.value),l.minutes.ToString(),l.saves.ToString(),l.conceded.ToString(),Mathf.RoundToInt(x.SaveShare)+" %",F2(x.Saves),l.cleanSheets.ToString()}:
                    new[]{x.age.ToString(),ScoutFinder.Money(x.value),l.minutes.ToString(),l.goals.ToString(),l.assists.ToString(),F2(x.Xg),F2(x.Xa)};
                foreach(var cell in cells)Text(row,cell,"scout-cell");
            }
        }
        void ScoutRadars(VisualElement zone,ScoutFinderReport report,ScoutPlayer me)
        {
            var card=SectionCard(zone,"Les pistes les plus proches",name:"scout-radars");
            if(!report.comparable){Text(card,me.name+" a joué "+me.Minutes+" minutes : il en faut "+ScoutFinder.MinSampleMinutes+" pour le comparer.","empty-state").name="scout-radar-empty";return;}
            if(report.picks.Count==0){Text(card,"Aucune piste avec ces filtres.","empty-state").name="scout-radar-empty";return;}
            Text(card,report.radarTitle,"scout-subtitle").name="scout-radar-title";
            Text(card,"Chaque radar superpose une piste (bleu) à "+me.name+" (orange), en rang parmi "+report.rankPool+" "+ScoutFinder.GroupName(me.group,true)+" : 100 = meilleur, le cercle clair est la médiane. Sous chaque axe : rang de la piste, puis de "+me.name+".","dc-help");
            var list=new VisualElement();list.AddToClassList("scout-picks");card.Add(list);
            var labels=report.axes.Select(a=>a.label).ToArray();
            foreach(var pick in report.picks){
                var x=pick.player;var id=x.id;var block=new VisualElement{name="scout-pick-"+id};block.AddToClassList("scout-pick");list.Add(block);
                var head=Button(block,x.name+"\n"+ClubName(x.club)+", "+x.age+" ans, "+ScoutFinder.Money(x.value),()=>ScoutOpen(id));head.AddToClassList("scout-player");
                block.Add(new ScoutRadarElement(labels,report.referenceRanks,pick.ranks));
                Text(block,pick.sentence,"dc-reading");
            }
        }
        void ScoutReferenceSheet()
        {
            var body=DataSheet("Joueur à remplacer","scout-reference-sheet");
            foreach(var p in Database.Squad(Career.club).OrderBy(p=>PlayerStats.Group(p.position)).ThenByDescending(p=>p.rating+p.development)){
                var id=p.id;DataChip(body,p.name+" · "+FrenchFootballPositions.Short(p.position),id==scoutReference,()=>{scoutReference=id;scoutMinMinutes=-1;CloseModal();DataRestart();},"scout-ref-"+id);}
        }
    }
}
