using System;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Mise en scène d'un grand moment hors action de jeu (Ballon d'Or, affiche, sacre) : tableaux de Core/Original/Showcase,
    // défilement automatique, retour, suivant et « Passer » toujours visibles. Aucun rendu 3D : le match n'est pas alourdi.
    // Photo réelle embarquée si elle existe, sinon initiales ; écussons par TvClubBadge (pack du joueur ou initiales).
    public sealed partial class TouchlineApp
    {
        public const string BigMomentsKey="big-moments";
        bool BigMomentsEnabled=>PlayerPrefs.GetInt(BigMomentsKey,1)==1;
        Showcase showcase;int showcaseIndex;float showcaseElapsed,showcaseLastTick;bool showcaseAuto;Action showcaseDone;
        VisualElement showcaseBody,showcaseProgress;Label showcaseCounter;Button showcasePrevious,showcaseNext,showcaseAutoButton;IVisualElementScheduledItem showcaseTimer;

        // Après une avancée du calendrier : joue la plus ancienne mise en scène en attente (une seule à la fois).
        bool PlayPendingShowcase()
        {
            if(modal!=null||launchMenuVisible||Career?.world==null||VisualValidation||page=="Match"&&Career.match!=null)return false;
            if(!BigMomentsEnabled){while(Career.TakeShow()!=null){}return false;}   // réglage coupé : la file se vide, les messages gardent « Revoir »
            for(string key=Career.TakeShow();key!=null;key=Career.TakeShow()){var show=Showcases.Build(Career,Database,key);if(show!=null){ShowShowcase(show,null);return true;}}
            return false;
        }
        void ReplayShowcase(string key)
        {
            var show=Showcases.Build(Career,Database,key);
            if(show==null){Message("Cette cérémonie n’est plus dans les archives de la carrière.");return;}
            ShowShowcase(show,null);
        }
        void ShowShowcase(Showcase show,Action done)
        {
            CloseModal();showcase=show;showcaseIndex=0;showcaseElapsed=0;showcaseAuto=MotionEnabled;showcaseDone=done;
            modal=new VisualElement{name="showcase"};modal.AddToClassList("modal-backdrop");modal.AddToClassList("prematch-backdrop");root.Add(modal);
            var panel=new VisualElement{name="showcase-panel"};panel.AddToClassList("prematch-panel");panel.AddToClassList("show-panel");modal.Add(panel);
            var top=Row(panel,"prematch-top");Text(top,show.title.ToUpper(French),"eyebrow").AddToClassList("show-heading");showcaseCounter=Text(top,"","prematch-counter");
            var rail=new VisualElement();rail.AddToClassList("prematch-rail");panel.Add(rail);showcaseProgress=new VisualElement();showcaseProgress.AddToClassList("prematch-progress");rail.Add(showcaseProgress);
            var scroll=Scroll(panel);scroll.name="showcase-scroll";showcaseBody=new VisualElement{name="showcase-body"};showcaseBody.AddToClassList("prematch-body");showcaseBody.AddToClassList("show-body");scroll.Add(showcaseBody);
            scroll.RegisterCallback<PointerDownEvent>(_=>{if(showcaseAuto){showcaseAuto=false;UpdateShowcaseControls();}},TrickleDown.TrickleDown);
            var controls=Row(panel,"prematch-controls");
            showcasePrevious=Button(controls,"← Retour",()=>ShowcaseGo(showcaseIndex-1));showcasePrevious.name="showcase-previous";
            showcaseAutoButton=Button(controls,"",()=>{showcaseAuto=!showcaseAuto;UpdateShowcaseControls();});showcaseAutoButton.name="showcase-auto";
            showcaseNext=Button(controls,"Suivant →",()=>ShowcaseGo(showcaseIndex+1));showcaseNext.name="showcase-next";
            var close=Button(controls,"Passer",CloseShowcase);close.name="showcase-close";close.AddToClassList("primary");
            RenderShowcaseSlide();showcaseLastTick=Time.realtimeSinceStartup;
            showcaseTimer?.Pause();showcaseTimer=panel.schedule.Execute(TickShowcase).Every(50);
        }
        void CloseShowcase()
        {
            var done=showcaseDone;showcaseDone=null;showcaseTimer?.Pause();showcaseTimer=null;showcase=null;
            if(modal?.name=="showcase")CloseModal();
            done?.Invoke();
        }
        void TickShowcase()
        {
            float now=Time.realtimeSinceStartup,delta=Mathf.Clamp(now-showcaseLastTick,0,.15f);showcaseLastTick=now;
            if(showcase==null||modal?.name!="showcase"||applicationSuspended){if(modal?.name!="showcase"){showcaseTimer?.Pause();showcaseTimer=null;}return;}
            if(!showcaseAuto||showcaseIndex>=showcase.slides.Count-1)return;
            showcaseElapsed+=delta;UpdateShowcaseProgress();
            if(showcaseElapsed>=Showcases.SlideSeconds)ShowcaseGo(showcaseIndex+1);
        }
        void ShowcaseGo(int index)
        {
            if(showcase==null)return;showcaseIndex=Mathf.Clamp(index,0,showcase.slides.Count-1);showcaseElapsed=0;RenderShowcaseSlide();
        }
        void UpdateShowcaseProgress()
        {
            int n=showcase.slides.Count;bool last=showcaseIndex>=n-1;
            showcaseProgress.style.width=Length.Percent(last?100:100*(showcaseIndex+Mathf.Clamp01(showcaseElapsed/Showcases.SlideSeconds))/n);
        }
        void UpdateShowcaseControls()
        {
            int n=showcase.slides.Count;bool last=showcaseIndex>=n-1;
            showcaseCounter.text=(showcaseIndex+1)+" / "+n;
            showcasePrevious.SetEnabled(showcaseIndex>0);showcaseNext.SetEnabled(!last);
            showcaseAutoButton.text=showcaseAuto?"Pause":"Défilement auto";showcaseAutoButton.SetEnabled(!last);
            modal.Q<Button>("showcase-close").text=last?"Fermer":"Passer";
            UpdateShowcaseProgress();
        }
        void RenderShowcaseSlide()
        {
            var slide=showcase.slides[showcaseIndex];showcaseBody.Clear();UpdateShowcaseControls();
            showcaseBody.EnableInClassList("show-highlight",slide.highlight);
            if(!string.IsNullOrEmpty(slide.eyebrow))Text(showcaseBody,slide.eyebrow,"show-eyebrow");
            var head=Row(showcaseBody,"show-head");
            if(!string.IsNullOrEmpty(slide.player))ShowcasePortrait(head,slide.player);
            else if(!string.IsNullOrEmpty(slide.club)&&string.IsNullOrEmpty(slide.rival))TvClubBadge(head,slide.club,"show-crest");
            var copy=new VisualElement();copy.AddToClassList("show-copy");head.Add(copy);
            if(!string.IsNullOrEmpty(slide.rival)){
                var bill=Row(copy,"show-bill");TvClubBadge(bill,slide.club,"show-crest");Text(bill,ClubName(slide.club),"show-bill-name");Text(bill,"contre","show-versus");Text(bill,ClubName(slide.rival),"show-bill-name");TvClubBadge(bill,slide.rival,"show-crest");
            }
            Text(copy,slide.title,"prematch-title").AddToClassList("show-title");
            if(!string.IsNullOrEmpty(slide.player)&&!string.IsNullOrEmpty(slide.club)){var club=Row(copy,"show-club");TvClubBadge(club,slide.club,"tv-badge-small");Text(club,ClubName(slide.club),"show-club-name");}
            if(!string.IsNullOrEmpty(slide.text))Text(showcaseBody,slide.text,"prematch-description");
            if(slide.figures.Count>0){var figures=Row(showcaseBody,"show-figures");foreach(var f in slide.figures){var cell=new VisualElement();cell.AddToClassList("show-figure");figures.Add(cell);Text(cell,f.value,"show-figure-value");Text(cell,f.label,"show-figure-label");}}
            if(slide.lines.Count>0){var list=new VisualElement();list.AddToClassList("show-lines");showcaseBody.Add(list);foreach(var line in slide.lines)Text(list,line,"show-line");}
            if(MotionEnabled)AnimateEntry(showcaseBody,true);
            modal.Q<ScrollView>("showcase-scroll").scrollOffset=Vector2.zero;
        }
        void ShowcasePortrait(VisualElement parent,string id)
        {
            var player=Database.Find(id);string name=player?.name??id;
            var portrait=new VisualElement{name="showcase-portrait"};portrait.AddToClassList("show-portrait");parent.Add(portrait);
            Text(portrait,string.Concat(name.Split(' ').Where(s=>s.Length>0).Take(2).Select(s=>s.Substring(0,1))),"prematch-avatar-initials");
            if(player==null)return;
            portraits??=gameObject.AddComponent<PortraitStore>();string credit=portraits.Credit(id);
            portraits.Load(id,texture=>{
                if(texture==null||portrait.panel==null)return;
                portrait.Clear();var photo=new Image{image=texture,scaleMode=ScaleMode.ScaleAndCrop,name="showcase-photo"};photo.AddToClassList("prematch-player-photo");portrait.Add(photo);
                if(!string.IsNullOrEmpty(credit)&&showcaseBody?.panel!=null)Text(showcaseBody,credit,"show-credit");
            });
        }
    }
}
