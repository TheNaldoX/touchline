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
        string scoutReference,scoutSearch="";int scoutMaxAge=ScoutNoAgeLimit,scoutMinMinutes=-1;long scoutMaxValue=ScoutNoValueLimit;bool? scoutPreviousPick;
        List<ScoutPlayer> scoutCache;bool scoutCachePrevious;VisualElement scoutResults;Label scoutTitle;IVisualElementScheduledItem scoutPending;
        const int ScoutNoAgeLimit=45,ScoutMinutesStep=90,ScoutDefaultMinutes=900,ScoutSearchHits=8;
        const long ScoutNoValueLimit=200000000,ScoutLowestValue=500000;   // au maximum du curseur : aucune limite

        // Ouverture depuis la fiche joueur.
        void OpenReplacement(string id)
        {
            scoutReference=id;scoutSearch="";scoutMinMinutes=-1;scoutMaxValue=ScoutNoValueLimit;scoutPreviousPick=null;dataSection="Remplacer";
            CloseModal();Navigate("Données");CancelScrollRestore();
            var scroll=root.Q<ScrollView>("data-scroll");if(scroll!=null)scroll.scrollOffset=Vector2.zero;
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

            scoutTitle=Text(s,"","scout-title");scoutTitle.name="scout-title";
            var filters=SectionCard(s,"Filtres",name:"scout-filters");
            var sliders=new VisualElement();sliders.AddToClassList("scout-sliders");filters.Add(sliders);
            ScoutNumber(sliders,"scout-age","Âge maximum (45 : tous)",NumberSpec.Count(16,ScoutNoAgeLimit,"ans"),scoutMaxAge,v=>scoutMaxAge=(int)v);
            ScoutNumber(sliders,"scout-value","Valeur maximum (200 M€ : toutes)",NumberSpec.Euro(ScoutLowestValue,ScoutNoValueLimit).NoRelative().NoMax(),scoutMaxValue,v=>scoutMaxValue=v);
            ScoutNumber(sliders,"scout-minutes","Minutes minimum",NumberSpec.Count(ScoutFinder.MinSampleMinutes,sliderMax,"min").WithStep(ScoutMinutesStep),scoutMinMinutes,v=>scoutMinMinutes=(int)v);
            var search=new TextField{value=scoutSearch,name="scout-search",tooltip="Trouver un joueur ou un club"};search.textEdition.placeholder="Trouver un joueur ou un club";search.AddToClassList("scout-search");filters.Add(search);
            search.RegisterValueChangedCallback(e=>{scoutSearch=e.newValue;ScoutSchedule();});
            scoutResults=new VisualElement{name="scout-results"};s.Add(scoutResults);
            ScoutFill();
        }
        void ScoutNumber(VisualElement parent,string name,string label,NumberSpec spec,long value,Action<long> set)
        {
            var field=new NumberField(label,spec){name=name};field.AddToClassList("scout-number");parent.Add(field);
            field.SetValueWithoutNotify(value);
            field.RegisterValueChangedCallback(e=>{set(e.newValue);ScoutSchedule();});
        }
        // Pendant un glissement, les résultats ne sont recalculés qu'une fois le doigt ralenti.
        void ScoutSchedule(){scoutPending?.Pause();var zone=scoutResults;scoutPending=zone.schedule.Execute(()=>{if(zone.panel!=null)ScoutFill();}).StartingIn(150);}

        void ScoutFill()
        {
            var zone=scoutResults;zone.Clear();
            var p=Database.Find(scoutReference);if(p==null)return;
            var me=scoutCache.FirstOrDefault(x=>x.id==p.id)??new ScoutPlayer{id=p.id,name=p.name,club=p.team,group=PlayerStats.Group(p.position),age=p.age,value=p.value,line=new ScoutLine{id=p.id}};
            var query=new ScoutQuery{maxAge=scoutMaxAge>=ScoutNoAgeLimit?0:scoutMaxAge,maxValue=scoutMaxValue>=ScoutNoValueLimit?0:scoutMaxValue,minMinutes=scoutMinMinutes,previous=scoutCachePrevious};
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
            ScoutSimilar(zone,report,me);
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

        // Sans défilement horizontal : en écran étroit, les chiffres passent sous le nom ; sinon tout tient sur une ligne.
        void ScoutTable(VisualElement zone,ScoutFinderReport report,bool keeper)
        {
            var card=SectionCard(zone,keeper?"Les dix meilleurs avec ces filtres":"Les dix plus dangereux avec ces filtres",name:"scout-table");
            Text(card,keeper?"Classés par part d’arrêts.":"Classés par xG hors penalty + xA par 90 minutes.","dc-help");
            if(report.top.Count==0){Text(card,"Aucun joueur ne correspond : élargissez les filtres.","muted");return;}
            VisualElement Line(string cls){var line=new VisualElement();line.AddToClassList("scout-line");line.AddToClassList(cls);card.Add(line);return line;}
            VisualElement Cells(VisualElement line,string[] texts){var cells=new VisualElement();cells.AddToClassList("scout-cells");line.Add(cells);foreach(var text in texts)Text(cells,text,"scout-cell");return cells;}
            var header=Line("scout-head");Text(header,"Joueur","scout-player-head");
            Cells(header,keeper?new[]{"Âge","Valeur","Min.","Arrêts","Encais.","% arr.","Arr./90","Sans but"}:new[]{"Âge","Valeur","Min.","Buts","P. déc.","xG/90","xA/90"});
            foreach(var x in report.top){
                var id=x.id;var line=Line("scout-entry");var l=x.line;
                var name=Button(line,x.name+" · "+ClubName(x.club),()=>ScoutOpen(id));name.AddToClassList("scout-player");name.name="scout-row-"+id;
                Cells(line,keeper?new[]{x.age.ToString(),ScoutFinder.Money(x.value),l.minutes.ToString(),l.saves.ToString(),l.conceded.ToString(),Mathf.RoundToInt(x.SaveShare)+" %",F2(x.Saves),l.cleanSheets.ToString()}:
                    new[]{x.age.ToString(),ScoutFinder.Money(x.value),l.minutes.ToString(),l.goals.ToString(),l.assists.ToString(),F2(x.Xg),F2(x.Xa)});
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
                var head=Button(block,x.name+" · ressemblance "+Mathf.RoundToInt(pick.similarity)+" %\n"+ClubName(x.club)+", "+x.age+" ans, "+ScoutFinder.Money(x.value),()=>ScoutOpen(id));head.AddToClassList("scout-player");
                block.Add(new ScoutRadarElement(labels,report.referenceRanks,pick.ranks));
                Text(block,pick.sentence,"dc-reading");
            }
        }
        // Joueurs similaires : score de ressemblance et prix, du plus proche au moins proche.
        void ScoutSimilar(VisualElement zone,ScoutFinderReport report,ScoutPlayer me)
        {
            if(!report.comparable||report.similar.Count==0)return;
            var card=SectionCard(zone,"Joueurs similaires et leur prix",name:"scout-similar");
            foreach(var pick in report.similar){
                var x=pick.player;var id=x.id;var data=Database.Find(id);var listing=Career.ListingFor(id);bool listed=listing!=null&&!listing.loan&&listing.asking>0;
                long price=listed?listing.asking:RecruitmentDesk.EstimatedPrice(x.value,x.age,Career.ContractDaysLeft(data),data?.wage??0);
                ListItem(card,x.name+" · "+x.age+" ans",ClubName(x.club)+" · valeur "+ScoutFinder.Money(x.value)+" · "+(listed?"prix demandé ":"prix estimé ")+ScoutFinder.Money(price)+" · "+x.Minutes+" min",()=>ScoutOpen(id),null,null,
                    Mathf.RoundToInt(pick.similarity)+" %",pick.similarity>=SimilarClose?ToneLime:ToneBlue,"scout-similar-"+id);
            }
            Text(card,"Ressemblance : 100 moins l’écart moyen des rangs avec "+me.name+" sur les axes du radar (100 % = mêmes rangs partout). Prix demandé : celui de la liste des transferts. Prix estimé : règle de mise en vente du jeu d’après la valeur, l’âge, le contrat et le salaire ; le club peut demander plus.","dc-help");
            DataChip(DataChipRow(card,"scout-similar-actions"),"Comparer les trois plus proches sur un radar",false,()=>{marketCompare=new[]{me.id}.Concat(report.similar.Take(2).Select(p=>p.player.id)).ToArray();marketView="Comparer";DataSwitch("Marché");},"scout-similar-compare");
        }
        const float SimilarClose=85f;   // pastille verte : écart moyen de rang de 15 points au plus
        void ScoutReferenceSheet()
        {
            var body=DataSheet("Joueur à remplacer","scout-reference-sheet");
            foreach(var p in Database.Squad(Career.club).OrderBy(p=>PlayerStats.Group(p.position)).ThenByDescending(p=>p.rating+p.development)){
                var id=p.id;DataChip(body,p.name+" · "+FrenchFootballPositions.Short(p.position),id==scoutReference,()=>{scoutReference=id;scoutMinMinutes=-1;CloseModal();DataRestart();},"scout-ref-"+id);}
        }
    }
}
