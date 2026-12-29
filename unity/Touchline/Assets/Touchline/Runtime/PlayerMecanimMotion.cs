using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Touchline.Core;

namespace Touchline
{
    // Animation par mouvements capturés (Mixamo, Humanoid) jouée sur le squelette
    // du joueur Touchline via un graphe Playables évalué à chaque image :
    // déplacements (arrêt, course, conduite de balle) mélangés selon la vitesse,
    // gestes (frappe, passe, tête, tacle, gardien…) calés pour que l'instant de
    // contact du clip tombe sur l'instant de contact décidé par le moteur.
    public sealed partial class PlayerView
    {
        // Réglage : animations capturées (true) ou animation procédurale historique.
        public static bool UseMecanim=true;

        // QA : les 12 clips ajoutés doivent être chargés par Resources.LoadAll("Animations/Mixamo") (ligne TL_QA_CLIPS dans logcat).
        static readonly string[] QaNewClips={"Jog Forward Slow","Jog Forward Fast","Standard Run Slow","Standard Run Fast","Soccer Idle Look Around","Soccer Idle Weight Shift","Turn 180","Turn 90","Celebration Fist Pump","Celebration Arms Out Run","Celebration Knee Slide","Dejected Idle"};
        static void QaClipReport(Dictionary<string,AnimationClip> loaded){var missing=new List<string>();foreach(var n in QaNewClips)if(!loaded.ContainsKey(n))missing.Add(n);QaProbe.Mark("CLIPS","loaded="+loaded.Count+" new="+(QaNewClips.Length-missing.Count)+"/"+QaNewClips.Length+(missing.Count>0?" missing="+string.Join("|",missing):""));}
        static Dictionary<string,AnimationClip> mecanimClips;
        static Dictionary<string,AnimationClip> MecanimClips{get{
            if(mecanimClips==null){mecanimClips=new Dictionary<string,AnimationClip>();foreach(var clip in Resources.LoadAll<AnimationClip>("Animations/Mixamo"))if(clip!=null&&!clip.name.StartsWith("__preview__"))mecanimClips[clip.name]=clip;
                // Marche : cycle de la base CMU (Resources/Animations/CMU), garde seulement si Unity l'a importe en Humanoid.
                foreach(var clip in Resources.LoadAll<AnimationClip>("Animations/CMU"))if(clip!=null&&clip.humanMotion&&!clip.name.StartsWith("__preview__"))mecanimClips[clip.name]=clip;
                if(QaProbe.Requested)QaClipReport(mecanimClips);
                // Load only the selected gestures, not the entire personal capture library.
                var soccerPass=Resources.Load<AnimationClip>("Animations/RohrSoccer/"+CapturedInsidePass);
                if(soccerPass!=null&&soccerPass.humanMotion)mecanimClips[CapturedInsidePass]=soccerPass;
                foreach(var name in new[]{CapturedPowerKick,CapturedPlacedKick,CapturedDrivenKick,CapturedCelebration,CapturedTurnCelebration,CapturedThrow,CapturedLowCatch}){
                    var capture=Resources.Load<AnimationClip>("Animations/RohrSoccer/"+name);
                    if(capture!=null&&capture.humanMotion)mecanimClips[name]=capture;
                }
            }
            return mecanimClips;}}
        const string IdleClip="Soccer Idle",JogClip="Jog Forward",DribbleClip="Dribble",KeeperIdleClip="Goalkeeper Idle";
        const string CapturedInsidePass="Rohr_08_Side_Foot_Kick";
        const string CapturedPowerKick="Rohr_09_Power_Kick",CapturedPlacedKick="Rohr_10_Penalty_Kick_01",CapturedDrivenKick="Rohr_11_Penalty_Kick_02";
        const string VictoryClip="Victory";
        const string CapturedCelebration="Rohr_13_Goal_Celebration_02";
        const string CapturedTurnCelebration="Rohr_14_Goal_Celebration_03";
        const string CapturedThrow="Rohr_07_Throw_In",CapturedLowCatch="Rohr_17_Goalkeeper_Save_03";
        const string RunClip="Standard Run",SprintClip="Two Cycle Sprint",JogBackClip="Jog Backward",RunBackClip="Run Backward",StrafeLeftClip="Jog Strafe Left",StrafeRightClip="Jog Strafe Right";
        // Clips créés par édition des courbes FBX (tools/FbxCurves) ; chacun a un repli sur le clip d'origine si absent.
        const string IdleLookClip="Soccer Idle Look Around",IdleShiftClip="Soccer Idle Weight Shift",DejectedClip="Dejected Idle";
        const string FistPumpClip="Celebration Fist Pump",ArmsOutRunClip="Celebration Arms Out Run",KneeSlideClip="Celebration Knee Slide";
        const string Turn180Clip="Turn 180",Turn90Clip="Turn 90";
        const string JogSlowClip="Jog Forward Slow",JogFastClip="Jog Forward Fast",RunSlowClip="Standard Run Slow",RunFastClip="Standard Run Fast";
        // Rapport vitesse du clip / clip d'origine (intervalles entiers à 30 images/s : 25/29, 25/22, 22/26, 22/19).
        const float JogSlowFactor=25f/29f,JogFastFactor=25f/22f,RunSlowFactor=22f/26f,RunFastFactor=22f/19f;
        public static bool MecanimReady=>MecanimClips.ContainsKey(IdleClip)&&MecanimClips.ContainsKey(JogClip);
        // Marche (CMU, sujet 35, essai 01 : foulee de 1,44 m en 1,117 s). Sans ce clip, un joueur a 1,3 m/s trottait au ralenti (clip de trot a 70 % de sa cadence).
        const string WalkClip="Walk Forward";
        const float WalkNaturalSpeed=1.29f;                 // m/s, mesuree sur le cycle
        const float WalkBelow=1.75f,JogAbove=2.05f;         // m/s : en dessous il marche, au-dessus il trotte ; entre les deux il garde son allure
        const float WalkBlendRate=5f;                       // 1/s : fondu marche <-> trot
        public static bool WalkReady=>MecanimClips.ContainsKey(WalkClip);
        public static bool WalkEnabled=true;                // film temoin : meme match sans la marche
        public static float WalkTarget(float current,float speed)=>speed<WalkBelow?1:speed>JogAbove?0:current>=.5f?1:0;
        public float WalkWeight=>walkBlend;

        // Deplacements captures de la base CMU (tools/Blender/make_cmu_clips.py, liste MOVES). Chacun a son interrupteur pour les films temoins.
        // Arret de course (sujet 104, essai 56) : course a 4,2 m/s, freinage en petits pas, debout. Le clip n'est pas joue a sa cadence :
        // il est lu a l'instant ou la capture allait a la vitesse reelle du joueur, pour que ses appuis avancent comme le corps.
        const string RunStopClip="Run Stop";
        public static bool CmuStopEnabled=true;
        // m/s, vitesse du bassin de la capture tous les 0,1 s (mesure du convertisseur, rendue decroissante).
        static readonly float[] RunStopSpeeds={3.83f,3.83f,3.83f,3.35f,3.07f,3.07f,2.57f,2.46f,2.36f,1.59f,1.37f,1.37f,1.11f,.77f,.55f,.40f,.27f,.13f,.07f,.01f,0f};
        const float RunStopTableStep=.1f;                   // s entre deux valeurs de RunStopSpeeds
        const float RunStopMinSpeed=2.2f,RunStopMaxSpeed=4.4f; // m/s : allure du joueur au declenchement (a 1,2 m/s le geste occupait 12 % des images d'un match)
        const float RunStopBrake=3.5f;                      // m/s2 : freinage (lisse) qui declenche le geste ; un changement d'allure de placement freine a 1,5
        const float RunStopBrakeSmoothing=12f;              // 1/s : lissage du freinage mesure d'une image a la suivante
        const float RunStopRestart=.4f;                     // m/s repris au-dessus de la vitesse la plus basse atteinte : le joueur repart, le geste s'efface
        const float RunStopMinRate=.6f,RunStopMaxRate=2.6f; // cadence de lecture du clip, bornee, pendant le freinage
        const float RunStopFadeIn=.2f;                      // s : entree plus longue qu'un geste de ballon (deux foulees a raccorder)
        const float RunStopMaxSideways=.3f;                 // part de course arriere ou de cote toleree au declenchement
        bool runStopping;string runStopKey;float runStopTime,runStopBrake,runStopLastSpeed,runStopLowest;
        public bool RunStopActive=>runStopping;
        // Instant du clip (s) ou la capture allait a la vitesse `speed`.
        public static float RunStopTimeFor(float speed)
        {
            for(int k=0;k<RunStopSpeeds.Length;k++)if(RunStopSpeeds[k]<=speed){
                if(k==0)return 0;
                float above=RunStopSpeeds[k-1],below=RunStopSpeeds[k];
                return (k-1+(above>below?Mathf.InverseLerp(above,below,speed):1))*RunStopTableStep;
            }
            return (RunStopSpeeds.Length-1)*RunStopTableStep;
        }
        // Ecart avant-arriere des deux pieds (m, pied gauche du squelette Humanoid moins pied droit) dans le repere du joueur.
        float StrideOffset()
        {
            if(mecanimAnimator==null)return 0;
            var left=mecanimAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);var right=mecanimAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            return left==null||right==null?0:transform.InverseTransformPoint(left.position).z-transform.InverseTransformPoint(right.position).z;
        }
        // Meme ecart dans un clip, echantillonne une fois (YawCurveRate par seconde) : sert a entrer dans le clip sur le bon pied.
        static readonly Dictionary<string,float[]> clipStrideCurves=new Dictionary<string,float[]>();
        float[] ClipStrideCurve(string name)
        {
            if(clipStrideCurves.TryGetValue(name,out var curve))return curve;
            curve=null;
            if(mecanimAnimator!=null&&MecanimClips.TryGetValue(name,out var clip)){
                var graph=PlayableGraph.Create("Touchline stride "+name);graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output=AnimationPlayableOutput.Create(graph,"Stride",mecanimAnimator);var playable=AnimationClipPlayable.Create(graph,clip);output.SetSourcePlayable(playable);
                int count=Mathf.Max(2,Mathf.CeilToInt(clip.length*YawCurveRate)+1);curve=new float[count];
                for(int k=0;k<count;k++){playable.SetTime(Mathf.Min(k/YawCurveRate,clip.length));graph.Evaluate(0);curve[k]=StrideOffset();}
                graph.Destroy();
            }
            clipStrideCurves[name]=curve;return curve;
        }
        // Arret de course : vrai tant que le clip d'arret doit etre joue. Appele a chaque image (le freinage est mesure en continu).
        bool MecanimRunStop(Actor actor,float poseSpeed,float dt,bool reset,bool free,PlayerMotionContext context,out string clip)
        {
            clip=null;
            float brake=!reset&&dt>0?(runStopLastSpeed-poseSpeed)/dt:0;runStopLastSpeed=poseSpeed;
            runStopBrake=reset?0:Mathf.Lerp(runStopBrake,brake,1-Mathf.Exp(-Mathf.Max(0,dt)*RunStopBrakeSmoothing));
            bool eligible=CmuStopEnabled&&free&&!reset&&actor.slot!=0&&(actor.action=="run"||actor.action=="idle")&&!context.carrying&&context.reaction==0&&context.contactWeight<=.1f;
            if(!eligible){runStopping=false;return false;}
            if(runStopping){
                runStopLowest=Mathf.Min(runStopLowest,poseSpeed);
                float length=MecanimClips[runStopKey].length,settle=(RunStopSpeeds.Length-1)*RunStopTableStep;
                // Freinage : le clip suit la vitesse reelle, sans jamais reculer ; une fois la capture arretee, il finit a sa cadence.
                runStopTime=runStopTime>=settle?runStopTime+dt:Mathf.Clamp(RunStopTimeFor(poseSpeed),runStopTime+dt*RunStopMinRate,runStopTime+dt*RunStopMaxRate);
                if(poseSpeed>runStopLowest+RunStopRestart||runStopTime>=length-ActionFadeOut){runStopping=false;return false;}
                clip=runStopKey;return true;
            }
            if(runStopBrake<RunStopBrake||poseSpeed<RunStopMinSpeed||poseSpeed>RunStopMaxSpeed||backwardBlend>RunStopMaxSideways||sideBlend>RunStopMaxSideways||!MecanimClips.ContainsKey(RunStopClip))return false;
            runStopTime=RunStopTimeFor(poseSpeed);runStopKey=RunStopClip;
            // Entree sur le bon pied : si le pied avance n'est pas celui du clip a cet instant, la version miroir (l'autre foulee).
            string mirror=RunStopClip+" (miroir)";var stride=ClipStrideCurve(RunStopClip);
            if(stride!=null&&MecanimClips.ContainsKey(mirror)){
                float ahead=stride[Mathf.Clamp(Mathf.RoundToInt(runStopTime*YawCurveRate),0,stride.Length-1)];
                if(ahead*StrideOffset()<0)runStopKey=mirror;
            }
            runStopping=true;runStopLowest=poseSpeed;clip=runStopKey;return true;
        }
        // Virage a 90 degres en course (sujet 16, essai 51, 2,3 a 3,6 m/s) : pour un coureur a allure moyenne, la ou « Sprint Turn » (60 degres, sprint) etait etire.
        const string RunTurnClip="Run Turn 90";
        public static bool CmuTurnEnabled=true;
        const float RunTurnMaxSpeed=4.5f;                   // m/s : au-dela, le virage de sprint
        const float RunTurnMinAngle=60f;                    // deg : en dessous, le virage de sprint (60 degres) suffit
        // Pas chasses (sujet 78, essai 30) : un cycle de deplacement lateral vers la gauche, miroir vers la droite.
        const string ShuffleClip="Shuffle Strafe";
        public static bool CmuShuffleEnabled=true;
        const float ShuffleNaturalSpeed=2.6f;               // m/s, mesuree sur le cycle
        bool cmuShuffle;

