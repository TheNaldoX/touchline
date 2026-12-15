using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Composants de la refonte (feat/refonte-ui) : styles dans Resources/UI/TouchlineTheme.uss (classes tl-*).
    // Chaque helper construit une brique réutilisable ; les écrans les assemblent sans style en ligne.
    public sealed partial class TouchlineApp
    {
        const string ThemeStyleSheet="UI/TouchlineTheme";
        // Tons de la charte : citron (positif/actif), bleu (info), orange (attention), rouge (urgent), violet (finances).
        public const string ToneLime="lime",ToneBlue="blue",ToneOrange="orange",ToneRed="red",ToneViolet="violet",ToneNeutral="neutral";
        static string ToneClass(string tone)=>"tl-tone-"+(string.IsNullOrEmpty(tone)?ToneNeutral:tone);

        // Carte avec en-tête : titre et lien d'action facultatif (« Tout voir »).
        static VisualElement SectionCard(VisualElement parent,string title,string action=null,Action open=null,string name=null)
        {
            var card=new VisualElement();card.AddToClassList("tl-card");if(name!=null)card.name=name;parent.Add(card);
            var head=Row(card,"tl-section-head");Text(head,title,"tl-section-title");
            if(action!=null&&open!=null){var link=Button(head,action,open);link.AddToClassList("tl-link");if(name!=null)link.name=name+"-open";}
            return card;
        }
        static Label Badge(VisualElement parent,string text,string tone)
        {
            var badge=Text(parent,text,"tl-badge");badge.AddToClassList(ToneClass(tone));badge.pickingMode=PickingMode.Ignore;return badge;
        }
        // Ligne de liste : pastille de couleur ou avatar, titre, sous-titre, badge, chevron si action.
        static Button ListItem(VisualElement parent,string title,string sub,Action open,string dotTone=null,string avatar=null,string tag=null,string tagTone=null,string name=null)
        {
            var row=Button(parent,"",open);row.AddToClassList("tl-item");if(name!=null)row.name=name;
            if(avatar!=null)Text(row,avatar,"tl-avatar").pickingMode=PickingMode.Ignore;
            else if(dotTone!=null){var dot=new VisualElement{pickingMode=PickingMode.Ignore};dot.AddToClassList("tl-dot");dot.AddToClassList(ToneClass(dotTone));row.Add(dot);}
            var copy=new VisualElement{pickingMode=PickingMode.Ignore};copy.AddToClassList("tl-item-copy");row.Add(copy);
            Text(copy,title,"tl-row-title").pickingMode=PickingMode.Ignore;if(!string.IsNullOrEmpty(sub))Text(copy,sub,"tl-row-sub").pickingMode=PickingMode.Ignore;
            if(tag!=null)Badge(row,tag,tagTone);
            if(open!=null)Text(row,"›","tl-chevron").pickingMode=PickingMode.Ignore;
            return row;
        }
        // Barre de progression 0-1 avec libellé et valeur.
        static VisualElement Meter(VisualElement parent,string label,float value01,string valueText,string tone=ToneLime)
        {
            var meter=new VisualElement();meter.AddToClassList("tl-meter");parent.Add(meter);
            var head=Row(meter,"tl-meter-head");Text(head,label,"tl-meter-label");Text(head,valueText,"tl-meter-value");
            MeterTrack(meter,value01,tone);return meter;
        }
        static VisualElement MeterTrack(VisualElement parent,float value01,string tone)
        {
            var track=new VisualElement{pickingMode=PickingMode.Ignore};track.AddToClassList("tl-meter-track");parent.Add(track);
            var fill=new VisualElement{pickingMode=PickingMode.Ignore};fill.AddToClassList("tl-meter-fill");fill.AddToClassList(ToneClass(tone));
            fill.style.width=Length.Percent(Mathf.Clamp01(value01)*100);track.Add(fill);return track;
        }
        // Tuile chiffrée (libellé, valeur, précision) ; bouton si une destination est donnée.
        static VisualElement Tile(VisualElement parent,string label,string value,string sub=null,Action open=null,bool warning=false,string name=null)
        {
            VisualElement tile=open!=null?Button(parent,"",open):new VisualElement();if(open==null)parent.Add(tile);
            tile.AddToClassList("tl-tile");tile.EnableInClassList("tl-warning",warning);if(name!=null)tile.name=name;
            Text(tile,label,"tl-tile-label").pickingMode=PickingMode.Ignore;Text(tile,value,"tl-tile-value").pickingMode=PickingMode.Ignore;
            if(!string.IsNullOrEmpty(sub))Text(tile,sub+(open!=null?"  ›":""),"tl-tile-sub").pickingMode=PickingMode.Ignore;
            return tile;
        }
        // Onglets soulignés (citron sur l'onglet actif).
        static VisualElement TabStrip(VisualElement parent,string[] labels,string active,Action<string> pick,string namePrefix=null)
        {
            var scroll=new ScrollView(ScrollViewMode.Horizontal);scroll.horizontalScrollerVisibility=ScrollerVisibility.Hidden;scroll.AddToClassList("tl-tabs");parent.Add(scroll);
            foreach(var label in labels){var target=label;var b=Button(scroll.contentContainer,label,()=>pick(target));b.EnableInClassList("active",label==active);if(namePrefix!=null)b.name=namePrefix+label;}
            return scroll;
        }
        // Bandeau de chiffres clés en tête d'écran (valeur, libellé, ton facultatif) : Effectif, Tactique, Mercato, Finances, Calendrier.
        static VisualElement StatStrip(VisualElement parent,string name,params (string label,string value,string tone)[] stats)
        {
            var strip=Row(parent,"tl-stat-strip");strip.name=name;
            foreach(var (label,value,tone) in stats){var cell=new VisualElement();cell.AddToClassList("tl-stat");strip.Add(cell);var v=Text(cell,value,"tl-stat-value");if(tone!=null)v.AddToClassList("tl-text-"+tone);Text(cell,label,"tl-stat-label");}
            return strip;
        }
        // Puce de forme (V/N/D) en couleur.
        static void FormChips(VisualElement parent,string[] letters)
        {
            var strip=Row(parent,"tl-form");
            foreach(var l in letters){var chip=Text(strip,l,"tl-form-chip");chip.AddToClassList(l==Core.FormGuide.Win?"form-win":l==Core.FormGuide.Loss?"form-loss":"form-draw");}
        }
        // Blason du club, ou ses initiales dans un disque si le logo manque.
        static VisualElement Crest(VisualElement parent,string clubId,string clubName)
        {
            var logo=Resources.Load<Texture2D>("Logos/club-"+clubId);
            if(logo!=null){var image=new Image{image=logo,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};image.AddToClassList("tl-crest");parent.Add(image);return image;}
            var initials=string.Concat((clubName??"?").Split(' ').Where(s=>s.Length>2||s.All(char.IsUpper)).Take(3).Select(s=>char.ToUpperInvariant(s[0])));
            var label=Text(parent,initials.Length==0?"?":initials,"tl-crest-fallback");label.pickingMode=PickingMode.Ignore;return label;
        }
        // Couleur d'un attribut sur 20 (barres de la fiche joueur).
        static string AttributeTone(int value)=>value>=StrongAttribute?ToneLime:value>=AverageAttribute?ToneBlue:ToneOrange;
        const int StrongAttribute=15,AverageAttribute=11; // seuils sur 20, mêmes paliers que la maquette de fiche joueur
        const float AttributeScale=20f;                   // attributs affichés sur 20
        // Barres de navigation : un bouton du menu latéral sorti de sa zone de défilement n'est pas visible (tests de fumée).
        public static bool NavigationShown(Button button)
        {
            var scroll=button.GetFirstAncestorOfType<ScrollView>();if(scroll==null)return true;
            var view=scroll.contentViewport.worldBound;return button.worldBound.yMax>view.yMin+1&&button.worldBound.yMin<view.yMax-1;
        }
    }
}
