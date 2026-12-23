using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        // Feuille latérale : toucher le joueur à sortir (déjà proposé), puis « Faire entrer ».
        void MatchBench()
        {
            UseMatchDayStyles();arena.Paused=true;var m=Career.match;var panel=Modal("Le banc de touche");panel.name="match-bench";panel.AddToClassList("match-bench");MatchSideSheet(panel);
            var summary=Text(panel,"","bench-summary");var available=m.actors.Where(a=>a.side==0&&!a.sentOff).OrderBy(a=>a.slot).ToArray();
            if(m.finished||available.Length==0){Text(panel,"Aucun changement possible dans cette rencontre.");return;}
            // Joueur le plus fatigué parmi ceux qui n’ont pas déjà un remplaçant préparé : un deuxième changement ne repasse pas par la liste.
            var replaced=m.pendingSubstitutions.Where(p=>p.side==0).Select(p=>p.outgoing).ToArray();int selection=System.Array.IndexOf(available,available.OrderBy(a=>replaced.Contains(a.id)?1:0).ThenBy(a=>a.fitness).First());
            // L'adjoint propose en premier un joueur blessé, averti, fatigué ou adapté au score.
            var advice=MatchAssistant.SubstitutionSuggestions(m,id=>Database.Find(id)?.name??id);
            if(advice.Count>0){int pick=System.Array.FindIndex(available,a=>a.id==advice[0].outgoing);if(pick>=0)selection=pick;}
            // Grand écran : joueurs à sortir et remplaçants côte à côte, la liste garde toute la hauteur.
            var columns=new VisualElement();columns.AddToClassList("bench-columns");panel.Add(columns);
            var side=new VisualElement();side.AddToClassList("bench-side");columns.Add(side);
            var outgoing=Scroll(side);outgoing.name="bench-outgoing-scroll";outgoing.AddToClassList("bench-outgoing-scroll");
            var grid=Row(outgoing,"md-outgoing");grid.name="bench-outgoing";
            var list=Scroll(columns);list.name="bench-candidates";
            void Populate(){
                list.Clear();var target=available[selection];var role=m.homeTactic.withoutBall[target.slot].role;
                foreach(var chip in grid.Query<Button>().ToList())chip.EnableInClassList("active",chip.name=="bench-out-"+target.id);
                summary.text="Sort : "+Database.Find(target.id).name+" · "+(5-m.substitutions[0])+" remplacement(s) · "+(3-m.homeWindows.Count)+" fenêtre(s)";
                foreach(var pending in m.pendingSubstitutions.Where(p=>p.side==0).ToArray()){
                    var row=Row(list,"bench-pending");Text(row,Database.Find(pending.incoming).name+" pour "+Database.Find(pending.outgoing).name,"muted");Button(row,"Annuler",()=>{arena.Simulation.CancelSubstitution(pending.outgoing);SaveSoon();Populate();UpdatePendingBanner();}).name="bench-cancel";
                }
                var candidates=(m.homeSquad.Count>0?m.homeSquad.Select(Database.Find).Where(p=>p!=null):Database.Squad(Career.club)).Where(p=>!m.actors.Any(a=>a.side==0&&a.id==p.id)).Where(p=>!m.used.Contains(p.id)).OrderByDescending(p=>p.Fit(role)).ThenByDescending(p=>p.fitness).ToArray();
                foreach(var player in candidates){
                    var row=Card(list,"bench-candidate");var copy=new VisualElement();copy.AddToClassList("bench-copy");row.Add(copy);Text(copy,player.name,"section-title");float fit=player.Fit(role);
                    Text(copy,FrenchFootballPositions.Label(player.position)+" · "+Mathf.RoundToInt(player.fitness)+" % · "+(player.Familiarity(role)!='\0'?"Poste : "+Core.PositionFamiliarity.Label(player.Familiarity(role)).ToLower(System.Globalization.CultureInfo.GetCultureInfo("fr-FR")):fit>=.8f?"Adaptation possible":"Poste inhabituel"),"muted");
                    string restriction=Career.LineupRestriction(Database,target.slot,player.id);if(Career.life.managerBanUntil>Career.life.day)restriction="Vous êtes suspendu : la gestion revient à votre staff.";
                    if(restriction!=null)Text(copy,restriction,"bench-unavailable");
                    var choose=Button(row,"Faire entrer",()=>{try{Career.AssignTacticalPlayer(Database,target.slot,player.id);SaveSoon();CloseModal();MatchBench();UpdatePendingBanner();}catch(System.Exception e){Message(FriendlyError(e));}});choose.name="bench-enter-"+player.id;choose.SetEnabled(restriction==null);
                }
                if(candidates.Length==0)Text(list,"Aucun autre joueur disponible sur le banc.","empty-state");
                foreach(var tip in advice.Take(2)){var card=Card(list,"bench-suggestion");Text(card,"L’ADJOINT","eyebrow");Text(card,tip.text);}
                Text(list,"Les joueurs sont triés selon leur aisance au poste. Un changement préparé attend le prochain arrêt de jeu.","muted");
            }
            for(int i=0;i<available.Length;i++){int index=i;var actor=available[i];var p=Database.Find(actor.id);
                var chip=Button(grid,MatchPlayerLabels.Surname(p.name,p.nationality)+"\n"+Mathf.RoundToInt(actor.fitness)+" %"+(actor.injured?" · blessé":replaced.Contains(actor.id)?" · prévu":""),()=>{selection=index;Populate();list.scrollOffset=Vector2.zero;});
                chip.name="bench-out-"+actor.id;chip.tooltip=p.name;chip.EnableInClassList("md-alert",actor.injured||actor.fitness<65);}
            Populate();
            // Grand écran : les actions restent sous les joueurs à sortir, la liste descend jusqu’en bas.
            var actions=Row(root.ClassListContains("narrow")?panel:side,"bench-actions");Button(actions,"Revoir la tactique",()=>Navigate("Tactique"));Button(actions,m.halfTime?"Deuxième mi-temps":"Reprendre le match",()=>{CloseModal();if(m.halfTime)arena.Simulation.ResumeHalf();arena.Paused=false;}).AddToClassList("primary");
        }
    }
}