        // Vitesse (m/s) à laquelle le clip de course/conduite est joué à vitesse 1.
        // Vitesses naturelles des boucles (m/s), mesurées sur le modèle Touchline par
        // MecanimPrototypeFilm (recul du pied d'appui par rapport aux hanches).
        const float JogNaturalSpeed=2.3f,DribbleNaturalSpeed=1.8f;
        const float RunNaturalSpeed=3.8f,SprintNaturalSpeed=5.7f;       // mesurées
        const float JogBackNaturalSpeed=2.1f,RunBackNaturalSpeed=2.9f;  // mesurées
        const float StrafeLeftNaturalSpeed=2.9f,StrafeRightNaturalSpeed=2.0f; // m/s, pas chassés (mesurées, colonne naturalX)
        const float DirectionTurnAngle=12f;           // ° : en dessous, le côté du pas chassé ne change pas (évite le scintillement gauche/droite)
        const float BackwardSmoothing=6f;              // 1/s : lissage de la direction de course
        // Entrées du mixeur : déplacements, puis deux emplacements de gestes.
        const int IdleInput=0,JogInput=1,DribbleInput=2,RunInput=3,SprintInput=4,JogBackInput=5,RunBackInput=6,StrafeLeftInput=7,StrafeRightInput=8,ActionInput=9,JogSlowInput=11,JogFastInput=12,RunSlowInput=13,RunFastInput=14,WalkInput=15,MixerInputs=16;
        const float LoopRateMin=.7f,LoopRateMax=2.6f; // cadence relative ; au-delà, le verrouillage des pieds absorbe l'écart
        const float MoveBlendFrom=.25f,MoveBlendTo=1.3f;     // m/s : de l'arrêt à la course
        const float StrikeFadeOut=.40f;                        // s : le suivi du geste de frappe (jambe qui passe devant) finit avant le retour a la course
        const float ActionFadeIn=.10f,ActionFadeOut=.28f;     // s ; sortie plus longue (.22 : retour sec à la course après passe ou frappe)
        // Passe courte (clip Soccer Pass), mesure strike-trace.txt du film perfcontour (30 i/s) : le pied n'atteignait le ballon qu'environ 2 images
        // apres son depart (le pic de vitesse du pied, ClipContact, precede l'arrivee sur le ballon), puis la jambe restait tendue en l'air
        // environ 0,3 s (accompagnement du clip, coupe par la fin de l'action). Avance du clip et retour a la course plus tot.
        const float PassFollowStart=.26f,PassFollowEnd=.56f;    // s apres le debut du geste
        static bool ShortPassClip(string clip)=>clip=="Soccer Pass"||clip=="Soccer Pass (miroir)";
        const float FallFadeIn=.55f; // s: a full-body drop needs longer than a foot delivery, including tall players at 30Hz.
        const float FallGroundFade=.30f,FallRecoveryFade=.35f; // s: matched outgoing/incoming fades; finish trip before the recovery slot is reused.
        const float LocomotionBlendRate=8f;                  // 1/s : lissage arrêt/course/conduite

        // Instant (s dans le clip) où le pied, la tête ou les mains touchent le ballon.
        // Mesuré sur les clips (vitesse maximale du membre, voir MecanimPrototypeFilm).
        static readonly Dictionary<string,float> ClipContact=new Dictionary<string,float>{
            {CapturedInsidePass,1.4f}, // s: right-foot speed peak measured on the Touchline avatar at 60 Hz, excluding initial pose settling.
            {CapturedPowerKick,2.617f},{CapturedPlacedKick,6.583f},{CapturedDrivenKick,4.933f}, // seconds: striking-foot peaks; approach trimmed to the engine preparation.
            {CapturedThrow,6.60f},{CapturedLowCatch,7.20f}, // seconds: overhead release and low gather, checked in full native captures (not global hand-speed peaks).
            // Pic de vitesse du pied qui frappe (analyse 60 Hz des clips Mixamo).
            {"Kick Soccerball",.517f},{"Kick Soccerball (1)",.417f},{"Soccer Pass",.433f},{"Chip",.483f},{"Soccer Penalty Kick",.733f},{"Strike Forward Jog",.467f},{"Goalkeeper Drop Kick",2.083f},
            // Pic de vitesse des mains.
            {"Throw In",1.60f},{"Goalkeeper Overhand Throw",1.60f},{"Goalkeeper Pass",1.133f},{"Goalkeeper Diving Save",1.25f},{"Goalkeeper Diving Save (miroir)",1.25f},{"Goalkeeper Catch",.25f},
            // Estimés (pas de membre dominant mesuré) : tête, tacle glissé, chute.
            {"Header",.55f},{"Receive Soccerball",.30f},{"Fallen Idle",0f},{"Standing Up",StandUpSkip},{"Soccer Header",.95f},{"Soccer Tackle",.45f},{"Soccer Trip",.70f},
            // Tacle debout (pied intérieur) : pic de vitesse du pied, comme la passe.
            // Frappes CMU : pic de vitesse du pied droit, 0,9 s apres le debut de l'extrait (make_cmu_clips.py).
            {"Shot Instep A",.9f},{"Shot Instep B",.9f},{"Shot Instep C",.9f},{"Shot Instep D",.9f},{"Shot Instep E",.9f},
            {"Shot Instep A (miroir)",.9f},{"Shot Instep B (miroir)",.9f},{"Shot Instep C (miroir)",.9f},{"Shot Instep D (miroir)",.9f},{"Shot Instep E (miroir)",.9f},
            {"Pass Jog",.533f},{"Pass Jog (miroir)",.533f}, // image 16 sur 30 par seconde (build_football.py)
            {"Soccer Pass (miroir)",.433f},{"Strike Forward Jog (miroir)",.467f},{"Chip (miroir)",.483f},{"Victory",0f},
            // Amortis : poitrine juste avant le recul maximal du buste (0,75 s), cuisse au plus haut du genou.
            {"Header Soccerball (1)",.65f},{"Kneeing Soccerball",.283f},{"Kneeing Soccerball (1)",.55f},
        };

        Animator mecanimAnimator;PlayableGraph mecanimGraph;AnimationMixerPlayable mecanimMixer;
        AnimationClipPlayable walkPlayable;float walkBlend;
        AnimationClipPlayable idlePlayable,jogPlayable,dribblePlayable,runPlayable,sprintPlayable,jogBackPlayable,runBackPlayable,jogSlowPlayable,jogFastPlayable,runSlowPlayable,runFastPlayable;
        readonly AnimationClipPlayable[] actionPlayables=new AnimationClipPlayable[2];
        readonly string[] actionNames=new string[2]; // Cached once per gesture; Unity Object.name allocates on every read.
        readonly float[] actionWeights=new float[2];readonly bool[] actionLive=new bool[2];
        int activeAction=-1;string mecanimActionKey;int mecanimActionSequence=-1;float mecanimActionElapsed,mecanimActionContact,celebrationEntryTime;
        float moveBlend,dribbleBlend,backwardBlend,sideBlend,sideSign=1,strafeRightBlend=1;bool mecanimKeeper;
        AnimationClipPlayable strafeLeftPlayable,strafeRightPlayable;

