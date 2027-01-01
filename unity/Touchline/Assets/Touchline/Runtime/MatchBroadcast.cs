using System;
using System.Collections.Generic;
using Touchline.Core;

namespace Touchline
{
    public enum MatchViewingMode { Full=0, KeyMoments=1, Highlights=2, Extended=3 }
    // Selects presentation and pacing only. All decisions, injuries and ball
    // contacts still run through the same fixed-step simulation and RNG.
    public sealed class MatchBroadcast
    {
        const float KeyMomentShotQuality=.18f; // Internal xG threshold for selecting a clear chance, not changing its outcome.
        readonly MatchSimulation simulation;
        readonly ExitBroadcastWindow exitWindow=new ExitBroadcastWindow();
        int observedEvents;
        float visibleUntil;
        int presentationSpeed=1;
        string protectedReason;float protectedUntil;
        string threatOwner,flightSource,flightKind;int threatPeriod,flightSequence=-1;Point threatPosition;float previousFlightElapsed;
        // Anticipation : une copie du match (MatchSimulation.Fork) joue ScoutLead secondes en avance. Quand elle ouvre un temps fort,
        // le direct commence avant, à la récupération ou à la remise en jeu qui lance l'action, au lieu d'arriver sur le tir.
        public const float MaxContext=8;       // s montrées au plus avant le déclencheur, à vitesse x1 (l'action en cours est rejointe au-delà)
        public const float MinContext=3;       // s montrées au moins avant le déclencheur, à vitesse x1
        public const int ContextSpeedCap=3;    // le contexte s'allonge avec la vitesse du direct jusqu'à x3 (8 s de match à x1, 24 s à x3 et au-delà)
        public const float RecoveryContext=1.5f;// s de match montrées avant la récupération du ballon qui lance l'action
        public const float MinQuietSeconds=1;  // s réelles : durée minimale du tableau de bord avant un temps fort connu d'avance (pas de flash)
        public const float RestartContext=1.5f;// s de match montrées avant la remise en jeu qui lance l'action
        public const float BridgeGap=4;        // s de match : deux temps forts plus proches que cela s'enchaînent sans retour au tableau de bord
        public const float ScoutMargin=BridgeGap+1; // s de match : avance de la copie au-delà du contexte maximal (voir venir le temps fort suivant avant de couper)
        const int ScoutStepsQuiet=224,ScoutStepsLive=12; // pas de 0,1 s de la copie par image : rattrapage rapide hors direct, étalé pendant le direct
        const string BuildupReason="Construction de l’action";
        readonly bool isScout;MatchSimulation scoutSim;MatchBroadcast scoutView;int scoutBudget,verifiedTick=-1;float scoutResumedAt=-100;
        readonly int[] scoutTicks=new int[512],scoutPrints=new int[512]; // empreinte de la copie à chaque pas (51,2 s gardées)
        float quietSeconds;bool holding; // temps réel passé sur le tableau de bord ; attente avant un temps fort connu
        int ContextScale=>Math.Min(ContextSpeedCap,presentationSpeed);
        public float ScoutLead=>MaxContext*ContextScale+ScoutMargin; // s de match : avance de la copie sur le match affiché
        readonly List<float> leadStart=new List<float>(),leadEnd=new List<float>(); // débuts anticipés connus : [début affiché, déclencheur]
        public int ScoutResyncs {get;private set;} // fois où la copie a dû repartir du match (consigne du manager, mi-temps, écart)
        public MatchViewingMode Mode {get;private set;}=MatchViewingMode.Full;
        // Compatibility for old callers: the previous highlights switch means
        // the standard selection, not the new minimal selection.
        public bool Enabled {get=>Mode!=MatchViewingMode.Full;set{if(!value)Mode=MatchViewingMode.Full;else if(!Enabled)Mode=MatchViewingMode.Highlights;}}
        public static MatchViewingMode ResolveMode(int savedMode,int legacyHighlights)=>savedMode>=0&&savedMode<=3?(MatchViewingMode)savedMode:legacyHighlights==0?MatchViewingMode.Full:MatchViewingMode.Highlights;
        public static string ModeName(MatchViewingMode mode)=>mode switch{MatchViewingMode.Full=>"Match complet",MatchViewingMode.KeyMoments=>"Moments clés",MatchViewingMode.Extended=>"Temps forts étendus",_=>"Temps forts"};
        public static string ModeDescription(MatchViewingMode mode)=>mode switch{
            MatchViewingMode.Full=>"Toute la rencontre en 3D, à la vitesse choisie.",
            MatchViewingMode.KeyMoments=>"Occasions dangereuses, buts, montants et incidents majeurs. Les tentatives faibles peuvent rester dans les statistiques.",
            MatchViewingMode.Extended=>"Davantage de construction, de transitions et d’actions sur les ailes pour analyser votre tactique.",
            _=>"Actions dangereuses et approches de la surface, avec un suivi statistique entre les séquences."};
        public void SetMode(MatchViewingMode mode)
        {
            Mode=ResolveMode((int)mode,1);threatOwner=flightSource=flightKind=null;flightSequence=-1;DropScout();
            ShowLive(4,"Changement de visionnage");Refresh();
        }
        public int QuietSpeed=12;
        public bool Quiet {get;private set;}
        public bool PauseRequested {get;private set;}
        public string Reason {get;private set;}="Début de rencontre";
        public string QuietSituation
        {
            get{
                var m=simulation.State;
                if(m.halfTime)return "Mi-temps · préparez vos ajustements";
                if(m.finished)return "Match terminé";
                if(m.phase=="free-kick"&&m.restart>0&&!simulation.FreeKickDeliveryApproaching)return "Coup franc · mise en place du tireur et du mur";
                if(m.restart>0){string phase=m.phase switch{"throw-in"=>"Touche","goal-kick"=>"Six mètres","corner"=>"Corner","free-kick"=>"Coup franc","penalty"=>"Penalty","goal"=>"Après le but","kickoff"=>"Engagement",_=>"Arrêt de jeu"};return phase+" · préparation, reprise dans "+Math.Max(1,(int)Math.Ceiling(m.restart))+" s";}
                if(m.ball.held)return "Gardien en possession · préparation de la relance";
                int side=MatchSimulation.PossessionSide(m);if(side<0)side=m.ball.side;
                float depth=m.ball.position.x*simulation.Direction(side);
                string action=m.ball.elapsed>=0?m.ball.kind switch{"cross"=>"Centre en cours","through"=>"Passe dans la profondeur","clearance"=>"Dégagement","keeper-roll"=>"Relance au sol","keeper-throw"=>"Relance à la main",_=>"Circulation du ballon"}:m.clock-m.turnoverAt<4?"Transition après récupération":depth>18?"Construction dans le camp adverse":depth< -18?"Relance depuis la défense":"Construction au milieu";
                float flank=m.ball.position.z*simulation.Direction(side);return action+" · "+(flank>9?"côté gauche":flank< -9?"côté droit":"axe central");
            }
        }
        public static string EventHeadline(string kind)=>kind switch{"goal"=>"BUT !","shot"=>"FRAPPE","save"=>"ARRÊT DU GARDIEN","woodwork"=>"SUR LE MONTANT","penalty"=>"PENALTY","offside"=>"HORS-JEU","red"=>"EXCLUSION","yellow"=>"CARTON JAUNE","substitution"=>"REMPLACEMENT","assistant"=>"L’ADJOINT","shout"=>"DEPUIS LA TOUCHE","order"=>"ORDRE DU BANC","injury"=>"BLESSURE",_=>null};
        public int LastFrameSteps {get;private set;}
        public bool BudgetLimited {get;private set;}
        public float EffectiveSpeed {get;private set;}
        public MatchBroadcast(MatchSimulation simulation)
        {
            this.simulation=simulation??throw new ArgumentNullException(nameof(simulation));
            QuietSpeed=simulation.State.HalfDuration==2700?60:12;
            observedEvents=simulation.State.events.Count;visibleUntil=simulation.State.clock+4;
        }
        // Vue de la copie : mêmes règles et même mémoire de détection que la vue affichée au moment de la copie.
        MatchBroadcast(MatchSimulation copy,MatchBroadcast shown)
        {
            simulation=copy;isScout=true;Mode=shown.Mode;QuietSpeed=shown.QuietSpeed;presentationSpeed=shown.presentationSpeed;Quiet=shown.Quiet;
            observedEvents=shown.observedEvents;visibleUntil=shown.visibleUntil;protectedReason=shown.protectedReason;protectedUntil=shown.protectedUntil;
            threatOwner=shown.threatOwner;threatPeriod=shown.threatPeriod;threatPosition=shown.threatPosition;
            flightSource=shown.flightSource;flightKind=shown.flightKind;flightSequence=shown.flightSequence;previousFlightElapsed=shown.previousFlightElapsed;
        }
        void DropScout(){scoutSim=null;scoutView=null;leadStart.Clear();leadEnd.Clear();}
        // Empreinte d'un instant du match : tirages (graine), ballon, joueurs, score, événements. Deux matchs qui la partagent pas après pas jouent la même suite.
        static int Print(MatchState m)
        {
            unchecked{
                int h=(int)m.seed*31+m.events.Count;h=h*31+m.score[0]*7+m.score[1];h=h*31+m.ball.position.x.GetHashCode();h=h*31+m.ball.position.z.GetHashCode();
                float x=0,z=0,fitness=0;foreach(var a in m.actors){x+=a.position.x;z+=a.position.z;fitness+=a.fitness;}
                return (h*31+x.GetHashCode())*31+z.GetHashCode()+fitness.GetHashCode()*17+m.pendingSubstitutions.Count;
            }
        }
        static int Tick(MatchState m)=>(int)Math.Round(m.clock*10)+m.period*100000;
        // Avance la copie jusqu'à ScoutLead secondes devant le match affiché et note les temps forts qu'elle ouvre.
        void RunScout()
        {
            var m=simulation.State;
            if(isScout||!Enabled||m.halfTime||m.finished){if(scoutSim!=null)DropScout();return;}
            if(scoutSim==null||scoutView.Mode!=Mode){DropScout();scoutSim=simulation.Fork();scoutView=new MatchBroadcast(scoutSim,this);scoutResumedAt=-100;verifiedTick=Tick(m);ScoutResyncs++;}
            var s=scoutSim.State;scoutView.presentationSpeed=presentationSpeed;
            while(scoutBudget>0&&!s.halfTime&&!s.finished&&s.clock<m.clock+ScoutLead){
                bool stopped=s.restart>0,quiet=scoutView.Quiet;
                scoutSim.Advance(MatchSimulation.Step);scoutBudget--;
                int tick=Tick(s);scoutTicks[tick&511]=tick;scoutPrints[tick&511]=Print(s);
                if(stopped&&s.restart<=0)scoutResumedAt=s.clock;
                scoutView.Refresh();
                if(!quiet||scoutView.Quiet||s.halfTime||s.finished)continue;
                // Coup de pied arrêté : la mise en place est déjà le début de l'action. Jeu en cours : remonter à ce qui l'a lancée.
                float trigger=s.clock,start=s.restart>0?trigger:Math.Min(trigger-MinContext*ContextScale,Math.Max(trigger-MaxContext*ContextScale,Math.Max(s.turnoverAt-RecoveryContext,scoutResumedAt-RestartContext)));
                leadStart.Add(start);leadEnd.Add(trigger);
            }
        }
        bool ScoutBehind=>scoutSim!=null&&!scoutSim.State.halfTime&&!scoutSim.State.finished&&scoutSim.State.clock<simulation.State.clock+ScoutLead;
        // Le match affiché doit suivre pas après pas ce que la copie a joué ; sinon (consigne, remplacement, reprise) elle repart d'ici.
        void VerifyScout()
        {
            if(scoutSim==null)return;var m=simulation.State;int tick=Tick(m);if(tick==verifiedTick)return;verifiedTick=tick;
            if(m.halfTime||m.finished)return;
            if(scoutTicks[tick&511]!=tick||scoutPrints[tick&511]!=Print(m))DropScout();
        }
        bool AnnouncedAt(float clock){for(int i=0;i<leadStart.Count;i++)if(clock>=leadStart[i]&&clock<=leadEnd[i])return true;return false;}
        // Ouvre le direct au début anticipé d'une action, ou le garde ouvert quand la suivante est proche.
        void FollowScout(MatchState m)
        {
            for(int i=leadStart.Count-1;i>=0;i--){
                if(m.clock>leadEnd[i]){leadStart.RemoveAt(i);leadEnd.RemoveAt(i);continue;}
                if(m.clock<leadStart[i]-(m.clock<visibleUntil?BridgeGap:0))continue;
                ShowLive(leadEnd[i]-m.clock+MatchSimulation.Step,BuildupReason);
            }
        }
        public void ShowLive(float seconds=5,string reason="Retour au direct")
        {visibleUntil=Math.Max(visibleUntil,simulation.State.clock+seconds);Reason=simulation.State.clock<protectedUntil?protectedReason:reason;Quiet=false;}
        void ShowEvent(string kind,string reason)
        {
            // Scale visible windows by the selected live pace, preserving every
            // simulation step. Even at x10 a goal remains readable for five seconds.
            float window=kind=="goal"?Math.Max(7,5*presentationSpeed):kind=="shot"?Math.Max(5,2.1f*presentationSpeed):Math.Max(5,1.5f*presentationSpeed);
            if(kind=="goal"||simulation.State.clock>=protectedUntil){protectedReason=reason;protectedUntil=simulation.State.clock+window;}
            ShowLive(window,reason);
        }
        public void Refresh()
        {
            var m=simulation.State;
            // Le tableau de bord vient d'apparaître et un temps fort connu d'avance commence ici : le laisser lire, l'horloge attend.
            holding=!isScout&&Enabled&&Quiet&&quietSeconds<MinQuietSeconds&&!m.halfTime&&!m.finished&&AnnouncedAt(m.clock);
            if(holding)return;
            visibleUntil=exitWindow.Extend(simulation.ExitContact,m,Quiet,visibleUntil);
            if(observedEvents>m.events.Count)observedEvents=m.events.Count;
            while(observedEvents<m.events.Count){
                var e=m.events[observedEvents++];
                string reason=e.kind switch{"goal"=>"But !","shot"=>"Frappe","save"=>"Intervention du gardien","woodwork"=>"Sur le montant","penalty"=>"Penalty","red"=>"Exclusion","yellow"=>"Avertissement","injury"=>"Intervention médicale","substitution"=>"Changement de joueur",_=>null};
                bool major=e.kind=="goal"||(e.kind=="shot"&&e.xg>=KeyMomentShotQuality)||(e.kind=="save"&&m.clock<visibleUntil)||e.kind=="woodwork"||e.kind=="penalty"||e.kind=="red"||e.kind=="injury";
                if(reason!=null&&(Mode!=MatchViewingMode.KeyMoments||major))ShowEvent(e.kind,reason);
                if(Mode==MatchViewingMode.Extended&&(e.kind=="offside"||e.kind=="foul"))ShowEvent(e.kind,e.kind=="offside"?"Hors-jeu":"Faute sifflée");
                if(Enabled&&e.side==0&&(e.kind=="injury"||e.kind=="red"))PauseRequested=true;
            }
            if(m.halfTime||m.finished){Quiet=false;Reason=m.finished?"Fin de la rencontre":"Mi-temps";return;}
            if(!Enabled){Quiet=false;return;}
            string threat=Threat(m);
            if(threat!=null){ShowLive(Mode==MatchViewingMode.Extended?8:Mode==MatchViewingMode.KeyMoments?3:4,threat);}
            if(threat==null&&leadStart.Count>0)FollowScout(m);
            Quiet=Enabled&&m.clock>=visibleUntil;
        }
        string Threat(MatchState m)
        {
            var b=m.ball;
            if(m.restart>0){
                if(m.HalfDuration==2700&&m.phase=="free-kick"&&(!simulation.FreeKickDeliveryApproaching||m.restart>(Mode==MatchViewingMode.Extended?6:3)))return null;
                // Full-duration stoppages include retrieval and preparation.
                // Show the award through the event window, then return for
                // the actual delivery instead of filming 30 seconds of waiting.
                if(m.HalfDuration==2700&&(m.phase=="goal"||m.restart>(Mode==MatchViewingMode.Extended?12:6))&&m.phase!="kickoff")return null;
                if(m.phase=="goal")return "Célébration";
                if(m.phase=="penalty")return "Penalty";
                if(Mode==MatchViewingMode.KeyMoments)return m.phase=="free-kick"&&b.position.x*simulation.Direction(m.restartSide)>28.5f&&Math.Abs(b.position.z)<14?"Coup franc dangereux":null;
                if(m.phase=="corner")return "Corner";
                if(m.phase=="free-kick"&&b.position.x*simulation.Direction(m.restartSide)>16)return "Coup franc dangereux";
                if(m.phase=="kickoff")return "Engagement";
                return null;
            }
            if(b.kind=="shot"||b.goalAttempt)return Mode!=MatchViewingMode.KeyMoments||m.shotXg>=KeyMomentShotQuality?"Frappe en cours":null;
            if(b.held)return null;
            int side=MatchSimulation.PossessionSide(m);if(side<0)side=b.side;
            int direction=simulation.Direction(side);
            float progress=b.position.x*direction;
            Actor owner=null,source=null,receiver=null;float deepest=-100,secondDeepest=-100;
            foreach(var actor in m.actors){
                if(actor.id==b.owner)owner=actor;if(actor.id==b.from)source=actor;if(actor.id==b.to)receiver=actor;
                if(actor.side==side||actor.sentOff)continue;float depth=actor.position.x*direction;
                if(depth>deepest){secondDeepest=deepest;deepest=depth;}else if(depth>secondDeepest)secondDeepest=depth;
            }
            bool committed=(b.kind=="cross"||b.kind=="cutback"||b.kind=="through")&&b.end.x*direction>27&&Math.Abs(b.end.z)<24;
            bool penetrating=b.kind=="pass"&&b.end.x*direction>36&&Math.Abs(b.end.z)<18&&
                (b.end.x-b.start.x)*direction>6&&receiver!=null&&simulation.ShotQuality(receiver)>.08f;
            if(Mode==MatchViewingMode.KeyMoments){committed=committed&&b.end.x*direction>38&&Math.Abs(b.end.z)<14&&receiver!=null&&simulation.ShotQuality(receiver)>.18f;penetrating=penetrating&&receiver!=null&&simulation.ShotQuality(receiver)>.18f;}
            bool buildup=Mode==MatchViewingMode.Extended&&(b.kind=="pass"||b.kind=="through"||b.kind=="cross")&&b.end.x*direction>18&&((b.end.x-b.start.x)*direction>8||Math.Abs(b.end.z-b.start.z)>25);
            if(committed||penetrating||buildup){
                int sequence=source?.actionSequence??0;
                bool fresh=flightSource!=b.from||flightKind!=b.kind||flightSequence!=sequence||b.elapsed<previousFlightElapsed;
                flightSource=b.from;flightKind=b.kind;flightSequence=sequence;previousFlightElapsed=b.elapsed;
                if(fresh)return committed||penetrating?"Ballon vers la surface":"Construction offensive";
            }
            if(owner!=null&&!owner.sentOff&&owner.slot>0){
                direction=simulation.Direction(owner.side);progress=owner.position.x*direction;
                bool finish=progress>32&&Math.Abs(owner.position.z)<18&&simulation.ShotQuality(owner)>.10f;
                var towardGoal=(new Point(direction*52.5f,0)-owner.position).Normalized;
                bool run=progress>32&&Math.Abs(owner.position.z)<22&&owner.velocity.x*direction>3&&
                    Point.Dot(owner.velocity.Normalized,towardGoal)>.75f&&
                    (simulation.ShotQuality(owner)>.08f||progress>secondDeepest-5);
                if(Mode==MatchViewingMode.KeyMoments){finish=finish&&progress>38&&simulation.ShotQuality(owner)>.18f;run=run&&finish;}
                bool transition=Mode==MatchViewingMode.Extended&&progress>10&&owner.velocity.x*direction>3&&Point.Dot(owner.velocity.Normalized,towardGoal)>.6f;
                // Presence in the final third is not itself a highlight. Open
                // the window for a real goal threat or advancing run, then
                // renew only after meaningful progress by that same carrier.
                bool fresh=threatOwner!=owner.id||threatPeriod!=m.period||
                    (owner.position.x-threatPosition.x)*direction>3||finish&&Point.Distance(owner.position,threatPosition)>6;
                if((finish||run||transition)&&fresh){threatOwner=owner.id;threatPeriod=m.period;threatPosition=owner.position;return finish?"Possibilité de frappe":run?"Percée vers la surface":"Transition offensive";}
            }
            return null;
        }
        public void Advance(float realSeconds,int liveSpeed)
        {
            if(float.IsNaN(realSeconds)||float.IsInfinity(realSeconds)||realSeconds<=0)return;
            int requestedSpeed=Math.Max(1,Math.Min(10,liveSpeed));
            if(requestedSpeed!=presentationSpeed&&simulation.State.clock<protectedUntil){float previousUntil=protectedUntil;protectedUntil=simulation.State.clock+(protectedUntil-simulation.State.clock)/presentationSpeed*requestedSpeed;visibleUntil+=protectedUntil-previousUntil;}
            presentationSpeed=requestedSpeed;
            PauseRequested=false;LastFrameSteps=0;BudgetLimited=false;EffectiveSpeed=0;scoutBudget=Quiet?ScoutStepsQuiet:ScoutStepsLive;quietSeconds=Quiet?quietSeconds+Math.Min(.1f,realSeconds):0;Refresh();
            if(PauseRequested)return;
            float startClock=simulation.State.clock;
            double remaining=Math.Min(.1f,realSeconds);
            // Reconsider at every 0.1 s boundary: an accelerated frame cannot
            // silently consume a whole shot, goal or medical interruption.
            while(remaining>1e-8&&!simulation.State.halfTime&&!simulation.State.finished&&!PauseRequested&&LastFrameSteps<64){
                RunScout();
                if(Quiet&&(ScoutBehind||holding))break; // hors direct, ne pas dépasser ce que la copie a déjà vu : attendre l'image suivante
                int speed=Quiet?Math.Max(4,Math.Min(simulation.State.HalfDuration==2700?120:24,QuietSpeed)):Math.Max(1,Math.Min(10,liveSpeed));
                double untilTick=Math.Max(1e-7,MatchSimulation.Step-simulation.State.remainder);
                double realStep=Math.Min(remaining,untilTick/speed);
                simulation.Advance(realStep*speed);remaining-=realStep;LastFrameSteps++;VerifyScout();Refresh();
            }
            BudgetLimited=LastFrameSteps>=64&&remaining>1e-8&&!simulation.State.halfTime&&!simulation.State.finished;
            EffectiveSpeed=(simulation.State.clock-startClock)/Math.Min(.1f,realSeconds);
        }
    }
}
