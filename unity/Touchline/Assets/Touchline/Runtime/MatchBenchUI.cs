using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        void MatchBench()
        {
            arena.Paused=true;var m=Career.match;var panel=Modal("Le banc de touche");panel.name="match-bench";panel.AddToClassList("match-bench");
            var summary=Text(panel,"","bench-summary");var available=m.actors.Where(a=>a.side==0&&!a.sentOff).OrderBy(a=>a.slot).ToArray();
            if(m.finished||available.Length==0){Text(panel,"Aucun changement possible dans cette rencontre.");return;}
            // Joueur le plus fatigué parmi ceux qui n’ont pas déjà un remplaçant préparé : un deuxième changement ne repasse pas par la liste.
            var replaced=m.pendingSubstitutions.Where(p=>p.side==0).Select(p=>p.outgoing).ToArray();int selection=System.Array.IndexOf(available,available.OrderBy(a=>replaced.Contains(a.id)?1:0).ThenBy(a=>a.fitness).First());
            var labels=available.Select(a=>Database.Find(a.id).name+" · "+Mathf.RoundToInt(a.fitness)+" % de condition"+(a.injured?" · blessé":"")).ToList();
            // L'adjoint propose en premier un joueur blessé, averti, fatigué ou adapté au score : le menu s'y place et un bouton l'explique.
            var advice=MatchAssistant.SubstitutionSuggestions(m,id=>Database.Find(id)?.name??id);
            if(advice.Count>0){int pick=System.Array.FindIndex(available,a=>a.id==advice[0].outgoing);if(pick>=0)selection=pick;}
            foreach(var tip in advice.Take(2)){var card=Card(panel,"bench-suggestion");Text(card,"L’ADJOINT","eyebrow");Text(card,tip.text);}
            var outgoing=new DropdownField("Joueur à remplacer",labels,selection){name="bench-outgoing"};panel.Add(outgoing);
            Text(panel,"Les joueurs sont triés selon leur aisance au poste. Un changement préparé attend le prochain arrêt de jeu.","muted");
            var list=Scroll(panel);list.name="bench-candidates";
            void Populate(){
                list.Clear();var target=available[outgoing.index];var role=m.homeTactic.withoutBall[target.slot].role;
                summary.text=(5-m.substitutions[0])+" remplacement(s) restant(s) · "+(3-m.homeWindows.Count)+" fenêtre(s) hors mi-temps";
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
            }
            outgoing.RegisterValueChangedCallback(_=>Populate());Populate();
            var actions=Row(panel,"bench-actions");Button(actions,"Revoir la tactique",()=>Navigate("Tactique"));Button(actions,m.halfTime?"Deuxième mi-temps":"Reprendre le match",()=>{CloseModal();if(m.halfTime)arena.Simulation.ResumeHalf();arena.Paused=false;}).AddToClassList("primary");
        }
    }
}