        bool EnsureMecanimGraph(bool keeper)
        {
            if(mecanimGraph.IsValid()&&mecanimKeeper==keeper)return true;
            if(!MecanimReady)return false;
            DisposeMecanim();mecanimKeeper=keeper;
            if(mecanimAnimator==null){mecanimAnimator=body.gameObject.GetComponent<Animator>();if(mecanimAnimator==null)mecanimAnimator=body.gameObject.AddComponent<Animator>();}
            mecanimAnimator.avatar=HumanoidAvatar();mecanimAnimator.applyRootMotion=false;mecanimAnimator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            // Courbes de lacet des virages mesurées avant la création du graphe du joueur.
            foreach(var turnClip in new[]{SprintTurnClip,Turn180Clip,Turn90Clip,RunTurnClip}){ClipYawCurve(turnClip);ClipYawCurve(turnClip+" (miroir)");}turning=false;turnSlot=-1;
            ClipStrideCurve(RunStopClip);runStopping=false;
            mecanimGraph=PlayableGraph.Create("Touchline player "+PlayerId);mecanimGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output=AnimationPlayableOutput.Create(mecanimGraph,"Body",mecanimAnimator);mecanimOutput=output;
            mecanimMixer=AnimationMixerPlayable.Create(mecanimGraph,MixerInputs);output.SetSourcePlayable(mecanimMixer);
            AnimationClipPlayable Loop(string name,string fallback=IdleClip){var clip=MecanimClips.TryGetValue(name,out var c)?c:MecanimClips[fallback];var p=AnimationClipPlayable.Create(mecanimGraph,clip);p.SetApplyFootIK(true);
                // Phase de départ propre à chaque joueur : pas de foulées synchronisées.
                p.SetTime(clip.length*((motionIdentity%97)/97f));return p;}
            idlePlayable=Loop(keeper&&MecanimClips.ContainsKey(KeeperIdleClip)?KeeperIdleClip:keeper?IdleClip:IdleVariant(motionIdentity));jogPlayable=Loop(JogClip);dribblePlayable=Loop(MecanimClips.ContainsKey(DribbleClip)?DribbleClip:JogClip);
            runPlayable=Loop(RunClip,JogClip);sprintPlayable=Loop(SprintClip,RunClip);jogBackPlayable=Loop(JogBackClip,JogClip);runBackPlayable=Loop(RunBackClip,JogBackClip);
            mecanimGraph.Connect(idlePlayable,0,mecanimMixer,IdleInput);mecanimGraph.Connect(jogPlayable,0,mecanimMixer,JogInput);mecanimGraph.Connect(dribblePlayable,0,mecanimMixer,DribbleInput);
            mecanimGraph.Connect(runPlayable,0,mecanimMixer,RunInput);mecanimGraph.Connect(sprintPlayable,0,mecanimMixer,SprintInput);mecanimGraph.Connect(jogBackPlayable,0,mecanimMixer,JogBackInput);mecanimGraph.Connect(runBackPlayable,0,mecanimMixer,RunBackInput);
            // Variantes de cadence : mêmes boucles rééchantillonnées, même phase de départ que le clip d'origine (voir MecanimRender).
            jogSlowPlayable=Loop(JogSlowClip,JogClip);jogFastPlayable=Loop(JogFastClip,JogClip);runSlowPlayable=Loop(RunSlowClip,RunClip);runFastPlayable=Loop(RunFastClip,RunClip);
            mecanimGraph.Connect(jogSlowPlayable,0,mecanimMixer,JogSlowInput);mecanimGraph.Connect(jogFastPlayable,0,mecanimMixer,JogFastInput);mecanimGraph.Connect(runSlowPlayable,0,mecanimMixer,RunSlowInput);mecanimGraph.Connect(runFastPlayable,0,mecanimMixer,RunFastInput);
            walkPlayable=Loop(WalkClip,JogClip);mecanimGraph.Connect(walkPlayable,0,mecanimMixer,WalkInput);
            cmuShuffle=CmuShuffleEnabled&&MecanimClips.ContainsKey(ShuffleClip)&&MecanimClips.ContainsKey(ShuffleClip+" (miroir)");
            strafeLeftPlayable=Loop(cmuShuffle?ShuffleClip:StrafeLeftClip,JogClip);strafeRightPlayable=Loop(cmuShuffle?ShuffleClip+" (miroir)":StrafeRightClip,JogClip);mecanimGraph.Connect(strafeLeftPlayable,0,mecanimMixer,StrafeLeftInput);mecanimGraph.Connect(strafeRightPlayable,0,mecanimMixer,StrafeRightInput);
            for(int i=0;i<2;i++){actionWeights[i]=0;actionLive[i]=false;}activeAction=-1;mecanimActionKey=null;mecanimActionSequence=-1;
            return true;
        }

