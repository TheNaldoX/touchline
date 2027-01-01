using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Touchline.Core;

namespace Touchline.Editor
{
    // Tourne une courte séquence de match dans GitHub Actions (Unity en mode batch,
    // rendu logiciel sous xvfb) pour juger les animations sans téléphone.
    // Images JPEG à 30 i/s dans build/film/<nom>/{broadcast,follow}/, encodées
    // ensuite en vidéo par le workflow. Paramètres : -touchlineFilm=nom,
    // -touchlineFilmStart=secondes de jeu avant de filmer, -touchlineFilmSeconds,
    // -touchlineFilmHome / -touchlineFilmAway (identifiants de clubs), -touchlineFilmSeed.
    // Nom contenant « goal » : le film commence GoalLead s avant le premier but du
    // club recevant marqué après le départ demandé (graines suivantes essayées si la
    // première mi-temps n'en a pas) et suit le buteur et ses voisins jusqu'à la fin de la célébration.
    // Nom contenant « turn » : un joueur qui fait demi-tour à basse vitesse (Turn 180 / 90), suivi.
    // Nom contenant « idle » : un arrêt de jeu où beaucoup de joueurs attendent debout (variantes d'attente).
    // Chaque mode écrit key-frame.txt (image clé) pour les planches rapprochées, et clip-usage.txt (clips Mecanim vus).
    public static class CiMatchFilm
    {
        const int Fps=30,Width=960,Height=540;
        const float GoalLead=3f;          // s de jeu filmées avant le but
        const float GoalFilmSeconds=11f;  // s : 3 s avant le but + 8 s après (célébration, abattement)
        const float SpotTurnMaxSpeed=2.5f,TurnLookback=.6f,TurnLead=1.2f,IdleLead=.5f; // m/s ; s ; s ; s
        const int IdleMinPlayers=9; // joueurs debout pour un arrêt de jeu filmé
        const float WalkMinSpeed=.9f,WalkMaxSpeed=1.8f,WalkHold=2.5f; // m/s ; m/s ; s : joueur qui marche pour un film « marche »
        const float NearFocusRadius=12f; // m : voisins cadrés avec le joueur suivi
        const uint GoalSeedAttempts=24;   // graines essayées pour trouver un but
        static readonly string[] JointTraceBones={"upperarm01.L","upperarm01.R","lowerarm01.L","lowerarm01.R","spine02","upperleg01.L","upperleg01.R"};
        static string Arg(string key,string fallback)=>Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith(key+"="))?.Substring(key.Length+1)??fallback;

