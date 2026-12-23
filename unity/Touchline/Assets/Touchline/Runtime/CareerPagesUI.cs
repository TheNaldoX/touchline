using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Touchline
{
    // Briques des écrans Carrière, Histoire du club et Réglages (styles : Resources/UI/Career.uss).
    public sealed partial class TouchlineApp
    {
        string managerTab="Poste";
        readonly HashSet<string> settingsOpen=new HashSet<string>{"affichage"};
        VisualElement CareerPageRoot(string name)
        {
            var page=new VisualElement{name=name};page.AddToClassList("cr-page");page.AddToClassList("cr-fill");content.Add(page);return page;
        }
        // Onglets sans Build() : chaque zone est construite à sa première ouverture puis gardée, avec sa position.
        void CareerTabs(VisualElement parent,(string key,string label,string name)[] tabs,string active,Action<string> remember,Action<VisualElement,string> fill)
        {
            var zones=new Dictionary<string,VisualElement>();VisualElement strip=null,host=null;
            void Show(string key)
            {
                remember(key);
                foreach(var t in tabs)strip.Q<Button>(t.name)?.EnableInClassList("active",t.key==key);
                if(!zones.ContainsKey(key)){var zone=new VisualElement();zone.AddToClassList("cr-fill");host.Add(zone);zones[key]=zone;fill(zone,key);}
                foreach(var z in zones)z.Value.style.display=z.Key==key?DisplayStyle.Flex:DisplayStyle.None;
            }
            strip=TabStrip(parent,tabs,active,Show);strip.AddToClassList("cr-tabs");
            host=new VisualElement();host.AddToClassList("cr-fill");parent.Add(host);Show(active);
        }
        VisualElement SettingsSection(VisualElement parent,string key,string title)
        {
            var fold=new Foldout{text=title,value=settingsOpen.Contains(key),name="settings-fold-"+key};fold.AddToClassList("cr-section");parent.Add(fold);
            fold.RegisterValueChangedCallback(e=>{if(e.target!=fold)return;if(e.newValue)settingsOpen.Add(key);else settingsOpen.Remove(key);});
            return fold;
        }
    }
}
