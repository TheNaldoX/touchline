using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Immersion d'avant-match et de mi-temps : interview bord terrain (questions de PressContext, effet via
    // Career.PressInterview) et causerie au vestiaire (Career.GiveTeamTalk), scènes procédurales légères en
    // UI Toolkit aux couleurs du club et du diffuseur, animées par la même mécanique que le générique TV
    // (tvTweens/TvApply, horloge rejouable image par image). Tout est passable d'un tap ; désactivable dans Réglages.
    public sealed partial class TouchlineApp
    {
        public const string ImmersionPreferenceKey="match-immersion";
        bool ImmersionEnabled=>PlayerPrefs.GetInt(ImmersionPreferenceKey,1)==1;
        const float ReactionStagger=.08f;     // décalage entre deux joueurs qui réagissent (s)
        const float ReactionLength=1.2f;      // durée d'une réaction (s)
        const float ReactionThreshold=.04f;   // variation de sang-froid + engagement jugée visible
        const float TalkBob=.04f,TalkBobSpeed=9f; // l'entraîneur « parle » : amplitude (fraction de taille) et vitesse (rad/s)
        const int LockerCount=11;
        static readonly string[] InterviewTones={"calm","ambition","protect"};
        static readonly string[] LockerTones={TeamTalks.Calm,TeamTalks.Encourage,TeamTalks.Demand,TeamTalks.Fire,TeamTalks.Free,TeamTalks.Praise};
        VisualElement tvScene,sceneHead;float tvSceneTime,tvSceneLast,talkingUntil=-1;bool tvSceneManual;Action tvSceneDone;IVisualElementScheduledItem tvSceneTimer;string halftimeSceneFor;readonly List<Action> sceneChoices=new List<Action>(); // choix affichés (films : réponse simulée)
        Action sceneCleanup,scenePending;float scenePendingAt;InterviewSet interviewSet; // interview 3D : remise en état, étape différée (horloge de la scène)
        const float InterviewReplyLength=2.6f;   // s : l'entraîneur répond (sous-titre) avant la question suivante
        const float InterviewFirstQuestion=1.2f; // s : première question après le plan large (= InterviewSet.EstablishEnd)

        // Avant-match : interview (si la conférence d'avant-match est disponible) puis causerie, puis coup d'envoi.
        void RunPrematchImmersion(Action kickoff)
        {
            if(!ImmersionEnabled||Career.match==null){kickoff();return;}
            void Locker(){if(Career.TalkMoment()==TeamTalks.PreMatch)ShowLockerRoom(kickoff);else kickoff();}
            var press=Career.Conference("before");
            if(press.Available)ShowInterview(Locker);else Locker();
        }
        float HomeHalfSign(MatchState m)
        {
            var home=m.actors.Where(a=>a.side==0).ToList();return home.Count>0&&home.Average(a=>a.position.x)>0?1:-1;
        }

        // Mécanique commune des scènes.
        VisualElement OpenScene(string name,Action done)
        {
            CloseScene(false);tvTweens.Clear();tvSceneTime=0;tvSceneDone=done;talkingUntil=-1;sceneHead=null;scenePending=null;
            tvScene=new VisualElement{name=name};tvScene.AddToClassList("imm-scene");root.Add(tvScene);
            tvSceneLast=Time.realtimeSinceStartup;tvSceneTimer=tvScene.schedule.Execute(TickScene).Every(0);
            var skip=Button(tvScene,"Passer →",()=>CloseScene(true));skip.name=name+"-skip";skip.AddToClassList("imm-skip");
            return tvScene;
        }
        void TickScene()
        {
            float now=Time.realtimeSinceStartup,dt=Mathf.Clamp(now-tvSceneLast,0,TvMaxFrameStep);tvSceneLast=now;
            if(tvScene==null||tvSceneManual||applicationSuspended)return;
            tvSceneTime+=dt;ApplyScene();
            if(tvScene?.name=="imm-locker-halftime"&&Career.match!=null&&!Career.match.halfTime)CloseScene(false); // reprise du match sans passer par la scène
        }
        void ApplyScene()
        {
            TvApply(tvSceneTime);
            if(scenePending!=null&&tvSceneTime>=scenePendingAt){var next=scenePending;scenePending=null;next();}
            if(interviewSet!=null)InterviewApply(tvSceneTime);
            if(walkoutScreen!=null)WalkoutApply(tvSceneTime);
            var skipButton=tvScene?.Q<Button>(className:"imm-skip");
            if(skipButton!=null){ // « Passer » toujours au-dessus des décors et hors encoche / barre système
                var h=skipButton.parent;if(h!=null&&h.IndexOf(skipButton)!=h.childCount-1)skipButton.BringToFront();
                skipButton.style.top=Mathf.Max(12,root.resolvedStyle.paddingTop+8);skipButton.style.right=Mathf.Max(12,root.resolvedStyle.paddingRight+8);
            }
            if(sceneHead!=null)sceneHead.style.translate=new Translate(0,Length.Percent(tvSceneTime<talkingUntil?-100*TalkBob*Mathf.Abs(Mathf.Sin(tvSceneTime*TalkBobSpeed)):0));
        }
        void TvSceneSeek(float t){tvSceneTime=Mathf.Max(0,t);if(tvScene==null)return;if(tvScene.panel==null)root.Add(tvScene);ApplyScene();} // films CI et QA
        void CloseScene(bool proceed)
        {
            if(tvScene==null)return;tvSceneTimer?.Pause();tvScene.RemoveFromHierarchy();tvScene=null;var cleanup=sceneCleanup;sceneCleanup=null;scenePending=null;cleanup?.Invoke();tvTweens.Clear();var done=tvSceneDone;tvSceneDone=null;
            if(proceed)done?.Invoke();
        }

        // Silhouette procédurale (tête, torse aux couleurs du club, numéro).
        VisualElement Figure(VisualElement parent,string cls,Color shirt,string number,out VisualElement head)
        {
            var figure=new VisualElement{pickingMode=PickingMode.Ignore};figure.AddToClassList("imm-figure");figure.AddToClassList(cls);parent.Add(figure);
            head=new VisualElement{pickingMode=PickingMode.Ignore};head.AddToClassList("imm-head");figure.Add(head);
            var body=new VisualElement{pickingMode=PickingMode.Ignore};body.AddToClassList("imm-body");body.style.backgroundColor=shirt;figure.Add(body);
            if(!string.IsNullOrEmpty(number)){var n=new Label(number){pickingMode=PickingMode.Ignore};n.AddToClassList("imm-body-number");n.style.color=TvContrast(shirt);body.Add(n);}
            return figure;
        }
        Color ClubShirt(string club)=>TvColor(LogoPack.BadgeColor(Database.clubs.FirstOrDefault(c=>c.id==club)?.color,ClubName(club)),new Color(.2f,.4f,.7f));
        VisualElement LowerThird(VisualElement parent,BroadcastIdentity id,string title,string subtitle,string club=null)
        {
            var band=new VisualElement{pickingMode=PickingMode.Ignore};band.AddToClassList("imm-lower-third");band.AddToClassList(TvBandClass(id));parent.Add(band);TvPaint(band,id.primary);TvAccent(band,id.accent);
            if(club!=null)TvClubBadge(band,club,"tv-badge-lower"); // écusson réel du club (initiales seulement si aucun logo)
            else{var code=Text(band,id.shortCode,"tv-intro-code");code.style.backgroundColor=TvColor(id.accent,Color.white);code.style.color=TvColor(id.primary,Color.black);}
            var copy=new VisualElement();band.Add(copy);TvInk(Text(copy,title,"imm-lower-title"),id.ink);TvInk(Text(copy,subtitle,"imm-lower-subtitle"),id.accent);
            return band;
        }

        // Interview d'avant-match en zone mixte : trois questions de la conférence d'avant-match, effet par Career.PressInterview.
        void ShowInterview(Action done)
        {
            var context=Career.Conference("before");if(!context.Available){done?.Invoke();return;}
            var id=MatchIdentity(Career.match);
            if(arena!=null&&arena.Ready&&arena.World!=null&&ShowInterview3D(done,context,id))return;
            var scene=OpenScene("imm-interview",done);TvPaint(scene,id.primary);
            var wall=new VisualElement{pickingMode=PickingMode.Ignore};wall.AddToClassList("imm-press-wall");scene.Insert(0,wall);
            string[] marks={ClubName(Career.club).ToUpper(French),"ZONE MIXTE",id.HasBroadcaster?id.broadcaster.ToUpper(French):"TOUCHLINE TV",id.competitionName.ToUpper(French)};
            for(int i=0;i<16;i++){var m=Text(wall,marks[i%marks.Length],"imm-wall-mark");TvInk(m,i%2==0?id.ink:id.accent);}
            Tw(wall,0,.6f,Vector2.zero,Vector2.zero,0,.35f,1.05f,1,EaseOutCubic);
            var stage=new VisualElement{pickingMode=PickingMode.Ignore};stage.AddToClassList("imm-interview-stage");scene.Add(stage);
            var coach=Figure(stage,"imm-coach",new Color(.12f,.14f,.18f),null,out var head);sceneHead=head;
            var tie=new VisualElement{pickingMode=PickingMode.Ignore};tie.AddToClassList("imm-tie");tie.style.backgroundColor=ClubShirt(Career.club);coach.Q(className:"imm-body").Add(tie);
            var mic=new VisualElement{pickingMode=PickingMode.Ignore};mic.AddToClassList("imm-mic");stage.Add(mic);
            var micHead=new VisualElement{pickingMode=PickingMode.Ignore};micHead.AddToClassList("imm-mic-head");mic.Add(micHead);
            var flag=Text(mic,id.shortCode,"imm-mic-flag");flag.style.backgroundColor=TvColor(id.accent,Color.white);flag.style.color=TvColor(id.primary,Color.black);
            var stick=new VisualElement{pickingMode=PickingMode.Ignore};stick.AddToClassList("imm-mic-stick");mic.Add(stick);
            TvIn(coach,.2f,.6f,new Vector2(0,40));TvIn(mic,.7f,.5f,new Vector2(160,0));
            var third=LowerThird(scene,id,Career.manager.ToUpper(French)+" · ENTRAÎNEUR DE "+ClubName(Career.club).ToUpper(French),"Interview d’avant-match · "+ClubName(context.fixture.home)+" – "+ClubName(context.fixture.away),Career.club);
            TvIn(third,1f,.5f,new Vector2(-110,0));
            var card=new VisualElement();card.AddToClassList("imm-question");scene.Add(card);TvIn(card,1.6f,.5f,new Vector2(0,30));
            var replies=new string[3];int question=0;
            void Show(){
                card.Clear();sceneChoices.Clear();TvInk(Text(card,"QUESTION "+(question+1)+" / 3","imm-question-eyebrow"),id.accent);Text(card,Core.Career.PressQuestion(context,question),"imm-question-text");
                foreach(var tone in InterviewTones){string choice=tone;sceneChoices.Add(()=>Answer(choice));var b=Button(card,PressDepth.Label(tone)+" · « "+Core.Career.PressReply(context,question,tone)+" »",()=>Answer(choice));b.name="imm-answer-"+tone;b.AddToClassList("imm-answer");}
            }
            void Answer(string tone){
                replies[question]=tone;talkingUntil=tvSceneTime+1.6f;
                if(question<2){question++;Show();Tw(card,tvSceneTime,.35f,new Vector2(0,20),Vector2.zero,0,1,1,1,EaseOutCubic);return;}
                card.Clear();
                try{Career.PressInterview("before",replies);Career.ApplyLife(Database);SaveSoon();Text(card,"Déclaration enregistrée : la presse, le vestiaire et la pression en tiennent compte.","imm-question-text");}
                catch(Exception e){Text(card,FriendlyError(e),"status-warning");}
                Button(card,"Continuer →",()=>CloseScene(true)).name="imm-interview-continue";
            }
            Show();ApplyScene();
        }

        // Interview 3D façon TV : plateau InterviewSet bord terrain filmé par la caméra du match (rendu plein écran le temps
        // de la scène), plan large puis champ / contrechamp, sous-titres de la question et de la réponse, bandeau du diffuseur.
        // Mêmes questions, mêmes réponses et même effet (Career.PressInterview) que l'interview d'interface.
        Label interviewSubtitle,interviewSpeaker;string interviewQuestion,interviewReply;Image interviewScreen;
        bool ShowInterview3D(Action done,PressContext context,BroadcastIdentity id)
        {
            int quality=PlayerPrefs.GetInt("render-quality",1);var fixture=context.fixture;
            var marks=new List<string>{ClubName(Career.club),id.HasBroadcaster?id.broadcaster:"Touchline TV",id.competitionName};
            try{marks.AddRange(Career.MatchBannerTexts(Database,fixture).Where(t=>!string.IsNullOrWhiteSpace(t)&&!marks.Contains(t)).Take(3));}catch(Exception){} // partenaires : logo du pack (sponsors/) sinon texte
            // Logos du pack de l'utilisateur en regard des mentions (club, diffuseur, compétition, partenaires) ; null = texte.
            var clubData=Database.clubs.FirstOrDefault(c=>c.id==Career.club);var broadcasterLogo=id.HasBroadcaster?LogoPackStore.Load(LogoPack.Broadcasters,id.broadcaster):null;
            var logos=new List<Texture2D>{LogoPackStore.Load(LogoPack.Clubs,Career.club,LogoPack.ClubAlias(clubData?.logo)),broadcasterLogo,LogoPackStore.Load(LogoPack.Leagues,id.competitionId)};
            for(int i=logos.Count;i<marks.Count;i++)logos.Add(LogoPackStore.Load(LogoPack.Sponsors,marks[i]));
            CloseScene(false);InterviewSet set;
            try{set=InterviewSet.Build(arena.World,arena.Grade,Career.manager,ClubShirt(Career.club),TvContrast(ClubShirt(Career.club)),TvColor(id.primary,new Color(.1f,.12f,.2f)),TvColor(id.ink,Color.white),TvColor(id.accent,Color.white),id.shortCode,marks,quality,logos,broadcasterLogo);}
            catch(Exception e){Debug.LogException(e);return false;} // repli : interview d'interface
            var scene=OpenScene("imm-interview",done);scene.AddToClassList("imm-scene-3d");interviewSet=set;
            var screen=new Image{name="imm-interview-screen",scaleMode=ScaleMode.StretchToFill,pickingMode=PickingMode.Ignore};screen.AddToClassList("imm-screen");scene.Insert(0,screen);
            interviewScreen=screen;arena.BindViewport(screen);arena.CinematicShot=()=>set.Shot(tvSceneTime,arena.MatchCamera);
            sceneCleanup=()=>{if(arena!=null){arena.CinematicShot=null;var surface=root.Q<Image>("match-viewport");if(surface!=null)arena.BindViewport(surface);}if(set!=null)Destroy(set.gameObject);if(interviewSet==set)interviewSet=null;};
            var dock=new VisualElement{pickingMode=PickingMode.Ignore};dock.AddToClassList("imm-dock");scene.Add(dock);
            var third=LowerThird(dock,id,Career.manager.ToUpper(French)+" · ENTRAÎNEUR DE "+ClubName(Career.club).ToUpper(French),"Interview d’avant-match · "+ClubName(fixture.home)+" – "+ClubName(fixture.away),Career.club);
            TvIn(third,.6f,.5f,new Vector2(-110,0));
            var subtitle=new VisualElement{pickingMode=PickingMode.Ignore};subtitle.AddToClassList("imm-subtitle");dock.Add(subtitle);
            interviewSpeaker=Text(subtitle,"","imm-subtitle-speaker");TvInk(interviewSpeaker,id.accent);interviewSubtitle=Text(subtitle,"","imm-subtitle-text");
            var card=new VisualElement();card.AddToClassList("imm-question");dock.Add(card);
            var replies=new string[3];int question=0;interviewQuestion=interviewReply=null;
            string journalist=id.HasBroadcaster?"JOURNALISTE · "+id.broadcaster.ToUpper(French):"JOURNALISTE · TOUCHLINE TV";
            void Ask(){
                card.Clear();sceneChoices.Clear();set.questionAt=tvSceneTime;interviewQuestion=Core.Career.PressQuestion(context,question);
                interviewSpeaker.userData=journalist;
                TvInk(Text(card,"QUESTION "+(question+1)+" / 3 · VOTRE RÉPONSE","imm-question-eyebrow"),id.accent);
                foreach(var tone in InterviewTones){string choice=tone;sceneChoices.Add(()=>Answer(choice));var b=Button(card,PressDepth.Label(tone)+" · « "+Core.Career.PressReply(context,question,tone)+" »",()=>Answer(choice));b.name="imm-answer-"+tone;b.AddToClassList("imm-answer");}
                Tw(card,tvSceneTime,.35f,new Vector2(0,30),Vector2.zero,0,1,1,1,EaseOutCubic);
            }
            void Answer(string tone){
                replies[question]=tone;interviewReply=Core.Career.PressReply(context,question,tone);
                set.answerAt=tvSceneTime;set.talkUntil=tvSceneTime+InterviewReplyLength;talkingUntil=set.talkUntil;card.Clear();sceneChoices.Clear();
                if(question<2){question++;scenePendingAt=set.talkUntil;scenePending=Ask;return;}
                try{Career.PressInterview("before",replies);Career.ApplyLife(Database);SaveSoon();Text(card,"Déclaration enregistrée : la presse, le vestiaire et la pression en tiennent compte.","imm-question-text");}
                catch(Exception e){Text(card,FriendlyError(e),"status-warning");}
                Button(card,"Continuer →",()=>CloseScene(true)).name="imm-interview-continue";
            }
            scenePendingAt=InterviewFirstQuestion;scenePending=Ask;
            ApplyScene();return true;
        }
        // Sous-titres et pose à l'instant t (rejouable : films).
        void InterviewApply(float t)
        {
            if(arena!=null&&interviewScreen!=null&&arena.Viewport!=null&&!arena.Viewport.BoundTo(interviewScreen))arena.BindViewport(interviewScreen); // page du match reconstruite (rotation, pli)
            interviewSet.Pose(t);if(interviewSubtitle==null)return;
            bool reply=interviewReply!=null&&interviewSet.answerAt>=0&&t>=interviewSet.answerAt&&t<interviewSet.talkUntil+.4f&&!(interviewSet.questionAt>interviewSet.answerAt&&t>=interviewSet.questionAt);
            bool asked=!reply&&interviewQuestion!=null&&interviewSet.questionAt>=0&&t>=interviewSet.questionAt;
            interviewSpeaker.text=reply?Career.manager.ToUpper(French):asked?interviewSpeaker.userData as string??"":"";
            interviewSubtitle.text=reply?"« "+interviewReply+" »":asked?interviewQuestion:"";
            interviewSubtitle.parent.style.opacity=reply||asked?1:0;
        }
        public string FilmInterviewBudget()=>interviewSet==null?"interview 3D absente":"interview 3D : "+interviewSet.Triangles+" triangles, "+interviewSet.DrawCalls+" appels de rendu"+(interviewSet.Lightweight?" (Économie)":"");

        // Causerie au vestiaire (avant-match ou mi-temps) : casiers, banc, onze assis, réactions animées.
        void ShowLockerRoom(Action done)
        {
            string moment=Career.TalkMoment();if(moment==null){done?.Invoke();return;}
            var id=MatchIdentity(Career.match);var scene=OpenScene(moment==TeamTalks.HalfTime?"imm-locker-halftime":"imm-locker",done);scene.AddToClassList("imm-locker-scene");
            var shirt=ClubShirt(Career.club);
            var lockers=Row(scene,"imm-lockers");lockers.pickingMode=PickingMode.Ignore;
            var starters=Career.match.actors.Where(a=>a.side==0&&!a.sentOff).OrderBy(a=>a.slot).Select(a=>Database.Find(a.id)).Where(p=>p!=null).Take(LockerCount).ToList();
            for(int i=0;i<LockerCount;i++){
                var locker=new VisualElement{pickingMode=PickingMode.Ignore};locker.AddToClassList("imm-locker");locker.style.borderTopColor=shirt;lockers.Add(locker);
                var kit=new VisualElement{pickingMode=PickingMode.Ignore};kit.AddToClassList("imm-kit");kit.style.backgroundColor=shirt;locker.Add(kit);
                if(i<starters.Count){var n=new Label(starters[i].number>0?starters[i].number.ToString():""){pickingMode=PickingMode.Ignore};n.AddToClassList("imm-kit-number");n.style.color=TvContrast(shirt);kit.Add(n);}
                TvIn(locker,.05f*i,.4f,new Vector2(0,-20));
            }
            var bench=new VisualElement{pickingMode=PickingMode.Ignore};bench.AddToClassList("imm-bench");scene.Add(bench);
            var seated=new Dictionary<string,VisualElement>();
            var row=Row(bench,"imm-seated");row.pickingMode=PickingMode.Ignore;
            for(int i=0;i<starters.Count;i++){
                var p=starters[i];var fig=Figure(row,"imm-player",shirt,p.number>0?p.number.ToString():"",out _);
                var bubble=new Label(""){pickingMode=PickingMode.Ignore,name="imm-bubble"};bubble.AddToClassList("imm-bubble");fig.Insert(0,bubble);
                var tag=new Label(BroadcastFacts.Surname(p)){pickingMode=PickingMode.Ignore};tag.AddToClassList("imm-player-name");fig.Add(tag);
                seated[p.id]=fig;TvIn(fig,.5f+.06f*i,.45f,new Vector2(0,30));
            }
// L'entraîneur n'est plus dessiné (silhouette qui recouvrait le n°1) : il est nommé dans le bandeau.
            var third=LowerThird(scene,id,"CAUSERIE · "+TeamTalks.MomentLabel(moment).ToUpper(French),ClubName(Career.club)+(moment==TeamTalks.HalfTime?" · "+Career.match.score[0]+" – "+Career.match.score[1]:" · dans le vestiaire"),Career.club);
            TvIn(third,1.3f,.5f,new Vector2(-110,0));
            var card=new VisualElement();card.AddToClassList("imm-question");scene.Add(card);TvIn(card,1.8f,.5f,new Vector2(0,30));
            TvInk(Text(card,"LE TON DE VOTRE DISCOURS","imm-question-eyebrow"),id.accent);
            var grid=Row(card,"imm-tones");sceneChoices.Clear();
            foreach(var tone in LockerTones.Where(t=>moment==TeamTalks.HalfTime||t!=TeamTalks.Praise)){
                string chosen=tone;sceneChoices.Add(()=>Talk(chosen));var b=Button(grid,TeamTalks.Label(tone),()=>Talk(chosen));b.name="imm-tone-"+tone;b.tooltip=TeamTalks.Hint(tone);b.AddToClassList("imm-tone");
            }
            void Talk(string tone){
                List<TalkReaction> reactions;
                try{reactions=Career.GiveTeamTalk(Database,tone,null);SaveSoon();}
                catch(Exception e){card.Clear();Text(card,FriendlyError(e),"status-warning");Button(card,"Continuer →",()=>CloseScene(true)).name="imm-locker-continue";return;}
                talkingUntil=tvSceneTime+1.8f;float start=tvSceneTime+.6f;int k=0;
                foreach(var r in reactions){
                    if(!seated.TryGetValue(r.player,out var fig))continue;float score=r.composure+r.drive;var bubble=fig.Q<Label>("imm-bubble");
                    float at=start+ReactionStagger*k++;
                    if(score>ReactionThreshold){bubble.text="↑";bubble.AddToClassList("imm-bubble-up");Tw(fig,at,ReactionLength*.4f,Vector2.zero,new Vector2(0,-14),1,1,1,1.06f,EaseOutCubic);Tw(fig,at+ReactionLength*.4f,ReactionLength*.6f,new Vector2(0,-14),Vector2.zero,1,1,1.06f,1,EaseOutBack);}
                    else if(score< -ReactionThreshold){bubble.text="↓";bubble.AddToClassList("imm-bubble-down");Tw(fig,at,ReactionLength,Vector2.zero,new Vector2(0,6),1,.72f,1,.94f,EaseOutCubic);}
                    else bubble.text="…";
                    Tw(bubble,at,.35f,Vector2.zero,Vector2.zero,0,1,0,1,EaseOutBack);
                }
                card.Clear();TvInk(Text(card,"« "+TeamTalks.Label(tone)+" »","imm-question-eyebrow"),id.accent);
                var summary=reactions.GroupBy(r=>r.label).OrderByDescending(g=>g.Count()).Select(g=>g.Count()+" "+g.Key.ToLower(French));
                Text(card,"Réactions : "+string.Join(" · ",summary)+".","imm-question-text");
                Button(card,moment==TeamTalks.HalfTime?"Retour au match →":"Coup d’envoi →",()=>CloseScene(true)).name="imm-locker-continue";
            }
            ApplyScene();
        }

        // Mi-temps : causerie au vestiaire, une fois par match, si elle n'a pas déjà été faite.
        void MaybeHalftimeLocker()
        {
            var m=Career.match;if(!ImmersionEnabled||m==null||!m.halfTime||m.finished||tvScene!=null||page!="Match"||arena==null)return;
            string key=Career.world?.activeFixture??m.home+"-"+m.away;if(halftimeSceneFor==key)return;halftimeSceneFor=key;
            var mind=m.mindset!=null&&m.mindset.Length==2?m.mindset[0]:null;
            if(Career.TalkMoment()!=TeamTalks.HalfTime||mind!=null&&mind.talks.Any(t=>t.StartsWith(TeamTalks.HalfTime+"|group|",StringComparison.Ordinal)))return;
            ShowLockerRoom(null);
        }

        // Films CI (CiUiScreens, film/ui-imm…) : match réel de la carrière, horloges manuelles.
        void FilmStartMatch(){var f=Career.NextFixture();if(f!=null){Career.life.day=f.day;Career.life.nextFixture=f.day;}tvIntroManual=true;tvSceneManual=true;StartCareerMatch(false);}
        bool FilmMatchReady()=>!matchLoading&&arena!=null&&Career.match!=null;
        void FilmInterview(){tvSceneManual=true;FinishTvIntro(false);ShowInterview(null);TvSceneSeek(0);}
        void FilmLocker(){tvSceneManual=true;FinishTvIntro(false);CloseScene(false);ShowLockerRoom(null);TvSceneSeek(0);}
        void FilmInterviewHand(bool on){if(interviewSet!=null)interviewSet.handCloseUp=on;} // films : gros plan de la main sur le micro
        void FilmAnswer(int index){if(sceneChoices.Count>0)sceneChoices[Mathf.Clamp(index,0,sceneChoices.Count-1)]();}
    }
}