        public static void Run()
        {
            var log=new System.Text.StringBuilder();Application.LogCallback hook=(message,stack,type)=>{if(log.Length<200000)log.AppendLine(type+": "+message+(type==LogType.Exception||type==LogType.Error?"\n"+stack:""));};
            Application.logMessageReceived+=hook;string logPath=null;
            try{
                string name=Arg("-touchlineFilm","film");if(!System.Text.RegularExpressions.Regex.IsMatch(name,"^[a-zA-Z0-9.-]+$"))throw new Exception("Nom de film invalide");
                bool cameraCrossing=name.Contains("camera-crossing"); // diagnostic de cadrage : ballon imposé, pas un match simulé
                float start=float.Parse(Arg("-touchlineFilmStart","95"),System.Globalization.CultureInfo.InvariantCulture);
                float seconds=Mathf.Clamp(float.Parse(Arg("-touchlineFilmSeconds","15"),System.Globalization.CultureInfo.InvariantCulture),1,40);if(name.Contains("-hd"))seconds=Mathf.Min(seconds,2);
                uint seed=uint.Parse(Arg("-touchlineFilmSeed","731"));
                if(cameraCrossing){start=0;seconds=8;}
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
                bool national=name.Contains("national"); // match de sélection (France - Brésil par défaut) dans l'arène, terrain neutre, couleurs des pays
                string home=Arg("-touchlineFilmHome",national?"France":"176"),away=Arg("-touchlineFilmAway",national?"Brazil":"160");
                List<PlayerData> NationPool(string nation)=>db.players.Where(p=>Career.NationOf(p.nationality)==nation&&p.age>=18&&p.team!=null&&p.team!="retired"&&!p.team.StartsWith("academy-")).OrderByDescending(p=>p.rating+p.development).Take(Career.NationalSquadSize).ToList();
                if(national){if(NationPool(home).Count<11||NationPool(away).Count<11)throw new Exception("Nations introuvables : "+home+" / "+away);}
                else if(db.Find(db.Squad(home).FirstOrDefault()?.id??"")==null||!db.Squad(away).Any())throw new Exception("Clubs introuvables : "+home+" / "+away);
                MatchSimulation NewMatch(uint matchSeed){
                    if(national){var tactic=new Tactic();var squad=NationPool(home);var nationalMatch=MatchSimulation.CreateNational(db,tactic,home,Career.SelectFrom(squad,tactic),away,NationPool(away),squad.Select(p=>p.id).ToList(),matchSeed,2700);nationalMatch.State.professionalRules=true;nationalMatch.State.venueSide=-1;return nationalMatch;}
                    var career=new Career{club=home};career.lineup=Career.Select(db,home,career.tactic);
                    var match=MatchSimulation.Create(db,career,away,matchSeed,2700);match.State.professionalRules=true;match.State.venueSide=0;return match;}
                string goalNote="";string focusId=null;bool idleFocus=false;int keyFrame=-1;
                if(name.Contains("goal")){
                    for(uint attempt=0;attempt<GoalSeedAttempts;attempt++){
                        var probe=NewMatch(seed+attempt);while(probe.State.clock<start&&!probe.State.halfTime&&!probe.State.finished)probe.Advance(MatchSimulation.Step);
                        int before=probe.State.score[0]; // buts du club recevant (tribunes les plus grandes)
                        while(!probe.State.halfTime&&!probe.State.finished&&probe.State.score[0]==before)probe.Advance(MatchSimulation.Step);
                        if(probe.State.score[0]==before)continue;
                        goalNote=$" goal_clock={probe.State.clock:0.0} goal_seed={seed+attempt}";seed+=attempt;float lead=name.Contains("fete")?.5f:GoalLead;start=Mathf.Max(0,probe.State.clock-lead);keyFrame=Mathf.RoundToInt(lead*Fps); // « fete » : le film commence 0,5 s avant le but (celebration dans un film court)
                        focusId=probe.State.events.LastOrDefault(e=>e.kind=="goal"&&e.side==0)?.player;
                        if(Arg("-touchlineFilmSeconds",null)==null)seconds=GoalFilmSeconds;break;
                    }
                }
                if(name.Contains("turn")){
                    // Demi-tour à basse vitesse : l'écart de cap sur TurnLookback s (≥135° : Turn 180, ≥65° : Turn 90), hors porteur.
                    var probe=NewMatch(seed);int lag=Mathf.RoundToInt(TurnLookback/MatchSimulation.Step);var history=new List<float[]>();string id180=null,id90=null;float t180=0,t90=0;
                    while(!probe.State.halfTime&&!probe.State.finished&&id180==null){
                        probe.Advance(MatchSimulation.Step);var angles=probe.State.actors.Select(a=>a.angle).ToArray();history.Add(angles);if(history.Count>lag+1)history.RemoveAt(0);
                        if(history.Count<=lag||probe.State.clock<20)continue;
                        for(int k=0;k<angles.Length;k++){var a=probe.State.actors[k];if(a.sentOff||(a.action!="run"&&a.action!="idle")||a.id==probe.State.ball.owner||a.velocity.Length>=SpotTurnMaxSpeed)continue;
                            float turned=Mathf.Abs(Mathf.DeltaAngle(history[0][k]*Mathf.Rad2Deg,angles[k]*Mathf.Rad2Deg));
                            if(turned>=135f&&id180==null){id180=a.id;t180=probe.State.clock;}else if(turned>=65f&&turned<135f&&id90==null){id90=a.id;t90=probe.State.clock;}}
                    }
                    focusId=id180??id90;float turnClock=id180!=null?t180:t90;if(focusId==null)throw new Exception("No low-speed turn found in first half.");
                    start=Mathf.Max(0,turnClock-TurnLead);keyFrame=Mathf.RoundToInt((turnClock-start)*Fps);goalNote+=$" turn_clock={turnClock:0.0} turn_player={focusId} kind={(id180!=null?"180":"90")}";
                    if(Arg("-touchlineFilmSeconds",null)==null)seconds=8;
                }
                if(name.Contains("idle")){
                    // Arrêt de jeu : IdleMinPlayers joueurs ou plus immobiles en même temps.
                    var probe=NewMatch(seed);bool Standing()=>probe.State.clock>20&&(probe.State.phase=="free-kick"||probe.State.phase=="corner"||probe.State.phase=="throw-in"||probe.State.phase=="goal-kick")&&probe.State.restart>0&&probe.State.actors.Count(a=>!a.sentOff&&a.action=="idle"&&a.velocity.Length<.3f)>=IdleMinPlayers;
                    while(!probe.State.halfTime&&!probe.State.finished&&!Standing())probe.Advance(MatchSimulation.Step);
                    if(!Standing())throw new Exception("No stoppage with standing players found in first half.");
                    idleFocus=true;start=Mathf.Max(0,probe.State.clock-IdleLead);keyFrame=Mathf.RoundToInt((probe.State.clock-start)*Fps);goalNote+=$" idle_clock={probe.State.clock:0.0}";
                    if(Arg("-touchlineFilmSeconds",null)==null)seconds=10;
                }
                if(Arg("-touchlineFilmDuel","")=="true"||name.Contains("duel")){
                    var probe=NewMatch(seed);
                    bool Tackling()=>probe.State.actors.Any(p=>p.action=="tackle"&&p.actionKind==MatchSimulation.StandingDuel&&p.tackleWithdrawFrom<=0);
                    while(!probe.State.halfTime&&!probe.State.finished&&!Tackling())probe.Advance(MatchSimulation.Step);
                    if(!Tackling())throw new Exception("No prepared standing duel found in first half.");
                    start=Mathf.Max(0,probe.State.clock-.5f);goalNote+=$" standing_duel_clock={probe.State.clock:0.0}";
                }
                if(Arg("-touchlineFilmMovingControl","")=="true"||name.Contains("controle")){
                    var probe=NewMatch(seed);
                    bool Moving(Actor x)=>x.action=="control"&&x.actionKind=="control-foot"&&x.velocity.Length>1.5f&&Point.Dot(x.velocity.Normalized,(x.carryTarget-x.position).Normalized)>.7f;
                    bool Receiving()=>probe.State.clock>=start&&probe.State.actors.Any(Moving);
                    while(!probe.State.halfTime&&!probe.State.finished&&!Receiving())probe.Advance(MatchSimulation.Step);
                    if(!Receiving())throw new Exception("No moving foot reception found in first half.");
                    // « controle » dans le nom : la camera rapprochee suit le receveur, 1 s avant son controle.
                    if(name.Contains("controle")){focusId=probe.State.actors.First(Moving).id;start=Mathf.Max(0,probe.State.clock-1f);keyFrame=Mathf.RoundToInt((probe.State.clock-start)*Fps);if(Arg("-touchlineFilmSeconds",null)==null)seconds=5;}
                    else start=Mathf.Max(0,probe.State.clock-.5f);
                    goalNote+=$" moving_control_clock={probe.State.clock:0.0}";
                }
                if(name.Contains("tir-elan")){
                    // Tir au sol d'un joueur de champ qui avance a allure de marche ou de petit trot : la camera rapprochee suit le tireur, 1 s avant sa frappe.
                    var probe=NewMatch(seed);
                    bool Striking(Actor x)=>x.slot>0&&x.action=="kick"&&x.actionKind=="shot"&&x.actionHeight>0&&x.actionHeight<.3f&&x.actionTime>.6f&&x.velocity.Length>1f&&x.velocity.Length<2.2f; // actionTime : premier pas de la frappe (0,64 s), l'allure qui choisit le clip
                    bool Shooting()=>probe.State.clock>=start&&probe.State.actors.Any(Striking);
                    while(!probe.State.halfTime&&!probe.State.finished&&!Shooting())probe.Advance(MatchSimulation.Step);
                    if(!Shooting())throw new Exception("No moving ground shot found in first half.");
                    var striker=probe.State.actors.First(Striking);focusId=striker.id;goalNote+=$" shot_clock={probe.State.clock:0.0} shot_speed={striker.velocity.Length:0.0}";
                    start=Mathf.Max(0,probe.State.clock-1f);keyFrame=Mathf.RoundToInt((probe.State.clock-start)*Fps);if(Arg("-touchlineFilmSeconds",null)==null)seconds=4;
                }
                if(name.Contains("passe-arret")){
                    // Passe au sol d'un joueur de champ a l'arret ou au pas (moins de 1 m/s au premier pas du geste), sans controle juste avant : la camera rapprochee suit le passeur.
                    var probe=NewMatch(seed);
                    bool Passing(Actor x)=>x.slot>0&&x.action=="kick"&&(x.actionKind=="pass"||x.actionKind=="through"||x.actionKind=="cutback")&&x.actionHeight<.3f&&x.actionTime>.6f&&x.velocity.Length<1f;
                    bool Found()=>probe.State.clock>=start&&probe.State.actors.Any(Passing);
                    while(!probe.State.halfTime&&!probe.State.finished&&!Found())probe.Advance(MatchSimulation.Step);
                    if(!Found())throw new Exception("No standing ground pass found in first half.");
                    var passer=probe.State.actors.First(Passing);focusId=passer.id;goalNote+=$" pass_clock={probe.State.clock:0.0} pass_speed={passer.velocity.Length:0.0}";
                    start=Mathf.Max(0,probe.State.clock-1f);keyFrame=Mathf.RoundToInt((probe.State.clock-start)*Fps);if(Arg("-touchlineFilmSeconds",null)==null)seconds=4;
                }
                if(name.Contains("passe-elan")){
                    // Passe au sol d'un joueur de champ qui trotte (1,9 a 3,2 m/s au premier pas du geste) : la camera rapprochee suit le passeur, 1 s avant.
                    var probe=NewMatch(seed);
                    bool Passing(Actor x)=>x.slot>0&&x.action=="kick"&&(x.actionKind=="pass"||x.actionKind=="through"||x.actionKind=="cutback")&&x.actionHeight<.3f&&x.actionTime>.6f&&x.velocity.Length>1.9f&&x.velocity.Length<3.2f;
                    bool Found()=>probe.State.clock>=start&&probe.State.actors.Any(Passing);
                    while(!probe.State.halfTime&&!probe.State.finished&&!Found())probe.Advance(MatchSimulation.Step);
                    if(!Found())throw new Exception("No jogging ground pass found in first half.");
                    var passer=probe.State.actors.First(Passing);focusId=passer.id;goalNote+=$" pass_clock={probe.State.clock:0.0} pass_speed={passer.velocity.Length:0.0}";
                    start=Mathf.Max(0,probe.State.clock-1f);keyFrame=Mathf.RoundToInt((probe.State.clock-start)*Fps);if(Arg("-touchlineFilmSeconds",null)==null)seconds=4;
                }
                if(name.Contains("marche")){
                    // Joueur de champ qui marche (WalkMinSpeed a WalkMaxSpeed) depuis WalkHold s, jeu en cours : la camera rapprochee le suit.
                    var probe=NewMatch(seed);var since=new float[probe.State.actors.Length];string walker=null;
                    while(!probe.State.halfTime&&!probe.State.finished&&walker==null){
                        probe.Advance(MatchSimulation.Step);
                        for(int k=0;k<since.Length;k++){var a=probe.State.actors[k];float v=a.velocity.Length;
                            bool walking=a.slot>0&&!a.sentOff&&probe.State.restart<=0&&a.action=="run"&&a.id!=probe.State.ball.owner&&v>=WalkMinSpeed&&v<=WalkMaxSpeed;
                            since[k]=walking?since[k]+MatchSimulation.Step:0;
                            if(probe.State.clock>=start&&since[k]>=WalkHold&&Point.Distance(a.position,probe.State.ball.position)<30){walker=a.id;break;}}
                    }
                    if(walker==null)throw new Exception("No walking player found in first half.");
                    focusId=walker;start=Mathf.Max(0,probe.State.clock-WalkHold);keyFrame=Mathf.RoundToInt((probe.State.clock-start)*Fps);goalNote+=$" walk_clock={probe.State.clock:0.0} walk_player={walker}";
                    if(Arg("-touchlineFilmSeconds",null)==null)seconds=6;
                }
                if(Arg("-touchlineFilmHeader","")=="true"){
                    var probe=NewMatch(seed);
                    while(!probe.State.halfTime&&!probe.State.finished&&!probe.State.actors.Any(p=>p.action=="header"))probe.Advance(MatchSimulation.Step);
                    if(!probe.State.actors.Any(p=>p.action=="header"))throw new Exception("No header found in first half.");
                    start=Mathf.Max(0,probe.State.clock-1);goalNote+=$" header_clock={probe.State.clock:0.0}";
                }
                if(Arg("-touchlineFilmSave","")=="true"){
                    var probe=NewMatch(seed);
                    while(!probe.State.halfTime&&!probe.State.finished&&probe.State.metrics[0].saves+probe.State.metrics[1].saves==0)probe.Advance(MatchSimulation.Step);
                    if(probe.State.metrics[0].saves+probe.State.metrics[1].saves==0)throw new Exception("No save found in first half.");
                    // La camera rapprochee suit le gardien qui plonge.
                    focusId=probe.State.actors.FirstOrDefault(p=>p.slot==0&&p.action=="dive")?.id;keyFrame=Fps;
                    start=Mathf.Max(0,probe.State.clock-1);goalNote+=$" save_clock={probe.State.clock:0.0} keeper={focusId}";
                }
                string fallPlayer=null;
                if(Arg("-touchlineFilmFall","")=="true"){
                    var probe=NewMatch(seed);
                    while(!probe.State.halfTime&&!probe.State.finished&&!probe.State.actors.Any(p=>p.action=="fall"))probe.Advance(MatchSimulation.Step);
                    fallPlayer=probe.State.actors.FirstOrDefault(p=>p.action=="fall")?.id;
                    if(fallPlayer==null)throw new Exception("No fall found in first half.");
                    start=Mathf.Max(0,probe.State.clock-1);goalNote+=$" fall_clock={probe.State.clock:0.0} fall_player={fallPlayer}";
                }
                var sim=NewMatch(seed);
                // Avance la partie jusqu'au moment filmé (pas de rendu pendant ce temps).
                while(sim.State.clock<start&&!sim.State.halfTime&&!sim.State.finished)sim.Advance(MatchSimulation.Step);
                string requestedRestart=Arg("-touchlineFilmRestart","");
                if(requestedRestart=="wide-free-kick"||requestedRestart=="central-free-kick"){
                    bool Found()=>sim.State.phase=="free-kick"&&sim.State.restart<=3&&sim.FreeKickDeliveryApproaching&&sim.State.ball.position.x*sim.Direction(sim.State.restartSide)>16&&(requestedRestart=="wide-free-kick"?Math.Abs(sim.State.ball.position.z)>=18:Point.Distance(sim.State.ball.position,new Point(sim.Direction(sim.State.restartSide)*52.5f,0))<27&&Math.Abs(sim.State.ball.position.z)<18);
                    while(!Found()&&!sim.State.halfTime&&!sim.State.finished)sim.Advance(MatchSimulation.Step);
                    if(!Found())throw new Exception("No requested free kick found in this half and seed.");
                    start=sim.State.clock;goalNote+=" restart="+requestedRestart;
                }
                var output=Path.GetFullPath(Path.Combine("build","film",name));if(Directory.Exists(output))Directory.Delete(output,true);
                logPath=Path.Combine(output,"unity-messages.txt");
                var diagnostics=new System.Text.StringBuilder();
                diagnostics.AppendLine("pipeline="+(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline!=null?UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline.name:"none")+" quality="+(QualitySettings.renderPipeline!=null?QualitySettings.renderPipeline.name:"none"));
                var broadcastDir=Path.Combine(output,"broadcast");var followDir=Path.Combine(output,"follow");Directory.CreateDirectory(broadcastDir);Directory.CreateDirectory(followDir);
                // -touchlineLighting=night : éclairage de soirée (projecteurs) ; sinon après-midi.
                PlayerPrefs.SetInt(StadiumLighting.PreferenceKey,Arg("-touchlineLighting","day")=="night"?StadiumLighting.Night:StadiumLighting.Day);
                // -touchlineWeather=rain|storm|cloudy|cold|… : météo imposée au match filmé (effets 3D : MatchWeatherView).
                string filmWeather=Arg("-touchlineWeather","");PlayerPrefs.SetInt(MatchWeatherView.PreferenceKey,1);
                if(filmWeather!="")sim.State.weather=new MatchWeather{kind=filmWeather,temperature=filmWeather=="cold"?-3:filmWeather=="heat"?33:12,wind=filmWeather=="storm"?10:filmWeather=="wind"?10:4,pitch=filmWeather=="rain"?"humide":filmWeather=="storm"?"lourd":filmWeather=="cold"?"gelé":"sec"};
                diagnostics.AppendLine("weather="+(sim.State.weather?.Summary??"none"));
                // « haute » dans le nom : niveau de qualité haut (profondeur de champ…) ; sinon niveau moyen (défaut du jeu).
                PlayerPrefs.SetInt("render-quality",name.Contains("haute")?BroadcastGrade.HighQuality:1);
                if(cameraCrossing){PlayerPrefs.SetInt("match-camera-mode",0);PlayerPrefs.SetFloat("match-camera-zoom",.85f);}
                // « ballon-avant » dans le nom : film temoin sans le mode Naturel du ballon (taille reelle, ancienne ombre) ; sinon mode par defaut.
                if(name.Contains("ballon-avant"))PlayerPrefs.SetInt(MatchArena.BallDisplayKey,(int)MatchBallDisplay.Off);else PlayerPrefs.DeleteKey(MatchArena.BallDisplayKey);
                var root=new GameObject("CI match film");var arena=root.AddComponent<MatchArena>();arena.Initialize(db,sim);PlayerView.UseMecanim=Arg("-touchlineMecanim","1")=="1";arena.Speed=1;arena.Paused=false;arena.Broadcast.SetMode(MatchViewingMode.Full);
                // « temps-forts » dans le nom : le match est vu en mode Temps forts (chrono calme x60). Seules les images du direct sont filmées ;
                // temps-forts.txt date chaque ouverture, chaque retour au tableau de bord et chaque tir (image, horloge du match).
                bool highlightsFilm=name.Contains("temps-forts");var highlightsLog=new System.Text.StringBuilder("image\thorloge\tévénement\n");bool highlightsQuiet=true;int highlightsSeen=sim.State.events.Count;
                if(highlightsFilm){arena.Broadcast.SetMode(MatchViewingMode.Highlights);arena.Broadcast.QuietSpeed=60;arena.SetAutomaticGoalReplays(false);if(Arg("-touchlineFilmSeconds",null)==null)seconds=20;}
                if(name.Contains("goal"))arena.SetAutomaticGoalReplays(false); // le ralenti rejoue le but dans le monde et masquerait la célébration filmée
                {// Budget du décor (stade, public, ciel ; sans les joueurs) : triangles et appels de rendu (sous-maillages), hors ombres.
                 long decorTriangles=0;int decorCalls=0;var heaviest=new List<(long tris,string name)>();
                 foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){if(r.GetComponentInParent<PlayerView>()!=null||!r.enabled)continue;var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null)continue;
                     long t=0;for(int k=0;k<f.sharedMesh.subMeshCount;k++)t+=f.sharedMesh.GetIndexCount(k)/3;decorTriangles+=t;decorCalls+=f.sharedMesh.subMeshCount;heaviest.Add((t,r.name));}
                 heaviest.Sort((x,y)=>y.tris.CompareTo(x.tris));
                 File.WriteAllText(Path.Combine(output,"budget-decor.txt"),FormattableString.Invariant($"Décor (qualité {PlayerPrefs.GetInt("render-quality",1)}) : {decorTriangles} triangles, {decorCalls} appels de rendu (sans ombres ni joueurs)\n")+string.Join("\n",heaviest.Take(12).Select(h=>h.tris+" "+h.name))+"\n");}
                if(cameraCrossing){arena.Paused=true;arena.SetAutomaticGoalReplays(false);if(arena.TacticalCamera)arena.CameraMode();}
                // « portrait » dans le nom : format du Fold plié (540×1260), aussi pour un match normal.
                PlayerView.TurnFadeMeasured=!name.Contains("sans-main");
                PlayerView.HandmadeClipsEnabled=!name.Contains("sans-main"); // film temoin : memes images sans les gestes ecrits a la main
                PlayerView.CmuTurnEnabled=!name.Contains("sans-dep")&&!name.Contains("sans-virage"); // film temoin : memes images sans les deplacements CMU
                PlayerView.CmuShotsEnabled=!name.Contains("sans-cmu"); // film temoin : memes images sans les frappes CMU
                PlayerView.WalkEnabled=!name.Contains("sans-marche"); // film temoin : memes images sans le clip de marche
                LifeMotion.Enabled=!name.Contains("sans-vie"); // film témoin : mêmes images sans le calque regard/respiration
                bool portraitFilm=name.Contains("portrait");
                bool hdFilm=name.Contains("-hd"); // « -hd » dans le nom : 1920x1080 (juger les textures ; rendu logiciel ~4x plus lent, 2 s au plus)
                 int width=portraitFilm?540:hdFilm?Width*2:Width,height=portraitFilm?1260:cameraCrossing?728:hdFilm?Height*2:Height;
                var target=new RenderTexture(width,height,24){antiAliasing=4};target.Create(); // même MSAA que TouchlineURP (4×)
                arena.MatchCamera.targetTexture=target;arena.MatchCamera.aspect=(float)width/height;
                {var probe=new GameObject("Probe camera").AddComponent<Camera>();probe.enabled=false;probe.clearFlags=CameraClearFlags.SolidColor;probe.backgroundColor=Color.red;probe.cullingMask=0;probe.targetTexture=target;
                 Capture(probe,target,root,Path.Combine(output,"probe-red.jpg"));diagnostics.AppendLine("probe-red mean="+MeanColor(target));UnityEngine.Object.DestroyImmediate(probe.gameObject);}
                // Caméra « télé » rapprochée : basse, sur le côté, qui suit l'action en douceur.
                var follow=new GameObject("Follow camera").AddComponent<Camera>();follow.enabled=false;follow.fieldOfView=focusId!=null||idleFocus?22:32;follow.nearClipPlane=.15f;follow.farClipPlane=270;
                follow.clearFlags=CameraClearFlags.SolidColor;follow.backgroundColor=RenderSettings.fogColor;follow.targetTexture=target;follow.aspect=(float)width/height;
                // Même post-traitement que la caméra de diffusion (étalonnage BroadcastGrade).
                follow.GetUniversalAdditionalCameraData().renderPostProcessing=arena.MatchCamera.GetUniversalAdditionalCameraData().renderPostProcessing;
                bakeMs=renderMs=0;renderTimes.Clear();timingOutput=output;double simulationMs=0;
                PlayerView.LodCameras.Clear();PlayerView.LodCameras.Add(arena.MatchCamera);PlayerView.LodCameras.Add(follow); // niveau de détail : la caméra la plus proche décide
                var lodFrames=new int[PlayerView.LodLevels];long broadcastTriangles=0,broadcastCalls=0,legacyTriangles=0;int budgetFrames=0,peakTriangles=0;
                Vector3 focus=Vector3.zero,focusVelocity=Vector3.zero;float followHeight=3.4f,followHeightVelocity=0,followBack=0,followBackVelocity=0;int count=Mathf.RoundToInt(seconds*Fps);
                // Mesures de fluidité sur les 22 joueurs (rendu à 30 i/s) :
                // glissement d'un pied posé (m/s), à-coup de trajectoire (variation
                // d'accélération, m/s³) et vitesse de rotation (°/s).
                var gazeErrors=new List<float>();var headRates=new List<float>();var lastHeadYaw=new float[22];var lastRoot=new Vector3[22];var lastVelocity=new Vector3[22];var lastAcceleration=new Vector3[22];var lastYaw=new float[22];var lastFeet=new Vector3[44];
                var prevFoot=new Vector3[2];var curFoot=new Vector3[2];var supportByAction=new Dictionary<string,List<float>>();var slides=new List<float>();var slidesByAction=new Dictionary<string,List<float>>();var yawByAction=new Dictionary<string,List<float>>();var jerks=new List<float>();var jerkSpikes=new System.Text.StringBuilder("frame\tactor\tid\taction\tintent\tjerk\tspeed_m_s\n");var yawRates=new List<float>();float dt=1f/Fps;
                var rootTrace=new System.Text.StringBuilder("frame\tid\tkind\troot_x\troot_z\tprev_x\tprev_z\tsim_x\tsim_z\tspeed\n");
                const float FootTraceThreshold=4f; // m/s: locate the most visible grounded-foot jumps in this editor diagnostic
                var footTrace=new System.Text.StringBuilder("frame\tactor\tfoot\taction\tx\ty\tz\tactor_speed\tclip\tstate\n");var footEvents=new System.Text.StringBuilder("frame\tactor\tid\tfoot\taction\tspeed_m_s\tprevious_y\tcurrent_y\tscreen_x\tscreen_y_from_bottom\tactor_speed\tstate\n");
                var jointTrace=new System.Text.StringBuilder("image\taction\tgeste\tlacet\tbassin\t"+string.Join("\t",JointTraceBones)+"\n");var jointTraceLast=new Quaternion[JointTraceBones.Length];bool jointTraceKnown=false;
                Vector3 previousCamera=Vector3.zero;float largestCameraStep=0;var clipUsage=new Dictionary<string,int>();var strikeTrace=new System.Text.StringBuilder("image\tjoueur\taction\tgeste\tactionTime\tdist_pied_ballon\tpied_x\tpied_y\tpied_z\tballon_x\tballon_y\tballon_z\t[clip duree contactClip decalage ecoule tempsClip poids etat]\n");var focusTrace=new System.Text.StringBuilder("frame\taction\tgesture_clip\tspeed_m_s\tyaw_deg\n");
                for(int i=0;i<count;i++){
                    if(cameraCrossing){
                        // Aller-retour devant l'ancien seuil x=28 m ; scène fixe pour isoler le recul caméra.
                        float x=20+16*Mathf.Sin(Mathf.PI*i/(count-1));sim.State.clock=i*dt;
                        sim.State.ball.owner=null;sim.State.ball.held=false;sim.State.ball.position=sim.State.ball.previous=new Point(x,0);
                        sim.State.ball.height=sim.State.ball.previousHeight=.11f;
                    }
                    var frameWatch=System.Diagnostics.Stopwatch.StartNew();arena.RenderFrame(1f/Fps);simulationMs+=frameWatch.Elapsed.TotalMilliseconds;
                    if(highlightsFilm){
                        if(arena.Paused)arena.Paused=false; // blessure ou exclusion : pas d'arrêt pendant le tournage
                        string At(string what)=>FormattableString.Invariant($"{i}\t{sim.State.clock:0.0}\t{what}\n");
                        for(;highlightsSeen<sim.State.events.Count;highlightsSeen++){var e=sim.State.events[highlightsSeen];if(e.kind=="shot"||e.kind=="goal"||e.kind=="save"||e.kind=="corner"||e.kind=="free-kick")highlightsLog.Append(At(e.kind+" ("+(arena.QuietPresentation?"hors direct":"en direct")+")"));}
                        if(sim.State.halfTime||sim.State.finished){highlightsLog.Append(At("fin de période"));count=i;break;}
                        if(arena.QuietPresentation){if(!highlightsQuiet)highlightsLog.Append(At("retour au tableau de bord"));highlightsQuiet=true;i--;continue;} // hors direct : rien à filmer, l'image suivante reprend le même numéro
                        if(highlightsQuiet){highlightsQuiet=false;var b=sim.State.ball;highlightsLog.Append(At("ouverture : "+arena.Broadcast.Reason+" · phase "+sim.State.phase+" · ballon "+b.kind+FormattableString.Invariant($" à ({b.position.x:0},{b.position.z:0})")+" · caméra "+arena.MatchCamera.transform.position.ToString("F0")));}
                    }
                    if(cameraCrossing){
                        var position=arena.MatchCamera.transform.position;if(i>0)largestCameraStep=Mathf.Max(largestCameraStep,Vector3.Distance(previousCamera,position));previousCamera=position;
                        var projected=arena.MatchCamera.WorldToViewportPoint(arena.BallDisplayPosition);
                        if(projected.z<=0||projected.x<.1f||projected.x>.9f||projected.y<.1f||projected.y>.9f)throw new Exception("Ballon hors cadrage diagnostic, image "+i);
                    }
                    for(int k=0;k<22;k++){var v=arena.PlayerVisual(k);if(v==null||sim.State.actors[k].sentOff)continue;var rootPosition=v.transform.position;float yaw=v.transform.eulerAngles.y;
                        for(int f=0;f<2;f++){var foot=v.FootPosition(f==0);if(i<=130)footTrace.AppendLine(FormattableString.Invariant($"{i}\t{k}\t{f}\t{sim.State.actors[k].action}\t{foot.x:F3}\t{foot.y:F3}\t{foot.z:F3}\t{sim.State.actors[k].velocity.Length:F2}\t{v.MecanimGestureClip??v.MecanimIdleVariant}\t{v.FootLockDebug(f)}"));
                            if(i>1&&foot.y<.12f&&lastFeet[k*2+f].y<.12f){var d=foot-lastFeet[k*2+f];d.y=0;float speed=d.magnitude/dt;slides.Add(speed);var key=sim.State.actors[k].action;
                            if(speed>=FootTraceThreshold){var screen=arena.MatchCamera.WorldToScreenPoint(foot);footEvents.AppendLine(FormattableString.Invariant($"{i}\t{k}\t{sim.State.actors[k].id}\t{f}\t{key}\t{speed:F3}\t{lastFeet[k*2+f].y:F3}\t{foot.y:F3}\t{screen.x:F1}\t{screen.y:F1}\t{sim.State.actors[k].velocity.Length:F2}\t{v.FootLockDebug(f)}"));}
                            if(!slidesByAction.TryGetValue(key,out var list))slidesByAction[key]=list=new List<float>();list.Add(d.magnitude/dt);}prevFoot[f]=lastFeet[k*2+f];curFoot[f]=foot;lastFeet[k*2+f]=foot;}
                        // Appui : seul le pied le plus bas, au sol et sans vitesse verticale, compte comme glissant (le pied qui balaie pour frapper ou tacler est exclu).
                        if(i>1){int low=curFoot[0].y<=curFoot[1].y?0:1;if(curFoot[low].y<.12f&&prevFoot[low].y<.12f&&Mathf.Abs(curFoot[low].y-prevFoot[low].y)/dt<.3f){var ds=curFoot[low]-prevFoot[low];ds.y=0;var skey=sim.State.actors[k].action;if(!supportByAction.TryGetValue(skey,out var slist))supportByAction[skey]=slist=new List<float>();slist.Add(ds.magnitude/dt);}}
                        var velocity=(rootPosition-lastRoot[k])/dt;var acceleration=(velocity-lastVelocity[k])/dt;
                        if(i>3&&(rootPosition-lastRoot[k]).magnitude<.5f){float jerk=(acceleration-lastAcceleration[k]).magnitude/dt;jerks.Add(jerk);if(jerk>500)jerkSpikes.AppendLine(FormattableString.Invariant($"{i}\t{k}\t{sim.State.actors[k].id}\t{sim.State.actors[k].action}\t{sim.State.actors[k].intent}\t{jerk:F0}\t{velocity.magnitude:F2}"));yawRates.Add(Mathf.Abs(Mathf.DeltaAngle(lastYaw[k],yaw))/dt);var key=sim.State.actors[k].action;if(!yawByAction.TryGetValue(key,out var list))yawByAction[key]=list=new List<float>();list.Add(Mathf.Abs(Mathf.DeltaAngle(lastYaw[k],yaw))/dt);}
                        {var ac=sim.State.actors[k];if(ac.action=="tackle")rootTrace.AppendLine(FormattableString.Invariant($"{i}\t{ac.id}\t{ac.actionKind}\t{rootPosition.x:F4}\t{rootPosition.z:F4}\t{ac.previous.x:F4}\t{ac.previous.z:F4}\t{ac.position.x:F4}\t{ac.position.z:F4}\t{ac.velocity.Length:F3}"));}
                        {var ac=sim.State.actors[k];float headYaw=v.HeadWorldYaw();
                         if(i>3&&ac.slot!=0&&(ac.action=="idle"||ac.action=="run")){var toBall=arena.BallDisplayPosition-rootPosition;toBall.y=0;if(toBall.magnitude>1&&toBall.magnitude<35){gazeErrors.Add(Mathf.Abs(Mathf.DeltaAngle(headYaw,Mathf.Atan2(toBall.x,toBall.z)*Mathf.Rad2Deg)));headRates.Add(Mathf.Abs(Mathf.DeltaAngle(lastHeadYaw[k]-lastYaw[k],headYaw-yaw))/dt);}}
                         lastHeadYaw[k]=headYaw;}
                        lastRoot[k]=rootPosition;lastVelocity[k]=velocity;lastAcceleration[k]=acceleration;lastYaw[k]=yaw;}
                    for(int k=0;k<22;k++){var v=arena.PlayerVisual(k);var a=sim.State.actors[k];if(v==null||a.sentOff||a.action!="kick"&&a.action!="control"&&a.action!="tackle")continue;
                        var boot=v.BootContactPosition(v.KickingFootIsRigLeft);var shown=arena.BallDisplayPosition;
                        strikeTrace.AppendLine(FormattableString.Invariant($"{i}\t{k}\t{a.action}\t{a.actionKind}\t{a.actionTime:F3}\t{Vector3.Distance(boot,shown):F3}\t{boot.x:F3}\t{boot.y:F3}\t{boot.z:F3}\t{shown.x:F3}\t{shown.y:F3}\t{shown.z:F3}\t{v.MecanimGestureTrace()}"));}
                    var desired=arena.BallDisplayPosition;desired.y=.9f;
                    var owner=sim.State.ball.owner==null?-1:Array.FindIndex(sim.State.actors,a=>a.id==sim.State.ball.owner);
                    if(owner>=0){var visual=arena.PlayerVisual(owner);if(visual!=null)desired=Vector3.Lerp(visual.transform.position+Vector3.up*.9f,desired,.3f);}
                    if(fallPlayer!=null){int fallen=Array.FindIndex(sim.State.actors,a=>a.id==fallPlayer);if(fallen>=0)desired=arena.PlayerVisual(fallen).transform.position+Vector3.up*.9f;}
                    {int fi=focusId==null?-1:Array.FindIndex(sim.State.actors,a=>a.id==focusId);
                     if(fi>=0&&arena.PlayerVisual(fi)!=null)desired=NearbyCentroid(arena,sim,fi,sim.State.actors[fi].id);
                     else if(idleFocus){int near=-1;float best=float.MaxValue;for(int k=0;k<22;k++){var a=sim.State.actors[k];if(a.sentOff||a.action!="idle")continue;float d=Point.Distance(a.position,sim.State.ball.position);if(d<best){best=d;near=k;}}
                         if(near>=0&&arena.PlayerVisual(near)!=null)desired=NearbyCentroid(arena,sim,near,null);}}
                    for(int k=0;k<22;k++){var v=arena.PlayerVisual(k);if(v==null||sim.State.actors[k].sentOff)continue;var clipSeen=v.MecanimGestureClip??v.MecanimUpperClip;if(clipSeen==null&&sim.State.actors[k].action=="idle"&&sim.State.actors[k].velocity.Length<.3f)clipSeen="(attente) "+v.MecanimIdleVariant;if(clipSeen==null)continue;clipUsage.TryGetValue(clipSeen,out var n);clipUsage[clipSeen]=n+1;
                        if(sim.State.actors[k].id==focusId)focusTrace.AppendLine(FormattableString.Invariant($"{i}\t{sim.State.actors[k].action}\t{clipSeen}\t{sim.State.actors[k].velocity.Length:F2}\t{v.transform.eulerAngles.y:F0}"));}
                    // Trace articulaire du joueur suivi, a chaque image : lacet du joueur, lacet du bassin (ligne des cuisses), rotation de chaque os depuis l'image precedente (deg).
                    {int fj=focusId==null?-1:Array.FindIndex(sim.State.actors,a=>a.id==focusId);var fv=fj>=0?arena.PlayerVisual(fj):null;
                     if(fv!=null){var line=new System.Text.StringBuilder();var legL=fv.Bone("upperleg01.L");var legR=fv.Bone("upperleg01.R");float pelvis=0;
                         if(legL!=null&&legR!=null){var facing=Vector3.Cross(legR.position-legL.position,Vector3.up);pelvis=Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg;}
                         line.Append(FormattableString.Invariant($"{i}\t{sim.State.actors[fj].action}\t{fv.MecanimGestureClip??"-"}\t{fv.transform.eulerAngles.y:F0}\t{pelvis:F0}"));
                         for(int b=0;b<JointTraceBones.Length;b++){var bone=fv.Bone(JointTraceBones[b]);if(bone==null){line.Append("\t");continue;}
                             line.Append('\t').Append((jointTraceKnown?Quaternion.Angle(jointTraceLast[b],bone.rotation):0).ToString("F0",System.Globalization.CultureInfo.InvariantCulture));jointTraceLast[b]=bone.rotation;}
                         jointTraceKnown=true;jointTrace.AppendLine(line.ToString());}}
                    // Plans d'officiels (film/…banc…, film/…arbitre…) : la caméra suit les remplaçants à l'échauffement ou l'arbitre.
                    if(Arg("-touchlineFilmFocus","")=="bench")desired=new Vector3(BenchWarmup.CentreX,.9f,BenchWarmup.TouchlineZ);
                    else if(Arg("-touchlineFilmFocus","")=="referee"&&arena.RefereePosition.HasValue)desired=arena.RefereePosition.Value+Vector3.up*.9f;
                    focus=i==0?desired:Vector3.SmoothDamp(focus,desired,ref focusVelocity,.35f,40,1f/Fps);
                    {var heads=new List<Vector3>(22);for(int k=0;k<22;k++){var v=arena.PlayerVisual(k);if(v!=null&&!sim.State.actors[k].sentOff)heads.Add(v.transform.position);}
                     var basePosition=new Vector3(focus.x,3.4f,Mathf.Max(focus.z-12,-40));float wantedBack=BroadcastFraming.NearCameraBackoff(basePosition,focus,heads);followBack=i==0?wantedBack:Mathf.SmoothDamp(followBack,wantedBack,ref followBackVelocity,.3f,20,1f/Fps);basePosition.z-=followBack;float wantedHeight=BroadcastFraming.ClearOccluders(basePosition,focus,heads,3.4f);
                     followHeight=i==0?wantedHeight:Mathf.SmoothDamp(followHeight,wantedHeight,ref followHeightVelocity,.5f,20,1f/Fps);basePosition.y=followHeight;follow.transform.position=basePosition;}follow.transform.LookAt(focus+Vector3.down*.2f); // caméra basse et proche, façon diffusion rapprochée
                    {int frameTriangles=0;for(int k=0;k<22;k++){var v=arena.PlayerVisual(k);if(v==null||sim.State.actors[k].sentOff)continue;int level=v.LevelFor(arena.MatchCamera);lodFrames[level]++;frameTriangles+=PlayerView.TrianglesAt(level);broadcastCalls+=v.DrawCalls;legacyTriangles+=PlayerView.TrianglesAt(0);}
                     broadcastTriangles+=frameTriangles;peakTriangles=Mathf.Max(peakTriangles,frameTriangles);budgetFrames++;}
                    Capture(arena.MatchCamera,target,root,Path.Combine(broadcastDir,"frame-"+i.ToString("D4")+".jpg"));
                    if(i==0||i==count-1)diagnostics.AppendLine("frame "+i+" broadcast mean="+MeanColor(target)+" camera="+arena.MatchCamera.transform.position+" enabled="+arena.MatchCamera.enabled);
                    if(!cameraCrossing&&!highlightsFilm)Capture(follow,target,root,Path.Combine(followDir,"frame-"+i.ToString("D4")+".jpg")); // le diagnostic mesure seulement la caméra du match
                    if(arena.Paused&&!cameraCrossing)arena.Paused=false; // pas d'arrêt de diffusion pendant le tournage normal
                }
                if(highlightsFilm)File.WriteAllText(Path.Combine(output,"temps-forts.txt"),highlightsLog.ToString());
                if(focusId!=null)File.WriteAllText(Path.Combine(output,"joint-trace.txt"),jointTrace.ToString());
                File.WriteAllText(Path.Combine(output,"clip-usage.txt"),"clips Mecanim d'action (image-joueur, 22 joueurs) :\n"+string.Join("\n",clipUsage.OrderByDescending(x=>x.Value).Select(x=>"  "+x.Key+" : "+x.Value))+"\n\ntrace du joueur suivi :\n"+focusTrace);
                if(keyFrame>=0)File.WriteAllText(Path.Combine(output,"key-frame.txt"),keyFrame.ToString());
                File.WriteAllText(Path.Combine(output,"strike-trace.txt"),strikeTrace.ToString());File.WriteAllText(Path.Combine(output,"foot-events.txt"),footEvents.ToString());File.WriteAllText(Path.Combine(output,"foot-trace.txt"),footTrace.ToString());
                string Stats(List<float> values){if(values.Count==0)return "—";values.Sort();return $"moyenne {values.Average():0.00} · médiane {values[values.Count/2]:0.00} · p95 {values[(int)(values.Count*.95f)]:0.00} · max {values[values.Count-1]:0.00} (n={values.Count})";}
                File.WriteAllText(Path.Combine(output,"jerk-spikes.txt"),jerkSpikes.ToString());
                File.WriteAllText(Path.Combine(output,"gaze.txt"),"regard, écart tête-ballon (°, joueurs de champ à moins de 35 m) : "+Stats(gazeErrors)+"\nvitesse de la tête (°/s) : "+Stats(headRates)+"\n");
                File.WriteAllText(Path.Combine(output,"root-trace.txt"),rootTrace.ToString());
                if(budgetFrames>0)File.WriteAllText(Path.Combine(output,"budget-joueurs.txt"),FormattableString.Invariant($"Budget des 22 joueurs vus par la caméra de diffusion ({budgetFrames} images, hors ombres)\ntriangles par joueur : LOD0 {PlayerView.TrianglesAt(0)} · LOD1 {PlayerView.TrianglesAt(1)} · LOD2 {PlayerView.TrianglesAt(2)}\nimages-joueur par niveau : LOD0 {lodFrames[0]} · LOD1 {lodFrames[1]} · LOD2 {lodFrames[2]}\ntriangles par image : moyenne {broadcastTriangles/(double)budgetFrames:0} · max {peakTriangles} (tout en LOD0 : {legacyTriangles/(double)budgetFrames:0})\nappels de rendu par image (joueurs) : {broadcastCalls/(double)budgetFrames:0.0} (+ autant pour la passe d'ombre, sans le flocage)\n"));
                PlayerView.LodCameras.Clear();
                File.WriteAllText(Path.Combine(output,"timing.txt"),FormattableString.Invariant($"ms par image (éditeur, rendu logiciel) : simulation+poses {simulationMs/count:0.0} · figeage des maillages (BakeMesh) {bakeMs/count:0.0} · rendu caméras {renderMs/count:0.0}\n")+RenderSpread());
                File.WriteAllText(Path.Combine(output,"metrics.txt"),"pied posé, glissement (m/s) : "+Stats(slides)+"\nà-coup de trajectoire (m/s³) : "+Stats(jerks)+"\nrotation (°/s) : "+Stats(yawRates)+"\n\nglissement par action :\n"+string.Join("\n",slidesByAction.OrderByDescending(x=>x.Value.Count).Select(x=>"  "+x.Key+" : "+Stats(x.Value)))+"\n\nglissement du pied d'appui par action :\n"+string.Join("\n",supportByAction.OrderByDescending(x=>x.Value.Count).Select(x=>"  "+x.Key+" : "+Stats(x.Value)))+"\n\nrotation par action :\n"+string.Join("\n",yawByAction.OrderByDescending(x=>x.Value.Count).Select(x=>"  "+x.Key+" : "+Stats(x.Value)))+"\n");
                if(cameraCrossing)File.WriteAllText(Path.Combine(output,"metrics.txt"),$"Diagnostic caméra uniquement, joueurs et simulation figés ; trajectoire ballon imposée.\nDéplacement maximal par image : {largestCameraStep:0.000} m à {Fps} i/s.\nBallon dans la zone utile à chaque image. Aucune mesure d'animation ni performance Android.\n");
                File.WriteAllText(Path.Combine(output,"info.txt"),$"home={home} away={away} seed={seed} start={start} seconds={seconds} fps={Fps} clock_end={sim.State.clock:0.0} score={sim.State.score[0]}-{sim.State.score[1]}{goalNote}\nmecanim={PlayerView.UseMecanim} ready={PlayerView.MecanimReady} marche={PlayerView.WalkEnabled&&PlayerView.WalkReady}\ngraphics={SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceVersion}\n"+diagnostics);
                arena.MatchCamera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(follow.gameObject);UnityEngine.Object.DestroyImmediate(root);
                Debug.Log("TOUCHLINE_FILM_OK "+output);File.WriteAllText(logPath,log.ToString());EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);if(logPath!=null)File.WriteAllText(logPath,log.ToString());EditorApplication.Exit(1);}
        }

        // Joueur suivi (75 %) + voisins à moins de NearFocusRadius (25 %) : cadre le buteur et ses coéquipiers/adversaires proches.
        static Vector3 NearbyCentroid(MatchArena arena,MatchSimulation sim,int index,string excludeId)
        {
            var main=arena.PlayerVisual(index).transform.position+Vector3.up*.9f;Vector3 sum=Vector3.zero;int n=0;
            for(int k=0;k<22;k++){if(k==index||sim.State.actors[k].sentOff)continue;var v=arena.PlayerVisual(k);if(v==null)continue;if(Vector3.Distance(v.transform.position,main)<NearFocusRadius){sum+=v.transform.position+Vector3.up*.9f;n++;}}
            return n==0?main:Vector3.Lerp(main,sum/n,.25f);
        }

        static string MeanColor(RenderTexture target)
        {
            var previous=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();RenderTexture.active=previous;
            var pixels=image.GetPixels32();double r=0,g=0,b=0;foreach(var p in pixels){r+=p.r;g+=p.g;b+=p.b;}UnityEngine.Object.DestroyImmediate(image);
            return $"{r/pixels.Length:0}/{g/pixels.Length:0}/{b/pixels.Length:0}";
        }
        // Même principe que NaturalMatchFilm : les maillages animés sont figés
        // (BakeMesh) avant chaque image, car le mode batch ne les met pas à jour seul.
        static double bakeMs,renderMs; // mesure du temps passé par image (timing.txt)
        static readonly List<double> renderTimes=new List<double>();static string timingOutput; // ms par appel camera.Render
        static string RenderSpread(){
            if(renderTimes.Count==0)return "";var sorted=new List<double>(renderTimes);sorted.Sort();
            double first=0;int n=Mathf.Min(10,renderTimes.Count);for(int i=0;i<n;i++)first+=renderTimes[i];
            return FormattableString.Invariant($"camera.Render ({renderTimes.Count} appels) : médiane {sorted[sorted.Count/2]:0} ms · p95 {sorted[(int)(sorted.Count*.95f)]:0} · max {sorted[sorted.Count-1]:0} · 10 premiers {first/n:0} ms · total {renderMs/1000:0} s\n");
        }
        static void Capture(Camera camera,RenderTexture target,GameObject root,string path)
        {
            var skins=new List<SkinnedMeshRenderer>();var proxies=new List<GameObject>();var meshes=new List<Mesh>();var previous=RenderTexture.active;Texture2D image=null;
            try{
                foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>()){
                    if(!skin.enabled||!skin.gameObject.activeInHierarchy)continue;var mesh=new Mesh();var bake=System.Diagnostics.Stopwatch.StartNew();skin.BakeMesh(mesh,true);bakeMs+=bake.Elapsed.TotalMilliseconds;meshes.Add(mesh);
                    var proxy=new GameObject("Baked skin");proxy.layer=skin.gameObject.layer;proxy.transform.SetParent(skin.transform,false);
                    proxy.AddComponent<MeshFilter>().sharedMesh=mesh;proxy.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;proxies.Add(proxy);skins.Add(skin);skin.enabled=false;
                }
                root.GetComponent<MatchArena>()?.FitBallTo(camera); /* taille du ballon pour cette camera (hors mode Play, pas de rappel avant rendu) */ var draw=System.Diagnostics.Stopwatch.StartNew();camera.Render();double drawn=draw.Elapsed.TotalMilliseconds;renderMs+=drawn;renderTimes.Add(drawn);if(timingOutput!=null&&renderTimes.Count%60==0)File.WriteAllText(Path.Combine(timingOutput,"timing-partiel.txt"),RenderSpread()); /* lisible même si le film dépasse le délai */RenderTexture.active=target;image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToJPG(88));
            }finally{
                foreach(var skin in skins)skin.enabled=true;foreach(var proxy in proxies)UnityEngine.Object.DestroyImmediate(proxy);
                foreach(var mesh in meshes)UnityEngine.Object.DestroyImmediate(mesh);if(image!=null)UnityEngine.Object.DestroyImmediate(image);RenderTexture.active=previous;
            }
        }
    }
}
