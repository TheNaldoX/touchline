using System;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Briques du lot F (vestiaire, staff, santé) : feuille de style, choix segmentés, ordre figé des listes.
    public sealed partial class TouchlineApp
    {
        readonly StableOrder stableOrder=new StableOrder();
        StyleSheet lockerStyles;

        void UseLockerStyles()
        {
            if(lockerStyles==null)lockerStyles=Resources.Load<StyleSheet>("UI/LockerRoom");
            if(lockerStyles!=null&&!root.styleSheets.Contains(lockerStyles))root.styleSheets.Add(lockerStyles);
            if(builtPage!=page)stableOrder.Forget(); // page ouverte à nouveau : la liste reprend son tri
        }
        // Choix court visible en entier, sans menu à ouvrir : une touche suffit.
        static VisualElement Segments(VisualElement parent,string name,string[] labels,int active,Action<int> pick,Func<int,string> button,bool enabled=true)
        {
            var row=new VisualElement{name=name};row.AddToClassList("lk-segments");parent.Add(row);
            for(int i=0;i<labels.Length;i++){int index=i;var b=Button(row,labels[i],()=>{if(index!=active)pick(index);});b.name=button(i);b.EnableInClassList("active",i==active);b.SetEnabled(enabled);}
            return row;
        }
    }
}
