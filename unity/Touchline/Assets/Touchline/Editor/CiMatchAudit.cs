using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Editor
{
    // Match entier affiché à 30 i/s sans aucun rendu d'image : mesure sur la couche d'affichage ce qu'un film de 4 s ne peut pas couvrir
    // (glissement des pieds par geste, ballon et pied à la frappe, gardien, téléportations, coups d'envoi). Branche film/audit-<nom>, résultat audit.txt.
    // Observateur : lit la scène, ne modifie ni la simulation ni les poses.
    public static class CiMatchAudit
    {
        const float Dt=1f/30,WallMinutes=80;     // s ; durée réelle au-delà de laquelle l'audit s'arrête (la minute atteinte est écrite)
        const float GroundedFoot=.12f;           // m : cheville au sol (même seuil que CiMatchFilm)
        const float TeleportSpeed=14f,BallTeleportSpeed=60f; // m/s affichés
        static string Arg(string key,string fallback)=>Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith(key+"="))?.Substring(key.Length+1)??fallback;
        static readonly Dictionary<string,List<float>> values=new Dictionary<string,List<float>>();
        static readonly Dictionary<string,int> counts=new Dictionary<string,int>();static readonly Dictionary<string,List<string>> examples=new Dictionary<string,List<string>>();
        static void Value(string key,float v){if(!values.TryGetValue(key,out var l))values[key]=l=new List<float>();l.Add(v);}
        static void Hit(string key,string detail){counts.TryGetValue(key,out int n);counts[key]=n+1;if(!examples.TryGetValue(key,out var l))examples[key]=l=new List<string>();if(l.Count<8)l.Add(detail);}
        // Alternances de vitesse affichée de 3 m/s ou plus en moins de 2,5 s, à intention constante (définition de NaturalnessAudit).
        sealed class Pump{float ext,extAt,lastAt;bool up;string intent;
            public bool Sample(float s,float clock,string now){
                if(s>ext&&up||s<ext&&!up){ext=s;extAt=clock;return false;}
                if(up&&ext-s>=3f||!up&&s-ext>=3f){bool hit=clock-lastAt<2.5f&&now==intent;lastAt=extAt;up=!up;ext=s;extAt=clock;intent=now;return hit;}
                return false;}}
        sealed class Strike{public int player,frames=-1;public float before,yaw;public Vector3 contact,ballBefore,footBefore;public string kind;}

        public static void Run()
        {
            values.Clear();counts.Clear();examples.Clear();
            try{
                string name=Arg("-touchlineFilm","audit");PlayerView.FluidLayers=!name.Contains("sans-fluide");PlayerView.CarrierRunGait=!name.Contains("sans-conduite");MatchSimulation.StrideDeliveryMaxSpeed=name.Contains("sans-fluide")||name.Contains("sans-foulee")?0:3.4f;PlayerView.WalkEnabled=!name.Contains("sans-marche");PlayerView.CmuTurnEnabled=!name.Contains("sans-dep")&&!name.Contains("sans-virage");uint seed=uint.Parse(Arg("-touchlineFilmSeed","731"));string home=Arg("-touchlineFilmHome","176"),away=Arg("-touchlineFilmAway","160");
                var output=Path.GetFullPath(Path.Combine("build","film",name));Directory.CreateDirectory(output);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
                var career=new Career{club=home};career.lineup=Career.Select(db,home,career.tactic);
                var sim=MatchSimulation.Create(db,career,away,seed,2700);sim.State.professionalRules=true;sim.State.venueSide=0;
                var root=new GameObject("CI match audit");var arena=root.AddComponent<MatchArena>();arena.Initialize(db,sim);PlayerView.UseMecanim=true;arena.Speed=1;arena.Paused=false;arena.Broadcast.SetMode(MatchViewingMode.Full);arena.SetAutomaticGoalReplays(false);
                PlayerView.LodCameras.Clear();
                var m=sim.State;var watch=System.Diagnostics.Stopwatch.StartNew();int frames=0,pumps=0,period=m.period;
                PerfSections.Active=true;Array.Clear(PerfSections.Ticks,0,PerfSections.Ticks.Length);double frameCpuMs=0; // cout CPU par image (sans rendu) : postes de PerfMonitor
                var lastRoot=new Vector3[22];var lastYaw=new float[22];var lastFeet=new Vector3[44];var known=new bool[22];var lastAction=new string[22];var strikes=new Strike[22];var pump=new Pump[22];
                var lastBall=Vector3.zero;bool ballKnown=false;string lastPhase=m.phase;float kickoffTurn=0,diveMin=99;int diver=-1,diveSequence=-1;string diveKind="";bool wasCeremony=false;
                for(int i=0;i<22;i++)pump[i]=new Pump();
                // Transitions entre clips : variation de vitesse angulaire (°/s d'une image a la suivante) des cuisses, des bras et du buste, en orientation monde (ce que voit le spectateur ; le lacet du corps et celui du joueur se compensent pendant un virage).
                // Une pose qui saute a un changement de geste donne un pic ; classe par transition (geste precedent > geste) pendant TransitionWindow, sinon « hors transition ».
                var jointRotation=new Quaternion[22*JointBones.Length];var jointSpeed=new float[22*JointBones.Length];var jointKnown=new int[22];var transitionLeft=new int[22];var transitionKey=new string[22];var jointClip=new string[22];
                // Detail des a-coups (observateur) : pose a la sortie du graphe (avant appuis et contacts) pour dire si le pic vient du melange des clips ou des couches suivantes.
                var graphRotation=new Quaternion[22*JointBones.Length];var graphSpeed=new float[22*JointBones.Length];var feetRotation=new Quaternion[22*JointBones.Length];var feetSpeed=new float[22*JointBones.Length];var lastMixer=new string[22];bool clipsTraced=false;var joltLines=new List<string>();var joltBy=new SortedDictionary<string,int>();var controlLines=new List<string>();
                void JoltCount(string joltKey){joltBy.TryGetValue(joltKey,out int joltN);joltBy[joltKey]=joltN+1;}
                PlayerView.JointProbeBones=JointBones;
                while(!m.finished&&watch.Elapsed.TotalMinutes<WallMinutes){
                    if(m.halfTime){sim.ResumeHalf();for(int k=0;k<22;k++)known[k]=false;ballKnown=false;}
                    arena.Paused=false;long cpuStart=System.Diagnostics.Stopwatch.GetTimestamp();arena.RenderFrame(Dt);frameCpuMs+=(System.Diagnostics.Stopwatch.GetTimestamp()-cpuStart)*1000.0/System.Diagnostics.Stopwatch.Frequency;frames++;
                    if(frames%9000==0)Debug.Log(FormattableString.Invariant($"TOUCHLINE_AUDIT clock={m.clock:0} minutes={watch.Elapsed.TotalMinutes:0.0}"));
                    if(!clipsTraced&&arena.PlayerVisual(5)!=null&&frames>30){clipsTraced=true;var traced=arena.PlayerVisual(5);var trace=new List<string>{"Vitesse angulaire monde par image (°/s) : "+string.Join(" ",JointBones)};
                        foreach(var clipName in new[]{"Sprint Turn","Run Turn 90","Soccer Tackle","Chip","Throw In","Turn 180","Soccer Pass"}){trace.Add(traced.ClipJointTrace(clipName,JointBones,true));if(clipName=="Sprint Turn")trace.Add(traced.ClipJointTrace(clipName,JointBones,false));}
                        File.WriteAllLines(Path.Combine(output,"clips.txt"),trace);}
                    bool ceremony=arena.CeremonyActive;if(ceremony||wasCeremony){wasCeremony=ceremony;for(int k=0;k<22;k++){known[k]=false;strikes[k]=null;}ballKnown=false;continue;} // plans coupés : chorégraphie, pas le match
                    var ball=arena.BallDisplayPosition;bool open=m.restart<=0;string At(int k)=>FormattableString.Invariant($"t={m.clock:0.0} joueur {k} {m.actors[k].action}/{m.actors[k].actionKind}/{m.actors[k].intent}");
                    for(int k=0;k<22;k++){
                        var a=m.actors[k];var v=arena.PlayerVisual(k);if(v==null||a.sentOff){known[k]=false;continue;}
                        var p=v.transform.position;float yaw=v.transform.eulerAngles.y;var left=v.FootPosition(true);var right=v.FootPosition(false);
                        if(known[k]){
                            float speed=Vector3.Distance(p,lastRoot[k])/Dt;if(speed>TeleportSpeed)Hit("joueur téléporté à l'écran",At(k)+FormattableString.Invariant($" {speed:0} m/s phase {m.phase}"));
                            float turn=Mathf.Abs(Mathf.DeltaAngle(lastYaw[k],yaw));Value("rotation (°/s) "+a.action,turn/Dt);if(turn/Dt>620)Hit("rotation plus rapide que 620 °/s",At(k)+FormattableString.Invariant($" {turn/Dt:0} °/s"));
                            if(open&&a.slot>0&&pump[k].Sample(speed,m.clock,a.intent))pumps++;
                            string gesture=a.action=="control"?"control "+a.actionKind:a.action;
                            int low=left.y<=right.y?0:1;
                            // Contrôle du pied : l'appui est le pied le plus loin du ballon (l'autre accompagne le ballon).
                            if(gesture=="control control-foot"&&open){int plant=Vector3.Distance(left,ball)>Vector3.Distance(right,ball)?0:1;var now=plant==0?left:right;var old=lastFeet[k*2+plant];string pace=a.velocity.Length<1.5f?"lent":"en course";
                                if(now.y<GroundedFoot&&old.y<GroundedFoot)Value("contrôle "+pace+", pied opposé au ballon, glissement (m/s)",Vector3.ProjectOnPlane(now-old,Vector3.up).magnitude/Dt);
                                var toe=plant==0?right:left;var toeOld=lastFeet[k*2+1-plant];Value("contrôle "+pace+", pied côté ballon, déplacement par image (m)",Vector3.Distance(toe,toeOld));
                                if(Vector3.Distance(toe,toeOld)>ControlJumpAlert){Hit("contrôle du pied : pied côté ballon déplacé de plus de "+ControlJumpAlert.ToString(System.Globalization.CultureInfo.InvariantCulture)+" m en une image",At(k)+FormattableString.Invariant($" {Vector3.Distance(toe,toeOld):0.00} m"));
                                    controlLines.Add(At(k)+FormattableString.Invariant($" {pace} saut {Vector3.Distance(toe,toeOld):0.00} m, par rapport au corps {Vector3.Distance(toe-p,toeOld-lastRoot[k]):0.00} m, racine {Vector3.Distance(p,lastRoot[k]):0.00} m, lacet {Mathf.DeltaAngle(lastYaw[k],yaw):0} °, geste depuis {.30f-a.actionTime:0.00} s, action précédente {lastAction[k]}, pied {(plant==0?"D":"G")}, portée {v.FootReceptionReach:0.00}, ballon-pied {Vector3.Distance(toe,ball):0.00} m, ballon local {v.transform.InverseTransformPoint(ball).ToString("F2")}, {v.MecanimGestureTrace()}"));}}
                            for(int f=0;f<2;f++){var now=f==0?left:right;var old=lastFeet[k*2+f];if(now.y>=GroundedFoot||old.y>=GroundedFoot)continue;var d=now-old;float vertical=Mathf.Abs(d.y)/Dt;d.y=0;float slide=d.magnitude/Dt;
                                Value("glissement, pied au sol (m/s) "+gesture,slide);if(f==low&&vertical<.3f)Value("glissement, pied d'appui (m/s) "+gesture,slide);
                                // Deplacements : meme mesure par geste de deplacement (arret, virage) et pour les pas chasses (plus de 70 % de la vitesse de cote, au-dessus de 0,5 m/s).
                                if(a.action=="run"||a.action=="idle"){
                                    var local=v.transform.InverseTransformDirection(p-lastRoot[k]);
                                    string move=v.MecanimGestureClip!=null?Short(v.MecanimGestureClip):speed>.5f&&Mathf.Abs(local.x)>.7f*speed*Dt?"pas chassés":null;
                                    if(move!=null){Value("glissement, pied au sol (m/s) déplacement "+move,slide);if(f==low&&vertical<.3f)Value("glissement, pied d'appui (m/s) déplacement "+move,slide);}
                                }}
                            if((a.action=="run"||a.action=="idle")&&speed<1&&Mathf.Min(left.y,right.y)>.22f)Hit("joueur lent, deux pieds en l'air",At(k)+FormattableString.Invariant($" {Mathf.Min(left.y,right.y):0.00} m"));
                            if(Mathf.Min(left.y,right.y)<0)Hit("pied sous la pelouse",At(k));
                        }
                        // Frappe : distance pied-ballon à la dernière image avant le départ, puis avancée du pied dans le sens du ballon sur les trois images suivantes.
                        if(a.action=="kick"&&lastAction[k]!="kick"&&ballKnown)strikes[k]=new Strike{player=k,contact=new Vector3(a.actionTarget.x,a.actionHeight,a.actionTarget.z),kind=a.actionKind,yaw=yaw};
                        var strike=strikes[k];
                        if(strike!=null){
                            bool rig=v.KickingFootIsRigLeft;var boot=v.BootContactPosition(rig);var foot=v.FootPosition(rig);float reach=Mathf.Min(Vector3.Distance(boot,ball),Vector3.Distance(v.InsideFootContactPosition(rig),ball));
                            if(strike.frames<0){
                                if(.64f-a.actionTime-Mathf.Clamp01(1-(float)(m.remainder/.1))*MatchSimulation.Step>=.18f&&strike.before>0){strike.frames=0;Value("frappe : pied au point d'impact, première image après l'impact (m)",Mathf.Min(Vector3.Distance(boot,strike.contact),Vector3.Distance(v.InsideFootContactPosition(rig),strike.contact)));Value("frappe : avance du ballon sur le point d'impact, première image après (m)",Vector3.Distance(ball,strike.contact));Value("frappe : pied-ballon à la dernière image avant le départ (m)",strike.before);if(strike.before>.25f)Hit("ballon frappé sans contact visible ("+strike.kind+")",At(k)+FormattableString.Invariant($" {strike.before:0.00} m {strike.kind}, ballon local {v.transform.InverseTransformPoint(strike.contact)}, pied local {v.transform.InverseTransformPoint(strike.footBefore)}, vitesse {a.velocity.Length:0.0}, clip {v.MecanimGestureClip}"));}
                                else{strike.before=reach;strike.footBefore=foot;strike.ballBefore=ball;if(a.action!="kick")strikes[k]=null;}
                            }
                            if(strike.frames>=0){
                                strike.frames++;var along=Vector3.ProjectOnPlane(ball-strike.contact,Vector3.up).normalized;
                                Value("frappe : avancée du pied vers le ballon, image "+strike.frames+" après le départ (m)",Vector3.Dot(foot-strike.footBefore,along));
                                if(strike.frames>=3)strikes[k]=null;
                            }
                        }
                        {
                            string jt_clipNow=v.MecanimGestureClip??a.action;
                            if(jointKnown[k]>0&&jt_clipNow!=jointClip[k]){transitionKey[k]=Short(jointClip[k])+" > "+Short(jt_clipNow);transitionLeft[k]=TransitionWindow;}
                            if(!known[k])jointKnown[k]=0;
                            float jt_jolt=0,jt_graphAtWorst=0,jt_feetAtWorst=0;string jt_worst="";
                            for(int jt_j=0;jt_j<JointBones.Length;jt_j++){
                                var jt_bone=v.Bone(JointBones[jt_j]);if(jt_bone==null)continue;var jt_rotation=jt_bone.rotation;int jt_index=k*JointBones.Length+jt_j;
                                float jt_graphChange=0,jt_feetChange=0;
                                if(v.JointProbeFeet!=null){var jt_feet=v.JointProbeFeet[jt_j];if(jointKnown[k]>=1){float jt_feetAngular=Quaternion.Angle(feetRotation[jt_index],jt_feet)/Dt;if(jointKnown[k]>=2)jt_feetChange=Mathf.Abs(jt_feetAngular-feetSpeed[jt_index]);feetSpeed[jt_index]=jt_feetAngular;}feetRotation[jt_index]=jt_feet;}
                                if(v.JointProbe!=null){var jt_graph=v.JointProbe[jt_j];if(jointKnown[k]>=1){float jt_graphAngular=Quaternion.Angle(graphRotation[jt_index],jt_graph)/Dt;if(jointKnown[k]>=2)jt_graphChange=Mathf.Abs(jt_graphAngular-graphSpeed[jt_index]);graphSpeed[jt_index]=jt_graphAngular;}graphRotation[jt_index]=jt_graph;}
                                if(jointKnown[k]>=1){float jt_angular=Quaternion.Angle(jointRotation[jt_index],jt_rotation)/Dt;if(jointKnown[k]>=2){float jt_change=Mathf.Abs(jt_angular-jointSpeed[jt_index]);if(jt_change>jt_jolt){jt_jolt=jt_change;jt_worst=JointBones[jt_j];jt_graphAtWorst=jt_graphChange;jt_feetAtWorst=jt_feetChange;}}jointSpeed[jt_index]=jt_angular;}
                                jointRotation[jt_index]=jt_rotation;
                            }
                            if(jointKnown[k]>=2&&open){
                                bool jt_inTransition=transitionLeft[k]>0;
                                Value("à-coup articulaire (°/s par image), "+(jt_inTransition?"transition "+transitionKey[k]:"hors transition "+Short(jt_clipNow)),jt_jolt);
                                Value("à-coup articulaire (°/s par image), "+(jt_inTransition?"toutes transitions":"hors transition"),jt_jolt);
                                if(jt_inTransition&&jt_jolt>JointJoltAlert)Hit("à-coup articulaire en transition (> "+JointJoltAlert+" °/s par image)",At(k)+FormattableString.Invariant($" {transitionKey[k]} {jt_worst} {jt_jolt:0} °/s"));
                            }
                            if(jointKnown[k]>=2&&open&&jt_jolt>JointJoltAlert){
                                bool jt_in=transitionLeft[k]>0;string jt_where=jt_in?"en transition":"hors transition",jt_key=jt_in?"transition "+transitionKey[k]:"hors transition "+Short(jt_clipNow);
                                string jt_source=jt_graphAtWorst>=.6f*jt_jolt?"mélange des clips (graphe)":jt_feetAtWorst>=.6f*jt_jolt?"appuis et contacts du geste (MecanimRender)":"couches suivantes (contexte, réception, conduite, mains, gardien)";
                                string jt_mixer=v.MecanimMixerTrace();
                                JoltCount(jt_where+", total");JoltCount(jt_where+", par geste : "+jt_key);JoltCount(jt_where+", par os : "+jt_worst);JoltCount(jt_where+", par source : "+jt_source);
                                if(jt_in)JoltCount("en transition, image "+(TransitionWindow-transitionLeft[k]+1)+" après le changement de geste");
                                if(joltLines.Count<6000)joltLines.Add(At(k)+FormattableString.Invariant($" | {jt_key} | image {(jt_in?TransitionWindow-transitionLeft[k]+1:0)} | {jt_worst} {jt_jolt:0} °/s, graphe {jt_graphAtWorst:0}, appuis {jt_feetAtWorst:0} | vitesse {a.velocity.Length:0.0} m/s | {v.MecanimGestureTrace()} | {jt_mixer} | avant : {lastMixer[k]}"));
                            }
                            lastMixer[k]=v.MecanimMixerTrace();
                            if(transitionLeft[k]>0)transitionLeft[k]--;
                            jointKnown[k]=Mathf.Min(2,jointKnown[k]+1);jointClip[k]=jt_clipNow;
                        }
                        lastRoot[k]=p;lastYaw[k]=yaw;lastFeet[k*2]=left;lastFeet[k*2+1]=right;known[k]=true;
                    }
                    // Coup d'envoi : angle entre le corps du tireur et sa passe à l'image où le geste commence.
                    for(int k=0;k<22;k++){var a=m.actors[k];if(a.action=="kick"&&lastAction[k]!="kick"&&m.ball.fixedStart&&m.ball.start.x==0&&m.ball.start.z==0&&m.clock-m.events.Where(e=>e.kind=="kickoff").Select(e=>e.time).DefaultIfEmpty(-99).Last()<1){
                        var aim=m.ball.end-m.ball.start;kickoffTurn=Mathf.Abs(Mathf.DeltaAngle(arena.PlayerVisual(k).transform.eulerAngles.y,Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg));
                        Value("coup d'envoi : pivot restant du tireur quand il frappe (°)",kickoffTurn);if(kickoffTurn>40)Hit("pivot au coup d'envoi",At(k)+FormattableString.Invariant($" {kickoffTurn:0} °"));}}
                    // Gardien : plus petite distance entre le ballon affiché et ses mains, sa tête, son buste ou ses pieds pendant un arrêt.
                    for(int s=0;s<2;s++){var a=m.actors[s*11];var v=arena.PlayerVisual(s*11);if(v==null||a.sentOff)continue;
                        if(a.action=="dive"&&(diver!=s||diveSequence!=a.actionSequence)){if(diver>=0)CloseDive();diver=s;diveSequence=a.actionSequence;diveMin=99;diveKind=a.actionKind;}
                        if(diver!=s)continue;
                        if(a.action=="dive"&&a.actionSequence==diveSequence){diveKind=a.actionKind;diveMin=Mathf.Min(diveMin,BodyDistance(v,ball));}else CloseDive();}
                    void CloseDive(){if(diver<0)return;string kind=diveKind=="save-catch"||diveKind=="save-parry"?"arrêt : ballon au plus près du corps (m)":"plongeon sans arrêt : ballon au plus près (m)";Value(kind,diveMin);
                        if(kind[0]=='a'&&diveMin>.35f)Hit("arrêt du gardien sans contact visible",FormattableString.Invariant($"t={m.clock:0.0} gardien {diver} {diveKind} {diveMin:0.00} m"));diver=-1;}
                    if(m.ball.held&&m.ball.owner!=null){int k=Array.FindIndex(m.actors,x=>x.id==m.ball.owner);if(k>=0&&m.actors[k].action!="place-ball"&&m.actors[k].action!="dive"&&arena.PlayerVisual(k)!=null){float d=HandDistance(arena.PlayerVisual(k),ball);Value("ballon tenu : distance aux mains (m)",d);}}
                    if(ballKnown){float speed=Vector3.Distance(ball,lastBall)/Dt;if(speed>BallTeleportSpeed)Hit("ballon téléporté à l'écran "+(open?"en jeu":"sur "+m.phase),FormattableString.Invariant($"t={m.clock:0.0} {speed*Dt:0.0} m, type {m.ball.kind}, phase précédente {lastPhase}"));if(open&&ball.y<.05f)Hit("ballon sous la pelouse",FormattableString.Invariant($"t={m.clock:0.0} {ball.y:0.00}"));}
                    lastBall=ball;ballKnown=true;lastPhase=m.phase;for(int k=0;k<22;k++)lastAction[k]=m.actors[k].action;
                }
                var report=new System.Text.StringBuilder(FormattableString.Invariant($"Audit d'affichage : {home}-{away} graine {seed}, horloge atteinte {m.clock:0} s, {frames} images, {watch.Elapsed.TotalMinutes:0} min, score {m.score[0]}-{m.score[1]}, mecanim {PlayerView.MecanimReady}, marche {PlayerView.WalkEnabled&&PlayerView.WalkReady}\nvariations de vitesse affichées par joueur (90 min) : {pumps/20f*5400/Mathf.Max(1,m.clock):0}\n\nAnomalies\n"));
                report.Append(FormattableString.Invariant($"cout CPU par image, sans rendu ({SystemInfo.processorType}) : RenderFrame {frameCpuMs/Math.Max(1,frames):0.00} ms"));for(int perfPost=0;perfPost<PerfSections.Count-1;perfPost++)report.Append(FormattableString.Invariant($" · {PerfSections.Names[perfPost]} {PerfSections.Milliseconds(perfPost)/Math.Max(1,frames):0.00}"));report.Append(" (graphe inclus dans poses)\n");PerfSections.Active=false;
                foreach(var kv in counts.OrderByDescending(x=>x.Value))report.AppendLine($"  {kv.Key} : {kv.Value}\n    "+string.Join("\n    ",examples[kv.Key]));
                report.AppendLine("\nMesures");
                foreach(var kv in values.OrderBy(x=>x.Key)){var l=kv.Value;l.Sort();report.AppendLine(FormattableString.Invariant($"  {kv.Key} : moyenne {l.Average():0.00} · médiane {l[l.Count/2]:0.00} · p95 {l[(int)(l.Count*.95f)]:0.00} · max {l[l.Count-1]:0.00} (n={l.Count})"));}
                report.AppendLine("\nDétail des à-coups articulaires de plus de "+JointJoltAlert+" °/s par image (lignes dans a-coups.txt)");foreach(var kv in joltBy)report.AppendLine($"  {kv.Key} : {kv.Value}");
                PlayerView.JointProbeBones=null;File.WriteAllLines(Path.Combine(output,"a-coups.txt"),joltLines);File.WriteAllLines(Path.Combine(output,"controle-sauts.txt"),controlLines);
                File.WriteAllText(Path.Combine(output,"audit.txt"),report.ToString());Debug.Log("TOUCHLINE_AUDIT_OK");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static readonly string[] JointBones={"upperleg01.L","upperleg01.R","upperarm01.L","upperarm01.R","spine02"};
        const int TransitionWindow=9;        // images (0,3 s) apres un changement de geste
        const float JointJoltAlert=1500;     // °/s d'une image a la suivante
        const float ControlJumpAlert=.5f;    // m en une image (15 m/s) : pied cote ballon pendant un controle du pied
        static string Short(string clip)=>clip==null?"?":clip.Replace(" (miroir)","");
        static float HandDistance(PlayerView v,Vector3 ball){float d=99;foreach(var n in new[]{"wrist.L","wrist.R"}){var bone=v.Bone(n);if(bone!=null)d=Mathf.Min(d,Vector3.Distance(bone.position,ball));}return d;}
        static float BodyDistance(PlayerView v,Vector3 ball){float d=HandDistance(v,ball);foreach(var n in new[]{"head","spine01","spine02","foot.L","foot.R","lowerleg01.L","lowerleg01.R","lowerarm01.L","lowerarm01.R"}){var bone=v.Bone(n);if(bone!=null)d=Mathf.Min(d,Vector3.Distance(bone.position,ball));}return d;}
    }
}
