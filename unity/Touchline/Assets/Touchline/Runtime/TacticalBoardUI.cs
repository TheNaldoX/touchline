using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        const int TacBenchPositions=3; // postes affichés sur une ligne de remplaçant
        string tacticalTab="Composition",benchSearch="";bool includeStarters,phasePitchVisible;
        string tacticalFeedback,tacticalFeedbackState;
        string[] lineupUndo;VisualElement tacticalPitch,tacticalField,benchList,dragGhost;ScrollView tacticsOuter;Vector2 dragPosition;IVisualElementScheduledItem dragScroll;readonly VisualElement[] tacticalTokens=new VisualElement[11];
        void PendingChanges(VisualElement parent)
        {
            var pending=Career.match?.pendingSubstitutions?.Where(p=>p.side==0).ToArray();if(pending==null||pending.Length==0)return;
            var panel=Card(parent,"pending-changes");panel.name="pending-changes";Text(panel,"Au prochain arrêt de jeu","section-title");
            Text(panel,"Ces changements restent annulables. Ils utiliseront une seule fenêtre s’ils entrent ensemble.","muted");
            foreach(var request in pending){var row=Row(panel);Text(row,Database.Find(request.outgoing).name+" → "+Database.Find(request.incoming).name);var cancel=Button(row,"Annuler",()=>{new MatchSimulation(Database,Career.match).CancelSubstitution(request.outgoing);SaveSoon();RefreshTactics();});cancel.name="cancel-sub-"+request.outgoing;}
        }
        void PopulateTacticalBench()
        {
            if(benchList==null)return;benchList.Clear();string role=Career.tactic.withoutBall[selectedSlot].role;
            var candidates=(Career.InNationalContext?Career.NationalSquadIds(Database).Select(Database.Find).Where(q=>q!=null):Database.Squad(Career.club)).Where(p=>p.id!=Lineup[selectedSlot]&&(includeStarters||!Lineup.Contains(p.id))&&DirectoryMatches(p.name,benchSearch.Trim())).OrderByDescending(p=>Career.LineupRestriction(Database,selectedSlot,p.id)==null).ThenByDescending(p=>p.Fit(role)).ThenByDescending(p=>p.rating*PlayerFitness(p)/100).ToList();
            var outgoing=Database.Find(Lineup[selectedSlot]);
            foreach(var p in candidates){var row=new VisualElement{name="bench-player-"+p.id};row.AddToClassList("bench-player");benchList.Add(row);
                // La note sert de poignée : la faire glisser sur un poste du terrain.
                var handle=new VisualElement{name="bench-drag-"+p.id,tooltip="Glisser vers un poste"};handle.AddToClassList("bench-handle");row.Add(handle);Text(handle,Mathf.RoundToInt(p.rating).ToString(),"bench-rating").pickingMode=PickingMode.Ignore;AttachTacticalDrag(handle,p.id,-1,false);
                var copy=new Button(()=>AssignFromTactics(selectedSlot,p.id)){name="select-bench-"+p.id,tooltip="Remplacer le joueur du poste sélectionné"};copy.AddToClassList("bench-copy");row.Add(copy);
                Text(copy,p.name,"bench-name");
                string restriction=Career.LineupRestriction(Database,selectedSlot,p.id);
                if(restriction!=null)Text(copy,restriction,"status-warning");
                else Text(copy,FrenchFootballPositions.CompactList((p.positions??new[]{p.position}).Take(TacBenchPositions).ToArray())+" · "+p.age+" ans · "+PlayerFitness(p).ToString("0")+" % · "+TacFamiliarity(p,role),"bench-detail");
                // Écart de note avec le joueur du poste : de quoi décider sans ouvrir la fiche.
                int diff=Mathf.RoundToInt(p.rating)-Mathf.RoundToInt(outgoing.rating);var delta=Text(row,diff==0?"=":(diff>0?"+":"")+diff,"bench-delta");delta.AddToClassList(diff>0?"bench-delta-up":diff<0?"bench-delta-down":"bench-delta-same");delta.tooltip="Écart de note avec "+outgoing.name;
                var button=Button(row,Lineup.Contains(p.id)?"Permuter":Career.match!=null&&Career.match.restart<=0&&!Career.match.halfTime?"Préparer":"Remplacer",()=>AssignFromTactics(selectedSlot,p.id));button.name="assign-"+p.id;button.AddToClassList("tac-assign");button.SetEnabled(restriction==null);handle.SetEnabled(restriction==null);copy.SetEnabled(restriction==null);foreach(var label in copy.Query<Label>().ToList())label.pickingMode=PickingMode.Ignore;
            }
            if(candidates.Count==0)Text(benchList,"Aucun joueur dans ce filtre.","muted");
        }
        void AssignFromTactics(int slot,string id)
        {
            if(Lineup[slot]==id)return;string error=Career.LineupRestriction(Database,slot,id);if(error!=null){Message(error);return;}
            void Apply(){try{string outgoing=Lineup[slot];bool swap=Lineup.Contains(id);var before=Career.match==null?(string[])Career.lineup.Clone():null;Career.AssignTacticalPlayer(Database,slot,id);selectedSlot=slot;bool pending=Career.match?.pendingSubstitutions?.Any(p=>p.incoming==id&&p.outgoing==outgoing)==true;
                string done=Database.Find(id).name+(pending?" entrera pour ":swap?" permute avec ":" remplace ")+Database.Find(outgoing).name+(pending?" au prochain arrêt de jeu.":".");
                if(before!=null){LineupChanged(before,done);return;}
                tacticalFeedback=done;tacticalFeedbackState=TacticalSelectionState();SaveSoon();RefreshTactics();
                // En match : un changement préparé s'annule, une permutation se refait à l'envers, une entrée immédiate est définitive (déjà confirmée).
                if(pending)ToastUndo(done,()=>{if(Career.match==null)return;new MatchSimulation(Database,Career.match).CancelSubstitution(outgoing);tacticalFeedback=null;SaveSoon();RefreshTactics();});
                else if(swap)ToastUndo(done,()=>{if(Career.match==null||Career.LineupRestriction(Database,slot,outgoing)!=null)return;Career.AssignTacticalPlayer(Database,slot,outgoing);tacticalFeedback=null;SaveSoon();RefreshTactics();});
                else Toast(done);
            }catch(Exception e){Message(FriendlyError(e));}}
            if(Career.match!=null&&!Lineup.Contains(id)&&(Career.match.halfTime||Career.match.restart>0))Confirm("Effectuer le remplacement ?",Database.Find(Lineup[slot]).name+" → "+Database.Find(id).name+". Le jeu est arrêté : ce changement sera immédiat et le joueur sorti ne pourra pas revenir.",Apply);else Apply();
        }
        int TacticalDropTarget(Vector2 point,int source)
        {
            int target=-1;float closest=float.MaxValue;for(int i=0;i<11;i++){if(i==source)continue;var bounds=tacticalTokens[i].worldBound;bounds.xMin-=12;bounds.xMax+=12;bounds.yMin-=12;bounds.yMax+=12;if(!bounds.Contains(point))continue;float d=Vector2.Distance(point,bounds.center);if(d<closest){target=i;closest=d;}}return target;
        }
        void ClearTacticalDrag(){dragScroll?.Pause();dragScroll=null;dragGhost?.RemoveFromHierarchy();dragGhost=null;foreach(var token in tacticalTokens)token?.RemoveFromClassList("drop-player");}
        string TacticalSelectionState()=>Career.club+"|"+string.Join(",",Lineup)+"|"+string.Join(",",Career.match?.pendingSubstitutions?.Select(p=>p.outgoing+">"+p.incoming).ToArray()??Array.Empty<string>());
        void AttachTacticalDrag(VisualElement handle,string id,int sourceSlot,bool movePosition)
        {
            Vector2 start=default;bool dragging=false;int pointer=-1;
            handle.RegisterCallback<PointerDownEvent>(e=>{if(e.button!=0||pointer>=0)return;pointer=e.pointerId;start=e.position;dragging=false;handle.CapturePointer(pointer);e.StopImmediatePropagation();},TrickleDown.TrickleDown);
            handle.RegisterCallback<PointerMoveEvent>(e=>{if(e.pointerId!=pointer||!handle.HasPointerCapture(pointer)||tacticalTab!="Composition"&&!movePosition)return;if(!dragging&&Vector2.Distance(start,e.position)<8)return;dragging=true;
                if(dragGhost==null){dragGhost=new Label(Database.Find(id).name){pickingMode=PickingMode.Ignore};dragGhost.AddToClassList("tactic-drag-ghost");root.Add(dragGhost);dragScroll=root.schedule.Execute(()=>{if(dragGhost==null||tacticsOuter==null)return;var bounds=tacticsOuter.worldBound;float delta=dragPosition.y<bounds.yMin+45?-9:dragPosition.y>bounds.yMax-45?9:0;tacticsOuter.scrollOffset+=Vector2.up*delta;}).Every(16);}dragPosition=e.position;var local=root.WorldToLocal(e.position);dragGhost.style.left=local.x-55;dragGhost.style.top=local.y-24;
                int target=movePosition?-1:TacticalDropTarget(e.position,sourceSlot);for(int i=0;i<11;i++)tacticalTokens[i].EnableInClassList("drop-player",i==target);e.StopImmediatePropagation();},TrickleDown.TrickleDown);
            handle.RegisterCallback<PointerUpEvent>(e=>{if(e.pointerId!=pointer)return;int captured=pointer;pointer=-1;if(handle.HasPointerCapture(captured))handle.ReleasePointer(captured);e.StopImmediatePropagation();bool moved=dragging;dragging=false;int target=moved?TacticalDropTarget(e.position,sourceSlot):-1;ClearTacticalDrag();
                if(!moved){if(sourceSlot>=0)SelectSlot(sourceSlot);return;}
                if(movePosition&&sourceSlot>=0&&tacticalField.worldBound.Contains(e.position)){var pos=tacticalField.WorldToLocal(e.position);var slots=tacticalTab=="Avec ballon"?Career.tactic.withBall:Career.tactic.withoutBall;slots[sourceSlot].x=Mathf.Clamp(pos.x/tacticalField.resolvedStyle.width*100,8,92);slots[sourceSlot].y=Mathf.Clamp(100-pos.y/tacticalField.resolvedStyle.height*100,6,92);SaveSoon();RefreshTactics();}
                else if(tacticalTab=="Composition"&&target>=0)AssignFromTactics(target,id);
            },TrickleDown.TrickleDown);
            handle.RegisterCallback<PointerCancelEvent>(e=>{if(e.pointerId!=pointer)return;pointer=-1;dragging=false;if(handle.HasPointerCapture(e.pointerId))handle.ReleasePointer(e.pointerId);ClearTacticalDrag();});
            handle.RegisterCallback<PointerCaptureOutEvent>(e=>{if(pointer<0)return;pointer=-1;dragging=false;ClearTacticalDrag();});
            handle.RegisterCallback<DetachFromPanelEvent>(_=>ClearTacticalDrag());
        }
        void InstructionChoice(VisualElement parent,string title,string[] labels,float value,Action<float> apply,string explanation)
        {
            var card=Card(parent,"instruction-card");Text(card,title,"section-title");var options=Row(card,"instruction-options");int selected=Mathf.RoundToInt(value*4);for(int i=0;i<labels.Length;i++){int index=i;var b=Button(options,labels[i],()=>{apply(index/4f);SaveSoon();var buttons=options.Query<Button>().ToList();for(int j=0;j<buttons.Count;j++)buttons[j].EnableInClassList("active",j==index);});if(i==selected)b.AddToClassList("active");}Text(card,explanation,"muted");
        }
    }
}
