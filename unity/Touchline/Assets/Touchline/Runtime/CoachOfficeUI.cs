using System;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Bureau du coach (Vestiaire > Bureau) : une du journal local, téléphone, dossiers de vie, agenda, propriétaire,
    // sondage des supporteurs, pronostics des consultants. Logique dans Core/Management/CoachOffice.cs.
    public sealed partial class TouchlineApp
    {
        const int OfficeAgendaDays=7,OfficeHistoryShown=5;

        static string OfficeToneFor(string tone)=>tone=="lime"?ToneLime:tone=="red"?ToneRed:tone=="orange"?ToneOrange:tone=="blue"?ToneBlue:ToneNeutral;
        static string OfficeDate(int day)=>Touchline.Core.Career.Epoch.AddDays(day).ToString("ddd dd MMM",French);

        // Carte de l'accueil : une du journal, appels en attente, prochain rendez-vous.
        void HomeOffice(VisualElement grid)
        {
            if(Career.world==null||Career.life==null||Career.world.managerStatus!="employed")return;
            var card=SectionCard(grid,"Bureau du coach","Ouvrir",()=>{lockerTab="Bureau";Navigate("Vestiaire");},"manager-office");
            var front=Career.LocalFront(Database);
            ListItem(card,front.headline,front.paper+" · "+front.kicker,()=>{lockerTab="Bureau";Navigate("Vestiaire");},OfficeToneFor(front.tone),null,null,null,"manager-office-front");
            int open=Career.OpenStories().Count(e=>OfficeRules.Handles(e.kind));
            ListItem(card,open>0?open+" dossier(s) au bureau":"Téléphone silencieux",open>0?"Appels, vie du groupe, supporteurs":"Aucun appel en attente",()=>{lockerTab="Bureau";Navigate("Vestiaire");},open>0?ToneOrange:ToneNeutral,null,open>0?"À TRAITER":null,open>0?ToneOrange:null,"manager-office-phone");
            var next=Career.OfficeAgenda(Database,OfficeAgendaDays).FirstOrDefault();
            if(next!=null)ListItem(card,next.label,OfficeDate(next.day),null,ToneBlue);
        }

        void OfficeStoryCard(VisualElement parent,StoryEvent e)
        {
            var card=Card(parent);card.name="office-"+e.kind;var head=Row(card);Text(head,e.title,"section-title");Text(head,"avant le "+OfficeDate(e.due),"footnote");
            if(!string.IsNullOrEmpty(e.rival))Text(card,(OfficeRules.IsCall(e.kind)?"Appel de ":"De ")+e.rival,"eyebrow");
            Text(card,e.text,"body-text");var row=Row(card,"inbox-thread-actions");row.style.flexWrap=Wrap.Wrap;
            foreach(var option in StoryRules.Options(e.kind)){var key=option.key;var storyId=e.id;var b=Button(row,option.label,()=>RunDecision(()=>Career.ResolveStory(Database,storyId,key)));b.name="office-"+e.kind+"-"+key;if(key==e.options[0])b.AddToClassList("primary");}
        }

        void CoachOfficePage(VisualElement s)
        {
            var o=Career.EnsureOffice();var db=Database;bool employed=Career.world.managerStatus=="employed";
            // Une du journal local
            var front=Career.LocalFront(db);var paper=SectionCard(s,front.paper,null,null,"office-front");
            Badge(paper,front.kicker,OfficeToneFor(front.tone));Text(paper,front.headline,"section-title");Text(paper,front.body,"muted");
            // Téléphone et dossiers
            var open=Career.OpenStories().Where(e=>OfficeRules.Handles(e.kind)).OrderBy(e=>e.due).ToList();
            var phone=SectionCard(s,"Téléphone et dossiers",null,null,"office-phone");
            if(open.Count==0)Text(phone,"Le téléphone est silencieux. Agents, président et journalistes appellent après les gros événements.","empty-state");
            foreach(var e in open)OfficeStoryCard(phone,e);
            if(o.calls.Count>0){
                Heading(s,"Derniers appels");
                foreach(var call in Enumerable.Reverse(o.calls).Take(OfficeHistoryShown)){
                    var label=StoryRules.Options(call.kind??"").FirstOrDefault(x=>x.key==call.choice)?.label??call.choice;
                    ListItem(s,call.subject,call.role+" · "+OfficeDate(call.day)+" · "+(call.expired?"sans réponse":label),null,call.expired?ToneOrange:ToneBlue);
                }
            }
            // Agenda
            var agenda=Career.OfficeAgenda(db,OfficeAgendaDays);var ag=SectionCard(s,"Agenda de la semaine",null,null,"office-agenda");
            if(agenda.Count==0)Text(ag,"Rien de prévu ces sept prochains jours.","empty-state");
            foreach(var a in agenda.Take(10))ListItem(ag,a.label,OfficeDate(a.day),null,a.kind=="match"?ToneLime:a.kind=="dossier"?ToneOrange:a.kind=="contrat"?ToneRed:ToneBlue);
            // Propriétaire, capitaine, supporteurs
            var club=SectionCard(s,"Club et supporteurs",null,null,"office-club");var tiles=Row(club,"tl-tiles");
            Tile(tiles,"PROPRIÉTAIRE",string.IsNullOrEmpty(o.ownerName)?"Actuel":o.ownerName,o.ownerStage==2?"Projet "+OfficeRules.AmbitionLabel(o.ownerAmbition).ToLowerInvariant():o.ownerStage==1?"Rumeur de rachat":"Aucun changement en vue",null,o.ownerStage==1);
            var cap=Career.TeamCaptain(db);Tile(tiles,"CAPITAINE",cap==null?"—":db.Find(cap)?.name??"—",cap==null?"":"Confiance "+Mathf.RoundToInt(Career.Person(cap).trust)+" / 100");
            Tile(tiles,"SUPPORTEURS",Mathf.RoundToInt(Career.world.supporterTrust)+" / 100",Career.world.supporterTrust<OfficeRules.ProtestTrust?"Risque de banderoles":"Climat calme",null,Career.world.supporterTrust<OfficeRules.ProtestTrust);
            if(o.surveys.Count>0){
                var sv=o.surveys.Last();var card=SectionCard(s,"Sondage des supporteurs · "+OfficeDate(sv.day),null,null,"office-survey");
                Meter(card,"Confiance dans le coach",sv.coach/100f,Mathf.RoundToInt(sv.coach)+" %",sv.coach<40?ToneOrange:ToneLime);
                Meter(card,"Ambition du projet",sv.ambition/100f,Mathf.RoundToInt(sv.ambition)+" %",ToneBlue);
                Meter(card,"Ambiance au stade",sv.atmosphere/100f,Mathf.RoundToInt(sv.atmosphere)+" %",sv.atmosphere<40?ToneOrange:ToneLime);
                if(sv.owner>=0)Meter(card,"Confiance dans le propriétaire",sv.owner/100f,Mathf.RoundToInt(sv.owner)+" %",ToneViolet);
                for(int i=0;sv.groupNames!=null&&i<sv.groupNames.Length&&i<sv.groupMoods.Length;i++)Meter(card,sv.groupNames[i],sv.groupMoods[i]/100f,Mathf.RoundToInt(sv.groupMoods[i])+" / 100",sv.groupMoods[i]<40?ToneOrange:ToneNeutral);
            }
            // Consultants
            var pron=SectionCard(s,"Les consultants",null,null,"office-consultants");var next=Career.NextFixture();var picks=next==null?null:Career.PicksFor(next.id);
            if(picks!=null&&picks.Count>0){Text(pron,"Pronostics pour "+OfficeDate(next.day)+" (score du club en premier)","muted");foreach(var p in picks){var c=OfficeRules.Consultants.FirstOrDefault(x=>x.name==p.consultant);ListItem(pron,p.consultant+" : "+p.own+"–"+p.other,c?.outlet,null,ToneBlue);}}
            else Text(pron,"Les consultants se prononcent avant les gros matchs : derbys, coupes, adversaires plus forts.","empty-state");
            foreach(var t in o.tally.OrderByDescending(x=>x.total==0?0:x.right/(float)x.total))Meter(pron,t.consultant,t.total==0?0:t.right/(float)t.total,t.right+" / "+t.total+" bons résultats · "+t.exact+" score(s) exact(s)",ToneBlue);
        }
    }
}
