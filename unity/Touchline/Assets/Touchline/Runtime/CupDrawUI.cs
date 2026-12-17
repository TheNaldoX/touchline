using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Tirage au sort animé des coupes : urnes avec boules qui rebondissent, boule tirée, affiches révélées une à une (les deux chapeaux et la
    // restriction de pays en Europe). Reconstruit depuis les matchs enregistrés (Career.BuildDrawShow) : aucune donnée de plus dans la sauvegarde.
    public sealed partial class TouchlineApp
    {
        const int DrawBallsPerBowl=12,DrawBowlSize=230,DrawBallSize=34,DrawStepMilliseconds=1100,DrawPhysicsMilliseconds=30;
        const float DrawBallSpeed=140f;   // px/s
        static readonly Color[] DrawBallColours={new Color32(198,244,50,255),new Color32(80,160,255,255),new Color32(255,120,90,255),new Color32(255,214,80,255),new Color32(170,120,255,255),new Color32(90,220,190,255)};

        // Carte « Tirages au sort » du calendrier : un bouton par coupe dont le tour en cours concerne le club (ou une coupe européenne).
        void CupDrawSection(VisualElement parent)
        {
            if(Career.world==null)return;
            var entries=Career.world.cups.Where(c=>!c.finished&&c.stage>=0&&Career.HasDrawShow(c.id,c.stage)).Select(c=>Career.BuildDrawShow(Database,c.id,c.stage))
                .Where(s=>s.ties.Any(t=>t.mine)||s.exempt.Contains(Career.club)||Career.world.cups.First(c=>c.id==s.cup).european).ToList();
            if(entries.Count==0)return;
            var card=new VisualElement();card.AddToClassList("tl-card");card.name="cup-draw-card";parent.Add(card);Text(card,"Tirages au sort","section-title");
            foreach(var show in entries){var s=show;var b=Button(card,"Revoir le tirage · "+s.title+" · "+s.round,()=>ShowCupDraw(s));b.name="cup-draw-"+s.cup;}
        }

        sealed class DrawBowl{public VisualElement element;public List<VisualElement> balls=new List<VisualElement>();public List<Vector2> velocity=new List<Vector2>(),position=new List<Vector2>();}
        DrawBowl MakeDrawBowl(VisualElement parent,string caption,int seed)
        {
            var wrap=new VisualElement();wrap.style.alignItems=Align.Center;wrap.style.marginLeft=wrap.style.marginRight=12;parent.Add(wrap);
            var bowl=new DrawBowl();var el=new VisualElement();bowl.element=el;el.style.width=el.style.height=DrawBowlSize;
            el.style.borderTopLeftRadius=el.style.borderTopRightRadius=el.style.borderBottomLeftRadius=el.style.borderBottomRightRadius=DrawBowlSize/2;
            el.style.backgroundColor=new Color32(19,27,48,255);el.style.borderTopWidth=el.style.borderBottomWidth=el.style.borderLeftWidth=el.style.borderRightWidth=4;
            el.style.borderTopColor=el.style.borderBottomColor=el.style.borderLeftColor=el.style.borderRightColor=new Color32(198,244,50,255);wrap.Add(el);
            var rng=new System.Random(seed);float radius=DrawBowlSize/2f-DrawBallSize/2f-6;
            for(int i=0;i<DrawBallsPerBowl;i++){
                var ball=new VisualElement();ball.style.position=Position.Absolute;ball.style.width=ball.style.height=DrawBallSize;ball.style.borderTopLeftRadius=ball.style.borderTopRightRadius=ball.style.borderBottomLeftRadius=ball.style.borderBottomRightRadius=DrawBallSize/2;
                ball.style.backgroundColor=DrawBallColours[i%DrawBallColours.Length];float angle=(float)(rng.NextDouble()*Math.PI*2),dist=(float)Math.Sqrt(rng.NextDouble())*radius;
                var start=new Vector2(DrawBowlSize/2f-DrawBallSize/2f+Mathf.Cos(angle)*dist,DrawBowlSize/2f-DrawBallSize/2f+Mathf.Sin(angle)*dist);ball.style.left=start.x;ball.style.top=start.y;el.Add(ball);bowl.balls.Add(ball);bowl.position.Add(start);
                float heading=(float)(rng.NextDouble()*Math.PI*2);bowl.velocity.Add(new Vector2(Mathf.Cos(heading),Mathf.Sin(heading))*DrawBallSpeed);
            }
            var label=new Label(caption);label.style.color=new Color32(152,162,184,255);label.style.fontSize=14;label.style.marginTop=8;label.style.unityTextAlign=TextAnchor.MiddleCenter;label.style.maxWidth=DrawBowlSize+40;label.style.whiteSpace=WhiteSpace.Normal;wrap.Add(label);
            return bowl;
        }
        static void StepDrawBowl(DrawBowl bowl,float dt)
        {
            float center=DrawBowlSize/2f-DrawBallSize/2f,radius=DrawBowlSize/2f-DrawBallSize/2f-6;
            for(int i=0;i<bowl.balls.Count;i++){
                var ball=bowl.balls[i];var v=bowl.velocity[i];float x=bowl.position[i].x+v.x*dt,y=bowl.position[i].y+v.y*dt;
                var offset=new Vector2(x-center,y-center);
                if(offset.magnitude>radius){var normal=offset.normalized;v-=2*Vector2.Dot(v,normal)*normal;offset=normal*radius;x=center+offset.x;y=center+offset.y;bowl.velocity[i]=v;}
                bowl.position[i]=new Vector2(x,y);ball.style.left=x;ball.style.top=y;
            }
        }

        void ShowCupDraw(DrawShow show)
        {
            CloseModal();var overlay=new VisualElement();overlay.name="cup-draw";overlay.style.position=Position.Absolute;overlay.style.left=overlay.style.right=overlay.style.top=overlay.style.bottom=0;
            overlay.style.backgroundColor=new Color32(10,15,28,250);overlay.style.alignItems=Align.Center;root.Add(overlay);
            var column=new VisualElement();column.style.width=Length.Percent(100);column.style.maxWidth=760;column.style.flexGrow=1;column.style.paddingLeft=column.style.paddingRight=16;column.style.paddingTop=24;column.style.paddingBottom=16;overlay.Add(column);
            var title=new Label(show.title.ToUpperInvariant());title.style.color=new Color32(198,244,50,255);title.style.fontSize=14;title.style.unityFontStyleAndWeight=FontStyle.Bold;column.Add(title);
            var round=new Label(show.round);round.style.color=Color.white;round.style.fontSize=30;round.style.unityFontStyleAndWeight=FontStyle.Bold;column.Add(round);
            string rule=show.pots?"Deux chapeaux : un club tête de série contre un non tête de série, jamais deux clubs du même pays.":"Tirage ouvert : le club le plus modeste reçoit.";
            if(show.exempt.Count>0)rule+=" "+show.exempt.Count+" clubs exemptés"+(show.exempt.Contains(Career.club)?" dont le vôtre.":".");
            var ruleLabel=new Label(rule);ruleLabel.style.color=new Color32(152,162,184,255);ruleLabel.style.fontSize=14;ruleLabel.style.whiteSpace=WhiteSpace.Normal;ruleLabel.style.marginBottom=10;column.Add(ruleLabel);

            bool still=PlayerPrefs.GetInt("reduce-motion",0)==1;
            var bowls=new List<DrawBowl>();var bowlRow=new VisualElement();bowlRow.style.flexDirection=FlexDirection.Row;bowlRow.style.justifyContent=Justify.Center;column.Add(bowlRow);
            if(show.pots){bowls.Add(MakeDrawBowl(bowlRow,show.potA,1));bowls.Add(MakeDrawBowl(bowlRow,show.potB,2));}else bowls.Add(MakeDrawBowl(bowlRow,"Urne unique",1));
            var drawn=new Label(still?"Tirage terminé":"Le tirage commence…");drawn.name="cup-draw-drawn";drawn.style.color=new Color32(198,244,50,255);drawn.style.fontSize=22;drawn.style.unityFontStyleAndWeight=FontStyle.Bold;drawn.style.unityTextAlign=TextAnchor.MiddleCenter;drawn.style.marginTop=12;drawn.style.marginBottom=8;drawn.style.minHeight=30;
            drawn.style.transitionProperty=new List<StylePropertyName>{"scale","opacity"};drawn.style.transitionDuration=new List<TimeValue>{new TimeValue(.3f,TimeUnit.Second)};column.Add(drawn);
            var list=new ScrollView(ScrollViewMode.Vertical);list.style.flexGrow=1;list.style.flexShrink=1;list.name="cup-draw-ties";column.Add(list);

            void AddTie(DrawTie t)
            {
                var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.alignItems=Align.Center;row.style.paddingTop=row.style.paddingBottom=8;row.style.paddingLeft=row.style.paddingRight=12;row.style.marginBottom=6;
                row.style.backgroundColor=t.mine?new Color32(198,244,50,255):new Color32(19,27,48,255);row.style.borderTopLeftRadius=row.style.borderTopRightRadius=row.style.borderBottomLeftRadius=row.style.borderBottomRightRadius=12;list.Add(row);
                var ink=t.mine?(Color)new Color32(10,15,28,255):Color.white;
                var home=new Label(ClubName(t.home)+(show.pots?"  ·  "+t.homeCountry.ToUpperInvariant():""));home.style.flexGrow=1;home.style.flexBasis=0;home.style.color=ink;home.style.fontSize=16;home.style.unityFontStyleAndWeight=FontStyle.Bold;home.style.whiteSpace=WhiteSpace.Normal;row.Add(home);
                var versus=new Label("contre");versus.style.color=t.mine?ink:(Color)new Color32(152,162,184,255);versus.style.fontSize=12;versus.style.marginLeft=8;versus.style.marginRight=8;row.Add(versus);
                var away=new Label(ClubName(t.away)+(show.pots?"  ·  "+t.awayCountry.ToUpperInvariant():""));away.style.flexGrow=1;away.style.flexBasis=0;away.style.color=ink;away.style.fontSize=16;away.style.unityTextAlign=TextAnchor.MiddleRight;away.style.whiteSpace=WhiteSpace.Normal;row.Add(away);
            }
            var steps=new List<(int tie,bool second)>();for(int i=0;i<show.ties.Count;i++){steps.Add((i,false));steps.Add((i,true));}
            int next=0;IVisualElementScheduledItem physics=null,sequence=null;
            void Reveal(bool finish)
            {
                if(next>=steps.Count){drawn.text=show.CountryRespected&&show.pots?"Tirage terminé · aucun duel entre clubs d’un même pays":"Tirage terminé";sequence?.Pause();return;}
                var (index,second)=steps[next++];var t=show.ties[index];
                if(!finish){
                    string club=ClubName(second?t.away:t.home);drawn.text=(second?"face à ":"Boule : ")+club;drawn.style.scale=new Scale(new Vector2(.6f,.6f));drawn.style.opacity=.3f;
                    drawn.schedule.Execute(()=>{drawn.style.scale=new Scale(Vector2.one);drawn.style.opacity=1;}).StartingIn(20);
                }
                if(second){AddTie(t);if(!finish)list.schedule.Execute(()=>list.scrollOffset=new Vector2(0,float.MaxValue/4)).StartingIn(50);}
            }
            if(still){while(next<steps.Count)Reveal(true);Reveal(true);}
            else{
                physics=overlay.schedule.Execute(()=>{foreach(var b in bowls)StepDrawBowl(b,DrawPhysicsMilliseconds/1000f);}).Every(DrawPhysicsMilliseconds);
                sequence=overlay.schedule.Execute(()=>Reveal(false)).StartingIn(600).Every(DrawStepMilliseconds);
            }
            var actions=new VisualElement();actions.style.flexDirection=FlexDirection.Row;actions.style.justifyContent=Justify.FlexEnd;actions.style.marginTop=8;column.Add(actions);
            var skip=new Button(()=>{sequence?.Pause();while(next<steps.Count)Reveal(true);Reveal(true);});skip.text="Tout révéler";skip.name="cup-draw-skip";skip.style.minHeight=48;actions.Add(skip);
            var close=new Button(()=>{physics?.Pause();sequence?.Pause();overlay.RemoveFromHierarchy();});close.text="Fermer";close.name="cup-draw-close";close.AddToClassList("primary");close.style.minHeight=48;actions.Add(close);
        }
    }
}
