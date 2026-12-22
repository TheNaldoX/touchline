using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Contenu du générique TV d'avant-match (une rencontre réelle du calendrier, ou le match en cours).
    public sealed class TvIntroData
    {
        public BroadcastIdentity id;
        public string key,round,home,away,headToHead;
        public readonly List<string> facts=new List<string>();
        public readonly TvIntroTeam[] teams={new TvIntroTeam(),new TvIntroTeam()};
    }
    public sealed class TvIntroTeam
    {
        public string club,formation,coach,rank,form,star,starWhy;
        public readonly List<(PlayerData player,Slot slot)> eleven=new List<(PlayerData,Slot)>();
    }

    // Générique d'avant-match animé façon TV (motion design, ~12 s, passable d'un tap) : volets aux couleurs du
    // diffuseur, compétition et chaîne, affiche qui glisse de chaque côté avec « VS », stade et météo, compositions
    // joueur par joueur, chiffres clés. Tout est piloté par une seule horloge (TvApply) : rejouable image par image
    // (films CI, QA) et fluide sur téléphone (styles en ligne translate/opacity/scale, aucune mise en page par image).
    public sealed partial class TouchlineApp
    {
        // Minutage (secondes depuis le début du générique).
        const float TvIntroLength=12f;
        const float TvTitleIn=.45f,TvTitleOut=2.2f,TvBillIn=2.3f,TvBillOut=4.4f,TvHomeIn=4.5f,TvAwayIn=6.9f,TvTeamHold=2.4f,TvKeyIn=9.3f,TvOutro=11.3f;
        const float TvPlayerStagger=.11f;  // entre deux joueurs qui apparaissent sur le terrain (s)
        const float TvWipeStagger=.12f;    // entre deux volets (s)
        const float TvWipeDuration=.6f;    // traversée d'un volet (s)
        const float TvMaxFrameStep=.1f;    // pas de temps maximal par image (s) : pas de saut après une image lente
        const float TvBackdropOpacity=.97f;
        const float PitchsideBackdropOpacity=.94f; // à .45 le bandeau et les boutons du direct restaient lisibles sous le générique (superposition) ; fond quand le stade 3D est filmé bord terrain derrière le générique
        float tvIntroBackdrop=TvBackdropOpacity;// fond du générique : laisse deviner le stade 3D derrière
        const float TvWipeAngle=14f;       // inclinaison des volets (degrés)

        sealed class TvTween{public float start,dur,a0,a1,s0,s1;public Vector2 from,to;public Func<float,float> ease;}
        readonly Dictionary<VisualElement,List<TvTween>> tvTweens=new Dictionary<VisualElement,List<TvTween>>();
        VisualElement tvIntro;TvIntroData tvIntroData;float tvIntroTime,tvIntroLastTick;bool tvIntroManual;string tvIntroPlayedFor;
        IVisualElementScheduledItem tvIntroTimer;Action tvIntroDone;

        static float EaseOutCubic(float t){t=1-t;return 1-t*t*t;}
        static float EaseInCubic(float t)=>t*t*t;
        static float EaseInOutCubic(float t)=>t<.5f?4*t*t*t:1-Mathf.Pow(-2*t+2,3)/2;
        static float EaseOutBack(float t){const float c1=1.70158f,c3=c1+1;t-=1;return 1+c3*t*t*t+c1*t*t;}

        void Tw(VisualElement e,float start,float dur,Vector2 from,Vector2 to,float a0,float a1,float s0,float s1,Func<float,float> ease)
        {
            if(!tvTweens.TryGetValue(e,out var list))tvTweens[e]=list=new List<TvTween>();
            list.Add(new TvTween{start=start,dur=Mathf.Max(.001f,dur),from=from,to=to,a0=a0,a1=a1,s0=s0,s1=s1,ease=ease});list.Sort((x,y)=>x.start.CompareTo(y.start));
        }
        void TvIn(VisualElement e,float start,float dur,Vector2 from,float scale=1)=>Tw(e,start,dur,from,Vector2.zero,0,1,scale,1,EaseOutCubic);
        void TvOut(VisualElement e,float start,float dur,Vector2 to)=>Tw(e,start,dur,Vector2.zero,to,1,0,1,1,EaseInCubic);
        void TvPop(VisualElement e,float start,float dur=.35f)=>Tw(e,start,dur,Vector2.zero,Vector2.zero,0,1,0,1,EaseOutBack);

        // État de chaque élément à l'instant t : dernière animation commencée (ou état initial de la première).
        void TvApply(float t)
        {
            foreach(var pair in tvTweens){
                var list=pair.Value;var cur=list[0];foreach(var tw in list)if(tw.start<=t)cur=tw;
                float k=cur.ease(Mathf.Clamp01((t-cur.start)/cur.dur));var e=pair.Key;var off=Vector2.LerpUnclamped(cur.from,cur.to,k);
                e.style.translate=new Translate(Length.Percent(off.x),Length.Percent(off.y));
                e.style.opacity=Mathf.Lerp(cur.a0,cur.a1,Mathf.Clamp01(k));float s=Mathf.Max(0,Mathf.LerpUnclamped(cur.s0,cur.s1,k));e.style.scale=new Scale(new Vector2(s,s));
            }
        }

        // Générique du match en cours, une fois par rencontre. Faux si rien n'est joué (match commencé, mouvement réduit).
        bool StartTvIntroForMatch()
        {
            var m=Career.match;if(m==null||m.clock>0||arena==null||(!MotionEnabled&&!tvIntroManual))return false;
            var f=Career.world?.fixtures.FirstOrDefault(x=>x.id==Career.world.activeFixture);
            if(f!=null&&f.home!=m.home&&f.away!=m.home)f=null; // calendrier d'une autre rencontre (match de sélection)
            var data=TvIntroFor(f,m);if(tvIntroPlayedFor==data.key)return false;
            arena.Paused=true;
            // Immersion : plans bord terrain dans le stade 3D, derrière un fond plus transparent.
            bool pitchside=ImmersionEnabled;tvIntroBackdrop=pitchside?PitchsideBackdropOpacity:TvBackdropOpacity;
            void Intro(){
                PlayTvIntro(data,()=>{if(presentationPending)RunPrematchImmersion(()=>{CancelPresentation();StartPresentedMatch();});});
                if(pitchside&&arena!=null){float sign=HomeHalfSign(m);arena.CinematicShot=()=>PitchsideShots.Shot(tvIntroTime,sign);}
            }
            // Immersion : sortie du tunnel (une fois par match, pas en film ni QA à horloge manuelle), puis générique bord terrain.
            if(pitchside&&!tvIntroManual&&walkoutPlayedFor!=data.key&&ShowWalkout(m,Intro)){walkoutPlayedFor=data.key;return true;}
            Intro();return true;
        }
        void PlayTvIntro(TvIntroData data,Action done)
        {
            if(tvIntro!=null&&tvIntro.panel!=null&&tvIntroData?.key==data.key)return;
            bool resume=tvIntroData?.key==data.key&&tvIntroTime>0&&tvIntroTime<TvIntroLength; // reconstruction (pli/dépli) : reprend où il en était
            tvIntroTimer?.Pause();tvIntro?.RemoveFromHierarchy();tvTweens.Clear();
            tvIntroData=data;tvIntroDone=done;if(!resume)tvIntroTime=0;
            BuildTvIntro(data);root.Add(tvIntro);TvApply(tvIntroTime);
            tvIntro.RegisterCallback<PointerDownEvent>(_=>FinishTvIntro(true));
            tvIntroLastTick=Time.realtimeSinceStartup;tvIntroTimer=tvIntro.schedule.Execute(TickTvIntro).Every(0);
        }
        void TickTvIntro()
        {
            float now=Time.realtimeSinceStartup,dt=Mathf.Clamp(now-tvIntroLastTick,0,TvMaxFrameStep);tvIntroLastTick=now;
            if(tvIntro==null||tvIntroManual||applicationSuspended)return;
            tvIntroTime+=dt;TvApply(tvIntroTime);if(tvIntroTime>=TvIntroLength)FinishTvIntro(true);
        }
        // Films CI et QA : position exacte dans le générique.
        void TvIntroSeek(float t){tvIntroTime=Mathf.Clamp(t,0,TvIntroLength);if(tvIntro==null)return;if(tvIntro.panel==null)root.Add(tvIntro);TvApply(tvIntroTime);} // rattaché après une reconstruction de l'écran
        void FilmTvIntro(Fixture f){tvIntroManual=true;tvIntroBackdrop=TvBackdropOpacity;PlayTvIntro(TvIntroFor(f,null),null);TvIntroSeek(0);}
        void FinishTvIntro(bool proceed)
        {
            if(tvIntro==null)return;
            tvIntroTimer?.Pause();tvIntroTimer=null;tvIntro.RemoveFromHierarchy();tvIntro=null;tvTweens.Clear();if(arena!=null)arena.CinematicShot=null;tvIntroBackdrop=TvBackdropOpacity;
            tvIntroPlayedFor=tvIntroData?.key;tvIntroTime=0;var done=tvIntroDone;tvIntroDone=null;
            if(proceed)done?.Invoke();
        }

        TvIntroData TvIntroFor(Fixture f,MatchState m)
        {
            var d=new TvIntroData{home=f?.home??m.home,away=f?.away??m.away};
            bool national=f==null&&m!=null&&(m.homeSquad.Count>0||m.awaySquad.Count>0);
            d.key=f?.id??"match-"+d.home+"-"+d.away;
            d.id=national?BroadcastIdentities.ForNational(ClubName(d.home),ClubName(d.away)):TvIdentityOf(f?.league,d.home,d.away);
            d.round=national?"MATCH INTERNATIONAL":f==null?"MATCH AMICAL":TvRoundLabel(f);
            PrematchBriefing briefing=null;
            if(f!=null&&Career.world!=null){
                briefing=PrematchBriefing.Create(Career,Database,f);d.facts.Add(FixtureDay(f));d.facts.Add(briefing.venue);
                var host=Database.clubs.FirstOrDefault(c=>c.id==f.home);int crowd=f.neutral?0:BroadcastFacts.ExpectedAttendance(host?.stadiumCapacity??0);
                if(crowd>0)d.facts.Add("Affluence attendue ≈ "+crowd.ToString("N0",French));
                var w=Career.ForecastFor(f,Database);if(w!=null)d.facts.Add(w.KindLabel+" · "+Mathf.RoundToInt(w.temperature)+" °C");
                var h2h=BroadcastFacts.HeadToHead(Career.world.history.Concat(Career.world.fixtures),f.home,f.away,f.id);int n=h2h.aWins+h2h.draws+h2h.bWins;
                d.headToHead=n==0?"Première confrontation dans cette carrière":"Confrontations : "+ClubName(f.home)+" "+h2h.aWins+" · nuls "+h2h.draws+" · "+ClubName(f.away)+" "+h2h.bWins;
            }else if(m?.weather!=null)d.facts.Add(m.weather.Summary);
            for(int side=0;side<2;side++){
                var team=d.teams[side];team.club=side==0?d.home:d.away;
                try{
                    Tactic tactic;List<PlayerData> players=new List<PlayerData>();List<Slot> slots=new List<Slot>();
                    if(m!=null&&(m.home==team.club||m.away==team.club)){
                        int s=PrematchBriefing.Side(m,team.club);tactic=s==0?m.homeTactic:m.awayTactic;
                        foreach(var a in m.actors.Where(a=>a.side==s).OrderBy(a=>a.slot)){var p=Database.Find(a.id);var slot=tactic?.withoutBall!=null&&a.slot<tactic.withoutBall.Length?tactic.withoutBall[a.slot]:null;if(p!=null&&slot!=null){players.Add(p);slots.Add(slot);}}
                    }else{
                        tactic=new Tactic();var ids=Core.Career.Select(Database,team.club,tactic);
                        for(int i=0;i<ids.Length&&i<tactic.withoutBall.Length;i++){var p=Database.Find(ids[i]);if(p!=null){players.Add(p);slots.Add(tactic.withoutBall[i]);}}
                    }
                    team.formation=tactic?.formation??"";for(int i=0;i<players.Count;i++)team.eleven.Add((players[i],slots[i]));
                    var star=BroadcastFacts.PlayerToWatch(players,Career.playerStats,Career.world?.year??0,out var why);team.star=star?.name;team.starWhy=why;
                }catch(Exception e){Debug.LogWarning("Générique TV : "+e.Message);}
                team.coach=team.club==Career.club&&!string.IsNullOrWhiteSpace(Career.manager)?Career.manager:"non communiqué";
                int rank=briefing!=null&&briefing.HasResults?briefing.table.FindIndex(r=>r.club==team.club):-1;
                team.rank=rank>=0?(rank+1)+(rank==0?"er":"e")+" · "+briefing.table[rank].points+" pts":"à venir";
                team.form=f!=null&&Career.world!=null?PrematchBriefing.Form(Career,f,team.club):"";
            }
            return d;
        }

        void BuildTvIntro(TvIntroData d)
        {
            var id=d.id;tvIntro=new VisualElement{name="tv-intro"};tvIntro.AddToClassList("tv-intro");
            var bg=TvLayer("tv-intro-bg");TvPaint(bg,id.primary);Tw(bg,0,.5f,Vector2.zero,Vector2.zero,0,tvIntroBackdrop,1,1,EaseOutCubic);Tw(bg,TvOutro+.4f,.3f,Vector2.zero,Vector2.zero,tvIntroBackdrop,0,1,1,EaseInCubic);
            // Volets : trois bandes inclinées qui balaient l'écran à l'ouverture et à la fermeture.
            var wipeColors=new[]{id.secondary,id.accent,id.primary};
            for(int i=0;i<wipeColors.Length;i++){
                var wipe=new VisualElement{pickingMode=PickingMode.Ignore};wipe.AddToClassList("tv-intro-wipe");TvPaint(wipe,wipeColors[i]);wipe.style.rotate=new Rotate(new Angle(TvWipeAngle,AngleUnit.Degree));tvIntro.Add(wipe);
                Tw(wipe,TvWipeStagger*i,TvWipeDuration,new Vector2(-560,0),new Vector2(560,0),1,1,1,1,EaseInOutCubic);
                Tw(wipe,TvOutro+TvWipeStagger*i,TvWipeDuration*.7f,new Vector2(-560,0),new Vector2(560,0),1,1,1,1,EaseInOutCubic);
            }
            // Titre : code, compétition, diffuseur.
            var title=TvLayer("tv-intro-center");
            var code=Text(title,id.shortCode,"tv-intro-big-code");code.style.backgroundColor=TvColor(id.accent,Color.white);code.style.color=TvColor(id.primary,Color.black);
            var compName=Text(title,id.competitionName.ToUpper(French),"tv-intro-competition");TvInk(compName,id.ink);
            var channel=Text(title,id.HasBroadcaster?"EN DIRECT SUR "+id.broadcaster.ToUpper(French):"TOUCHLINE TV","tv-intro-channel");TvInk(channel,id.accent);
            TvPop(code,TvTitleIn,.45f);TvIn(compName,TvTitleIn+.2f,.5f,new Vector2(-30,0));TvIn(channel,TvTitleIn+.45f,.5f,new Vector2(30,0));
            foreach(var e in new VisualElement[]{code,compName,channel})TvOut(e,TvTitleOut,.3f,new Vector2(0,-60));
            // Bandeau d'en-tête permanent après le titre.
            var header=Row(tvIntro,"tv-intro-header");header.pickingMode=PickingMode.Ignore;TvPaint(header,id.primary);TvAccent(header,id.accent);
            var chip=Text(header,id.shortCode,"tv-intro-code");chip.style.backgroundColor=TvColor(id.accent,Color.white);chip.style.color=TvColor(id.primary,Color.black);
            TvInk(Text(header,id.competitionName.ToUpper(French)+" · "+d.round,"tv-intro-header-title"),id.ink);
            TvInk(Text(header,id.HasBroadcaster?id.broadcaster:"Touchline TV","tv-intro-header-channel"),id.accent);
            TvIn(header,TvBillIn,.4f,new Vector2(0,-120));TvOut(header,TvOutro,.3f,new Vector2(0,-120));
            // Affiche : les deux clubs glissent de chaque côté, « VS », puis stade, date, affluence, météo.
            var stage=TvLayer("tv-intro-center");var bill=Row(stage,"tv-intro-bill");
            var home=TvIntroClub(bill,d.home,id);var vs=Text(bill,"VS","tv-intro-vs");vs.style.backgroundColor=TvColor(id.accent,Color.white);vs.style.color=TvColor(id.primary,Color.black);var away=TvIntroClub(bill,d.away,id);
            TvIn(home,TvBillIn+.1f,.6f,new Vector2(-120,0));TvIn(away,TvBillIn+.2f,.6f,new Vector2(120,0));TvPop(vs,TvBillIn+.6f,.4f);
            TvOut(home,TvBillOut,.3f,new Vector2(-120,0));TvOut(away,TvBillOut,.3f,new Vector2(120,0));TvOut(vs,TvBillOut,.25f,Vector2.zero);
            var facts=Row(stage,"tv-intro-facts");int k=0;
            foreach(var fact in d.facts.Where(s=>!string.IsNullOrWhiteSpace(s))){var c=Text(facts,fact,"tv-intro-fact");TvInk(c,id.ink);TvAccent(c,id.accent);TvIn(c,TvBillIn+.9f+TvWipeStagger*k++,.4f,new Vector2(0,60));TvOut(c,TvBillOut,.25f,new Vector2(0,30));}
            // Compositions, joueur par joueur.
            for(int side=0;side<2;side++)TvIntroLineup(d.teams[side],id,side==0?TvHomeIn:TvAwayIn);
            // Chiffres clés.
            var keys=TvLayer("tv-intro-center");TvInk(Text(keys,"LES CHIFFRES CLÉS","tv-intro-keys-title"),id.accent);var cards=Row(keys,"tv-intro-keys");
            TvIn(keys.Q<Label>(className:"tv-intro-keys-title"),TvKeyIn,.4f,new Vector2(0,-40));TvOut(keys.Q<Label>(className:"tv-intro-keys-title"),TvOutro,.3f,Vector2.zero);
            for(int side=0;side<2;side++){
                var t=d.teams[side];var card=new VisualElement();card.AddToClassList("tv-intro-key");cards.Add(card);TvPaint(card,id.secondary);TvAccent(card,id.accent);
                var head=Row(card,"tv-key-head");TvClubBadge(head,t.club,"tv-badge-small");TvInk(Text(head,ClubName(t.club),"tv-intro-key-name"),id.ink);
                TvInk(Text(card,"Classement : "+t.rank,"tv-intro-key-line"),id.ink);
                var form=Row(card,"tv-form");var results=(t.form??"").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Where(s=>s=="V"||s=="N"||s=="D").TakeLast(TvFormGames).ToArray();
                if(results.Length==0)TvInk(Text(form,"Forme : aucun match joué","tv-intro-key-line"),id.ink);
                foreach(var r in results){var fc=Text(form,r,"tv-form-chip");fc.AddToClassList(r=="V"?"tv-form-win":r=="N"?"tv-form-draw":"tv-form-loss");}
                if(t.star!=null){var watch=Row(card,"tv-watch");var tag=Text(watch,"À SUIVRE","tv-watch-tag");tag.style.backgroundColor=TvColor(id.accent,Color.white);tag.style.color=TvColor(id.primary,Color.black);TvInk(Text(watch,t.star,"tv-intro-key-star"),id.ink);TvInk(Text(card,t.starWhy,"tv-key-note"),id.ink);}
                TvIn(card,TvKeyIn+.15f+.15f*side,.5f,new Vector2(0,80));TvOut(card,TvOutro,.3f,new Vector2(0,40));
            }
            if(!string.IsNullOrEmpty(d.headToHead)){var h=Text(keys,d.headToHead,"tv-intro-h2h");TvInk(h,id.ink);TvIn(h,TvKeyIn+.6f,.4f,new Vector2(0,40));TvOut(h,TvOutro,.3f,Vector2.zero);}
            var hintRow=new VisualElement{pickingMode=PickingMode.Ignore};hintRow.AddToClassList("tv-intro-hint-row");tvIntro.Add(hintRow);var hint=Text(hintRow,"Touchez pour passer","tv-intro-hint");TvInk(hint,id.ink);hint.pickingMode=PickingMode.Ignore;Tw(hint,.8f,.4f,Vector2.zero,Vector2.zero,0,.8f,1,1,EaseOutCubic);
        }
        VisualElement TvLayer(string cls)
        {
            var layer=new VisualElement{pickingMode=PickingMode.Ignore};layer.AddToClassList("tv-intro-layer");layer.AddToClassList(cls);tvIntro.Add(layer);return layer;
        }
        VisualElement TvIntroClub(VisualElement parent,string club,BroadcastIdentity id)
        {
            var box=new VisualElement();box.AddToClassList("tv-intro-club");parent.Add(box);
            TvClubBadge(box,club,"tv-intro-crest");TvInk(Text(box,ClubName(club).ToUpper(French),"tv-intro-club-name"),id.ink);return box;
        }
        void TvIntroLineup(TvIntroTeam team,BroadcastIdentity id,float start)
        {
            var layer=TvLayer("tv-intro-team");
            var head=new VisualElement();head.AddToClassList("tv-intro-team-head");layer.Add(head);
            TvClubBadge(head,team.club,"tv-intro-crest-small");TvInk(Text(head,ClubName(team.club).ToUpper(French),"tv-intro-team-name"),id.ink);
            TvInk(Text(head,(string.IsNullOrEmpty(team.formation)?"":team.formation+" · ")+"Entraîneur : "+team.coach,"tv-intro-team-meta"),id.accent);
            var pitch=new VisualElement{pickingMode=PickingMode.Ignore};pitch.AddToClassList("tv-intro-pitch");layer.Add(pitch);PitchLines(pitch);
            var shirt=TvColor(LogoPack.BadgeColor(Database.clubs.FirstOrDefault(c=>c.id==team.club)?.color,ClubName(team.club)),new Color(.52f,.9f,.78f));
            for(int i=0;i<team.eleven.Count;i++){
                var (p,slot)=team.eleven[i];
                var anchor=new VisualElement{pickingMode=PickingMode.Ignore};anchor.AddToClassList("tv-intro-anchor");Position(anchor,new Slot(slot.role,Mathf.Lerp(10,90,slot.x/100),Mathf.Lerp(10,90,slot.y/100)));pitch.Add(anchor);
                var token=new VisualElement{pickingMode=PickingMode.Ignore};token.AddToClassList("tv-intro-token");anchor.Add(token);
                var number=Text(token,p.number>0?p.number.ToString():FrenchFootballPositions.Short(slot.role),"tv-intro-number");number.style.backgroundColor=shirt;number.style.color=TvContrast(shirt);
                Text(token,BroadcastFacts.Surname(p),"tv-intro-surname");
                TvPop(token,start+.35f+TvPlayerStagger*i);
            }
            pitch.RegisterCallback<GeometryChangedEvent>(_=>TvLayoutNames(pitch,team));
            TvIn(head,start,.45f,new Vector2(-60,0));TvIn(pitch,start+.1f,.45f,new Vector2(0,8),.94f);
            TvOut(head,start+TvTeamHold-.3f,.3f,new Vector2(-40,0));TvOut(pitch,start+TvTeamHold-.3f,.3f,new Vector2(40,0));
        }
        // Noms sans chevauchement (Core/Original/LineupLabels) une fois la taille réelle du terrain connue.
        static void TvLayoutNames(VisualElement pitch,TvIntroTeam team)
        {
            float w=pitch.contentRect.width,h=pitch.contentRect.height;if(w<=1||h<=1)return;
            var tokens=pitch.Query<VisualElement>(className:"tv-intro-token").ToList();if(tokens.Count!=team.eleven.Count)return;
            var number=tokens[0].Q<Label>(className:"tv-intro-number");float diameter=number!=null&&number.resolvedStyle.width>1?number.resolvedStyle.width:40;
            if(!(pitch.userData is float font)){var sample=tokens[0].Q<Label>(className:"tv-intro-surname");font=sample!=null&&sample.resolvedStyle.fontSize>1?sample.resolvedStyle.fontSize:LineupLabels.BaseFont;pitch.userData=font;} // police de base (USS), avant réduction
            var centers=team.eleven.Select(e=>(x:Mathf.Lerp(10,90,e.slot.x/100)/100*w,y:(100-Mathf.Lerp(10,90,e.slot.y/100))/100*h)).ToList();
            var labels=LineupLabels.Layout(centers,team.eleven.Select(e=>BroadcastFacts.Surname(e.player)).ToList(),w,diameter,font);
            for(int i=0;i<tokens.Count;i++){
                var label=tokens[i].Q<Label>(className:"tv-intro-surname");if(label==null)continue;
                label.text=labels[i].text;label.style.fontSize=labels[i].font;label.style.maxWidth=labels[i].width;label.style.overflow=Overflow.Hidden;label.style.whiteSpace=WhiteSpace.NoWrap;
                tokens[i].style.flexDirection=labels[i].above?FlexDirection.ColumnReverse:FlexDirection.Column;
            }
        }
    }
}
