using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Avant-match en un seul écran : adversaire, causerie, onze ; « Coup d'envoi » en barre fixe.
    // Le générique et le programme restent disponibles par « Entrer sur le terrain ».
    public sealed partial class TouchlineApp
    {
        string lobbyFixture,lobbyTalk;bool lobbyKickoff;
        void UseMatchDayStyles(){var sheet=Resources.Load<StyleSheet>("UI/MatchDay");if(sheet!=null&&!root.styleSheets.Contains(sheet))root.styleSheets.Add(sheet);}
        // Feuille à droite (en bas sur écran étroit) : le terrain reste visible.
        void MatchSideSheet(VisualElement panel){modal.AddToClassList("md-side-backdrop");panel.AddToClassList("md-side");}
        void LobbyStart(bool direct){lobbyKickoff=direct;RunDecision(()=>StartCareerMatch(false));if(!matchLoading)lobbyKickoff=false;}
        // La causerie choisie avant la création du match lui est appliquée avant le coup d'envoi.
        void ApplyLobbyTalk()
        {
            if(lobbyTalk==null||lobbyFixture!=Career.world.activeFixture)return;
            try{lastTalkReactions=Career.GiveTeamTalk(Database,lobbyTalk,null);lastTalkError=null;}catch(Exception e){Debug.LogWarning("Causerie non appliquée : "+e.Message);}
            lobbyTalk=null;
        }
        void ProfessionalMatchLobby()
        {
            UseMatchDayStyles();var f=Career.NextFixture();
            if(f==null){KitEmpty(content,"Aucun match restant","Continuez jusqu’à la nouvelle saison.");return;}
            if(lobbyFixture!=f.id){lobbyFixture=f.id;lobbyTalk=null;}
            bool home=f.home==Career.club;string opponentClub=home?f.away:f.home;
            bool employed=Career.world.managerStatus=="employed",banned=Career.life.managerBanUntil>Career.life.day;
            bool today=employed&&f.day<=Career.life.day&&Career.life.day>=Career.life.nextFixture;
            var (body,actions)=KitScreen(content,"match-lobby");actions.AddToClassList("md-lobby-actions");
            var head=Card(body,"md-card");head.name="lobby-fixture";
            Text(head,Career.CompetitionName(Database,f.league).ToUpper(French)+" · "+(today?"AUJOURD’HUI":"DANS "+Math.Max(1,f.day-Career.life.day)+" JOUR(S)"),"eyebrow");
            Text(head,ClubName(f.home)+" – "+ClubName(f.away),"md-fixture");
            Text(head,FixtureDay(f)+" · "+(f.venue??"Stade de "+ClubName(f.home))+" · "+(home?"Domicile":"Extérieur"),"muted");
            var unavailable=Career.lineup.Where(id=>!Career.Available(id)).Select(id=>Database.Find(id).name).ToArray();
            if(unavailable.Length>0)Text(body,"À remplacer : "+string.Join(", ",unavailable)+". L’adjoint complétera le onze si vous lancez directement.","notice");
            if(banned)Text(body,"Vous êtes suspendu : déléguez cette rencontre à l’adjoint.","notice");
            var (left,right)=KitMasterDetail(body,"match-lobby-panes");left.parent.AddToClassList("md-lobby-panes");var second=right??left;
            LobbyOpponent(left,f,opponentClub,!home);
            if(employed)LobbyTalk(second);
            LobbyLineup(second);
            var composition=Button(actions,"Composition",()=>Navigate("Tactique"));composition.name="lobby-lineup-open";
            Button(actions,"Conférence",()=>Navigate("Presse")).name="lobby-press";
            var delegated=Button(actions,"Déléguer à l’adjoint",()=>RunDecision(()=>StartCareerMatch(true)));delegated.name="match-delegate";delegated.SetEnabled(today);
            var quick=Button(actions,"Match rapide",()=>RunDecision(()=>StartCareerMatch(true,true)));quick.name="match-quick";quick.SetEnabled(today);
            var enter=Button(actions,"Entrer sur le terrain",()=>LobbyStart(false));enter.name="match-enter";enter.tooltip="Avec le générique et le programme d’avant-match";enter.SetEnabled(today&&!banned);
            var kickoff=Button(actions,"Coup d’envoi",()=>LobbyStart(true));kickoff.name="match-kickoff";kickoff.AddToClassList("primary");kickoff.SetEnabled(today&&!banned);
        }
        void LobbyOpponent(VisualElement parent,Fixture f,string club,bool opponentAtHome)
        {
            var card=Card(parent,"md-card");card.name="lobby-opponent";
            Text(card,"ADVERSAIRE","eyebrow");Text(card,ClubName(club),"section-title");
            var form=CalendarForm(club);if(form.Length>0){var row=Row(card,"calendar-form");FormChips(row,form);Text(row,FormGuide.Summary(form),"muted");}
            var report=Career.BuildOppositionReport(Database,f);
            if(report!=null){
                Text(card,report.formation+" · "+report.style+" · rapport "+report.Reliability.ToLower(French),"muted");
                foreach(var p in report.keyPlayers.Take(3))Text(card,"Danger : "+p.name+" · "+p.note,"md-line");
                foreach(var line in report.strengths)Text(card,"Point fort : "+line,"md-line");
                foreach(var line in report.weaknesses)Text(card,"Point faible : "+line,"md-line");
                foreach(var a in report.advice){var advice=a;Text(card,advice.text,"muted");
                    bool applied=Mathf.Approximately(MatchInstructionShortcuts.Read(Career.tactic,advice.instruction),MatchInstructionShortcuts.Value(advice.level));
                    var apply=Button(card,(applied?"Appliquée : ":"Appliquer : ")+advice.Label,()=>RunDecision(()=>Career.ApplyReportAdvice(advice)));apply.name="report-apply-"+advice.instruction;apply.SetEnabled(!applied);}
            }
            Text(card,"Adjoint : "+Career.StaffAdvice(Database),"muted");
        }
        void LobbyTalk(VisualElement parent)
        {
            var card=Card(parent,"md-card");card.name="lobby-talk";Text(card,"CAUSERIE","eyebrow");
            var grid=Row(card,"md-chips");var hint=Text(card,"","muted");
            void Mark(){foreach(var b in grid.Query<Button>().ToList())b.EnableInClassList("active",b.name=="lobby-talk-"+lobbyTalk);hint.text=lobbyTalk==null?"Facultative : elle sera dite au groupe avant le coup d’envoi.":TeamTalks.Hint(lobbyTalk);}
            foreach(var tone in TeamTalks.Tones){string chosen=tone;var b=Button(grid,TeamTalks.Label(tone),()=>{lobbyTalk=lobbyTalk==chosen?null:chosen;Mark();});b.name="lobby-talk-"+tone;}
            Mark();
        }
        void LobbyLineup(VisualElement parent)
        {
            var card=Card(parent,"md-card");card.name="lobby-eleven";Text(card,"NOTRE ONZE · "+Career.tactic.formation,"eyebrow");
            var grid=Row(card,"md-eleven");
            for(int i=0;i<Career.lineup.Length;i++){var p=Database.Find(Career.lineup[i]);if(p==null)continue;string id=p.id;
                var life=Career.life.players.FirstOrDefault(x=>x.id==id);bool ok=Career.Available(id);
                var b=Button(grid,FrenchFootballPositions.Short(Career.tactic.withoutBall[i].role)+"  "+MatchPlayerLabels.Surname(p.name,p.nationality)+"\n"+(!ok?"Indisponible":Mathf.RoundToInt(life?.fitness??p.fitness)+" %"),()=>PlayerProfile(id));
                b.name="lobby-player-"+i;b.tooltip=p.name;b.EnableInClassList("md-alert",!ok);}
        }
    }
}