        // Cadence de lecture d'une variante : sa durée est celle du clip d'origine divisée par `factor`, donc rate/factor garde la même fréquence de foulée (même phase) ; sans le clip, le repli est le clip d'origine.
        float VariantRate(string clip,float rate,float factor)=>MecanimClips.ContainsKey(clip)?rate/factor:rate;
        // Attente propre à chaque joueur : la moitié garde l'attente d'origine, un quart regarde autour, un quart change d'appui.
        public static string IdleVariant(int identity){int v=(identity/7)%4;return v==2?IdleLookClip:v==3?IdleShiftClip:IdleClip;}
        // Poids des trois cadences (lente / d'origine / rapide) d'une boucle selon la vitesse réelle : la plus proche de la
        // vitesse naturelle de chaque variante domine, avec fondu continu entre voisines. La somme vaut 1.
        public static void SpeedVariantWeights(float speed,float slowNatural,float natural,float fastNatural,out float slow,out float normal,out float fast)
        {
            slow=fast=0;
            if(speed<natural)slow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(natural,slowNatural,speed));else fast=Mathf.SmoothStep(0,1,Mathf.InverseLerp(natural,fastNatural,speed));
            normal=1-slow-fast;
        }

        void DisposeMecanim(){if(mecanimGraph.IsValid())mecanimGraph.Destroy();}

        // Geste du moteur → (clip, instant de contact côté moteur en s depuis le début du geste).
        bool leftFootedNow;float mecanimPoseSpeed;
        bool capturedContactSupports;
        const string RunningStrikeClip="Strike Forward Jog",KeeperThrowClip="Goalkeeper Overhand Throw";
        // Frappes du cou-de-pied de la base CMU (sujets 10 et 11, tools/Blender/make_cmu_clips.py), pied droit, elan de 1 a 1,8 m/s au contact :
        // pour un tireur qui avance a une allure de marche ou de petit trot, la ou il n'y avait que la frappe a l'arret. Miroir pour les gauchers.
        static readonly string[] CmuShotClips={"Shot Instep A","Shot Instep B","Shot Instep C","Shot Instep D","Shot Instep E"};
        public static bool CmuShotsEnabled=true; // film temoin : memes images sans ces clips
        const float CmuShotMinSpeed=.7f;      // m/s : en dessous, frappe a l'arret
        const float CmuShotSlowSpeed=1.3f;    // m/s : en dessous, le clip A (elan de 1,1 m/s) ; au-dessus, B a E (1,5 a 1,8 m/s)
        const float CmuShotMaxHeight=.3f;     // m : ballon au sol seulement
        // Gestes ecrits a la main sur les clips existants (tools/FbxCurves/build_football.py).
        public static bool HandmadeClipsEnabled=true; // film temoin : memes images sans ces clips
        // Passe de l'interieur du pied dans la foulee du trot : pour un passeur qui court, la ou la passe a l'arret bloquait ses jambes.
        const string PassJogClip="Pass Jog";
        const float PassJogMinSpeed=1.7f,PassJogMaxSpeed=3.4f; // m/s : allure du passeur au debut du geste (clip au trot, 2,5 m/s)
        const float PassJogFollowStart=.42f,PassJogFollowEnd=.72f; // s apres le debut du geste : le clip rend la main a la locomotion, qui suit l'allure reelle du joueur
        string PassJog(Actor actor)
        {
            if(!HandmadeClipsEnabled||actor.slot==0||!ShortPass(actor)||actor.actionHeight>=CmuShotMaxHeight||mecanimPoseSpeed<PassJogMinSpeed||mecanimPoseSpeed>PassJogMaxSpeed)return null;
            string clip=leftFootedNow?PassJogClip+" (miroir)":PassJogClip;
            return MecanimClips.ContainsKey(clip)?clip:null;
        }
        string CmuShot(Actor actor)
        {
            if(!CmuShotsEnabled||actor.slot==0||actor.actionHeight<=0||actor.actionHeight>=CmuShotMaxHeight||mecanimPoseSpeed<CmuShotMinSpeed||mecanimPoseSpeed>=RunningStrikeSpeed)return null;
            string clip=mecanimPoseSpeed<CmuShotSlowSpeed?CmuShotClips[0]:CmuShotClips[1+actor.actionSequence%(CmuShotClips.Length-1)];
            if(leftFootedNow)clip+=" (miroir)";
            return MecanimClips.ContainsKey(clip)?clip:null;
        }
        const float RunningStrikeSpeed=2.5f; // m/s : au-delà, le tireur frappe dans sa course
        const string ReceiveClip="Receive Soccerball",FallenClip="Fallen Idle",StandUpClip="Standing Up";
        const float ReceiveMaxSpeed=.7f;    // m/s : contrôle arrêté seulement (le clip fait des pas sur place)
        const float TripLyingFrom=.9f;      // s après la chute : fin de Soccer Trip, le joueur est au sol
        const float StandUpLead=1.0f;       // s avant la fin de la chute : début du relevé
        const float StandUpSkip=.67f;       // s : début utile de Standing Up (encore allongé avant)
        // Côté (+1 droite du gardien) vers lequel plongent les clips d'origine ; mesuré (colonne lean).
        const float DiveClipSide=1f;
        // Contrôles du corps et tacle debout (choisis sur les rendus de MecanimPrototypeFilm).
        const string ChestControlClip="Header Soccerball (1)";                              // buste qui recule, bras écartés
        const string RightThighClip="Kneeing Soccerball",LeftThighClip="Kneeing Soccerball (1)"; // genou droit / gauche levé
        const string StandingTackleClip="Soccer Pass";                                      // pied droit ; miroir pour le pied gauche
        const float BallSideDeadZone=.06f;  // m : ballon dans l'axe du corps, côté du pied fort
        bool BallOnLeft(Actor actor){float lateral=transform.InverseTransformPoint(new Vector3(actor.actionTarget.x,0,actor.actionTarget.z)).x;return Mathf.Abs(lateral)<BallSideDeadZone?leftFootedNow:lateral<0;}
        bool mecanimPhased; // geste en plusieurs clips (chute → au sol → relevé)
        bool MecanimAction(Actor actor,out string clip,out float simContact)
        {
            clip=null;simContact=0;mecanimPhased=false;
            switch(actor.action){
                case "kick":
                    // Kick Soccerball frappe du pied gauche, Kick Soccerball (1) du droit.
                    // Frappe en pleine course (élan) : Strike Forward Jog, sinon frappe arrêtée selon le pied fort.
                    clip=actor.actionKind=="shot"?(mecanimPoseSpeed>=RunningStrikeSpeed&&MecanimClips.ContainsKey(RunningStrikeClip)?RunningStrikeClip:leftFootedNow?"Kick Soccerball":"Kick Soccerball (1)"):actor.actionKind=="cross"||actor.actionKind=="switch"||actor.actionKind=="clearance"?"Chip":"Soccer Pass";
                    // The short-pass capture is right-footed; its mirrored clip keeps left-footed players consistent.
                    if(clip=="Soccer Pass"&&leftFootedNow&&MecanimClips.ContainsKey("Soccer Pass (miroir)"))clip="Soccer Pass (miroir)";
                    // Frappe en course et centre : captures du pied droit, versions miroir pour les gauchers.
                    if(leftFootedNow&&(clip==RunningStrikeClip||clip=="Chip")&&MecanimClips.ContainsKey(clip+" (miroir)"))clip+=" (miroir)";
                    // Slow right-foot deliveries only; deterministic variety, with the existing
                    // capture as fallback when the licensed personal pack is not installed.
                    if(!leftFootedNow&&ShortPass(actor)&&actor.actionHeight>0&&mecanimPoseSpeed<ReceiveMaxSpeed&&actor.actionSequence%3==2&&MecanimClips.ContainsKey(CapturedInsidePass))clip=CapturedInsidePass;
                    if(actor.actionKind=="shot"&&actor.actionHeight>0&&actor.actionHeight<.3f&&mecanimPoseSpeed<ReceiveMaxSpeed){
                        string strike=leftFootedNow?CapturedPowerKick:actor.actionSequence%2==0?CapturedPlacedKick:CapturedDrivenKick;
                        if(MecanimClips.ContainsKey(strike))clip=strike;
                    }
                    if(actor.actionKind=="shot"){string instep=CmuShot(actor);if(instep!=null)clip=instep;}
                    {string inStride=PassJog(actor);if(inStride!=null)clip=inStride;}
                    if(actor.slot==0&&MecanimClips.ContainsKey("Goalkeeper Drop Kick")&&actor.actionKind=="clearance")clip="Goalkeeper Drop Kick";
                    simContact=.18f;break;
                case "header":clip="Header";simContact=actor.actionContactTime>0?actor.actionContactTime:.12f;break;
                case "slide":clip="Soccer Tackle";simContact=actor.actionContactTime>0?actor.actionContactTime:.2f;break;
                case "fall":{
                    // Chute de contact : trébuche, reste au sol, se relève avant la fin.
                    float elapsed=MatchSimulation.ContactFallDuration-actor.actionTime;mecanimPhased=true;
                    clip=actor.actionTime<=StandUpLead&&MecanimClips.ContainsKey(StandUpClip)?StandUpClip:elapsed>=TripLyingFrom&&MecanimClips.ContainsKey(FallenClip)?FallenClip:"Soccer Trip";simContact=0;break;}
                case "control":
                    // Amorti de la poitrine (recul du buste, bras écartés) ou de la cuisse (genou levé du côté du ballon).
                    if(actor.actionKind==MatchSimulation.ChestControl){clip=ChestControlClip;simContact=actor.actionContactTime>0?actor.actionContactTime:MatchSimulation.BodyControlContactTime;break;}
                    if(actor.actionKind==MatchSimulation.ThighControl){clip=BallOnLeft(actor)?LeftThighClip:RightThighClip;simContact=actor.actionContactTime>0?actor.actionContactTime:MatchSimulation.BodyControlContactTime;break;}
                    if(mecanimPoseSpeed>ReceiveMaxSpeed)break;
                    clip=ReceiveClip;simContact=0;break;
                case "tackle":
                    // Tacle debout : pied intérieur dans le ballon, du côté où il se trouve.
                    if(actor.actionKind!=MatchSimulation.StandingDuel)break;
                    clip=BallOnLeft(actor)?StandingTackleClip+" (miroir)":StandingTackleClip;simContact=actor.actionContactTime>0?actor.actionContactTime:MatchSimulation.TacklePreparation;break;
                case "keeper-roll":clip="Goalkeeper Pass";simContact=actor.actionContactTime>0?actor.actionContactTime:MatchSimulation.KeeperDistributionContact;break;
                case "keeper-throw":clip=KeeperThrowClip;simContact=actor.actionContactTime>0?actor.actionContactTime:MatchSimulation.KeeperDistributionContact;break;
                case "throw":clip=actor.slot==0?(MecanimClips.ContainsKey(KeeperThrowClip)?KeeperThrowClip:"Goalkeeper Pass"):actor.actionHeight>0&&MecanimClips.ContainsKey(CapturedThrow)?CapturedThrow:"Throw In";simContact=actor.actionContactTime>0?actor.actionContactTime:.5f;break;
                case "dive":{
                    var local=transform.InverseTransformPoint(new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z));
                    // A fully compact catch includes reachable overhead balls.
                    // Its geometry already bounds height and reach; an extra
                    // chest-height cutoff incorrectly chose a sideways dive.
                    bool chest=actor.actionKind=="save-catch"&&local.y>=.75f&&KeeperCompactCatch.Weight(local)>=.9999f;
                    clip=chest?"Goalkeeper Catch":(actor.diveSide>=0)==(DiveClipSide>0)?"Goalkeeper Diving Save":"Goalkeeper Diving Save (miroir)";
                    // Prise basse dans l'axe : capture du pack privé si elle est installée ; sinon (APK de la CI, sans le pack) la prise
                    // debout « Goalkeeper Catch », repliée par MecanimKeeperDiveContact (buste fléchi, genoux pliés, appuis au sol)
                    // au lieu d'un plongeon latéral sur un ballon qui arrive dans les mains.
                    if(actor.actionKind=="save-catch"&&local.y>=.15f&&local.y<.75f&&KeeperCompactCatch.Weight(local)>=.9999f)clip=MecanimClips.ContainsKey(CapturedLowCatch)?CapturedLowCatch:"Goalkeeper Catch";
                    simContact=actor.actionContactTime>0?actor.actionContactTime:.2f;break;}
                case "claim":clip="Goalkeeper Catch";simContact=.2f;break;
            }
            return clip!=null&&MecanimClips.ContainsKey(clip);
        }

        // Retourne false si l'animation capturée n'est pas disponible (repli procédural).
        // Exact exponential response keeps reversals continuous at 30, 60 and 120 Hz.
        // Poids de la locomotion (0 arrêt, 1 jog) : linéaire en vitesse pour que le pied du clip avance comme le corps (l'ancien SmoothStep sous-pesait le milieu de la rampe).
        public static float MoveBlendTarget(float speed)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(MoveBlendFrom,MoveBlendTo,speed));
        public static float StrafeBlend(float current,float target,float dt)=>Mathf.Lerp(current,Mathf.Clamp01(target),1-Mathf.Exp(-Mathf.Max(0,dt)*LocomotionBlendRate));
        bool MecanimRender(Actor actor,float remaining,float dt,bool reset,float poseSpeed,PlayerMotionContext context)
        {
            // A zero-progress reception still owns the outgoing pose, even if a render frame elapsed.
            if(!reset&&ZeroProgressEntry(actor,remaining))dt=0;
            bool carrying=context.carrying;
            if(!UseMecanim||!EnsureMecanimGraph(actor.slot==0))return false;leftFootedNow=leftFooted;mecanimPoseSpeed=poseSpeed;
            PrepareCapturedReception(actor,dt,reset,context);
            PrepareCapturedSlide(actor,reset);
            if(reset){moveBlend=MoveBlendTarget(poseSpeed);dribbleBlend=carrying?1:0;}
            float k=1-Mathf.Exp(-dt*LocomotionBlendRate);
            moveBlend=Mathf.Lerp(moveBlend,MoveBlendTarget(poseSpeed),k);
            dribbleBlend=Mathf.Lerp(dribbleBlend,carrying?1:0,k);
            float Rate(float natural)=>Mathf.Clamp(poseSpeed/natural,LoopRateMin,LoopRateMax);
            // Marche ou trot : choisi par la vitesse, avec une plage ou l'allure en cours est gardee (pas de melange durable de deux foulees).
            walkPlayable.SetSpeed(Rate(WalkNaturalSpeed));
            jogPlayable.SetSpeed(Rate(JogNaturalSpeed));dribblePlayable.SetSpeed(Rate(DribbleNaturalSpeed));runPlayable.SetSpeed(Rate(RunNaturalSpeed));sprintPlayable.SetSpeed(Rate(SprintNaturalSpeed));
            // Variantes : même fréquence de foulée que le clip d'origine (vitesse = durée relative), poids selon la vitesse.
            float jogRate=Rate(JogNaturalSpeed),runRate=Rate(RunNaturalSpeed);
            jogSlowPlayable.SetSpeed(VariantRate(JogSlowClip,jogRate,JogSlowFactor));jogFastPlayable.SetSpeed(VariantRate(JogFastClip,jogRate,JogFastFactor));
            runSlowPlayable.SetSpeed(VariantRate(RunSlowClip,runRate,RunSlowFactor));runFastPlayable.SetSpeed(VariantRate(RunFastClip,runRate,RunFastFactor));
            jogBackPlayable.SetSpeed(Rate(JogBackNaturalSpeed));runBackPlayable.SetSpeed(Rate(RunBackNaturalSpeed));strafeLeftPlayable.SetSpeed(Rate(cmuShuffle?ShuffleNaturalSpeed:StrafeLeftNaturalSpeed));strafeRightPlayable.SetSpeed(Rate(cmuShuffle?ShuffleNaturalSpeed:StrafeRightNaturalSpeed));
            // Direction de course par rapport au regard : avant, arrière (repli) ou de côté
            // (pas chassés d'un défenseur qui reste face au jeu). Poids = cos² / sin².
            var travel=transform.InverseTransformDirection(new Vector3(poseVelocity.x,0,poseVelocity.z));travel.y=0;
            float backward=0,side=0;
            if(poseSpeed>=MoveBlendFrom&&travel.sqrMagnitude>1e-6f){
                travel.Normalize();backward=travel.z<0?travel.z*travel.z:0;side=travel.x*travel.x;
                if(Mathf.Abs(travel.x)>Mathf.Sin(DirectionTurnAngle*Mathf.Deg2Rad))sideSign=Mathf.Sign(travel.x);
            }
            float directionK=reset?1:1-Mathf.Exp(-dt*BackwardSmoothing);
            backwardBlend=Mathf.Lerp(backwardBlend,backward,directionK);sideBlend=Mathf.Lerp(sideBlend,side,directionK);
            strafeRightBlend=reset?(sideSign>0?1:0):StrafeBlend(strafeRightBlend,sideSign>0?1:0,dt);

            // Gestes : nouveau geste → emplacement libre, fondu d'entrée, temps calé sur le contact.
            bool acting=MecanimAction(actor,out var clipName,out var simContact),turnGesture=false;
            // Le geste de réaction est choisi après ReactionDecisionDelay (le buteur freine puis repart : sa vitesse à t=0 ne dit rien) puis gardé jusqu'à la fin de la réaction, sans repasser de Knee Slide à Arms Out Run.
            string celebrationClip=null;
            if(context.reaction!=0&&context.reactionTime>=ReactionDecisionDelay){
                if(reactionLock!=null&&context.reaction==reactionLockSide&&context.reactionTime>=reactionLockTime)celebrationClip=reactionLock;
                else{celebrationClip=ReactionClip(actor.actionSequence,poseSpeed,context.reaction);reactionLock=celebrationClip;reactionLockSide=context.reaction;}
                reactionLockTime=context.reactionTime;
            }else{reactionLock=null;reactionLockTime=-1;}
            // Buteur qui marche : poing leve sur les jambes de la marche (calque du haut du corps). Ce choix n'est pas garde : a l'arret ou en course, le geste habituel prend la suite.
            bool walkingCelebration=celebrationClip==WalkingCelebrationKey;
            if(walkingCelebration){celebrationClip=null;reactionLock=null;walkingCelebration=!acting&&context.reactionTime<3&&(actor.action=="idle"||actor.action=="run");}
            WalkingCelebration(walkingCelebration,context.reactionTime,dt,reset);
            bool celebrating=!acting&&celebrationClip!=null&&context.reactionTime>=0&&context.reactionTime<3&&(actor.action=="idle"||actor.action=="run");
            if(celebrating){acting=true;clipName=celebrationClip;mecanimPhased=true;}
            bool stopGesture=MecanimRunStop(actor,poseSpeed,dt,reset,!acting&&!turning,context,out var stopClip);
            if(stopGesture){acting=true;clipName=stopClip;}
            if(!acting)acting=turnGesture=MecanimSharpTurn(actor,poseSpeed,carrying,out clipName);else turning=false;
            // Un geste garde le clip choisi à son début, même si la vitesse change ensuite.
            if(acting&&!turnGesture&&!stopGesture&&!mecanimPhased&&mecanimActionKey!=null&&actor.actionSequence==mecanimActionSequence)clipName=mecanimActionKey;
            string key=acting?clipName:null;
            if(acting&&(key!=mecanimActionKey||!turnGesture&&!stopGesture&&actor.actionSequence!=mecanimActionSequence)){
                int slot=activeAction<0?0:1-activeAction;
                if(actionPlayables[slot].IsValid()){mecanimGraph.Disconnect(mecanimMixer,ActionInput+slot);actionPlayables[slot].Destroy();}
                var clip=MecanimClips[clipName];actionPlayables[slot]=AnimationClipPlayable.Create(mecanimGraph,clip);actionPlayables[slot].SetApplyFootIK(true);
                mecanimGraph.Connect(actionPlayables[slot],0,mecanimMixer,ActionInput+slot);actionLive[slot]=true;if(activeAction>=0)actionLive[activeAction]=false;
                actionNames[slot]=clipName;activeAction=slot;mecanimActionKey=key;mecanimActionSequence=actor.actionSequence;mecanimActionElapsed=0;
                mecanimActionContact=(ClipContact.TryGetValue(clipName,out var c)?c:clip.length*.4f)-simContact;
                if(celebrating){mecanimActionContact=0;celebrationEntryTime=reset?0:context.reactionTime;armsOutPhase=0;}
                if(PersonalFacing(clipName))ClipYawCurve(clipName);
                if(turnGesture)mecanimActionContact=TurnClipStart(clipName);
                if(turnSlot==slot)turnSlot=-1;if(turnGesture)turnSlot=slot;
                if(reset)actionWeights[slot]=1;
            }else if(!acting&&activeAction>=0){actionLive[activeAction]=false;mecanimActionKey=null;}
            if(activeAction>=0&&actionLive[activeAction]){
                // Contact gestures share the interpolated match clock even when a highlight joins mid-action.
                float duration=CapturedActionDuration(actor);
                mecanimActionElapsed=duration>0?Mathf.Clamp(duration-remaining,0,duration):mecanimActionElapsed+dt;var playable=actionPlayables[activeAction];float length=(float)playable.GetAnimationClip().length;
                // The turning variant includes its own landing. Fit all of it
                // into the existing three-second reaction before fading out.
                if(celebrating)mecanimActionElapsed=context.reactionTime*(clipName==CapturedTurnCelebration?MecanimClips[clipName].length/3f:1f);
                // Course bras écartés : la foulée du clip suit la vitesse réelle (boucle de quatre cycles, fermée).
                if(celebrating&&clipName==ArmsOutRunClip){armsOutPhase=reset?0:armsOutPhase+Mathf.Max(0,dt)*Mathf.Clamp(poseSpeed/RunNaturalSpeed,LoopRateMin,LoopRateMax);mecanimActionElapsed=Mathf.Repeat(armsOutPhase,Mathf.Max(.05f,length-.04f));}
                if(actor.action=="fall"&&mecanimActionKey=="Soccer Trip")mecanimActionElapsed=Mathf.Max(0,MatchSimulation.ContactFallDuration-remaining);
                if(actor.action=="tackle"&&actor.actionKind==MatchSimulation.StandingDuel&&actor.tackleWithdrawFrom>0){
                    float withdrawal=Mathf.Min(actor.tackleWithdrawFrom,MatchSimulation.TackleRecovery*.35f);
                    // An abandoned poke must not continue into its recorded strike.
                    mecanimActionElapsed=Mathf.Max(0,MatchSimulation.TacklePreparation+MatchSimulation.TackleRecovery-actor.tackleWithdrawFrom-Mathf.Max(0,remaining-withdrawal));
                }
                float clipTime=mecanimActionContact+mecanimActionElapsed;
                if(stopGesture)clipTime=runStopTime;
                if(actor.action=="dive"&&(mecanimActionKey=="Goalkeeper Diving Save"||mecanimActionKey=="Goalkeeper Diving Save (miroir)")){
                    // Keep impact at its recorded instant, then finish recovery
                    // inside the physical action instead of cutting a prone clip
                    // into idle. Smoothstep preserves sampling speed at both ends.
                    float impact=actor.actionContactTime>0?actor.actionContactTime:.2f;
                    float recovery=Mathf.InverseLerp(impact,duration,mecanimActionElapsed);
                    float missingTail=Mathf.Max(0,length-.001f-(mecanimActionContact+duration));
                    clipTime+=missingTail*Mathf.SmoothStep(0,1,recovery);
                }
                playable.SetTime(Mathf.Clamp(clipTime,0,length-.001f));playable.SetSpeed(0);
            }
            for(int i=0;i<2;i++){
                if(!actionPlayables[i].IsValid())continue;
                string actionClip=actionNames[i];
                // Grounded and standing-up phases crossfade at the same rate,
                // avoiding an abrupt pelvis lift when the new phase takes over.
                float fadeIn=actionClip=="Soccer Trip"?FallFadeIn:actionClip==FallenClip?FallGroundFade:actionClip==StandUpClip?FallRecoveryFade:actionClip==RunStopClip||actionClip==RunStopClip+" (miroir)"?RunStopFadeIn:ActionFadeIn;
                float fadeOut=actionClip=="Soccer Trip"?FallGroundFade:actionClip==FallenClip||actionClip==StandUpClip?FallRecoveryFade:PersonalStrike(actionClip)?StrikeFadeOut:ActionFadeOut;
                float target=actionLive[i]?1:0;float rate=actionLive[i]?1/fadeIn:1/fadeOut;
                actionWeights[i]=Mathf.MoveTowards(actionWeights[i],target,rate*dt);
                if(celebrating&&i==activeAction){
                    // The turning clip needs a longer entry when joined after
                    // a shot, so its rotated pelvis does not snap into place.
                    float entrySeconds=actionClip==CapturedTurnCelebration?.55f:actionClip==KneeSlideClip?.4f:.25f;
                    actionWeights[i]=Mathf.SmoothStep(0,1,(context.reactionTime-celebrationEntryTime)/entrySeconds)*(1-Mathf.SmoothStep(0,1,(context.reactionTime-CelebrationFadeStart)/CelebrationFadeLength));
                }
                // Do not start headers or body receptions before their physical action clock advances.
                if(i==activeAction&&(actor.action=="header"||MatchSimulation.IsBodyControl(actor)||actor.action=="fall"&&mecanimActionKey=="Soccer Trip"))actionWeights[i]=Mathf.Min(actionWeights[i],Mathf.Clamp01(mecanimActionElapsed/fadeIn));
                if(i==activeAction&&actor.action=="tackle"&&actor.actionKind==MatchSimulation.StandingDuel){
                    float envelope=Mathf.Clamp01(mecanimActionElapsed/fadeIn);
                    if(actor.tackleWithdrawFrom>0){float withdrawal=Mathf.Min(actor.tackleWithdrawFrom,MatchSimulation.TackleRecovery*.35f);envelope*=Mathf.SmoothStep(0,1,remaining/Mathf.Max(.001f,withdrawal));}
                    actionWeights[i]=Mathf.Min(actionWeights[i],envelope);
                }
                if(i==activeAction&&actor.action=="kick"&&(actionClip==PassJogClip||actionClip==PassJogClip+" (miroir)"))
                    actionWeights[i]=Mathf.Min(actionWeights[i],1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(PassJogFollowStart,PassJogFollowEnd,mecanimActionElapsed)));
                if(i==activeAction&&actor.action=="kick"&&ShortPassClip(actionClip))
                    actionWeights[i]=Mathf.Min(actionWeights[i],1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(PassFollowStart,PassFollowEnd,mecanimActionElapsed)));
                if(i==activeAction&&actor.action=="slide"){
                    // Finish the captured grounded gesture before the physical
                    // recovery releases the player back into locomotion.
                    float envelope=Mathf.Clamp01(mecanimActionElapsed/ActionFadeIn)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,MatchSimulation.SlidingDuelDuration,mecanimActionElapsed)));
                    actionWeights[i]=Mathf.Min(actionWeights[i],envelope);
                }
                if(!actionLive[i]){actionPlayables[i].SetSpeed(1);} // le geste finit naturellement pendant le fondu de sortie
                if(!actionLive[i]&&actionWeights[i]<=0){mecanimGraph.Disconnect(mecanimMixer,ActionInput+i);actionPlayables[i].Destroy();if(activeAction==i)activeAction=-1;if(turnSlot==i)turnSlot=-1;}
            }
            float a0=actionPlayables[0].IsValid()?actionWeights[0]:0,a1=actionPlayables[1].IsValid()?actionWeights[1]:0;
            // Deux gestes en fondu enchaîné : leur somme ne dépasse pas 1.
            if(a0+a1>1){float scale=1/(a0+a1);a0*=scale;a1*=scale;}
            float turnWeight=turnSlot==0?a0:turnSlot==1?a1:0;
            float locomotion=1-(a0+a1);
            // Allure avant : trot → course → sprint selon la vitesse, entre leurs vitesses naturelles.
            float toRun=Mathf.SmoothStep(0,1,Mathf.InverseLerp(JogNaturalSpeed,RunNaturalSpeed,poseSpeed)),toSprint=Mathf.SmoothStep(0,1,Mathf.InverseLerp(RunNaturalSpeed,SprintNaturalSpeed,poseSpeed));
            float toRunBack=Mathf.SmoothStep(0,1,Mathf.InverseLerp(JogBackNaturalSpeed,RunBackNaturalSpeed,poseSpeed));
            float moving=locomotion*moveBlend,free=moving*(1-dribbleBlend);
            float sideShare=Mathf.Clamp01(sideBlend),backShare=Mathf.Min(Mathf.Clamp01(backwardBlend),1-sideShare);
            float forward=free*(1-sideShare-backShare),back=free*backShare,lateral=free*sideShare;
            mecanimMixer.SetInputWeight(IdleInput,locomotion*(1-moveBlend));
            SpeedVariantWeights(poseSpeed,JogNaturalSpeed*JogSlowFactor,JogNaturalSpeed,JogNaturalSpeed*JogFastFactor,out float jogSlow,out float jogNormal,out float jogFast);
            SpeedVariantWeights(poseSpeed,RunNaturalSpeed*RunSlowFactor,RunNaturalSpeed,RunNaturalSpeed*RunFastFactor,out float runSlow,out float runNormal,out float runFast);
            // Pendant un geste (frappe, controle, tacle), l'allure de fond ne change pas : l'appui pose avant l'impact ne doit pas bouger.
            {bool walks=WalkEnabled&&WalkReady;float walkTarget=walks?WalkTarget(walkBlend,poseSpeed):0;
             if(reset)walkBlend=walkTarget;else if(!acting||!walks)walkBlend=Mathf.MoveTowards(walkBlend,walkTarget,Mathf.Max(0,dt)*WalkBlendRate);}
            float walkShare=forward*Mathf.SmoothStep(0,1,walkBlend);forward-=walkShare;mecanimMixer.SetInputWeight(WalkInput,walkShare);
            float jogShare=forward*(1-toRun),runShare=forward*toRun*(1-toSprint);
            mecanimMixer.SetInputWeight(JogInput,jogShare*jogNormal);mecanimMixer.SetInputWeight(JogSlowInput,jogShare*jogSlow);mecanimMixer.SetInputWeight(JogFastInput,jogShare*jogFast);
            mecanimMixer.SetInputWeight(RunInput,runShare*runNormal);mecanimMixer.SetInputWeight(RunSlowInput,runShare*runSlow);mecanimMixer.SetInputWeight(RunFastInput,runShare*runFast);
            mecanimMixer.SetInputWeight(SprintInput,forward*toRun*toSprint);
            mecanimMixer.SetInputWeight(JogBackInput,back*(1-toRunBack));
            mecanimMixer.SetInputWeight(RunBackInput,back*toRunBack);
            mecanimMixer.SetInputWeight(StrafeLeftInput,lateral*(1-strafeRightBlend));mecanimMixer.SetInputWeight(StrafeRightInput,lateral*strafeRightBlend);
            mecanimMixer.SetInputWeight(DribbleInput,moving*dribbleBlend);
            mecanimMixer.SetInputWeight(ActionInput,a0);mecanimMixer.SetInputWeight(ActionInput+1,a1);
            body.localPosition=Vector3.zero;body.localRotation=Quaternion.identity;
            long perfGraph=PerfSections.Begin();mecanimGraph.Evaluate(reset?0:Mathf.Max(0,dt));PerfSections.End(PerfSections.Graph,perfGraph);
            // Recorded run-ups do not necessarily face the actor's forward axis at impact.
            // Rotate the capture, not the actor or the authoritative ball trajectory.
            for(int slot=0;slot<2;slot++)if(PersonalFacing(actionNames[slot])&&actionPlayables[slot].IsValid()){
                var curve=ClipYawCurve(actionNames[slot]);float sample=ClipContact[actionNames[slot]]*YawCurveRate;
                int index=Mathf.Clamp((int)sample,0,curve.Length-2);
                float yaw=Mathf.Lerp(curve[index],curve[index+1],sample-index);
                body.localRotation*=Quaternion.Euler(0,-yaw*(slot==0?a0:a1),0);
            }
            if(turnWeight>0)MecanimTurnYaw(turnWeight);
            ContactLagShift(); // avant les appuis et les IK de contact : ils travaillent déjà sur le bassin décalé
            // Retargeted contacts own their supports. A standing anchor must
            // neither pull on their legs nor survive into the recovery.
            // At exact zero progress a reception still owns the outgoing
            // standing anchors; release them only as cushioning actually starts.
            bool contactSupports=actor.action=="slide"||actor.action=="tackle"&&actor.actionKind==MatchSimulation.StandingDuel||MatchSimulation.IsBodyControl(actor)&&remaining<MatchSimulation.BodyControlDuration(actor.actionKind)-.00001f;
            footContactOwned=!reset&&(contactSupports||capturedContactSupports);footHandoffEntry=!reset&&contactSupports&&!capturedContactSupports&&actor.action=="tackle"&&actor.actionKind==MatchSimulation.StandingDuel;
            {bool rigLeft=HumanSidesSwapped?!leftFootedNow:leftFootedNow;strikeSupportHeld=actor.action=="kick"&&.64f-remaining<StrikeSupportHold?System.Array.IndexOf(Sides,rigLeft?"R":"L"):-1;}
            MecanimFootLock(dt,reset||contactSupports||capturedContactSupports);
            capturedContactSupports=contactSupports;
            MecanimStandingSupport(actor,poseSpeed,dt,reset);
            bool wasSettling=stoppingSteps.Active;
            StopStepFootwork(actor,dt,reset,context,true);
            // The cancelled clip can still be fading when its physical timer
            // ends. Hand its visible feet back through the same support blend.
            MecanimStopRelease(actor,wasSettling||standingDuelWasCaptured&&actor.action!="tackle",dt,reset,context);
            standingDuelWasCaptured=actor.action=="tackle"&&actor.actionKind==MatchSimulation.StandingDuel;
            BodyReceptionPreparation(actor,context);
            MecanimStrikeSupport(actor,remaining);
            MecanimPassContact(actor,remaining);
            if(actor.action=="tackle"||actor.action=="block"){
                if(reset||poseAction!=actor.action||poseSequence!=actor.actionSequence){
                    float contactLateral=transform.InverseTransformPoint(new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z)).x;
                    contactLeft=Mathf.Abs(contactLateral)<.06f?leftFooted:contactLateral>0;
                    int footIndex=contactLeft?0:1;
                    standingDuelEntryFoot=transform.InverseTransformPoint(reset?Limb(Sides[footIndex]).foot.position:previousFeet[footIndex]);
                    standingDuelEntryRotation=Quaternion.Inverse(transform.rotation)*(reset?Limb(Sides[footIndex]).foot.rotation:previousFootRotations[footIndex]);
                }
                // Retarget the captured gesture to the authoritative impact.
                // DuelReach supplies the physical preparation/recovery envelope.
                FinalDuelContact(actor,remaining,actor.action=="tackle"&&actor.actionKind==MatchSimulation.StandingDuel);
            }
            // Retargeted clips can lower a rotated boot below the pitch during
            // action recovery. Preserve the captured knee plane and foot rotation.
            KeepBootSurfacesAbovePitch(Vector3.forward,true,actor.action=="idle"||actor.action=="run");
            return true;
        }

        // Plongeon : instant de l'ancien plongeon de 1,2 s (KeeperDiveGroundTime) qui montrait la meme image du clip que `elapsed` aujourd'hui.
        // Les appuis du releve (paume, pieds) ont ete regles sur ces images ; ils les suivent, quelle que soit la duree du plongeon.
        float LegacyDiveElapsed(Actor actor,float elapsed)
        {
            if(activeAction<0||!actionPlayables[activeAction].IsValid()||mecanimActionKey!="Goalkeeper Diving Save"&&mecanimActionKey!="Goalkeeper Diving Save (miroir)")return elapsed;
            float length=(float)actionPlayables[activeAction].GetAnimationClip().length,impact=actor.actionContactTime>0?actor.actionContactTime:.2f;
            const float Old=MatchSimulation.KeeperDiveGroundTime,Now=MatchSimulation.KeeperDiveDuration;
            float tailNow=Mathf.Max(0,length-.001f-(mecanimActionContact+Now)),tailOld=Mathf.Max(0,length-.001f-(mecanimActionContact+Old));
            float shown=elapsed+tailNow*Mathf.SmoothStep(0,1,Mathf.InverseLerp(impact,Now,elapsed));
            float low=0,high=Old;
            for(int i=0;i<16;i++){float mid=(low+high)*.5f;if(mid+tailOld*Mathf.SmoothStep(0,1,Mathf.InverseLerp(impact,Old,mid))<shown)low=mid;else high=mid;}
            return (low+high)*.5f;
        }
        static float CapturedActionDuration(Actor actor)
        {
            // Seconds: legacy foot/hand deliveries and dives have fixed lifetimes in Core.
            switch(actor.action){
                case "kick":return .64f;
                case "header":return MatchSimulation.AerialContestDuration;
                case "slide":return MatchSimulation.SlidingDuelDuration;
                case "tackle":return actor.actionKind==MatchSimulation.StandingDuel&&actor.tackleWithdrawFrom<=0?MatchSimulation.TacklePreparation+MatchSimulation.TackleRecovery:0;
                case "control":return MatchSimulation.IsBodyControl(actor)?MatchSimulation.BodyControlDuration(actor.actionKind):0;
                case "keeper-throw":return MatchSimulation.KeeperDistributionDuration;
                case "throw":return 1.1f;
                case "dive":return MatchSimulation.KeeperDiveDuration;
                default:return 0; // Multi-clip falls, turns and variable foot controls retain their own timing.
            }
        }
        // Côté (étiquette du maillage) du pied de frappe du geste capturé en cours ; pour les tests de contact.
        public bool KickingFootIsRigLeft=>HumanSidesSwapped?!leftFootedNow:leftFootedNow;
        const float PassFollowSpeed=6f,PassFollowReach=.45f; // m/s, m : accompagnement du ballon après l'impact
        void MecanimPassContact(Actor actor,float remaining)
        {
            // Older saved actions may have no contact metadata; leave their capture untouched.
            bool strike=PersonalStrike(mecanimActionKey);
            if(actor.action!="kick"||actor.actionHeight<=0)return;
            // Les autres frappes (longues, enroulées) n'étaient jamais ramenées au point d'impact : le pied d'un joueur de 1,60 m restait à 0,2 m du ballon.
            bool general=!ShortPass(actor)&&!strike;
            const float duration=.64f,contact=.18f,blendWindow=.14f; // seconds: engine kick and smooth correction around impact
            const float maxCorrection=.60f; // metres: .35 laissait le pied à 0,5 m et plus du ballon une fois sur vingt ; la jambe reste limitée par sa portée (SolveLeg)
            const float minBallOffset=.15f; // metres: ignore missing contact points directly under the pelvis
            float elapsed=duration-remaining;
            float weight=1-Mathf.SmoothStep(0,1,Mathf.Abs(elapsed-contact)/blendWindow);
            if(weight<=0)return;
            // Les clips frappent du pied anatomique ; les os « .L » du maillage sont du côté droit quand HumanSidesSwapped. Sans cette
            // inversion pour les clips Mixamo, la correction tirait le pied d'appui posé vers le ballon (0,2 à 0,4 m de glissement)
            // pendant que le pied de frappe passait à côté.
            bool rigLeft=KickingFootIsRigLeft;
            var foot=Limb(rigLeft?"L":"R").foot;
            var ball=new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
            // Après l'impact le pied accompagne le ballon au lieu de rester sur le point de contact pendant que le ballon file (il semblait partir seul).
            var departure=Vector3.ProjectOnPlane(lastBallPosition-ball,Vector3.up);
            if(elapsed>contact&&departure.sqrMagnitude>.0025f)ball+=Vector3.ClampMagnitude(departure,Mathf.Min((elapsed-contact)*PassFollowSpeed,PassFollowReach));
            if(Vector3.ProjectOnPlane(ball-transform.position,Vector3.up).sqrMagnitude<minBallOffset*minBallOffset)return;
            bool personal=strike||mecanimActionKey==CapturedInsidePass;
            if(personal){
                var forward=Vector3.ProjectOnPlane(foot.forward,Vector3.up);
                if(forward.sqrMagnitude>.001f)foot.rotation=Quaternion.Slerp(foot.rotation,Quaternion.LookRotation(forward,Vector3.up),weight);
            }
            const float personalReach=.60f; // metres: wider recorded swing; leg IK still enforces anatomical reach.
            var correction=Vector3.ClampMagnitude(ball-(strike||general?BootContactPosition(rigLeft):InsideFootContactPosition(rigLeft)),personal||general?personalReach:maxCorrection);
            var rotation=foot.rotation;
            SolveLeg(rigLeft?"L":"R",foot.position+correction*weight);
            foot.rotation=rotation;
        }
        static bool PersonalStrike(string clip)=>clip==CapturedPowerKick||clip==CapturedPlacedKick||clip==CapturedDrivenKick;
        static bool PersonalFacing(string clip)=>PersonalStrike(clip)||clip==CapturedThrow||clip==CapturedLowCatch;
        void MecanimStrikeSupport(Actor actor,float remaining)
        {
            if(actor.action!="kick"||!PersonalStrike(mecanimActionKey))return;
            float elapsed=.64f-remaining;
            float weight=Mathf.SmoothStep(0,1,elapsed/.10f)*(1-Mathf.SmoothStep(0,1,(elapsed-.22f)/.25f)); // seconds: settle before impact, then release into follow-through.
            bool rigLeft=HumanSidesSwapped?!leftFootedNow:leftFootedNow;
            string side=rigLeft?"R":"L";var leg=Limb(side);var support=leg.foot;var rotation=support.rotation;
            var center=rotation*new Vector3(0,.02f,.075f);
            float extent=Mathf.Abs((rotation*Vector3.right).y)*.057f+Mathf.Abs((rotation*Vector3.up).y)*.085f+Mathf.Abs((rotation*Vector3.forward).y)*.145f;
            var target=support.position;target.y=.01f-(center.y-extent)*transform.localScale.y;
            var pole=leg.lowerLeg.position-leg.upperLeg.position;
            float reach=Vector3.Distance(leg.upperLeg.position,leg.lowerLeg.position)+Vector3.Distance(leg.lowerLeg.position,support.position)-.005f;
            var delta=leg.upperLeg.position-target;
            float lowering=Mathf.Max(0,delta.y-Mathf.Sqrt(Mathf.Max(0,reach*reach-delta.x*delta.x-delta.z*delta.z)));
            body.position-=Vector3.up*Mathf.Min(lowering,MotionStature*.25f)*weight; // Only lower the pelvis when extending the support knee cannot reach the pitch.
            SolveCapturedSupport(side,Vector3.Lerp(support.position,target,weight),pole);support.rotation=rotation;
        }

        // Virage serré en course : au lieu de pivoter tout le corps d'un bloc pendant que
        // les jambes continuent leur foulée, le joueur plante un appui et repart dans la
        // nouvelle direction (« Sprint Turn », 60° à droite ; miroir à gauche). Le lacet
        // visible suit celui du clip, mis à l'échelle de l'angle réel du virage, puis
        // rejoint l'orientation de présentation au fondu de sortie (toujours interpolé).
        // Réaction à un but (scoreur : -1 = équipe qui encaisse, 2 = buteur) : clip choisi, ou null (pas de geste).
        // Buteur à l'arrêt : captures du pack privé, puis poing levé et glissade à genoux (variété par numéro de geste), repli sur l'ancien choix.
        // Buteur qui court : bras écartés. Équipe qui encaisse, à l'arrêt : abattement (tête basse, mains sur les hanches).
        const float ArmsOutMinSpeed=1.5f; // m/s : en dessous, le buteur marche ou s'arrête
        float armsOutPhase;
        const float CelebrationFadeStart=2.35f,CelebrationFadeLength=.65f; // s : sortie de geste plus longue (avant 2.6 / .4), retour au jeu sans a-coup
        const float ReactionDecisionDelay=.25f; // s après le but : vitesse du buteur fiable pour choisir le geste
        string reactionLock;int reactionLockSide;float reactionLockTime=-1;
        string ReactionClip(int sequence,float poseSpeed,int reaction)
        {
            if(reaction==-1)return poseSpeed<ReceiveMaxSpeed&&MecanimClips.ContainsKey(DejectedClip)?DejectedClip:null;
            if(reaction!=2)return null;
            if(poseSpeed>=ReceiveMaxSpeed)return poseSpeed>=ArmsOutMinSpeed?(MecanimClips.ContainsKey(ArmsOutRunClip)?ArmsOutRunClip:null):MecanimClips.ContainsKey(FistPumpClip)?WalkingCelebrationKey:null;
            return CelebrationClip(sequence);
        }
        public const int CelebrationVariants=5; // captures Rohr 02 et 03, poing, glissade, geste « Victory »
        string CelebrationClip(int sequence)
        {
            int pick=((sequence%CelebrationVariants)+CelebrationVariants)%CelebrationVariants;
            string wanted=pick==2?FistPumpClip:pick==3?KneeSlideClip:pick==4?VictoryClip:null;
            if(wanted!=null&&MecanimClips.ContainsKey(wanted))return wanted;
            string celebration=(sequence&1)==1&&MecanimClips.ContainsKey(CapturedTurnCelebration)?CapturedTurnCelebration:CapturedCelebration;
            if(!MecanimClips.ContainsKey(celebration)&&MecanimClips.ContainsKey(VictoryClip))celebration=VictoryClip; // sans le pack prive : geste Mixamo « Victory »
            return MecanimClips.ContainsKey(celebration)?celebration:null;
        }

        const string SprintTurnClip="Sprint Turn";
        const float SprintTurnClipSide=1f;          // +1 : le clip d'origine tourne vers la droite (lacet mesuré +60°)
        const float SharpTurnMinSpeed=2.5f;         // m/s : en dessous, le pivot ordinaire suffit
        const float SharpTurnMinAngle=40f,SharpTurnMaxAngle=120f; // ° d'écart entre le regard et la nouvelle direction
        const float SharpTurnMaxBackward=.3f,SharpTurnMaxSide=.4f; // part de course arrière / de côté tolérée au déclenchement
        const float SharpTurnMaxScale=2f;           // facteur maximal appliqué au lacet du clip
        const float TurnOnsetYaw=4f;                // ° : début de la rotation dans le clip
        const float TurnLead=.10f;                  // s de clip joués avant le début de la rotation (appui)
        const float YawCurveRate=30f;               // échantillons/s de la courbe de lacet d'un clip
        static readonly Dictionary<string,float[]> clipYawCurves=new Dictionary<string,float[]>();
        float mecanimFacingTarget;                  // ° : orientation de présentation visée (PlayerView)
        bool turning;float turnFrom;int turnSlot=-1;
        // Clip du geste capturé en cours (null : déplacement seul) ; pour les films de contrôle.
        public string MecanimGestureClip=>mecanimActionKey;
        // Films de controle : une entree par geste capture present dans le melangeur (vivant ou en fondu de sortie) :
        // clip, duree du clip, instant de contact du clip, decalage clip-simulation, temps du geste, temps lu dans le clip, poids.
        public string MecanimGestureTrace()
        {
            var text=new System.Text.StringBuilder();
            for(int i=0;i<2;i++){
                if(!actionPlayables[i].IsValid())continue;var clip=actionPlayables[i].GetAnimationClip();
                text.Append(System.FormattableString.Invariant($"[{actionNames[i]}\t{clip.length:F3}\t{(ClipContact.TryGetValue(actionNames[i],out var c)?c:-1):F3}\t{(i==activeAction?mecanimActionContact:float.NaN):F3}\t{(i==activeAction?mecanimActionElapsed:float.NaN):F3}\t{actionPlayables[i].GetTime():F3}\t{actionWeights[i]:F2}\t{(actionLive[i]?"live":"out")}]"));
            }
            return text.ToString();
        }
        public string MecanimIdleVariant=>IdleVariant(motionIdentity); // pour les films de contrôle

        // Diagnostic des tests de continuité (sortie TestContext) : état des couches qui déplacent les appuis.
        public string MotionDiagnostics{get{
            string Slot(int i)=>actionPlayables!=null&&actionPlayables[i].IsValid()?$"{actionNames[i]}@{actionPlayables[i].GetTime():F3}w{actionWeights[i]:F2}{(actionLive[i]?"L":"")}":"-";
            return $"a0={Slot(0)} a1={Slot(1)} turn={(turning?1:0)}/{turnSlot} mv={moveBlend:F2} step={footStep[0]:F2}/{footStep[1]:F2} lock={(footLocked[0]?1:0)}{footLockWeight[0]:F2}/{(footLocked[1]?1:0)}{footLockWeight[1]:F2} stand={standingSupportWeight:F2} stop={(stoppingSteps.Active?stoppingSteps.MovingFoot+1:0)} rel={stopReleaseRemaining:F2} pin={pinFoot}:{pinWeight:F2} body={body.localPosition.x:F3},{body.localPosition.y:F3},{body.localPosition.z:F3} yaw={Mathf.DeltaAngle(0,body.localEulerAngles.y):F1}";
        }}
        bool MecanimSharpTurn(Actor actor,float poseSpeed,bool carrying,out string clip)
        {
            clip=null;
            if(actor.action!="run"&&actor.action!="idle"||carrying){turning=false;return false;}
            if(turning){
                // Le virage dure jusqu'à la fin du clip, fondu de sortie compris.
                if(activeAction>=0&&activeAction==turnSlot&&actionLive[activeAction]&&mecanimActionKey!=null&&mecanimActionContact+mecanimActionElapsed<MecanimClips[mecanimActionKey].length-ActionFadeOut){clip=mecanimActionKey;return true;}
                turning=false;return false;
            }
            float delta=Mathf.DeltaAngle(transform.eulerAngles.y,mecanimFacingTarget);
            if(backwardBlend>SharpTurnMaxBackward||sideBlend>SharpTurnMaxSide)return false;
            string turnClip=TurnClipFor(actor.action=="run",poseSpeed,delta);
            if(turnClip==null)return false;
            float clipSide=SprintTurnClipSide;
            // Le sens du virage capture est lu sur sa courbe de lacet (+ = vers la droite).
            if(turnClip==RunTurnClip){var yaw=ClipYawCurve(RunTurnClip);if(yaw==null)turnClip=SprintTurnClip;else clipSide=Mathf.Sign(yaw[yaw.Length-1]);}
            clip=(delta>=0)==(clipSide>0)?turnClip:turnClip+" (miroir)";
            if(!MecanimClips.ContainsKey(clip)||ClipYawCurve(clip)==null){clip=null;return false;}
            turning=true;turnFrom=transform.eulerAngles.y;return true;
        }

        // Clip de virage selon la vitesse et l'écart de cap : virage en course (Sprint Turn) à partir de SharpTurnMinSpeed,
        // sinon demi-tour sur place (Turn 180) ou quart de tour (Turn 90) ; null si le pivot ordinaire suffit ou si le clip manque.
        const float ReverseTurnMinAngle=135f,SpotTurnMinAngle=65f; // ° d'écart entre le regard et la nouvelle direction
        string TurnClipFor(bool running,float poseSpeed,float delta)
        {
            float angle=Mathf.Abs(delta);
            if(poseSpeed>=SharpTurnMinSpeed){
                if(!running||angle<SharpTurnMinAngle||angle>SharpTurnMaxAngle)return null;
                return CmuTurnEnabled&&poseSpeed<=RunTurnMaxSpeed&&angle>=RunTurnMinAngle&&MecanimClips.ContainsKey(RunTurnClip)&&MecanimClips.ContainsKey(RunTurnClip+" (miroir)")?RunTurnClip:SprintTurnClip;
            }
            string clip=angle>=ReverseTurnMinAngle?Turn180Clip:angle>=SpotTurnMinAngle?Turn90Clip:null;
            return clip!=null&&MecanimClips.ContainsKey(clip)?clip:null;
        }

        // Instant du clip de virage où il commence (un peu avant le début de sa rotation).
        float TurnClipStart(string name)
        {
            var curve=ClipYawCurve(name);if(curve==null)return 0;
            for(int k=0;k<curve.Length;k++)if(Mathf.Abs(curve[k])>TurnOnsetYaw)return Mathf.Max(0,k/YawCurveRate-TurnLead);
            return 0;
        }

        public static bool TurnFadeMeasured=true; // film temoin : ancienne sortie de virage
        float turnFadeBias;
        const float TurnFadeRelease=.12f; // poids du clip de virage sous lequel la correction mesuree s'efface
        void MecanimTurnYaw(float weight)
        {
            var playable=actionPlayables[turnSlot];if(!playable.IsValid())return;
            var curve=ClipYawCurve(playable.GetAnimationClip().name);if(curve==null)return;
            float u=Mathf.Clamp((float)playable.GetTime()*YawCurveRate,0,curve.Length-1);int k=Mathf.Min((int)u,curve.Length-2);
            float clipYaw=Mathf.Lerp(curve[k],curve[k+1],u-k),clipTotal=curve[curve.Length-1];
            if(Mathf.Abs(clipTotal)<1)return;
            float scale=Mathf.Clamp(Mathf.DeltaAngle(turnFrom,mecanimFacingTarget)/clipTotal,0,SharpTurnMaxScale);
            // Lacet visible = mélange (poids du geste) entre l'orientation de présentation et le virage du clip.
            float wanted=Mathf.DeltaAngle(transform.eulerAngles.y,turnFrom+scale*clipYaw);
            float offset=weight*(wanted-clipYaw);
            // Fondu de sortie : le melange du clip (bassin tourne de 180 degres) et de la locomotion ne donne pas « poids x lacet du clip »
            // (deux poses opposees : le lacet melange n'est pas lineaire, et le corps faisait un tour complet en six images, film proto-mv4-main).
            // On mesure donc le lacet du bassin reellement obtenu et on l'annule. Tant que le clip joue seul, l'ecart entre cette mesure et
            // la formule d'origine (orientation du bassin dans la pose de depart du clip) est releve ; il est rendu avec le poids pendant le fondu.
            if(TurnFadeMeasured&&mecanimAnimator!=null){
                var left=mecanimAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);var right=mecanimAnimator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                if(left!=null&&right!=null){
                    var facing=Vector3.Cross(body.InverseTransformDirection(right.position-left.position),Vector3.up);
                    float measured=weight*wanted-Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg;
                    if(actionLive[turnSlot]){if(weight>=.999f)turnFadeBias=Mathf.DeltaAngle(measured,offset);}
                    // En toute fin de fondu la mesure ne contient plus que le balancement du bassin de la course : la correction s'efface avec le poids.
                    else offset=(measured+turnFadeBias*weight)*Mathf.SmoothStep(0,1,weight/TurnFadeRelease);
                }
            }
            body.localRotation=Quaternion.Euler(0,offset,0);
        }

        // Lacet du bassin (°, relatif au début du clip) échantillonné une fois par clip.
        float[] ClipYawCurve(string name)
        {
            if(clipYawCurves.TryGetValue(name,out var curve))return curve;
            curve=null;
            if(mecanimAnimator!=null&&MecanimClips.TryGetValue(name,out var clip)){
                var graph=PlayableGraph.Create("Touchline yaw "+name);graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output=AnimationPlayableOutput.Create(graph,"Yaw",mecanimAnimator);var playable=AnimationClipPlayable.Create(graph,clip);output.SetSourcePlayable(playable);
                var left=mecanimAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);var right=mecanimAnimator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                if(left!=null&&right!=null){
                    int count=Mathf.Max(2,Mathf.CeilToInt(clip.length*YawCurveRate)+1);curve=new float[count];float previous=0;
                    for(int k=0;k<count;k++){
                        playable.SetTime(Mathf.Min(k/YawCurveRate,clip.length));graph.Evaluate(0);
                        var facing=Vector3.Cross(body.InverseTransformDirection(right.position-left.position),Vector3.up);float yaw=Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg;
                        curve[k]=k==0?0:curve[k-1]+Mathf.DeltaAngle(previous,yaw);previous=yaw;
                    }
                }
                graph.Destroy();
            }
            clipYawCurves[name]=curve;return curve;
        }

        // Verrouillage des pieds : un pied qui touche le sol reste à sa place sur la
        // pelouse pendant l'appui (la jambe s'ajuste par IK) au lieu de glisser
        // quand la foulée du clip ne correspond pas exactement à la vitesse réelle.
        // Un pied posé trop loin de sa place dans la pose (corps qui pivote pendant un
        // contrôle, clip qui piétine sur place) ne glisse pas pour la rejoindre : il se
        // lève et se repose par un petit pas.
        const float StrikeSupportHold=.22f; // s depuis le debut de la frappe (impact a 0,18 s) : l'appui pose reste en place
        int strikeSupportHeld=-1;
        const float FootContactHeight=.12f; // m (cheville), joueur de 1,82 m
        const float FootStepTrigger=.20f;   // m : écart pied posé / pose qui déclenche un pas de replacement
        const float FootLockRelease=.40f;   // m : écart maximal, même si l'autre pied est déjà en train de se replacer
        const float FootStepDuration=.18f;  // s : durée d'un pas de replacement
        const float FootStepLift=.09f;      // m : hauteur du pied au milieu du pas
        const float FootRecoveryGap=.06f; // m at standard stature: repair visible anchor jumps, not small IK drift
        const float FootLockBlend=12f;      // 1/s : sortie du verrouillage quand la pose lève le pied
        readonly Vector3[] footLockPoint=new Vector3[2];readonly bool[] footLocked=new bool[2];readonly float[] footLockWeight=new float[2];
        readonly float[] footStep=new float[2];readonly Vector3[] footStepFrom=new Vector3[2];
        // Passage de la locomotion à un contact capturé (contrôle du pied, tacle debout) : un pied posé qui se retrouve à plus de
        // FootHandoffGap de l'endroit où il était affiché ne saute pas (jusqu'à 0,41 m en une image) ; il le rejoint par un pas de replacement.
        const float FootHandoffGap=.10f; // m, joueur de 1,82 m
        bool footContactOwned,footHandoffEntry;
        void MecanimFootLock(float dt,bool reset)
        {
            for(int i=0;i<2;i++){
                string side=Sides[i];var leg=Limb(side);var foot=leg.foot;var p=foot.position;
                // Stabilize the ankle without twisting the captured knee back
                // toward the actor's facing direction (especially on the ground).
                var kneePole=leg.lowerLeg.position-leg.upperLeg.position;
                bool contact=p.y<FootContactHeight*transform.localScale.y;
                if(reset){
                    if(footContactOwned&&dt>0){
                        if(footHandoffEntry&&footStep[i]<=0&&contact&&previousFeet[i].y<FootContactHeight*transform.localScale.y){
                            var gap=previousFeet[i]-p;gap.y=0;
                            if(gap.magnitude>FootHandoffGap*transform.localScale.y){footStepFrom[i]=previousFeet[i];footStep[i]=Mathf.Epsilon;}
                        }
                        if(footStep[i]<=0){footLocked[i]=false;footLockWeight[i]=0;continue;}
                    }else{footLocked[i]=false;footLockWeight[i]=0;footStep[i]=0;continue;}
                }
                if(footStep[i]>0){
                    // Pas de replacement : du point posé vers la place du pied dans la pose, en arc.
                    footStep[i]=Mathf.Min(1,footStep[i]+dt/FootStepDuration);float eased=Mathf.SmoothStep(0,1,footStep[i]);
                    var stepTarget=Vector3.Lerp(new Vector3(footStepFrom[i].x,p.y,footStepFrom[i].z),p,eased);stepTarget.y=p.y+Mathf.Sin(footStep[i]*Mathf.PI)*FootStepLift*transform.localScale.y;
                    if(footStep[i]>=1){footStep[i]=0;bool keep=contact&&!reset;footLocked[i]=keep;footLockPoint[i]=p;footLockWeight[i]=keep?1:0;}
                    var stepRotation=foot.rotation;SolveCapturedSupport(side,stepTarget,kneePole);foot.rotation=stepRotation;continue;
                }
                // Verrouillage immédiat sur la position affichée du pied (pas de saut, pas de glissement d'entrée).
                if(contact&&!footLocked[i]){var shown=Vector3.Lerp(p,footLockPoint[i],footLockWeight[i]);footLocked[i]=true;footLockPoint[i]=new Vector3(shown.x,p.y,shown.z);footLockWeight[i]=1;}
                var drift=footLockPoint[i]-p;drift.y=0;
                // Appui d'une frappe : une fois pose, il ne fait plus de pas de replacement avant l'impact (seul l'ecart maximal le libere).
                if(footLocked[i]&&contact&&(drift.magnitude>FootLockRelease||drift.magnitude>FootStepTrigger&&footStep[1-i]<=0&&i!=strikeSupportHeld)){
                    // Preserve reachable anchors; only recover from the visible foot when IK cannot reach the old support.
                    var hip=Limb(side).upperLeg;var knee=Limb(side).lowerLeg;
                    float reach=Vector3.Distance(hip.position,knee.position)+Vector3.Distance(knee.position,p)-.005f; // m: same reach margin as SolveLeg
                    var anchor=new Vector3(footLockPoint[i].x,p.y,footLockPoint[i].z);
                    var visibleGap=previousFeet[i]-footLockPoint[i];visibleGap.y=0;float tolerance=FootRecoveryGap*transform.localScale.y;
                    footStepFrom[i]=visibleGap.sqrMagnitude>tolerance*tolerance&&Vector3.Distance(hip.position,anchor)>reach?previousFeet[i]:footLockPoint[i];footStep[i]=Mathf.Epsilon;footLocked[i]=false;footLockWeight[i]=0;
                    var holdRotation=foot.rotation;SolveCapturedSupport(side,new Vector3(footStepFrom[i].x,p.y,footStepFrom[i].z),kneePole);foot.rotation=holdRotation;continue;
                }
                if(footLocked[i]&&!contact)footLocked[i]=false;
                footLockWeight[i]=Mathf.MoveTowards(footLockWeight[i],footLocked[i]?1:0,dt*FootLockBlend);
                if(footLockWeight[i]<=0)continue;
                var target=Vector3.Lerp(p,new Vector3(footLockPoint[i].x,p.y,footLockPoint[i].z),footLockWeight[i]);var rotation=foot.rotation;
                SolveCapturedSupport(side,target,kneePole);foot.rotation=rotation;
            }
        }
        // Diagnostic des films (foot-events.txt) : état du verrou, du pas de replacement et de l'appui debout d'un pied.
        public string FootLockDebug(int foot)=>System.FormattableString.Invariant($"lock={(footLocked[foot]?1:0)} w={footLockWeight[foot]:F2} step={footStep[foot]:F2} stand={standingSupportWeight:F2} stop={(stoppingSteps.Active?1:0)}");
        const float KneeForwardBias=.10f,KneePoleClearRatio=.25f; // part de la cuisse ajoutée vers l'avant ; écart relatif du genou à l'axe hanche-cible au-delà duquel la capture décide seule
        // Jambe capturée presque tendue : la projection du genou sur le plan de la jambe change de signe d'une image à l'autre et
        // le genou basculait (avant/arrière ou de côté). Un léger biais vers l'avant du joueur (sens anatomique de flexion) lève
        // l'ambiguïté, seulement quand le genou capturé est proche de l'axe hanche-cible (aucun effet sur un genou nettement fléchi).
        Vector3 StableKneePole(Vector3 pole,Vector3 hip,Vector3 target)
        {
            float clarity=Vector3.ProjectOnPlane(pole,target-hip).magnitude/Mathf.Max(1e-4f,pole.magnitude);
            return pole+transform.forward*(KneeForwardBias*pole.magnitude*(1-Mathf.SmoothStep(0,1,clarity/KneePoleClearRatio)));
        }
        void SolveCapturedSupport(string side,Vector3 target,Vector3 pole,float surfaceRadius=.075f)
        {
            var leg=Limb(side);var hip=leg.upperLeg.position;
            pole=StableKneePole(pole,hip,target);
            float upper=Vector3.Distance(hip,leg.lowerLeg.position),lower=Vector3.Distance(leg.lowerLeg.position,leg.foot.position);
            var direction=(target-hip).normalized;float distance=Mathf.Clamp(Vector3.Distance(target,hip),.10f,upper+lower-.005f);
            float along=(upper*upper+distance*distance-lower*lower)/(2*distance),lift=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            var bend=Vector3.ProjectOnPlane(pole,direction).normalized;var up=Vector3.ProjectOnPlane(Vector3.up,direction).normalized;
            // Metres at standard stature: clearance includes clothing around a bent knee.
            float floor=.005f+surfaceRadius*transform.localScale.y,baseHeight=hip.y+direction.y*along;
            if(baseHeight+bend.y*lift<floor&&up.y>bend.y){
                float low=0,high=1,angle=Vector3.SignedAngle(bend,up,direction);
                // Rotate in the leg's plane even for opposite poles; a generic
                // vector slerp can choose an axis outside that plane.
                for(int i=0;i<10;i++){float mid=(low+high)*.5f;var trial=Quaternion.AngleAxis(angle*mid,direction)*bend;if(baseHeight+trial.y*lift<floor)low=mid;else high=mid;}
                pole=Quaternion.AngleAxis(angle*high,direction)*bend;
            }
            SolveLeg(side,target,pole);
        }
    }
}
