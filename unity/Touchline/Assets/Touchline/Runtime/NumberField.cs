using System;
using System.Collections.Generic;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Champ de nombre unique du jeu (règle UI : jamais de champ numérique brut). Remplace LongField, IntegerField, FloatField et Slider.
    // Affichage formaté en français avec unité, boutons − / + (appui long qui accélère), curseur accroché aux valeurs rondes avec repère
    // recommandé, puces de préréglage, saisie directe (« 1,2m », « 800k », « 1 200 000 ») avec validation douce, ligne de conséquence.
    // Les affectations de `value` par le code passent telles quelles (aucun arrondi ni borne) : seules les actions du joueur sont bornées.
    public sealed class NumberField : BaseField<long>
    {
        public const float TouchSize=56f;                // boutons − / + (>= 48 px)
        const long HoldDelayMs=420,HoldIntervalMs=90;
        NumberSpec spec;
        NumberSpec percentSpec;
        Func<long> percentBase;
        string percentBaseName="du montant";
        bool percentMode,segmented,fillSegments,editing;
        string hintText,hintTone;

        VisualElement body,modeRow,stepRow,valueBox,editRow,sliderBlock,rail,fill,thumb,mark,boundsRow,chipRow,segmentRow;
        Label valueLabel,subLabel,minLabel,maxLabel,markLabel,messageLabel,hintLabel;
        VisualElement minus,plus;
        TextField editor;
        IVisualElementScheduledItem messageTimer,repeatTimer;
        int repeatTicks;
        readonly List<(Button button,long value)> chips=new List<(Button,long)>();
        readonly List<(Button button,long value)> segments=new List<(Button,long)>();
        Button modeEuro,modePercent;

        public NumberSpec Spec=>spec;
        // Valeur entière pour les API qui attendent un int (durées, pourcentages).
        public int intValue=>(int)Math.Max(int.MinValue,Math.Min(int.MaxValue,value));
        public Label Hint=>hintLabel;
        public Label Message=>messageLabel;
        public bool IsEditing=>editing;

        public NumberField(string label,NumberSpec spec):base(label,new VisualElement())
        {
            if(spec==null)throw new ArgumentNullException(nameof(spec));
            this.spec=spec;
            AddToClassList("tl-num");
            body=this.Q(className:inputUssClassName);body.AddToClassList("tl-num-body");
            if(labelElement!=null)labelElement.AddToClassList("tl-num-label");
            Build();
            Refresh();
        }

        // ---------- Configuration ----------
        // Boutons segmentés (durée en années, échéances, échelle nommée) ; fill : une seule ligne, cellules de largeur égale.
        public NumberField Segmented(bool fill=false)
        {
            segmented=true;fillSegments=fill;Build();Refresh();return this;
        }
        // Primes : bascule € / % d'une base (le montant annuel). La valeur reste en euros ; le pourcentage n'est qu'une façon de la saisir.
        public NumberField PercentOf(Func<long> baseAmount,string baseName="du montant annuel")
        {
            percentBase=baseAmount;percentBaseName=baseName;Build();Refresh();return this;
        }
        public void SetSpec(NumberSpec next)
        {
            if(next==null)return;spec=next;Build();Refresh();
        }
        // Repère recommandé (proposition de l'IA, plafond conseillé) ; modifiable sans reconstruire le champ.
        public void SetRecommended(long recommended,string label="Proposition")
        {
            spec.Recommend(recommended,label);Build();Refresh();
        }
        // Ligne de conséquence calculée par le jeu (impact mensuel, probabilité d'acceptation...). tone : null, "ok", "warn" ou "bad".
        public void SetHint(string text,string tone=null)
        {
            hintText=text;hintTone=tone;ApplyHint();
        }
        void ApplyHint()
        {
            string text=hintText,tone=hintTone;
            hintLabel.text=text??"";hintLabel.style.display=string.IsNullOrEmpty(text)?DisplayStyle.None:DisplayStyle.Flex;
            hintLabel.EnableInClassList("tl-num-hint-ok",tone=="ok");hintLabel.EnableInClassList("tl-num-hint-warn",tone=="warn");hintLabel.EnableInClassList("tl-num-hint-bad",tone=="bad");
        }
        // Message en ligne (validation douce) ; s'efface seul après quelques secondes.
        public void ShowMessage(string text)
        {
            messageLabel.text=text??"";messageLabel.style.display=string.IsNullOrEmpty(text)?DisplayStyle.None:DisplayStyle.Flex;
            messageTimer?.Pause();
            if(!string.IsNullOrEmpty(text))messageTimer=schedule.Execute(()=>{messageLabel.text="";messageLabel.style.display=DisplayStyle.None;}).StartingIn(5000);
        }

        // ---------- Construction ----------
        void Build()
        {
            body.Clear();chips.Clear();segments.Clear();
            percentSpec=null;
            if(percentBase!=null)
            {
                modeRow=new VisualElement();modeRow.AddToClassList("tl-num-mode");body.Add(modeRow);
                modeEuro=new Button(()=>SetPercentMode(false)){text="En euros"};modeEuro.AddToClassList("tl-num-seg");modeRow.Add(modeEuro);
                modePercent=new Button(()=>SetPercentMode(true)){text="En % "+percentBaseName};modePercent.AddToClassList("tl-num-seg");modeRow.Add(modePercent);
            }
            else modeRow=null;

            if(segmented&&spec.Span<=11)BuildSegments();
            else BuildStepper();

            messageLabel=new Label();messageLabel.AddToClassList("tl-num-message");messageLabel.style.display=DisplayStyle.None;body.Add(messageLabel);
            hintLabel=new Label();hintLabel.AddToClassList("tl-num-hint");body.Add(hintLabel);ApplyHint();
        }

        void BuildSegments()
        {
            stepRow=sliderBlock=chipRow=null;
            segmentRow=new VisualElement();segmentRow.AddToClassList("tl-num-segments");segmentRow.EnableInClassList("tl-num-segments-fill",fillSegments);body.Add(segmentRow);
            for(long v=spec.min;v<=spec.max;v++)
            {
                long target=v;var b=new Button(()=>UserSet(target)){text=NumberFormatFr.Format(v,spec)};b.AddToClassList("tl-num-seg");b.AddToClassList("tl-num-seg-cell");b.EnableInClassList("tl-num-seg-fill",fillSegments);segmentRow.Add(b);segments.Add((b,v));
            }
            valueLabel=subLabel=null;editRow=null;editor=null;
        }

        void BuildStepper()
        {
            segmentRow=null;
            stepRow=new VisualElement();stepRow.AddToClassList("tl-num-row");body.Add(stepRow);
            minus=StepButton("−",false);stepRow.Add(minus);
            valueBox=new VisualElement();valueBox.AddToClassList("tl-num-valuebox");stepRow.Add(valueBox);
            plus=StepButton("+",true);stepRow.Add(plus);
            valueLabel=new Label();valueLabel.AddToClassList("tl-num-value");valueLabel.pickingMode=PickingMode.Ignore;valueBox.Add(valueLabel);
            subLabel=new Label();subLabel.AddToClassList("tl-num-sub");subLabel.pickingMode=PickingMode.Ignore;valueBox.Add(subLabel);
            valueBox.RegisterCallback<ClickEvent>(_=>BeginEdit());
            BuildEditor();

            sliderBlock=new VisualElement();sliderBlock.AddToClassList("tl-num-slider");body.Add(sliderBlock);
            var track=new VisualElement();track.AddToClassList("tl-num-track");sliderBlock.Add(track);
            rail=new VisualElement();rail.AddToClassList("tl-num-rail");rail.pickingMode=PickingMode.Ignore;track.Add(rail);
            fill=new VisualElement();fill.AddToClassList("tl-num-fill");fill.pickingMode=PickingMode.Ignore;rail.Add(fill);
            mark=new VisualElement();mark.AddToClassList("tl-num-mark");mark.pickingMode=PickingMode.Ignore;rail.Add(mark);
            thumb=new VisualElement();thumb.AddToClassList("tl-num-thumb");thumb.pickingMode=PickingMode.Ignore;rail.Add(thumb);
            WireSlider(track);
            boundsRow=new VisualElement();boundsRow.AddToClassList("tl-num-bounds");sliderBlock.Add(boundsRow);
            minLabel=new Label();minLabel.AddToClassList("tl-num-bound");boundsRow.Add(minLabel);
            markLabel=new Label();markLabel.AddToClassList("tl-num-bound");markLabel.AddToClassList("tl-num-bound-mark");boundsRow.Add(markLabel);
            maxLabel=new Label();maxLabel.AddToClassList("tl-num-bound");boundsRow.Add(maxLabel);

            chipRow=new VisualElement();chipRow.AddToClassList("tl-num-chips");body.Add(chipRow);
            foreach(var preset in NumberStepping.Presets(spec,value))
            {
                long target=preset.value;var chip=new Button(()=>UserSet(target)){text=preset.label};chip.AddToClassList("tl-num-chip");chipRow.Add(chip);chips.Add((chip,preset.value));
            }
            chipRow.style.display=chips.Count==0?DisplayStyle.None:DisplayStyle.Flex;
        }

        VisualElement StepButton(string glyph,bool up)
        {
            var b=new VisualElement();b.AddToClassList("tl-num-step");b.focusable=false;
            var l=new Label(glyph);l.AddToClassList("tl-num-step-glyph");l.pickingMode=PickingMode.Ignore;b.Add(l);
            b.RegisterCallback<PointerDownEvent>(e=>{
                if(!enabledInHierarchy)return;
                b.CapturePointer(e.pointerId);b.AddToClassList("pressed");repeatTicks=0;StepOnce(up,1);
                repeatTimer?.Pause();
                repeatTimer=b.schedule.Execute(()=>{repeatTicks++;StepOnce(up,NumberStepping.RepeatMultiplier(repeatTicks-1));}).StartingIn(HoldDelayMs).Every(HoldIntervalMs);
                e.StopPropagation();
            });
            b.RegisterCallback<PointerUpEvent>(e=>{if(b.HasPointerCapture(e.pointerId))b.ReleasePointer(e.pointerId);StopRepeat(b);e.StopPropagation();});
            b.RegisterCallback<PointerCaptureOutEvent>(_=>StopRepeat(b));
            return b;
        }
        void StopRepeat(VisualElement b){repeatTimer?.Pause();repeatTimer=null;b.RemoveFromClassList("pressed");}

        void BuildEditor()
        {
            editRow=new VisualElement();editRow.AddToClassList("tl-num-edit");editRow.style.display=DisplayStyle.None;valueBox.Add(editRow);
            editor=new TextField();editor.AddToClassList("tl-num-input");editor.selectAllOnFocus=true;editor.textEdition.keyboardType=spec.unit==NumberUnit.Euro?TouchScreenKeyboardType.NumbersAndPunctuation:TouchScreenKeyboardType.NumberPad;
            editRow.Add(editor);
            if(spec.unit==NumberUnit.Euro)
            {
                var k=new Button(()=>AppendSuffix("k")){text="k"};k.AddToClassList("tl-num-quick");editRow.Add(k);
                var m=new Button(()=>AppendSuffix("M")){text="M"};m.AddToClassList("tl-num-quick");editRow.Add(m);
            }
            var ok=new Button(CommitEdit){text="OK"};ok.AddToClassList("tl-num-ok");editRow.Add(ok);
            editor.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter){CommitEdit();e.StopPropagation();}
                else if(e.keyCode==KeyCode.Escape){CancelEdit();e.StopPropagation();}
            },TrickleDown.TrickleDown);
            editor.RegisterCallback<FocusOutEvent>(e=>{
                // Le focus passe parfois à « k », « M » ou « OK » : on laisse la main à ce bouton.
                var next=e.relatedTarget as VisualElement;if(next!=null&&editRow.Contains(next))return;
                CommitEdit();
            });
        }

        void AppendSuffix(string suffix){editor.value=(editor.value??"").TrimEnd()+suffix;CommitEdit();}

        // ---------- Saisie directe ----------
        void BeginEdit()
        {
            if(!enabledInHierarchy||editing||editRow==null)return;
            editing=true;
            editor.SetValueWithoutNotify(percentMode?PercentOfValue(value).ToString():spec.unit==NumberUnit.Euro?NumberFormatFr.Group(value):value.ToString());
            valueLabel.style.display=DisplayStyle.None;subLabel.style.display=DisplayStyle.None;editRow.style.display=DisplayStyle.Flex;
            // Plié : le champ de saisie prend toute la ligne, les boutons − / + reviennent après validation.
            minus.style.display=plus.style.display=DisplayStyle.None;
            schedule.Execute(()=>editor.Focus());
        }
        void CancelEdit(){if(!editing)return;editing=false;editRow.style.display=DisplayStyle.None;Refresh();}
        void ShowSteppers(){if(minus!=null)minus.style.display=plus.style.display=DisplayStyle.Flex;}
        void CommitEdit()
        {
            if(!editing)return;
            string text=editor.value;editing=false;editRow.style.display=DisplayStyle.None;
            if(TryReadTyped(text,out long typed,out string error))
            {
                string range=NumberParseFr.CheckRange(typed,spec);
                if(range!=null){ShowMessage(range+" Valeur précédente conservée.");Refresh();return;}
                ShowMessage(null);UserSet(typed,false);
            }
            else ShowMessage(error+" Valeur précédente conservée.");
            Refresh();
        }
        // Lecture du texte tapé : en mode %, « 15 » = 15 % de la base ; « 150k » reste lu en euros.
        bool TryReadTyped(string text,out long euros,out string error)
        {
            long baseAmount=percentBase!=null?Math.Max(0,percentBase()):0;
            if(percentMode&&baseAmount>0)
            {
                if(NumberParseFr.TryParse(text,PercentSpec(),out long pct,out string pctError)){euros=ValueFromPercent(pct);error=null;return true;}
                if(NumberParseFr.TryParse(text,spec,baseAmount,out euros,out error))return true;
                error=pctError;return false;
            }
            return NumberParseFr.TryParse(text,spec,baseAmount,out euros,out error);
        }

        // ---------- Pourcentage d'une base ----------
        long BaseAmount=>percentBase!=null?Math.Max(0,percentBase()):0;
        NumberSpec PercentSpec()
        {
            long b=BaseAmount;long maxPct=b>0?Math.Min(200,(long)Math.Ceiling(spec.max*100.0/b)):0;
            if(percentSpec==null||percentSpec.max!=maxPct)percentSpec=NumberSpec.Percent(0,Math.Max(1,maxPct)).WithStep(maxPct>50?5:1);
            return percentSpec;
        }
        long PercentOfValue(long euros){long b=BaseAmount;return b>0?(long)Math.Round(euros*100.0/b,MidpointRounding.AwayFromZero):0;}
        long ValueFromPercent(long pct)
        {
            long b=BaseAmount;if(b<=0)return value;
            long raw=(long)Math.Round(b*(double)pct/100.0,MidpointRounding.AwayFromZero);
            return NumberStepping.Snap(spec.Clamp(raw),new NumberSpec(spec.unit,spec.min,spec.max){step=spec.step});
        }
        void SetPercentMode(bool on)
        {
            if(on&&BaseAmount<=0){ShowMessage("Fixez d'abord le montant annuel.");return;}
            percentMode=on;Refresh();
        }
        NumberSpec Active=>percentMode?PercentSpec():spec;
        long ActiveValue=>percentMode?PercentOfValue(value):value;

        // ---------- Actions du joueur ----------
        void StepOnce(bool up,int times)
        {
            if(!enabledInHierarchy)return;
            var active=Active;long next=NumberStepping.Advance(ActiveValue,up,active,times);
            if(next==ActiveValue)return;
            ShowMessage(null);UserSet(percentMode?ValueFromPercent(next):next,false);
        }

        void UserSet(long target,bool clamp=true)
        {
            if(!enabledInHierarchy)return;
            long v=clamp?spec.Clamp(target):target;
            if(v==value){Refresh();return;}
            value=v;               // notifie les abonnés, puis SetValueWithoutNotify met l'affichage à jour
            Refresh();
        }

        void WireSlider(VisualElement track)
        {
            void Apply(Vector2 worldPosition)
            {
                if(!enabledInHierarchy)return;
                float width=rail.layout.width;if(width<=1f)return;
                double t=Mathf.Clamp01(rail.WorldToLocal(worldPosition).x/width);
                var active=Active;long raw=NumberStepping.ToValue(t,active);long snapped=NumberStepping.Snap(raw,active);
                long target=percentMode?ValueFromPercent(snapped):snapped;
                if(target!=value){ShowMessage(null);UserSet(target,true);}
            }
            track.RegisterCallback<PointerDownEvent>(e=>{if(!enabledInHierarchy)return;track.CapturePointer(e.pointerId);track.AddToClassList("pressed");Apply(e.position);e.StopPropagation();});
            track.RegisterCallback<PointerMoveEvent>(e=>{if(track.HasPointerCapture(e.pointerId)){Apply(e.position);e.StopPropagation();}});
            track.RegisterCallback<PointerUpEvent>(e=>{if(track.HasPointerCapture(e.pointerId))track.ReleasePointer(e.pointerId);track.RemoveFromClassList("pressed");e.StopPropagation();});
            track.RegisterCallback<PointerCaptureOutEvent>(_=>track.RemoveFromClassList("pressed"));
        }

        // ---------- Affichage ----------
        public override void SetValueWithoutNotify(long newValue)
        {
            base.SetValueWithoutNotify(newValue);
            if(body!=null)Refresh();
        }

        void Refresh()
        {
            if(body==null||spec==null)return;
            bool out_=!spec.InRange(value);
            if(modeRow!=null)
            {
                modeEuro.EnableInClassList("active",!percentMode);modePercent.EnableInClassList("active",percentMode);
            }
            if(segmentRow!=null)
            {
                foreach(var (b,v) in segments)b.EnableInClassList("active",v==value);
                segmentRow.EnableInClassList("tl-num-out",out_);return;
            }
            if(valueLabel==null)return;
            if(!editing)ShowSteppers();
            var active=Active;long av=ActiveValue;
            string main=percentMode?NumberFormatFr.Format(av,active)+" "+percentBaseName:NumberFormatFr.Format(value,spec);
            valueLabel.text=main;valueLabel.EnableInClassList("tl-num-out",out_);
            if(!editing)
            {
                valueLabel.style.display=DisplayStyle.Flex;
                string sub=percentMode?"soit "+NumberFormatFr.Format(value,spec):out_?NumberParseFr.CheckRange(value,spec):spec.unit==NumberUnit.Euro&&(value>=1000&&value!=0)&&NumberFormatFr.Format(value,spec)!=NumberFormatFr.Exact(value,spec.unit)?NumberFormatFr.Exact(value,spec.unit):"Toucher pour saisir";
                subLabel.text=sub;subLabel.style.display=DisplayStyle.Flex;
            }
            double position=NumberStepping.ToPosition(av,active);
            fill.style.width=Length.Percent((float)(position*100));
            thumb.style.left=Length.Percent((float)(position*100));
            minLabel.text=NumberFormatFr.Format(active.min,active);maxLabel.text=NumberFormatFr.Format(active.max,active);
            bool hasMark=!percentMode&&spec.hasRecommended&&spec.InRange(spec.recommended);
            mark.style.display=hasMark?DisplayStyle.Flex:DisplayStyle.None;markLabel.style.display=hasMark?DisplayStyle.Flex:DisplayStyle.None;
            if(hasMark){mark.style.left=Length.Percent((float)(NumberStepping.ToPosition(spec.recommended,spec)*100));markLabel.text=spec.recommendedLabel+" : "+NumberFormatFr.Format(spec.recommended,spec);}
            foreach(var (b,v) in chips)b.EnableInClassList("active",v==value);
            minus.EnableInClassList("tl-num-step-off",ActiveValue<=active.min);plus.EnableInClassList("tl-num-step-off",ActiveValue>=active.max);
        }
    }
}
