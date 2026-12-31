using System;
using UnityEngine.UIElements;

namespace Touchline
{
    // Briques du système de design (styles : Resources/UI/Kit.uss ; mode d'emploi : docs/UI_REFONTE.md).
    // Déjà fournis ailleurs et repris tels quels : SectionCard, ListItem, Badge, TabStrip, Meter, KeyValue (InterfaceKit.cs).
    public sealed partial class TouchlineApp
    {
        static Button KitIconButton(VisualElement parent,string icon,Action action,string name,string tooltip)
        {
            var b=Button(parent,"",action);b.name=name;b.tooltip=tooltip;b.AddToClassList("kit-icon-button");b.Add(new KitIcon(icon));return b;
        }
        static Label KitCount(VisualElement parent,int count,string cls="kit-count")
        {
            var badge=Text(parent,count>99?"99+":count.ToString(),cls);badge.AddToClassList("manager-nav-badge");badge.pickingMode=PickingMode.Ignore;badge.style.display=count>0?DisplayStyle.Flex:DisplayStyle.None;return badge;
        }
        // Zone qui occupe la place restante, avec une barre d'actions toujours visible dessous (jamais coupée en bas).
        static (ScrollView body,VisualElement actions) KitScreen(VisualElement parent,string name)
        {
            var page=new VisualElement{name=name};page.AddToClassList("kit-screen");parent.Add(page);
            var body=Scroll(page);body.name=name+"-body";body.AddToClassList("kit-screen-body");
            var actions=new VisualElement{name=name+"-actions"};actions.AddToClassList("kit-action-bar");page.Add(actions);return (body,actions);
        }
        // Maître-détail : liste à gauche et détail à droite si la place le permet, sinon `detail` est nul et la fiche s'ouvre en fenêtre.
        (VisualElement list,VisualElement detail) KitMasterDetail(VisualElement parent,string name)
        {
            var row=new VisualElement{name=name};row.AddToClassList("kit-panes");parent.Add(row);
            var list=new VisualElement();list.AddToClassList("kit-pane-list");row.Add(list);if(!shellPlan.twoPane)return (list,null);
            var detail=new VisualElement{name=name+"-detail"};detail.AddToClassList("kit-pane-detail");row.Add(detail);return (list,detail);
        }
        // État vide : ce qui manque, et le geste qui le remplit.
        static VisualElement KitEmpty(VisualElement parent,string title,string text,string action=null,Action open=null)
        {
            var box=new VisualElement();box.AddToClassList("kit-empty");parent.Add(box);Text(box,title,"kit-empty-title");Text(box,text,"kit-empty-text");
            if(action!=null&&open!=null)Button(box,action,open).AddToClassList("primary");return box;
        }
        // Tâche de « À faire aujourd'hui » : une touche mène à l'endroit exact où décider.
        static Button KitTask(VisualElement parent,string title,string detail,bool urgent,string tone,Action open,string name)
        {
            var b=ListItem(parent,title,detail,open,tone,name:name);b.AddToClassList("kit-task");b.EnableInClassList("kit-task-urgent",urgent);return b;
        }
        // Action réversible faite tout de suite, sans fenêtre de confirmation : bandeau avec « Annuler ».
        static long UndoDurationMs=6000;   // ms ; allongé par le harnais de film, dont une image peut prendre plusieurs secondes
        void ToastUndo(string text,Action undo)
        {
            root.Q("kit-undo")?.RemoveFromHierarchy();var bar=new VisualElement{name="kit-undo"};bar.AddToClassList("kit-undo");root.Add(bar);Text(bar,text,"kit-undo-text");
            Button(bar,"Annuler",()=>{bar.RemoveFromHierarchy();undo();}).name="kit-undo-action";
            bar.schedule.Execute(()=>bar.RemoveFromHierarchy()).StartingIn(UndoDurationMs);
        }
    }
}
