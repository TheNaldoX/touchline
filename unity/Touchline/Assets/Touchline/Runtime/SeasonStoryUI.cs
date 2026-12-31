using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Page « Histoire du club » : salle des trophées, records, légendes, archive des saisons, cérémonies, palmarès de l'entraîneur.
    // Deux colonnes déplié (liste / détail), une colonne plié (SplitColumns), composants de la charte (InterfaceKit).
    public sealed partial class TouchlineApp
    {
        // Quatre onglets (six auparavant) : les légendes suivent les records, les cérémonies suivent les saisons.
        static readonly (string key,string label,string name)[] StoryTabs={("trophees","Trophées","story-tab-trophees"),("records","Records et légendes","story-tab-records"),("saisons","Saisons","story-tab-saisons"),("entraineur","Entraîneur","story-tab-entraineur")};
        string storyTab="trophees";
        string PlayerLabel(string id)=>Database.Find(id)?.name??id;

        void ClubHistoryPage()
        {
            if(Array.FindIndex(StoryTabs,t=>t.key==storyTab)<0)storyTab=storyTab=="legendes"?"records":storyTab=="ceremonies"?"saisons":"trophees";   // onglet d'une ancienne session
            var page=CareerPageRoot("story-workspace");var book=Career.RecordBook(Career.club);var room=Career.TrophyRoom(Career.club);var story=Career.Story;
            StatStrip(page,"story-stats",("Trophées",room.Sum(t=>t.years.Count).ToString(),ToneLime),("Saisons",book.seasons.Count.ToString(),null),("Légendes",Career.ClubLegends(Career.club,99).Count.ToString(),ToneBlue),("Vos titres",story.managerHonours.Count.ToString(),ToneViolet));
            CareerTabs(page,StoryTabs,storyTab,k=>storyTab=k,(zone,key)=>{
                var s=Scroll(zone);s.name="story-"+key;var (main,aside)=SplitColumns(s,"story-columns");
                switch(key){
                    case "records":StoryRecords(main,aside,book);StoryLegends(main,aside);break;
                    case "saisons":StorySeasons(main,aside,book);StoryCeremonies(main,aside);break;
                    case "entraineur":StoryManager(main,aside,book);break;
                    default:StoryTrophies(main,aside,room);break;
                }
            });
        }
        void StoryTrophies(VisualElement main,VisualElement aside,List<TrophyLine> room)
        {
            var card=SectionCard(main,"Salle des trophées",name:"story-trophies");
            foreach(var t in room)ListItem(card,Career.CompetitionName(Database,t.competition),string.Join(" · ",t.years.Select(y=>y+"/"+(y+1))),null,ToneLime,tag:"× "+t.years.Count,tagTone:ToneLime);
            if(room.Count==0)Text(card,"Aucun titre pour l'instant. Les trophées gagnés avec le club s'affichent ici.","muted");
            var lastTitle=(Career.world.honours??new List<Honour>()).LastOrDefault(h=>h.club==Career.club);
            if(lastTitle!=null){string sacre=Showcases.TitleKey(lastTitle.competition,lastTitle.year);Button(card,"Revoir le dernier sacre · "+Career.CompetitionName(Database,lastTitle.competition)+" "+Showcases.Season(lastTitle.year),()=>ReplayShowcase(sacre)).name="story-title-replay";}
            var recent=SectionCard(aside,"Dernières saisons");foreach(var r in Career.RecordBook(Career.club).seasons.OrderByDescending(r=>r.year).Take(3))KeyValue(recent,r.year+" / "+(r.year+1),r.rank+"e sur "+r.teams+(r.cup!=null?" · "+r.cup:""),r.rank==1?ToneLime:null);
        }
        void StoryRecords(VisualElement main,VisualElement aside,ClubRecordBook b)
        {
            string Match(ClubMatchRecord r)=>r==null?"Aucun":r.gf+"-"+r.ga+(r.home?" contre ":" chez ")+ClubName(r.opponent)+" · "+r.year;
            var card=SectionCard(main,"Records du club",name:"story-records");
            KeyValue(card,"Plus large victoire",Match(b.biggestWin),ToneLime);KeyValue(card,"Pire défaite",Match(b.biggestDefeat),ToneRed);
            KeyValue(card,"Affluence record",b.attendance>0?b.attendance.ToString("N0",French)+" · "+ClubName(b.attendanceOpponent)+" ("+b.attendanceYear+")":"Aucune");
            var top=Career.AllTimeScorers(Career.club,1).FirstOrDefault();var apps=Career.MostAppearances(Career.club);
            KeyValue(card,"Meilleur buteur",top==null?"Aucun":top.name+" · "+top.goals+" buts");KeyValue(card,"Plus d'apparitions",apps==null?"Aucun":apps.name+" · "+apps.apps+" matchs");
            var list=SectionCard(aside,"Buteurs depuis votre arrivée");foreach(var x in Career.AllTimeScorers(Career.club,8))ListItem(list,x.name,x.apps+" matchs",()=>PlayerProfile(x.player),null,x.name.Substring(0,1),x.goals+" buts",ToneBlue);
            if(b.scorers.Count==0)Text(list,"Aucun but enregistré.","muted");
        }
        void StoryLegends(VisualElement main,VisualElement aside)
        {
            var card=SectionCard(main,"Légendes du club",name:"story-legends");var legends=Career.ClubLegends(Career.club,12);
            foreach(var l in legends)ListItem(card,l.name,l.firstYear+" – "+l.lastYear+" · "+l.apps+" matchs, "+l.goals+" buts",()=>PlayerProfile(l.player),null,l.name.Substring(0,1),"Légende",ToneViolet);
            if(legends.Count==0)Text(card,"Une légende naît à "+Career.LegendPoints+" points (2 par but, 1 par match avec le club).","muted");
            var info=SectionCard(aside,"Comment on devient une légende");Text(info,"Chaque but vaut 2 points, chaque match 1 point, depuis votre arrivée. Au seuil de "+Career.LegendPoints+" points, le joueur entre dans la galerie.","muted");
        }
        void StorySeasons(VisualElement main,VisualElement aside,ClubRecordBook b)
        {
            var card=SectionCard(main,"Archive des saisons",name:"story-seasons");
            foreach(var r in b.seasons.OrderByDescending(r=>r.year))ListItem(card,r.year+" / "+(r.year+1)+" · "+r.rank+"e sur "+r.teams,r.points+" pts ("+r.won+"V "+r.draw+"N "+r.lost+"D, "+r.gf+"-"+r.ga+")"+(r.cup!=null?" · "+r.cup:""),null,r.rank==1?ToneLime:r.rank<=3?ToneBlue:null,tag:r.rank==1?"Champion":null,tagTone:ToneLime);
            if(b.seasons.Count==0)Text(card,"Premier classement à la fin de la saison.","muted");
            var champs=SectionCard(aside,"Champions de votre division");var league=Career.world.divisions.FirstOrDefault(d=>d.clubs.Contains(Career.club))?.id;
            foreach(var a in Career.Story.archive.Where(a=>a.league==league).OrderByDescending(a=>a.year).Take(8)){
                var row=ListItem(champs,a.year+" / "+(a.year+1)+" · "+ClubName(a.champion),(a.second!=null?"2e "+ClubName(a.second):"")+(a.third!=null?" · 3e "+ClubName(a.third):"")+(a.scorer!=null?"\nButeur : "+PlayerLabel(a.scorer)+" ("+a.scorerGoals+")":""),null,ToneBlue);row.pickingMode=PickingMode.Ignore;}
            if(!Career.Story.archive.Any(a=>a.league==league))Text(champs,"Les classements finaux sont archivés à chaque fin de saison.","muted");
        }
        void StoryCeremonies(VisualElement main,VisualElement aside)
        {
            var ceremonies=Career.Story.ceremonies.OrderByDescending(c=>c.year).ToList();var card=SectionCard(main,"Ballon d'Or mondial",name:"story-ceremonies");
            foreach(var c in ceremonies.Where(c=>c.ballon!=null).Take(8))ListItem(card,c.year+" / "+(c.year+1)+" · "+PlayerLabel(c.ballon.player),ClubName(c.ballon.club)+(c.ballonTop.Count>2?" · devant "+PlayerLabel(c.ballonTop[1].player)+" et "+PlayerLabel(c.ballonTop[2].player):""),()=>PlayerProfile(c.ballon.player),ToneViolet);
            if(ceremonies.Count==0)Text(card,"La première cérémonie a lieu à la fin de la saison.","muted");
            var latest=ceremonies.FirstOrDefault(c=>c.ballon!=null);if(latest!=null){string gala=Showcases.GalaKey(latest.year);Button(card,"Revoir la cérémonie "+Showcases.Season(latest.year),()=>ReplayShowcase(gala)).name="story-gala-replay";}
            var last=ceremonies.FirstOrDefault();if(last==null)return;var xi=SectionCard(aside,"Équipe type "+last.year+" / "+(last.year+1),name:"story-xi");
            foreach(var id in last.xi)ListItem(xi,PlayerLabel(id),ClubName(Database.Find(id)?.team??""),()=>PlayerProfile(id),null,PlayerLabel(id).Substring(0,1),Database.Find(id)?.team==Career.club?"Votre club":null,ToneLime);
            foreach(var (label,pick) in new[]{("Meilleur joueur",last.best),("Meilleur buteur",last.scorer),("Meilleur jeune",last.young)})if(pick!=null)KeyValue(xi,label,PlayerLabel(pick.player));
        }
        void StoryManager(VisualElement main,VisualElement aside,ClubRecordBook b)
        {
            var honours=Career.Story.managerHonours.OrderByDescending(h=>h.year).ToList();var card=SectionCard(main,"Palmarès de l'entraîneur",name:"story-manager");
            foreach(var h in honours)ListItem(card,Career.CompetitionName(Database,h.competition),h.year+" / "+(h.year+1)+" · "+ClubName(h.club),null,ToneLime,tag:"Titre",tagTone:ToneLime);
            if(honours.Count==0)Text(card,"Aucun titre avec vous sur le banc pour l'instant.","muted");
            var books=Career.world.clubHistory.books;var seasons=books.SelectMany(x=>x.seasons.Select(r=>new{club=x.club,r})).OrderByDescending(x=>x.r.year).ToList();
            var career=SectionCard(aside,"Parcours");KeyValue(career,"Saisons dirigées",seasons.Count.ToString());KeyValue(career,"Meilleur classement",seasons.Count==0?"—":seasons.OrderBy(x=>x.r.rank).First().r.rank+"e");
            foreach(var x in seasons.Take(5))KeyValue(career,x.r.year+" / "+(x.r.year+1)+" · "+ClubName(x.club),x.r.rank+"e");
            var intake=Career.Story.intakes.Where(i=>i.club==Career.club).OrderByDescending(i=>i.year).FirstOrDefault();
            if(intake!=null){var promo=SectionCard(aside,"Promotion "+intake.year+" du centre");foreach(var id in Career.IntakeHighlights(Database,intake,3))ListItem(promo,PlayerLabel(id),Database.Find(id).age+" ans",()=>PlayerProfile(id),null,PlayerLabel(id).Substring(0,1));}
        }
    }
}
