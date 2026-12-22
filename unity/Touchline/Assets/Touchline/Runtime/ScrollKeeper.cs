using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Défilement conservé : Build() recrée l'écran entier, donc chaque liste de la page est relue avant la
    // reconstruction puis replacée dès que sa mise en page est connue, avant l'affichage. Une position encore en attente
    // de mise en page reste la référence si une autre reconstruction arrive entre-temps (elle n'est plus lue à zéro).
    public sealed partial class TouchlineApp
    {
        const string MenuScrollPage="@menu";const long ScrollRetryMs=16,MenuActiveDelayMs=60;const float ScrollRestoreSeconds=.5f;
        readonly ScrollMemory scrollMemory=new ScrollMemory();
        readonly Dictionary<ScrollView,ScrollMemory.Place> scrollPending=new Dictionary<ScrollView,ScrollMemory.Place>();
        readonly Dictionary<string,bool> foldMemory=new Dictionary<string,bool>();
        string ScrollFormat=>root.ClassListContains("short-wide")?"short-wide":root.ClassListContains("narrow")?"narrow":compact?"compact":"wide";
        static float ScrollMax(ScrollView s){float max=s.contentContainer.layout.height-s.contentViewport.layout.height;return float.IsNaN(max)?0:Mathf.Max(0,max);}
        static bool ScrollReady(ScrollView s)=>s.panel!=null&&s.contentViewport.layout.height>0&&s.contentContainer.layout.height>0;
        void InstallScrollKeeper(){root.RegisterCallback<PointerDownEvent>(_=>CancelScrollRestore(),TrickleDown.TrickleDown);root.RegisterCallback<WheelEvent>(_=>CancelScrollRestore(),TrickleDown.TrickleDown);}
        // Le joueur (ou un saut volontaire vers une ligne) a la main : on arrête de replacer les listes.
        void CancelScrollRestore()=>scrollPending.Clear();
        IEnumerable<(ScrollView view,string page,string id)> TrackedScrolls(string pageKey)
        {
            if(content!=null){var seen=new Dictionary<string,int>();foreach(var s in content.Query<ScrollView>().ToList())yield return (s,pageKey,ScrollMemory.Identify(s.name,s.GetClasses(),seen));}
        }
        static string FoldKey(string pageKey,Foldout f)=>pageKey+"|"+(string.IsNullOrEmpty(f.name)?(f.text??"").Split('·')[0].Trim():f.name);
        // Les volets du recrutement mémorisent déjà leur état (recruitFoldsOpen, recruitAdvanced).
        static bool FoldTracked(Foldout f)=>f.name==null||!f.name.StartsWith("recruit-",StringComparison.Ordinal);
        void RememberScrolls(string pageKey,string format)
        {
            foreach(var (view,page,id) in TrackedScrolls(pageKey)){
                if(scrollPending.TryGetValue(view,out var waiting))scrollMemory.Remember(page,id,waiting.format,waiting.x,waiting.y,waiting.maxY);
                else if(ScrollReady(view)||view.panel==null)scrollMemory.Remember(page,id,format,view.scrollOffset.x,view.scrollOffset.y,ScrollMax(view));}
            if(content!=null)foreach(var f in content.Query<Foldout>().ToList())if(FoldTracked(f))foldMemory[FoldKey(pageKey,f)]=f.value;
        }
        void RestoreScrolls(string pageKey)
        {
            scrollPending.Clear();
            foreach(var f in content.Query<Foldout>().ToList())if(FoldTracked(f)&&foldMemory.TryGetValue(FoldKey(pageKey,f),out bool open)&&f.value!=open)f.value=open;
            foreach(var (view,page,id) in TrackedScrolls(pageKey))if(scrollMemory.TryGet(page,id,out var place)&&(place.x>0||place.y>0))RestoreScroll(view,place);
        }
        void RestoreScroll(ScrollView view,ScrollMemory.Place place)
        {
            scrollPending[view]=place;float deadline=Time.realtimeSinceStartup+ScrollRestoreSeconds;IVisualElementScheduledItem retry=null;
            void Attempt()
            {
                if(!scrollPending.ContainsKey(view)){retry?.Pause();return;}
                bool late=Time.realtimeSinceStartup>deadline;
                if(ScrollReady(view)){var target=new Vector2(place.x,ScrollMemory.TargetY(place,ScrollFormat,ScrollMax(view)));view.scrollOffset=target;if((view.scrollOffset-target).sqrMagnitude<1&&target.y<=ScrollMax(view)+1)late=true;}
                if(late){scrollPending.Remove(view);retry?.Pause();}
            }
            view.contentContainer.RegisterCallback<GeometryChangedEvent>(_=>Attempt());
            retry=view.schedule.Execute(Attempt).Every(ScrollRetryMs);
        }
        // Menu complet : rouvert là où il a été laissé (hors recherche en cours).
        void KeepMenuScroll(ScrollView list,Func<bool> searching)
        {
            if(scrollMemory.TryGet(MenuScrollPage,"list",out var place)&&place.y>0)RestoreScroll(list,place);
            // Puis la page ouverte est amenée entière à l’écran, seulement si elle ne l’était pas.
            var active=list.Q(className:"active");if(active!=null)list.schedule.Execute(()=>{if(active.panel!=null&&!searching()&&!scrollPending.ContainsKey(list))list.ScrollTo(active);}).StartingIn(MenuActiveDelayMs);
            list.verticalScroller.valueChanged+=y=>{if(!searching()&&!scrollPending.ContainsKey(list)&&ScrollReady(list))scrollMemory.Remember(MenuScrollPage,"list",ScrollFormat,0,y,ScrollMax(list));};
        }
        // Nouvelle recherche, nouveau filtre ou nouvel ordre : les résultats se lisent depuis le début.
        static void ListToTop(ListView list){var s=list.Q<ScrollView>();if(s!=null)s.scrollOffset=Vector2.zero;}
    }
}
