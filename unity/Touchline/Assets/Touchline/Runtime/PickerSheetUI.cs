using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Liste de choix sombre et lisible (feuille du bas en écran étroit, carte centrée sinon) qui remplace le menu natif blanc
    // des DropdownField : libellés complets sur plusieurs lignes si besoin, jamais de défilement horizontal, cibles de 52 px.
    // Installé une fois sur la racine : tout DropdownField du jeu, présent ou futur, ouvre cette liste (aucun site d'appel à modifier).
    public sealed partial class TouchlineApp
    {
        VisualElement pickerSheet;
        void InstallPickerSheet()
        {
            var sheet=Resources.Load<StyleSheet>("UI/TouchlinePicker");if(sheet!=null)root.styleSheets.Add(sheet);var ergo=Resources.Load<StyleSheet>("UI/TouchlineErgo");if(ergo!=null)root.styleSheets.Add(ergo);
            root.RegisterCallback<PointerDownEvent>(e=>InterceptPicker(e,e.target),TrickleDown.TrickleDown);
            root.RegisterCallback<MouseDownEvent>(e=>InterceptPicker(e,e.target),TrickleDown.TrickleDown);
            root.RegisterCallback<ClickEvent>(e=>InterceptPicker(e,e.target),TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(e=>InterceptPicker(e,e.target),TrickleDown.TrickleDown);
        }
        static DropdownField DropdownOf(IEventHandler target)=>target is VisualElement v?(v as DropdownField)??v.GetFirstAncestorOfType<DropdownField>():null;
        void InterceptPicker(EventBase e,IEventHandler target)
        {
            var field=DropdownOf(target);if(field==null||!field.enabledInHierarchy)return;
            e.StopImmediatePropagation();
            if(e is PointerDownEvent||e is NavigationSubmitEvent)OpenPickerSheet(field);
        }
        void ClosePickerSheet(){pickerSheet?.RemoveFromHierarchy();pickerSheet=null;}
        public bool PickerOpen=>pickerSheet!=null&&pickerSheet.parent==root;
        void OpenPickerSheet(DropdownField field)
        {
            if(PickerOpen||field.choices==null)return;
            var back=new VisualElement{name="pick-backdrop"};back.AddToClassList("pick-backdrop");
            bool bottom=root.worldBound.width<600||root.worldBound.height>root.worldBound.width;back.EnableInClassList("pick-bottom",bottom);
            var panel=new VisualElement{name="pick-sheet"};panel.AddToClassList("pick-sheet");back.Add(panel);
            var title=!string.IsNullOrWhiteSpace(field.label)?field.label.Trim():!string.IsNullOrWhiteSpace(field.tooltip)?field.tooltip:"Choisir";Text(panel,title,"pick-title");
            var list=Scroll(panel);list.name="pick-list";list.AddToClassList("pick-list");list.mode=ScrollViewMode.Vertical;
            var items=field.choices.ToList();Button selected=null;
            for(int i=0;i<items.Count;i++){int index=i;var b=new Button(()=>{ClosePickerSheet();field.index=index;}){text=field.formatListItemCallback!=null?field.formatListItemCallback(items[i]):items[i]};b.AddToClassList("pick-item");b.name="pick-item-"+i;
                bool current=i==field.index;b.EnableInClassList("active",current);if(current)selected=b;list.Add(b);}
            var cancel=new Button(ClosePickerSheet){text="Annuler",name="pick-cancel"};cancel.AddToClassList("pick-cancel");panel.Add(cancel);
            back.RegisterCallback<PointerDownEvent>(ev=>{if(ev.target==back)ClosePickerSheet();});
            root.Add(back);pickerSheet=back;
            if(selected!=null)list.schedule.Execute(()=>list.ScrollTo(selected)).StartingIn(30);
        }
    }
}
