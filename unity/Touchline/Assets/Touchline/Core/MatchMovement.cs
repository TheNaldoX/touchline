using System;

namespace Touchline.Core
{
    public sealed partial class MatchSimulation
    {
        public Point MovementTarget(int index)=>targets[index];
        void Move()
        {
            if(State.ball.fixedStart&&State.ball.elapsed<0&&!HandDistribution(State.ball.kind)){
                if(State.restartTaker==null)MoveKickoffRestart();
                else foreach(var p in State.actors){if(p.sentOff)continue;var q=p.position;if(State.ball.penalty&&p.slot==0&&p.side!=State.restartSide)q=new Point(-Direction(p.side)*52.5f,0);MoveActor(p,q,4.8f);}
                ResolvePlayerContacts();return;
            }
            var m=State;var b=m.ball;var owner=Owner;var protectedBody=owner??CommittedKickerBody();var protectedKeeper=KeeperBodyInHands();int possession=PossessionSide(m);var transition=m.clock-m.turnoverAt<5;bool free=owner==null&&(b.kind=="none"||b.kind=="loose");
            for(int side=0;side<2;side++){firstPress[side]=coverPress[side]=-1;float first=10000,second=10000;
                var focus=DefensiveFocus(side);
                for(int i=0;i<22;i++){var p=m.actors[i];if(p.sentOff||p.side!=side||p.slot==0)continue;var d=Point.Distance(p.position,focus);if(Tactic(side).withoutBall[p.slot].y<36)d+=3;d+=(100-p.fitness)*.025f;d-=PressRoleKeep(p);
                    if(Tactic(side).withoutBall[p.slot].y<36&&b.position.x*Direction(side)<-30&&Math.Abs(b.position.z)<18)d-=2.65f;
                    if(d<first){second=first;coverPress[side]=firstPress[side];first=d;firstPress[side]=i;}else if(d<second){second=d;coverPress[side]=i;}}RememberPressRoles(side);}
            for(int side=0;side<2;side++)carrierDoubled[side]=CarrierDoubled(side,owner);
            AssignBoxMarks(m.actors);AssignForwardOption(owner);
            Actor supportFocus=owner;if(supportFocus==null&&possession>=0&&b.side==possession&&!string.IsNullOrEmpty(b.to)&&b.kind!="none"&&b.kind!="loose")supportFocus=Find(b.to);
            if(supportFocus!=null&&supportFocus.side!=possession)supportFocus=null;AssignCloseSupport(supportFocus);
            for(int i=0;i<22;i++){
                var p=m.actors[i];
                // A run in behind lasts a fixed time whatever happens to the ball.
                if(p.runBehind>0)p.runBehind=Math.Max(0,p.runBehind-Step);if(p.overlap>0)p.overlap=Math.Max(0,p.overlap-Step);if(p.thirdMan>0)p.thirdMan=Math.Max(0,p.thirdMan-Step);if(p.pressCommit>0)p.pressCommit=Math.Max(0,p.pressCommit-Step);
                if(PreparingFootDelivery(p)&&(b.owner!=p.id||p.sentOff)){p.action=p.velocity.Length>.4f?"run":"idle";p.actionTime=0;}
                if(p.sentOff){targets[i]=p.position;continue;}var dir=Direction(p.side);var has=possession==p.side;var t=Tactic(p.side);var slot=(has?t.withBall:t.withoutBall)[p.slot];var bx=b.position.x*dir;
                var q=RoleShape(p,t.Position(p.slot,has,bx),has);p.intent=has?"support":"shape";
                q.z+=b.position.z*dir*(has?.12f:.34f*DefensiveShiftFactor(Tactic(1-p.side).width));if(!has&&p.slot>0)q.z*=DefensiveSpreadFactor(Tactic(1-p.side).width);
                if(!has&&p.slot>0&&slot.y<60){float danger=Mathx.Clamp((-bx-20)/22,0,1)*(1-Mathx.Clamp(Math.Abs(b.position.z)/24,0,1));q.z*=1-.45f*danger;}
                if(has&&p.slot>0&&slot.duty!="defend"&&owner!=null&&p!=owner)q.z=HalfSpaceLane(q.z,b.position.z*dir,t.width);
                if(has&&p.slot>0){q.x+=slot.duty=="attack"?5:slot.duty=="defend"?-5:0;InstructionWithBall(p,t,ref q);
                    if(transition&&CounterOn(p.side)&&slot.duty!="defend"){q.x+=8+Math.Max(0,MentalityCommit(Tactic(1-p.side)))*MentalityCounterRunBonus;p.intent="counter";}
                    if(slot.y<MentalityBlockFromY)q.x+=RestDefenceAdvance(t); // mentalité offensive : l'arrière-garde monte avec le ballon, l'espace derrière elle grandit
                    if(slot.duty=="defend")q.x=Math.Min(q.x,bx-7);
                    if(bx>22&&slot.duty=="attack"){q.x=Math.Min(48,Math.Max(q.x,bx+7));p.intent="run-behind";}
                    if(owner!=null&&p!=owner&&slot.duty=="support"&&Point.Distance(p.position,owner.position)<18&&Safety(owner,p.position)<.45f){float lateral=p.position.z>=owner.position.z?1:-1;q.z+=lateral*3.5f*dir;q.x=Math.Min(q.x,bx+5);p.intent="show-for-pass";}
                    DeliverySupport(p,owner,ref q);
                    if(p.intent=="support"||p.intent=="run-behind")Overlap(p,owner,ref q);
                    if(owner==null&&p.intent=="support")ThirdMan(p,ref q);
                    if(owner!=null&&p!=owner&&!RunBehind(p,owner,slot.duty,ref q))q.x=Math.Min(q.x,OffsideLine(p.side)-.9f);
                    if(forwardOptionRunner[p.side]==i){q=forwardOptionSpot[p.side];p.intent="forward-option";}
                }
                if(!has&&p.slot>0){InstructionWithoutBall(p,t,ref q);if(slot.y<38)q.x-=LineStagger(p);}
                // Transition défensive lente : les joueurs engagés restent un temps à hauteur de leur position d'attaque après la perte du ballon.
                if(!has&&p.slot>0&&slot.y>=MentalityBlockFromY&&m.clock-m.turnoverAt<MentalityCommit(t)*MentalityTransitionDelay)q.x=Math.Max(q.x,t.Position(p.slot,true,bx).x);
                q=q*dir;
                if(has&&supportFocus!=null&&p!=supportFocus&&(p.intent=="support"||p.intent=="show-for-pass")&&CloseSupporter(i))q=CloseSupportTarget(supportFocus.position,q);
                if(p.slot==0){p.intent="keeper";q=KeeperTarget(p);}
                else if(p==owner){if(Point.Distance(p.carryTarget,p.position)<1)m.decision=Math.Min(m.decision,.1f);if(p.slot>0&&OpponentsOnCarry(p,p.carryTarget)>=CarryCrowdReactCount)m.decision=Math.Min(m.decision,CarryCrowdReactDelay+(100-Skill(p,"composure"))*CarryCrowdReactPerPoint);q=p.carryTarget;p.intent="carry";if(p.controlTime>0&&!MovingFootControl(p))q=p.position;}
                // Until contact, keep the visible supporting run instead of chasing the random endpoint.
                else if(b.to==p.id&&b.kind!="none"&&b.elapsed>=0){q=ReceptionTarget(p);p.intent="receive";}
                else if(!has){
                    var focus=DefensiveFocus(p.side);float focusX=focus.x*dir;
                    if(slot.y<38&&bx< -24)q.x=dir*Math.Max(-49.2f,Math.Min(q.x*dir,bx-3.2f));
                    bool recovering=transition&&!t.counterPress;
                    // Un porteur dans son propre tiers défensif est pressé par le
                    // joueur le plus proche dès que l'équipe presse un minimum.
                    bool highPress=focusX>HighPressZone&&t.pressing>=HighPressMinPressing;
                    // The engagement zone belongs to pressing intensity. Line height
                    // already positions the block; raising it must not also order a press.
                    bool trigger=focusX<PressTriggerX(t.pressing)||Space(focus,p.side,true)<4||free||highPress;
                    bool closeDelay=recovering&&Point.Distance(p.position,focus)<7;
                    // Ballon perdu haut : le plus proche presse aussitôt au lieu de se replier.
                    bool press=trigger&&(!recovering||closeDelay||highPress)||transition&&t.counterPress;
                    float radius=(PressRadiusBase+t.pressing*PressRadiusPerPressing+(transition&&t.counterPress?7:0)+RolePress(p))*(1+Drive(p)*DrivePressReach);
                    if(firstPress[p.side]==i&&press&&Point.Distance(p.position,focus)<radius){q=JockeyTarget(p,owner,focus-new Point(dir*(closeDelay?1.4f:.65f),0));p.intent=closeDelay?"delay":"press";}
                    else if(coverPress[p.side]==i&&press&&t.pressing>.35f&&Point.Distance(p.position,focus)<(radius+3)*(1+Understanding(p.side)*UnderstandingCoverReach)){q=JockeyCoverTarget(focus,dir,4.8f-t.pressing*2,firstPress[p.side]>=0&&m.actors[firstPress[p.side]].pressCommit<=0?JockeyStand(p.side,owner):0);p.intent="cover";}
                    else{
                        // Track a runner only inside this player's zone; retain cover.
                        bool tight=Instruction(t,p.slot)==TightMarking;Actor threat=null;float best=tight?TightMarkingReach:DefaultMarkingReach;foreach(var o in m.actors)if(!o.sentOff&&o.side!=p.side&&o.slot>0&&!(o==owner&&(carrierDoubled[p.side]||CarrierLeftToPressers&&firstPress[p.side]!=i&&coverPress[p.side]!=i))){float d=Point.Distance(o.position,q)-(RunnerFor(p,o,dir)?RunnerReachBonus:0)-MarkKept(p,o);if(d<best&&o.position.x*dir<p.position.x*dir+12){best=d;threat=o;}}
                        if(slot.y<60)threat=CloseGoalSideMark(p,threat,m.actors,dir);
                        bool boxMarked=boxMark[p.side][i]!=null;if(boxMarked){threat=boxMark[p.side][i];}bool runs=threat!=null&&RunnerFor(p,threat,dir);RememberMark(p,threat,dir);
                        if(threat!=null&&slot.y<60){q=boxMarked?Point.Lerp(q,threat.position-new Point(dir*BoxMarkGoalSide,0),BoxMarkPull):Point.Lerp(q,threat.position-new Point(dir*2,0),(tight?TightMarkingPull:.30f)+Skill(p,"defensiveAwareness")*.003f+RoleMark(p)+RunnerPull(p,threat,dir,runs));p.intent=threat==owner?"mark-carrier":"mark";q=RunnerInterception(p,threat,q,dir,boxMarked,runs);}
                        if(!boxMarked&&focusX< -24&&slot.y<60){float behind=slot.y<38?4.2f:1.2f;q.x=dir*Math.Max(-49,Math.Min(q.x*dir,focusX-behind));}
                        if(recovering&&!boxMarked){q.x-=dir*5;p.intent="recover";}
                    }
                }
                if(!has&&owner!=null&&owner.side!=p.side&&OneOnOneChase(p,owner,ref q))p.intent="recover-chase";
                // Against a cross the two nearest defenders attack the flight
                // itself, like the intended receiver does, instead of standing
                // on the attacker's body while the ball drops over them.
                if(!has&&p.slot>0&&b.kind=="cross"&&b.elapsed>=0&&string.IsNullOrEmpty(b.owner)&&b.side!=p.side&&(firstPress[p.side]==i||coverPress[p.side]==i)&&Point.Distance(p.position,b.end)<14){q=ReceptionTarget(p);p.intent="attack-cross";}
                if(!has&&p.slot>0&&p.intent!="attack-cross"&&ZoneTarget(i,owner,out var zone)){q=zone;p.intent="zone";}
                if(free&&firstPress[p.side]==i){q=b.position+b.velocity*Mathx.Clamp(Point.Distance(p.position,b.position)/9,0,.65f);p.intent="loose-ball";}
                if(protectedBody!=null&&p.side!=protectedBody.side&&p.slot>0)q=ShieldSafePressTarget(p,protectedBody,q);
                if(protectedKeeper!=null&&p!=protectedKeeper)q=KeeperBodySafeTarget(p,protectedKeeper,q);
                if(p.action=="tackle"&&p.actionKind==StandingDuel&&p.actionTime>0){q=p.position;p.intent="duel";}
                if(PreparingFootDelivery(p)){q=p.position;p.intent="prepare-delivery";}
                if(p.actionTime>0&&(p.action=="kick"||p.action=="header"||p.action=="dive"||p.action=="claim"||p.action=="throw"||p.action=="keeper-hold"||p.action=="place-ball"||p.action=="keeper-rise"||HandDistribution(p.action)))q=p.position;
                bool stride=StrideDelivery(p);if(stride)q=p.position+p.velocity.Normalized*StrideDeliveryLead;
                if(ContactMobility(p)>0)foreach(var other in m.actors){if(other==p||other.sentOff)continue;var delta=p.position-other.position;float d=delta.Length;if(d<1.35f&&d>.02f)q+=delta/d*((1.35f-d)*1.5f);}
                // Formation margins must not stop a player reaching a ball
                // that is still in play beside the touchline or goal line.
                bool pursuing=p.intent=="loose-ball"||p.intent=="receive"||p.intent=="sweep"||TrackingCarrier(p);
                float limit=pursuing||p.slot==0&&b.penalty&&b.elapsed<0?52.5f:51.5f;
                float lateralLimit=pursuing?33.8f:32.5f;
                // Legal receptions can place a body beyond the formation's
                // interior margin. A planted kick/tackle must not slide back
                // inside solely because its stationary waypoint is clamped.
                if(p.intent=="shape"){float understanding=Understanding(p.side);if(understanding<0)q=Point.Lerp(q,p.position,-understanding*ShapeLagShare);}
                targets[i]=ContactMobility(p)==0&&!stride?p.position:new Point(Mathx.Clamp(q.x,-limit,limit),Mathx.Clamp(q.z,-lateralLimit,lateralLimit));
            }
            HoldBackLine(m.actors,possession);
            for(int i=0;i<22;i++){
                var p=m.actors[i];if(p.sentOff)continue;float maxSpeed=(4.1f+Skill(p,"sprintSpeed")*.043f)*(.74f+p.fitness*.0026f);
                if(p.injured)maxSpeed*=.65f;if(p==owner)maxSpeed*=TransitionAttack(p)?.80f*TransitionCarrySpeed(p):.80f;if(p.intent=="shape"||p.intent=="support")maxSpeed*=.76f*(1+Drive(p)*DriveShapeSpeed);
                if(p.intent=="counter"&&p!=owner)maxSpeed*=TransitionRunSpeed;
                if(possession>=0&&p.side!=possession&&CounterOn(possession)&&State.clock-State.turnoverAt<TransitionRecoveryWindow)maxSpeed*=TransitionRecoveryFactor(p,owner);
                if(p.intent=="press")maxSpeed*=(.83f+Tactic(p.side).pressing*.17f)*(1+Drive(p)*DrivePressSpeed);
                if(StrideDelivery(p))maxSpeed=Math.Min(maxSpeed,Math.Min(p.velocity.Length,StrideDeliveryMaxSpeed));
                var goal=ArrivalGoal(i,p,targets[i]);if(arrivalOn[i]){maxSpeed*=CruiseFactor(p.id);maxSpeed=Math.Min(maxSpeed,JogCeiling(Point.Distance(goal,p.position)));}
                MoveActor(p,goal,maxSpeed); // targets[i] reste la destination tactique brute (affichage, tests) ; le joueur suit la destination lissée
                p.fitness=Mathx.Clamp(p.fitness-(Step*State.LegacyTimeScale)*(.012f+p.velocity.Length*p.velocity.Length*.0006f)*(1.2f-Skill(p,"stamina")*.004f)*FatigueFactor(p)*(State.weather?.FatigueFactor??1f),15,100);
            }
            ResolvePlayerContacts();
        }
        const float PressTriggerBase=-18f,PressTriggerSlope=35f; // m (repère de l'équipe) : le pressing se déclenche quand le porteur est avant cette abscisse ; 0 = milieu de terrain
        public static float PressTriggerX(float pressing)=>PressTriggerBase+pressing*PressTriggerSlope;
        // Mentalité (0-1, 0,5 neutre) ramenée à -1…+1 : positif = engagement offensif.
        // Mentalité et risque : une équipe offensive (+1) accepte des passes moins sûres (seuil de sécurité abaissé de MentalityRiskSafety), donc plus de ballons perdus au milieu ; une équipe prudente (-1) relève le seuil. Hors centres.
        public const float MentalityRiskSafety=.25f; // seuil de sécurité d'une passe (0-1) par point de mentalité (-1…+1)
        public static float MentalityRiskShift(Tactic t,string candidate)=>candidate=="cross"?0:MentalityCommit(t)*MentalityRiskSafety;
        static float MentalityCommit(Tactic t)=>Mathx.Clamp((t.mentality-.5f)*2,-1,1);
        const float MentalityOpenSpaceMin=.3f;     // engagement adverse (−1…+1) à partir duquel le ballon récupéré lance une contre-attaque même sans consigne
        // Contre-attaque : consigne explicite, ou adversaire engagé qui a laissé de l'espace derrière lui.
        bool CounterOn(int side)=>Tactic(side).counterAttack||State.possessionSide==side&&(State.turnoverCounter||MentalityCommit(Tactic(1-side))>=MentalityOpenSpaceMin&&State.turnoverPassed>=MentalityPassedMin);
        const int MentalityPassedMin=3;             // adversaires de champ derrière le ballon récupéré pour qu'un bloc engagé (mentalité) ouvre vraiment l'espace : sans cela l'adversaire jouait en contre à chaque récupération (possession +8 points)
        const float MentalityCounterRunBonus=10f;   // m : course supplémentaire des contre-attaquants face à un adversaire engagé à +1
        public static float RestDefenceAdvance(Tactic t)=>Math.Max(0,MentalityCommit(t))*MentalityRestDefenceAdvance;
        public const float MentalityRestDefenceAdvance=8f; // m : avancée des défenseurs avec le ballon à mentalité +1 (0 à mentalité neutre ou prudente)
        const float MentalityBlockFromY=36f;       // profondeur (0-100) à partir de laquelle un poste est « devant » l'arrière-garde
        const float MentalityTransitionDelay=2f;   // s : durée pendant laquelle les engagés restent devant après une perte, à mentalité +1
        const float PressRadiusBase=8f,PressRadiusPerPressing=12f; // m : rayon d'engagement du presseur = base + pressing (0-1) × pente
        // Meet a travelling pass at a reachable point instead of blindly running
        // to its original endpoint. Heights exclude balls still out of reach.
        public Point ReceptionTarget(Actor player)
        {
            var b=State.ball;
            if(b.duration<=0||b.kind=="none"||b.kind=="loose")return b.end;
            float remaining=Math.Max(0,b.duration-b.elapsed);
            float topSpeed=(4.1f+Skill(player,"sprintSpeed")*.043f)*(.74f+player.fitness*.0026f)*(player.injured?.65f:1);
            float acceleration=3+Skill(player,"acceleration")*.055f;
            float receptionHeight=b.kind=="cross"?(player.slot==0?2.3f:HeaderMaximumHeight(player)):1.05f;
            for(float time=.12f;time<remaining;time+=.12f){
                float elapsed=b.elapsed+time;if(elapsed<0)continue;
                float u=Mathx.Clamp(elapsed/b.duration,0,1);
                float height=b.startHeight+(b.endHeight-b.startHeight)*u+(float)Math.Sin(Math.PI*u)*b.loft;
                if(height>receptionHeight)continue;
                var point=Point.Lerp(b.start,b.end,u);var delta=point-player.position;
                float initial=Math.Max(0,Point.Dot(player.velocity,delta.Normalized));
                float ramp=Mathx.Clamp((topSpeed-initial)/acceleration,0,time);
                float reach=initial*ramp+.5f*acceleration*ramp*ramp+topSpeed*(time-ramp);
                if(delta.Length<=reach+.55f)return point;
            }
            return b.end;
        }
        Point KeeperTarget(Actor p)
        {
            var b=State.ball;var dir=Direction(p.side);var depth=Math.Max(1,b.position.x*dir+52.5f);var offset=Mathx.Clamp(depth*.11f,1,4.5f+Tactic(p.side).line*1.5f)*RoleKeeperDepth(p);
            var q=new Point(dir*(-52.5f+offset),Mathx.Clamp(b.position.z*offset/depth,-3.2f,3.2f));
            if(b.penalty&&b.kind=="shot"&&b.elapsed<0)return new Point(-dir*52.5f,0);
            if(b.to==p.id&&b.side==p.side&&b.elapsed>=0)return ReceptionTarget(p);
            var owner=Owner;
            bool rush=owner!=null&&owner.side!=p.side&&depth>=KeeperCloseAngleDepth&&KeeperRushes(p,owner,depth); // au-delà de la zone de fermeture d'angle ordinaire
            if(owner!=null&&owner.side!=p.side&&(rush||depth<17&&Math.Abs(b.position.z)<10)){
                float cover=Space(b.position,p.side,true);
                if(cover>4||rush){
                    float advance=Mathx.Clamp(depth*.43f,1.5f,rush?KeeperRushMaxAdvance:7);
                    // Stand on the angular bisector of the two goalposts.
                    // The same forward advance then leaves equal shot angles
                    // on either side, including an attacker approaching wide.
                    var nearPost=new Point(-depth,3.66f-b.position.z).Normalized;
                    var farPost=new Point(-depth,-3.66f-b.position.z).Normalized;
                    var bisector=nearPost+farPost;
                    float lateral=b.position.z+(advance-depth)*bisector.z/bisector.x;
                    q=new Point(dir*(-52.5f+advance),Mathx.Clamp(lateral,-5,5));p.intent="close-angle";
                }
            }
            if(owner==null&&(b.kind=="loose"||b.kind=="none"||b.kind=="through")&&InOwnArea(p,b.position)&&b.height<1.6f){
                var intercept=b.position+b.velocity*.3f;float keeperTime=Point.Distance(p.position,intercept)/6;
                float attackerTime=Space(intercept,1-p.side)/7.5f;
                if(InOwnArea(p,intercept)&&keeperTime+.15f<attackerTime+RoleSweep(p)){q=intercept;p.intent="sweep";}
            }
            if(owner==null&&BallPathIntoGoal(p,out var path)){q=path;p.intent="sweep";}
            return AnticipateKeeperShot(p,q);
        }
        // Passe non reprise qui file vers le but (elle roule, ou un centre retombe) : le gardien se met sur sa trajectoire.
        // Resté sur l'axe ballon–centre du but, il le regardait passer à 1,5 m et entrer (0,08 but par match sans tir).
        public const float KeeperPathMinSpeed=3f;      // m/s vers le but : en dessous, le ballon mourra avant la ligne
        public const float KeeperPathPostMargin=.5f;   // m au-delà du poteau : trajectoire encore couverte (ballon qui frôle le montant)
        public const float KeeperPathMaxHeight=2.3f;   // m : au-dessus, ballon hors de portée de prise (même limite que la réception gardien)
        public const float KeeperPathLineGap=.3f;      // m : le gardien se place devant sa ligne, jamais dessus
        bool BallPathIntoGoal(Actor keeper,out Point target)
        {
            target=default;var b=State.ball;int dir=Direction(keeper.side);
            // Seulement une passe que personne n'a reprise : une passe encore destinée à un attaquant reste son duel, et un tir dévié ou
            // repoussé garde son issue (étendue à tout ballon libre, la règle retirait 0,26 but par match au lieu de 0,08).
            if(b.held||b.kind!="loose"||!b.unreceivedPass||b.goalAttempt||b.height>KeeperPathMaxHeight)return false;
            float towardGoal=-b.velocity.x*dir;if(towardGoal<KeeperPathMinSpeed)return false;
            float line=-dir*52.5f,time=(line-b.position.x)/b.velocity.x;if(time<=0)return false;
            if(Math.Abs(b.position.z+b.velocity.z*time)>3.66f+KeeperPathPostMargin)return false;
            var along=b.velocity.Normalized;float s=Math.Max(0,Point.Dot(keeper.position-b.position,along));
            var point=b.position+along*s;
            if(point.x*dir< -52.5f+KeeperPathLineGap)point=b.position+along*Math.Max(0,(dir*(-52.5f+KeeperPathLineGap)-b.position.x)/along.x);
            if(!InOwnArea(keeper,point))return false;
            target=point;return true;
        }
        // Passe dans la foulée : un joueur de champ lancé qui fait une passe au sol garde son cap pendant le geste, à son allure ramenée au
        // trot (StrideDeliveryMaxSpeed), au lieu de freiner jusqu'à l'arrêt puis de repartir. Sans accélération : l'allure ne monte pas pendant le geste.
        public static float StrideDeliveryMinSpeed=2f,StrideDeliveryMaxSpeed=3.4f; // m/s : en dessous de la première, passe à l'arrêt (comme avant) ; 0 pour la seconde coupe la règle
        const float StrideDeliveryLead=3f;      // m : destination tenue devant lui pendant le geste
        const float StrideDeliveryHeight=.3f;   // m : ballon au sol seulement (le geste affiché dans la foulée n'existe que pour lui)
        bool StrideDelivery(Actor p)=>StrideDeliveryMaxSpeed>0&&p.slot>0&&State.restart<=0&&p.actionTime>0&&p.action=="kick"&&p.actionHeight<StrideDeliveryHeight
            &&(p.actionKind=="pass"||p.actionKind=="through"||p.actionKind=="cutback")&&p.velocity.Length>StrideDeliveryMinSpeed;
        static bool MovingFootControl(Actor p)
        {
            const float RunningTouchSpeed=1.5f; // m/s: a planted reception must not start a new sprint
            const float AlignedTouchCosine=.7f; // retain motion only within about 45 degrees of the carry
            return p.action=="control"&&p.actionKind=="control-foot"&&p.velocity.Length>RunningTouchSpeed
                &&Point.Dot(p.velocity.Normalized,(p.carryTarget-p.position).Normalized)>AlignedTouchCosine;
        }
        // Tacle debout : le clip joué sur place ne suit pas le déplacement du corps, donc toute vitesse restante devient un
        // glissement visible du pied d'appui. Le défenseur freine pendant la préparation (appui qui se plante) puis franchement
        // une fois le contact résolu (retrait). La résolution du contact et des fautes garde la vitesse d'approche.
        public const float StandingDuelPrepareBrake=0f;public static float StandingDuelRecoverBrake=15f; // m/s² : décélération pendant la préparation / le retrait du tacle (20 avant : 69 sauts de vitesse de plus de 16 m/s² par match ; 15 arrête encore un sprinteur avant la fin du retrait)
        public static float StandingDuelAcceleration(Actor p,float acceleration)
        {
            if(p.action!="tackle"||p.actionTime<=0)return acceleration;
            if(p.actionKind==CarrierPressurePoke)return Math.Max(acceleration,StandingDuelRecoverBrake); // chipé sans clip dédié : le corps s'arrête, le pied d'appui ne glisse pas
            if(p.actionKind!=StandingDuel)return acceleration;
            return Math.Max(acceleration,p.actionTime>TackleRecovery?StandingDuelPrepareBrake:StandingDuelRecoverBrake);
        }
        void MoveActor(Actor p,Point target,float maxSpeed)
        {
            if(AdvanceKeeperLaunch(p))return;
            if(AdvanceAerialAction(p))return;
            if(AdvanceGroundAction(p))return;
            var delta=target-p.position;bool motion=MotionFree(p);float speed=motion?MotionSpeed(p,delta.Length,maxSpeed):Math.Min(delta.Length*2,maxSpeed);var desired=delta.Normalized*speed;var acceleration=(3+Skill(p,"acceleration")*.055f)*BodyAcceleration(p);acceleration=StandingDuelAcceleration(p,acceleration);
            var carrier=Owner??CommittedKickerBody();
            desired=SteadyPace(p,carrier,delta,desired,maxSpeed);
            desired=HoldOffThird(p,carrier,desired);
            if(carrier!=null&&p.side!=carrier.side&&p.slot>0&&TrackingCarrier(p)&&(p.action=="run"||p.action=="idle")&&Point.Distance(p.position,carrier.position)<6){
                // The pressure waypoint moves with the carrier. Feed forward
                // that motion, then correct the remaining distance; otherwise
                // pursuing players permanently trail a moving shoulder point.
                desired+=carrier.velocity;if(desired.Length>maxSpeed)desired=desired.Normalized*maxSpeed;
            }
            if(carrier!=null&&p.side!=carrier.side&&p.slot>0&&(p.action=="run"||p.action=="idle"))desired=ControlledPressVelocity(p,carrier,desired,maxSpeed);
            var straight=desired;desired=AvoidBodies(p,carrier,target,desired,maxSpeed);
            // Un joueur qui contourne un corps garde son acceleration entiere : avec la retenue il n'evitait plus a temps (chocs loin du ballon 55 -> 77 sur le match de BodyAvoidanceTests).
            bool dodging=(desired-straight).Length>DodgeThreshold;if(dodging)acceleration=StandingDuelAcceleration(p,3+Skill(p,"acceleration")*.055f);else acceleration=PaceAcceleration(p,carrier,acceleration);
            if(p.velocity.Length>1&&Point.Dot(p.velocity.Normalized,desired.Normalized)<.2f&&p.action!="tackle")acceleration*=1.25f; // le freinage du tacle est déjà fixé : majoré, il dépassait 16 m/s² (saut de vitesse)
            var protectedKeeper=KeeperBodyInHands();
            if(protectedKeeper!=null&&p!=protectedKeeper&&(p.action=="run"||p.action=="idle")){var around=KeeperBodySafeVelocity(p,protectedKeeper,desired,maxSpeed);if((around-desired).Length>DodgeThreshold)dodging=true;desired=around;} // contourner le gardien qui tient le ballon : même accélération qu'un évitement
            if(motion)acceleration=MotionAcceleration(p,acceleration,dodging);
            var change=desired-p.velocity;var maxChange=acceleration*Step;if(change.Length>maxChange)change=change.Normalized*maxChange;
            p.velocity+=change;p.position+=p.velocity*Step;p.position.x=Mathx.Clamp(p.position.x,-52.5f,52.5f);p.position.z=Mathx.Clamp(p.position.z,-33.8f,33.8f);p.stride+=p.velocity.Length*Step;
            var look=p.action=="tackle"&&p.actionKind==StandingDuel?p.actionTarget-p.position:p.slot==0?State.ball.position-p.position:p.velocity;
            look=KeeperDistributionLook(p,look);
            if(PreparingFootDelivery(p))look=p.actionTarget-p.position;
            // Slow jockeying and retreat keep the body facing the ball, as
            // their rendered defensive stance already does. Facing velocity
            // here would make a backpedalling defender unable to attempt a
            // legal poke visibly in front of him.
            if(carrier!=null&&p.side!=carrier.side&&p.slot>0&&(p.action=="run"||p.action=="idle")&&p.velocity.Length<3.2f&&Point.Distance(p.position,State.ball.position)<6)look=State.ball.position-p.position;
            if(FacesBall(p))look=State.ball.position-p.position;
            if(look.Length>.25f&&p.action!="kick"&&p.action!="dive"&&p.action!="header"&&p.action!="throw"){float angle=(float)Math.Atan2(look.x,look.z);float turn=angle-p.angle;while(turn>Math.PI)turn-=(float)Math.PI*2;while(turn< -Math.PI)turn+=(float)Math.PI*2;float turnRate=PreparingFootDelivery(p)?PrepareTurnRate:5;float applied=Mathx.Clamp(turn,-Step*turnRate,Step*turnRate);p.angle+=applied;moveTurn[p.side*11+p.slot]=applied;}
            else moveTurn[p.side*11+p.slot]=0;
            bool footPreparation=PreparingFootDelivery(p);
            p.actionTime=Math.Max(0,p.actionTime-Step);if(p.actionTime==0&&!FinishKeeperAction(p)){p.action=p.velocity.Length>.4f?"run":"idle";if(footPreparation)p.actionKind=PreparedFootDelivery;}
        }
    }
}

