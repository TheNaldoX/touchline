using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Liste de joueurs et volet détail de la Formation et des Équipes : les lignes et le volet sont ceux de l'Effectif.
    // Déplié : un toucher sélectionne, un second ouvre la fiche. Plié : le volet s'ouvre en fenêtre.
    public sealed partial class TouchlineApp
    {
        readonly Dictionary<string,string> rosterSelected=new Dictionary<string,string>();

        // Renvoie la fonction qui (re)remplit la liste ; `top` revient au début après un filtre ou un nouvel ordre.
        Action<List<PlayerData>,bool> PlayerRoster(VisualElement parent,string name,string rowPrefix,Func<PlayerData,string> status,Action<VisualElement,PlayerData> detail,string emptyText)
        {
            UseSquadStyles();portraits??=gameObject.AddComponent<PortraitStore>();
            var empty=new VisualElement{name=name+"-empty"};empty.AddToClassList("empty-card");Text(empty,emptyText,"empty-state");parent.Add(empty);
            var split=Row(parent,"squad-split");bool twoPane=SquadSplit;split.EnableInClassList("squad-split-on",twoPane);split.style.flexGrow=1;
            var list=new ListView{name=name,fixedItemHeight=SquadRowHeight,selectionType=SelectionType.None,virtualizationMethod=CollectionVirtualizationMethod.FixedHeight};list.AddToClassList("squad-list");split.Add(list);
            list.Q<ScrollView>().name=name+"-scroll";
            VisualElement pane=null;if(twoPane){pane=new VisualElement{name=name+"-detail"};pane.AddToClassList("squad-detail");pane.AddToClassList("sq-detail");split.Add(pane);}
            var visible=new List<PlayerData>();
            string Selected()=>rosterSelected.TryGetValue(name,out var id)?id:null;
            void ShowDetail(){var p=visible.FirstOrDefault(x=>x.id==Selected());if(pane!=null&&p!=null)detail(pane,p);}
            void Tap(string id)
            {
                if(!twoPane){PlayerSheet(name,id,detail,list.RefreshItems);return;}
                if(Selected()==id){ProfileFromList(visible.Select(x=>x.id),id);return;}
                rosterSelected[name]=id;ShowDetail();list.RefreshItems();
            }
            list.makeItem=()=>new SquadPlayerRow(this);
            list.bindItem=(element,index)=>{
                var row=(SquadPlayerRow)element;var p=visible[index];BindSquadRow(row,p,index);
                row.name=rowPrefix+p.id;row.tap=Tap;row.open.style.display=DisplayStyle.None;row.status.text=status(p);
                row.EnableInClassList("squad-selected",twoPane&&p.id==Selected());row.EnableInClassList("squad-warning",p.unavailableDays>0||PlayerFitness(p)<PlayerListView.RestBelowFitness);
            };
            list.unbindItem=(element,index)=>((SquadPlayerRow)element).Release();
            return (players,top)=>{
                squadSelect=_=>{ShowDetail();list.RefreshItems();}; // étoile : ToggleFavouriteUI met à jour cette liste
                bool same=list.itemsSource!=null&&visible.Select(p=>p.id).SequenceEqual(players.Select(p=>p.id));
                visible=players;empty.style.display=players.Count==0?DisplayStyle.Flex:DisplayStyle.None;split.style.display=players.Count==0?DisplayStyle.None:DisplayStyle.Flex;
                if(top)ListToTop(list);
                if(players.Count>0&&!players.Any(p=>p.id==Selected()))rosterSelected[name]=players[0].id;
                if(same)list.RefreshItems();else{list.itemsSource=players;list.Rebuild();} // même liste : la position reste
                ShowDetail();
            };
        }
        // Fenêtre du volet en écran plié (même contenu et mêmes noms qu'en déplié).
        void PlayerSheet(string name,string id,Action<VisualElement,PlayerData> detail,Action refreshList)
        {
            var p=Database.Find(id);if(p==null)return;UseSquadStyles();rosterSelected[name]=id;
            var panel=Modal("Joueur");panel.name=name+"-sheet";panel.AddToClassList("mk-sheet");panel.AddToClassList("ac-sheet");
            var pane=new VisualElement{name=name+"-detail"};pane.AddToClassList("kit-screen");panel.Add(pane);detail(pane,p);
            squadSelect=_=>{if(pane.panel!=null)detail(pane,p);refreshList();};
        }
        // Changement d'équipe (réversible) : fait tout de suite, avec « Annuler ».
        void MoveDepthWithUndo(PlayerData p,string target)
        {
            var from=Career.DepthTeamOf(Database,p.id);bool done=false;
            RunDecision(()=>{Career.MoveToDepthTeam(Database,p.id,target);done=true;});
            if(done)ToastUndo(p.name+" : "+DepthTeams.Label(from)+" → "+DepthTeams.Label(target),()=>RunDecision(()=>Career.MoveToDepthTeam(Database,p.id,from)));
        }
        void DepthMoveButton(VisualElement parent,PlayerData p,string target)
        {
            var b=Button(parent,"→ "+DepthTeams.Label(target),()=>MoveDepthWithUndo(p,target));b.name="teams-move-"+target+"-"+p.id;
            string issue=Career.DepthMoveIssue(Database,p.id,target);if(issue!=null){b.tooltip=issue;b.AddToClassList("disabled-look");}
        }
    }
}
