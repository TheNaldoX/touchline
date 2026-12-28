using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Centre des données, section « Saison » : classement mérité face au classement réel, projections de fin de championnat,
    // risque de blessure sur les prochains matchs. Calculs dans Core/DataCenter/SeasonOutlook.cs ; chaque estimation est annoncée comme telle.
    public sealed partial class TouchlineApp
    {
        static readonly string[] SeasonViews={"Mérité","Projections","Blessures"};
        string seasonView="Mérité",seasonProjectionKey;LeagueProjection seasonProjection;

        void DataSeason(VisualElement s)
        {
            var views=DataChipRow(s,"season-views");
            foreach(var view in SeasonViews){var v=view;DataChip(views,v,v==seasonView,()=>{seasonView=v;DataRestart();},"season-view-"+v);}
            switch(seasonView){
                case "Projections":SeasonProjections(s);break;
                case "Blessures":SeasonInjuries(s);break;
                default:SeasonDeserved(s);break;
            }
        }
        Label SeasonTitle(VisualElement s,string text){var t=Text(s,text,"scout-title");t.name="season-title";return t;}
        static string SeasonSigned(float v)=>(v>=0?"+":"")+F1(v);

        // ---- Classement mérité ----
        void SeasonDeserved(VisualElement s)
        {
            var t=Career.BuildDeservedTable();var own=t.rows.FirstOrDefault(r=>r.club==Career.club);
            if(t.covered==0||own==null){
                SeasonTitle(s,"Le classement mérité s’ouvre après la première journée");
                Text(s,"Aucun match de championnat suivi cette saison. Les matchs joués avant cette version ne sont pas reconstitués.","empty-state").name="data-empty";return;
            }
            SeasonTitle(s,own.RankGap==0?"Vous êtes "+SeasonOutlook.Ordinal(own.rank)+", la place que valent vos occasions":
                "Vous êtes "+SeasonOutlook.Ordinal(own.rank)+" ; vos occasions valaient la "+SeasonOutlook.Ordinal(own.deservedRank).Replace("1er","1re")+" place");
            StatStrip(s,"season-deserved-stats",("Rang réel",SeasonOutlook.Ordinal(own.rank),null),("Rang mérité",SeasonOutlook.Ordinal(own.deservedRank),null),("Points",own.coveredPoints.ToString(),null),("Points mérités",F1(own.xPts),null),
                ("Écart",SeasonSigned(own.Luck),own.Luck>=0?ToneLime:ToneOrange));
            var card=SectionCard(s,"Classement selon les buts attendus",name:"season-deserved");
            foreach(var r in t.rows.OrderBy(r=>r.deservedRank)){
                string tag=r.RankGap==0?"=":r.RankGap>0?"+"+r.RankGap:r.RankGap.ToString();
                ListItem(card,SeasonOutlook.Ordinal(r.deservedRank)+" · "+ClubName(r.club),F1(r.xPts)+" pts mérités · réel "+SeasonOutlook.Ordinal(r.rank)+", "+r.points+" pts · buts attendus "+F1(r.xgF)+" pour, "+F1(r.xgA)+" contre · "+r.matches+" matchs",
                    null,r.club==Career.club?ToneLime:ToneNeutral,null,tag,r.RankGap>0?ToneLime:r.RankGap<0?ToneOrange:ToneBlue,"season-deserved-"+r.club);
            }
            Text(card,"Pastille : places gagnées (+) ou perdues (-) au classement réel par rapport au classement mérité. Point vert : votre club.","dc-help");
            if(!t.Complete)Text(card,t.covered+" matchs suivis sur "+t.played+" joués : les matchs joués avant cette version ne sont pas reconstitués. Points et points mérités portent sur les matchs suivis.","dc-help").name="season-deserved-partial";
            var help=SectionCard(s,"D’où viennent ces chiffres",name:"season-deserved-help");
            Text(help,"Points mérités : pour chaque match, chance de victoire et de nul calculée à partir des buts attendus des deux équipes (deux lois de Poisson), soit 3 x victoire + nul.","dc-help");
            Text(help,"Vos matchs ("+own.engine+" joués par le moteur) : xG mesuré sur les tirs, multiplié par "+F2(TeamAnalytics.EngineXgScale)+" (rapport buts / xG du moteur). Matchs résolus par un score : buts attendus du tirage de la partie, tirés du niveau des onze disponibles et de l’avantage du terrain. Ce ne sont pas des tirs observés.","dc-help").name="season-deserved-source";
        }

        // ---- Projections ----
        void SeasonProjections(VisualElement s)
        {
            string key=Career.world.year+"/"+Career.life.day+"/"+Career.club+"/"+Career.world.fixtures.Count(f=>f.played);
            if(seasonProjection==null||seasonProjectionKey!=key){seasonProjection=Career.BuildLeagueProjection(Database);seasonProjectionKey=key;}
            var p=seasonProjection;var own=p.rows.FirstOrDefault(r=>r.club==Career.club);
            if(!p.available||own==null){SeasonTitle(s,"Aucun championnat à projeter");Text(s,"Votre club ne joue pas de championnat cette saison.","empty-state").name="data-empty";return;}
            bool settled=p.remaining==0;string Pct(float v)=>SeasonOutlook.Percent(v,settled);
            bool europe=p.europePlaces>0,down=p.relegationPlaces>0,up=p.promotionPlaces>0;
            SeasonTitle(s,settled?"Championnat terminé : vous finissez "+SeasonOutlook.Ordinal(own.rank):
                "Titre "+Pct(own.title)+(europe?" · Europe "+Pct(own.europe):"")+(up?" · montée "+Pct(own.promotion):"")+(down?" · relégation "+Pct(own.relegation):""));
            var stats=new List<(string,string,string)>{("Titre",Pct(own.title),own.title>=.5f?ToneLime:null)};
            if(europe)stats.Add(("Europe",Pct(own.europe),own.europe>=.5f?ToneLime:null));
            if(up)stats.Add(("Montée directe",Pct(own.promotion),own.promotion>=.5f?ToneLime:null));
            if(down)stats.Add(("Relégation",Pct(own.relegation),own.relegation>=.2f?ToneOrange:null));
            stats.Add(("Points estimés",Mathf.RoundToInt(own.meanPoints).ToString(),null));stats.Add(("Rang moyen",F1(own.meanRank),null));
            StatStrip(s,"season-projection-stats",stats.ToArray());
            var card=SectionCard(s,"Estimation pour chaque club",name:"season-projection");
            foreach(var r in p.rows){
                string sub="Titre "+Pct(r.title)+(europe?" · Europe "+Pct(r.europe):"")+(up?" · montée "+Pct(r.promotion):"")+(down?" · relégation "+Pct(r.relegation):"")+" · "+Mathf.RoundToInt(r.meanPoints)+" pts estimés · du "+SeasonOutlook.Ordinal(r.bestRank)+" au "+SeasonOutlook.Ordinal(r.worstRank)+" rang";
                ListItem(card,SeasonOutlook.Ordinal(r.rank)+" · "+ClubName(r.club)+" · "+r.points+" pts",sub,null,r.club==Career.club?ToneLime:ToneNeutral,null,null,null,"season-projection-"+r.club);
            }
            Text(card,"Ordre du classement actuel. Rangs extrêmes : le meilleur et le pire observés sur les saisons simulées.","dc-help");
            var help=SectionCard(s,"Comment lire ces estimations",name:"season-projection-help");
            Text(help,"Estimation, pas une prévision : les "+p.remaining+" matchs restants sont simulés "+p.runs+" fois avec la règle de score de la partie et le niveau actuel des onze disponibles. Vos propres matchs seront joués par le moteur : ils sont estimés ici par la même règle. Blessures, transferts et forme à venir ne sont pas simulés ; une part sous 1 % ou au-dessus de 99 % n’est pas une certitude.","dc-help").name="season-projection-method";
            Text(help,(europe?"Europe : les "+p.europePlaces+" premières places sont qualificatives dans votre partie ; au-delà, la partie départage les clubs de plusieurs championnats par leur niveau, ce qui n’est pas compté ici. ":"Europe : aucune place n’est assurée par le seul classement de ce championnat dans votre partie. ")+
                (down?"Relégation : les "+p.relegationPlaces+" dernières places descendent"+(p.relegationPlayoff?" ; la place juste au-dessus joue un barrage, non compté. ":". "):"Relégation : aucune descente n’est prévue par la partie pour ce championnat. ")+
                (up?"Montée : les "+p.promotionPlaces+" premières places montent directement"+(p.promotionPlayoff?" ; les barrages ne sont pas comptés.":"."):""),"dc-help").name="season-projection-zones";
            if(p.phased)Text(help,"Championnat en deux phases : la seconde phase n’est pas encore programmée, la projection s’arrête à la fin de la première.","dc-help").name="season-projection-phased";
        }

        // ---- Risque de blessure à venir ----
        void SeasonInjuries(VisualElement s)
        {
            var o=Career.BuildInjuryOutlook(Database);
            if(o.matches==0){SeasonTitle(s,"Aucun match officiel programmé");Text(s,"Le risque à venir se calcule sur vos prochains matchs officiels : aucun n’est au calendrier.","empty-state").name="data-empty";return;}
            var fit=o.rows.Where(r=>!r.injured).ToList();int high=fit.Count(r=>(r.share>=0?r.usualPct:r.fullPct)>=SeasonOutlook.RiskHighPct);
            string span=o.matches+(o.matches>1?" prochains matchs":" prochain match")+" ("+o.days+" jours)";
            SeasonTitle(s,high==0?"Aucun joueur au-dessus de "+Mathf.RoundToInt(SeasonOutlook.RiskHighPct)+" % de risque sur vos "+span:high+(high>1?" joueurs dépassent ":" joueur dépasse ")+Mathf.RoundToInt(SeasonOutlook.RiskHighPct)+" % de risque sur vos "+span);
            bool known=o.sampleMatches>0;
            StatStrip(s,"season-injury-stats",("Matchs couverts",o.matches.ToString(),null),("Jours",o.days.ToString(),null),("Blessures estimées",known?F1(o.expectedInjuries):"n. c.",null),("Au-dessus de "+Mathf.RoundToInt(SeasonOutlook.RiskHighPct)+" %",high.ToString(),high>0?ToneOrange:null));
            var card=SectionCard(s,"Risque de blessure en match, par joueur",name:"season-injury");
            foreach(var r in o.rows){var id=r.id;
                string sub=r.injured?"Blessé · "+r.injuryDays+" j estimés":"Condition "+Mathf.RoundToInt(r.fitness)+" % · "+
                    (r.share<0?"temps de jeu inconnu":r.apps==0?"n’a joué aucun des "+o.sampleMatches+" derniers matchs":"a joué "+r.apps+" des "+o.sampleMatches+" derniers matchs, "+Mathf.RoundToInt(r.minutesPerApp)+" min en moyenne")+
                    " · s’il joue tout : "+F1(r.fullPct)+" %, condition estimée "+Mathf.RoundToInt(r.endFitnessFull)+" % au bout";
                string tag=r.injured?"Blessé":F1(r.share>=0?r.usualPct:r.fullPct)+" %";
                ListItem(card,r.name+" · "+r.position,sub,()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données"),null,null,tag,r.tone=="red"?ToneRed:r.tone=="orange"?ToneOrange:ToneBlue,"season-injury-"+id);
            }
            Text(card,"Pastille : risque estimé de se blesser en match sur la période, à son temps de jeu "+(o.sampleIsSeason?"de la saison":"des 28 derniers jours")+(known?"":" (inconnu : valeur s’il joue tout)")+".","dc-help");
            if(known)Text(card,"Somme des risques de l’effectif : "+F1(o.expectedInjuries)+" blessure(s) estimée(s) en match sur la période. Repère : "+F1(SeasonOutlook.InjuryRisk(100,Enumerable.Repeat(100f,o.matches).ToList(),Enumerable.Repeat(1f,o.matches).ToList(),1f,SeasonOutlook.FullMatchMinutes,out _))+" % pour un titulaire frais, sans fragilité, qui joue tout.","dc-help").name="season-injury-total";
            var help=SectionCard(s,"Comment lire ce risque",name:"season-injury-help");
            Text(help,"Estimation d’après les règles de la partie, pas un diagnostic médical. Après chaque match joué, la partie tire une blessure avec une probabilité de 0,9 %, majorée par le manque de condition en fin de match, la fragilité du joueur et une blessure récente.","dc-help");
            Text(help,"Charge : entre deux matchs, la condition remonte selon votre entraînement actuel et les jours de repos autour des matchs ; un match coûte environ "+F2(Core.Career.EstimatedFitnessPerMinute)+" point de condition par minute jouée (estimation de la partie). Un calendrier serré laisse moins de récupération, donc plus de risque.","dc-help").name="season-injury-method";
            Text(help,"Temps de jeu : part des matchs officiels récents où le joueur est entré, et ses minutes moyennes. Les blessures à l’entraînement et les amicaux ne sont pas comptés. La section Santé donne le risque du prochain match et la charge passée.","dc-help");
        }
    }
}
