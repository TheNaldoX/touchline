using UnityEngine;
using Touchline.Core;
using System;

namespace Touchline
{
    public sealed partial class MatchArena : MonoBehaviour
    {
        // Stade d'un match de sélection : grand stade national (capacité 60 000, recettes élevées), identique pour les deux camps.
        static readonly int NationalStadiumTier=StadiumPlan.Tier(60000,300000000);
        public MatchSimulation Simulation {get; private set;}
        public MatchBroadcast Broadcast {get;private set;}
        public bool QuietPresentation=>!GoalReplayActive&&Broadcast!=null&&Broadcast.Enabled&&Broadcast.Quiet;
        public bool Paused=true;
        public int Speed=1;
        public static readonly int[] LiveSpeeds={1,2,3,5,10};
        public MatchNameDisplay NameDisplay {get;private set;}=MatchNameDisplay.NearBall;
        public void SetNameDisplay(MatchNameDisplay mode){NameDisplay=(MatchNameDisplay)Mathf.Clamp((int)mode,0,2);PlayerPrefs.SetInt("match-player-names",(int)NameDisplay);}
        public const string BallDisplayKey="match-ball-aid"; // nouvelle cle : l'ancien defaut (cercle discret, cle match-ball-locator) ne doit pas masquer le mode Naturel
        public MatchBallDisplay BallDisplay {get;private set;}=MatchBallDisplay.Natural;
        public Vector3 BallDisplayPosition=>ball!=null?ball.position:Vector3.zero;
        public void SetBallDisplay(MatchBallDisplay mode){BallDisplay=(MatchBallDisplay)Mathf.Clamp((int)mode,0,3);PlayerPrefs.SetInt(BallDisplayKey,(int)BallDisplay);}
        public void SetLiveSpeed(int speed){Speed=Array.IndexOf(LiveSpeeds,speed)>=0?speed:1;PlayerPrefs.SetInt("match-live-speed",Speed);}
        public Action<string> PlayerSelected;
        public Camera MatchCamera {get; private set;}
        public MatchViewport Viewport {get;private set;}
        public void BindViewport(UnityEngine.UIElements.Image image){Viewport??=gameObject.AddComponent<MatchViewport>();Viewport.Bind(this,image);}
        PlayerView[] players;
        public PlayerView PlayerVisual(int index)=>players!=null&&index>=0&&index<players.Length?players[index]:null;
        public string PlayerDisplayName(string id)=>database?.Find(id)?.name??id;
        public string PlayerSurname(string id){var player=database?.Find(id);return !string.IsNullOrWhiteSpace(player?.surname)?player.surname:MatchPlayerLabels.Surname(player?.name??id,player?.nationality);}
        readonly PausedPoseCache poseCache=new PausedPoseCache();
        float renderedAlpha=1,renderedClock=float.NaN;
        public int PoseEvaluations {get;private set;}
        Transform ball,world;
        readonly BallVisualRotation ballRotation=new BallVisualRotation();Transform ballVisual;Material ballPrintMaterial;float ballScale=1;
        readonly GoalNetPresentation goalNet=new GoalNetPresentation();readonly GoalNetRipple[] netRipples=new GoalNetRipple[2];
        readonly ExitRestartPresentation exitRestart=new ExitRestartPresentation();
        ExitRestartSample exitSample;bool showingExit,exitWasRepositioned;
        public float RestartCutOpacity=>showingExit?exitSample.opacity:0;
        public string RestartCutCaption=>showingExit?exitSample.caption:"";
        public bool ExitBallIsOutgoing=>showingExit&&!exitSample.repositioned;
        RenderBudget renderBudget;
        float zoom=1;Vector3 focus,velocity;float cameraDistance,cameraDistanceVelocity;float cameraAspect=-1;bool cameraReset=true,cameraHasFocus;bool goalWasShown;
        bool tactical;Vector2 pointerStart;float saveAt;bool savedAtStop;
        public const float LiveSaveInterval=300; // s de temps réel entre deux sauvegardes pendant le jeu
        // Vrai si la carrière doit être sauvée maintenant : une fois à chaque arrêt, sinon toutes les LiveSaveInterval s.
        public static bool AutosaveDue(bool paused,bool savedAtStop,float sinceLastSave)=>paused?!savedAtStop:sinceLastSave>LiveSaveInterval;
        bool wasQuiet;Database database;
        public Action SaveRequested;
        MatchWeatherLook weatherLook;MatchWeatherView weatherView;Material turf,white;Mesh pitchMesh;Texture2D turfGrain,boardAtlas,skyTexture,concreteTexture;readonly System.Collections.Generic.List<Mesh> stadiumMeshes=new System.Collections.Generic.List<Mesh>();
        LineRenderer[] tacticalLines;bool showTactics;Material tacticalMaterial;
        // Construction en étapes : l'application la répartit sur plusieurs images (écran de préparation) ; Initialize l'exécute d'un trait.
        public bool Ready{get;private set;}
        public void Initialize(Database database,MatchSimulation simulation){var steps=InitializeSteps(database,simulation);while(steps.MoveNext()){}}
        public System.Collections.IEnumerator InitializeSteps(Database database,MatchSimulation simulation)
        {
            Ready=false;
            weatherLook=MatchWeatherLook.For(simulation.State.weather,MatchWeatherView.Enabled); // avant la pelouse : couleur et brillance selon la météo
            Simulation=simulation;this.database=database;Broadcast=new MatchBroadcast(simulation);wasQuiet=false;
            goalNet.Reset();ResetGoalReplay(simulation.State);
            exitRestart.Reset();exitSample=default;showingExit=exitWasRepositioned=false;
            NameDisplay=(MatchNameDisplay)Mathf.Clamp(PlayerPrefs.GetInt("match-player-names",1),0,2);Speed=PlayerPrefs.GetInt("match-live-speed",1);if(Array.IndexOf(LiveSpeeds,Speed)<0)Speed=1;
            BallDisplay=(MatchBallDisplay)Mathf.Clamp(PlayerPrefs.GetInt(BallDisplayKey,(int)MatchBallDisplay.Natural),0,3);
            tactical=PlayerPrefs.GetInt("match-camera-mode",0)==1;zoom=Mathf.Clamp(PlayerPrefs.GetFloat("match-camera-zoom",DefaultZoom),.8f,1.35f);cameraReset=true;cameraHasFocus=false;velocity=Vector3.zero;
            poseCache.Reset();renderedAlpha=1;renderedClock=float.NaN;
            PlayerView.UseMecanim=PlayerPrefs.GetInt("match-mecanim",1)==1; // animations capturées (Mixamo) ou procédurales
            renderBudget=TouchlineApp.Instance==null?null:TouchlineApp.Instance.GetComponent<RenderBudget>();renderBudget?.ResetMatchSample();
            var root=new GameObject("Stadium · metres");root.transform.SetParent(transform);world=root.transform;
            // Bandes de tonte claire/sombre ; la texture de grain les assombrit en moyenne (compensé).
            yield return null;turfGrain=PitchTurf.FieldTexture();turf=TurfMaterial(DarkStripe);white=PlayerView.Material(MarkingWhite);
            // Après-midi : l'ombre du toit d'en face sur la pelouse est simulée (matières assombries,
            // sans ombre portée reçue) car elle dépasse la distance des ombres temps réel.
            var career=TouchlineApp.Instance!=null?TouchlineApp.Instance.Career:null;var fixture=career?.world?.fixtures?.Find(f=>f.id==career.world.activeFixture);
            bool floodlit=StadiumLighting.Floodlit(PlayerPrefs.GetInt(StadiumLighting.PreferenceKey,StadiumLighting.Auto),fixture);
            bool roofShade=RoofShadeSimulated&&!floodlit&&!MatchWeatherView.HidesRoofShadow(weatherLook); // ciel couvert : pas de soleil franc, pas d'ombre du toit
            float shadeEdge=!roofShade?float.NegativeInfinity:StadiumLighting.RoofShadowEdge(),shadeEndX=!roofShade?float.NegativeInfinity:StadiumLighting.RoofShadowEndX();
            CreatePitchSurface(false,shadeEdge,shadeEndX);yield return null;
            Surface(StadiumGeometry.Surround(false,shadeEdge,shadeEndX),PlayerView.Material(MatchWeatherView.Turf(SurroundGreen,weatherLook)),false);
            yield return null;var wear=PitchTurf.WearMaterial();if(wear!=null)Surface(PitchTurf.WearPatches(),wear,false,false); // usure : multipliée sur le gazon, sous les lignes
            Surface(StadiumGeometry.PitchMarkings(false,shadeEdge,shadeEndX),white,false);
            yield return null;if(roofShade){CreatePitchSurface(true,shadeEdge,shadeEndX);
                Surface(StadiumGeometry.Surround(true,shadeEdge,shadeEndX),StadiumLighting.ShadedMaterial(MatchWeatherView.Turf(SurroundGreen,weatherLook)),false,false);
                Surface(StadiumGeometry.PitchMarkings(true,shadeEdge,shadeEndX),StadiumLighting.ShadedMaterial(MarkingWhite),false,false);}
            // Cadres ronds et vernis (un maillage pour les deux buts) ; filet gris clair : ses mailles
            // fines laissent voir le fond, il ne doit pas paraître plus blanc et plein que les montants.
            yield return null;var frame=PlayerView.Material(GoalFrameWhite);frame.SetFloat("_Smoothness",GoalFrameSmoothness);Surface(StadiumGeometry.GoalFrames(),frame,false);
            var netMaterial=PlayerView.Material(NetGrey);netMaterial.SetFloat("_Smoothness",.12f);
            for(int sign=-1;sign<=1;sign+=2){
                var net=StadiumGeometry.GoalNet(sign);Surface(net,netMaterial,true);netRipples[(sign+1)/2]=new GoalNetRipple(net,sign);
            }
            yield return null;concreteTexture=StadiumSurfaceTexture.Concrete();var stands=StadiumLighting.StandLight(floodlit);var concrete=ConcreteMaterial(stands);var seats=PlayerView.Material(new Color(.23f,.31f,.36f)*stands);
            // Tribune d'en face : à l'ombre du toit l'après-midi (couleurs assombries).
            var far=stands*StadiumLighting.FarStandShade(floodlit);var farConcrete=ConcreteMaterial(far);var farSeats=PlayerView.Material(new Color(.23f,.31f,.36f)*far);
            int stadiumTier=simulation.State.homeSquad.Count>0?NationalStadiumTier:StadiumModules.TierOf(Array.Find(database.clubs,c=>c.id==simulation.State.home));
            var homeClub=Array.Find(database.clubs,c=>c.id==simulation.State.home);var awayClub=Array.Find(database.clubs,c=>c.id==simulation.State.away);
            if(!ColorUtility.TryParseHtmlString(homeClub?.color??Touchline.Core.Career.NationColor(simulation.State.home),out var homeColor))homeColor=new Color(.2f,.42f,.57f);
            if(!ColorUtility.TryParseHtmlString(awayClub?.color??Touchline.Core.Career.NationColor(simulation.State.away),out var awayColor))awayColor=new Color(.65f,.3f,.2f);
            boardAtlas=StadiumAtmosphere.BoardAtlas(homeColor,awayColor,BannerTexts(career,fixture,homeClub,awayClub));var boards=StadiumLighting.BoardMaterial(floodlit,boardAtlas);boardMaterial=boards;boardAtlas.wrapModeV=TextureWrapMode.Repeat;
            // Stade Blender précalculé (StadiumBowl) ; sinon stade procédural et modules.
            yield return null;bool bowl=BuildBowl(stadiumTier,floodlit,MatchWeatherView.SkyOvercast(weatherLook,floodlit),homeColor,boards);
            if(!bowl)for(int side=-1;side<=1;side+=2){Surface(StadiumGeometry.Stand(side,false),side<0?farConcrete:concrete,true);Surface(StadiumGeometry.Stand(side,true),side<0?farSeats:seats,true);Surface(StadiumGeometry.EndStand(side),seats,true);}
            // Le toit, le second anneau et le mur du fond projettent aussi une ombre réelle (joueurs proches de la caméra).
            yield return null;if(!bowl){Surface(StadiumGeometry.UpperStand(),farSeats,true);Surface(StadiumGeometry.StadiumShell(),ConcreteMaterial(far),true);}
            yield return null;if(!bowl){if(!StadiumModules.ReplacesMasts(stadiumTier))Surface(StadiumGeometry.FloodlightMasts(),MastMaterial(concrete),false);Surface(StadiumGeometry.FloodlightLamps(),StadiumLighting.LampMaterial(floodlit),false);}
            Surface(StadiumGeometry.PerimeterBoards(),boards,false);
            Surface(StadiumGeometry.TechnicalArea(),concrete,false); if(!bowl)StadiumModules.Build(world,stadiumTier,stands,homeColor,null); // modules Blender selon capacite/recettes (repli : stade procedural seul) // drapeaux de coin : StadiumFlags (BuildAtmosphere)
            yield return null;var crowdMesh=StadiumAtmosphere.CrowdWithBenches(simulation.State.home,simulation.State.away,StadiumAtmosphere.DefaultOccupancy,out var crowdRig);stadiumMeshes.Add(crowdMesh);
            var crowd=new GameObject(crowdMesh.name);crowd.transform.SetParent(world,false);crowd.AddComponent<MeshFilter>().sharedMesh=crowdMesh;
            var crowdRenderer=crowd.AddComponent<MeshRenderer>();crowdRenderer.sharedMaterials=CrowdMaterials(StadiumAtmosphere.Palette(homeColor,awayColor),stands);
            crowdRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;crowdRenderer.receiveShadows=false;BuildAtmosphere(crowdMesh,crowdRig,crowdRenderer.sharedMaterials);
            yield return null;var upperMesh=StadiumAtmosphere.UpperCrowd(simulation.State.home,simulation.State.away,StadiumAtmosphere.DefaultOccupancy,out var upperRig);stadiumMeshes.Add(upperMesh);BuildUpperReaction(upperMesh,upperRig);
            var upper=new GameObject(upperMesh.name);upper.transform.SetParent(world,false);upper.AddComponent<MeshFilter>().sharedMesh=upperMesh;
            var upperRenderer=upper.AddComponent<MeshRenderer>();upperRenderer.sharedMaterials=floodlit?crowdRenderer.sharedMaterials:CrowdMaterials(StadiumAtmosphere.Palette(homeColor,awayColor),far);upperRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;upperRenderer.receiveShadows=false;
            BuildCrowdCards(homeColor,awayColor,floodlit,far);
            yield return null;var sky=MatchWeatherView.ApplyLighting(world,floodlit,weatherLook,StadiumLighting.Apply(world,floodlit));var floodlightNode=world.Find(StadiumLighting.FloodlightName);floodlight=floodlit&&floodlightNode!=null?floodlightNode.GetComponent<Light>():null;RenderSettings.fogStartDistance=110*MatchWeatherView.FogStartScale(weatherLook);RenderSettings.fogEndDistance=240*MatchWeatherView.FogEndScale(weatherLook);
            MatchCamera=new GameObject("Broadcast camera").AddComponent<Camera>();MatchCamera.transform.SetParent(world);MatchCamera.fieldOfView=BroadcastFieldOfView;MatchCamera.nearClipPlane=.15f;MatchCamera.farClipPlane=270;MatchCamera.clearFlags=CameraClearFlags.SolidColor;MatchCamera.backgroundColor=sky;MatchCamera.tag="MainCamera";MatchCamera.gameObject.AddComponent<AudioListener>();MatchCamera.transform.position=new Vector3(0,19,29);
            MatchCamera.enabled=false; // pas d'image du stade à demi construit : réactivée en fin de construction
            Grade=BroadcastGrade.Attach(world,MatchCamera,floodlit);Grade.Overcast(MatchWeatherView.SkyOvercast(weatherLook,floodlit));
            float overcast=MatchWeatherView.SkyOvercast(weatherLook,floodlit);var photoSky=PhotoEnvironment.Choose(floodlit,overcast);bool photoLook=PhotoEnvironment.Enabled(PlayerPrefs.GetInt("render-quality",1));
            float sunAzimuth=PhotoEnvironment.LightAzimuth(StadiumLighting.SunRotation);
            if(photoLook){PhotoEnvironment.ApplyAmbient(photoSky,sunAzimuth);PhotoEnvironment.ApplyReflections(photoSky);} // ambiance et reflets du ciel photo, calculés une fois
            StadiumSky.Create(world,floodlit,out var skyDome,out skyTexture,out _,overcast,photoLook?PhotoEnvironment.SkyTexture(photoSky):null,sunAzimuth);weatherView=MatchWeatherView.Create(world,weatherLook,floodlit,PlayerPrefs.GetInt("render-quality",1)); if(NightLightShafts.Wanted(floodlit,PlayerPrefs.GetInt("render-quality",1)))NightLightShafts.Create(world);if(NightFlashes.Wanted(floodlit,PlayerPrefs.GetInt("render-quality",1)))NightFlashes.Create(world,out nightFlashes);if(CloudLayer.Wanted(floodlit,PlayerPrefs.GetInt("render-quality",1),MatchWeatherView.SkyOvercast(weatherLook,floodlit)))CloudLayer.Create(world,Color.white); // pluie : un maillage devant la camérastadiumMeshes.Add(skyDome); // ciel dégradé et horizon (pas en qualité basse)
            players=new PlayerView[22];var m=simulation.State;
            var kits=MatchKit.ForClubs(Touchline.Core.ClubKitCatalogue.For(simulation.State.home,"#"+ColorUtility.ToHtmlStringRGB(homeColor)),Touchline.Core.ClubKitCatalogue.For(simulation.State.away,"#"+ColorUtility.ToHtmlStringRGB(awayColor))); // tenues réelles (catalogue) ou repli sur la couleur du club
            yield return null;for(int i=0;i<22;i++){var p=m.actors[i];var go=new GameObject("Player "+database.Find(p.id).name);go.transform.SetParent(world);players[i]=go.AddComponent<PlayerView>();players[i].Build(database.Find(p.id),p.side,p.slot,kits[p.side]);if(i%2==1)yield return null;}
            BuildReferee(world);BuildWarmup(world);
            var ballPanel=PlayerView.Material(BallWhite);ballPanel.SetFloat("_Smoothness",BallSmoothness);var ballPrint=PlayerView.Material(new Color(.025f,.032f,.04f));ballPrint.SetFloat("_Smoothness",BallSmoothness);var football=FootballBallMesh.Create(ballPanel,ballPrint);ball=new GameObject("Ball").transform;ball.SetParent(world,false);football.transform.SetParent(ball,false);ballVisual=football.transform;ballPrintMaterial=ballPrint;ballScale=1; // ball : position simulee ; ballVisual : maillage, grossi selon la camera (FitBallToCamera)
            tacticalMaterial=PlayerView.Material(new Color(.75f,.9f,.25f));tacticalLines=new LineRenderer[11];for(int i=0;i<11;i++){var marker=new GameObject("Tactical intention "+i);marker.transform.SetParent(world);var line=marker.AddComponent<LineRenderer>();line.sharedMaterial=tacticalMaterial;line.positionCount=2;line.widthMultiplier=.075f;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.enabled=false;tacticalLines[i]=line;}
            yield return null;BuildContactShadows();BuildGoalReplay();RenderBowlReflections();MatchCamera.enabled=true;Ready=true;
        }
        int perfFrame;readonly float[] farDelta=new float[22];
        void Update()=>RenderFrame(Time.unscaledDeltaTime);
        void OnEnable()=>UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=FitBallToCamera;
        void OnDisable()=>UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=FitBallToCamera;
        // Grossissement du ballon affiche pour la camera actuelle de la rencontre (1 hors mode Naturel).
        public float BallScaleFor(Camera camera)=>BallDisplay==MatchBallDisplay.Natural&&ball!=null&&camera!=null&&!camera.orthographic?BallVisibility.Scale(Vector3.Distance(camera.transform.position,ball.position),camera.fieldOfView,camera.aspect):1;
        public float BallVisualScale=>ballScale;
        // Avant le rendu de chaque camera : taille minimale a l'ecran du ballon pour cette camera (une camera proche le voit a sa taille reelle).
        void FitBallToCamera(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera){if(camera!=null&&camera.cameraType==CameraType.Game)FitBallTo(camera);}
        // Aussi appele a chaque image pour la camera du match, et par les outils qui rendent une autre camera hors mode Play (films CI).
        public void FitBallTo(Camera camera){if(ballVisual!=null&&camera!=null)ApplyBallScale(BallScaleFor(camera));}
        void ApplyBallScale(float scale)
        {
            if(Mathf.Abs(scale-ballScale)<.002f)return;ballScale=scale;
            ballVisual.localScale=Vector3.one*(FootballBallMesh.Diameter*scale);ballVisual.localPosition=new Vector3(0,BallVisibility.Lift(scale),0);
            if(ballPrintMaterial!=null)ballPrintMaterial.color=BallVisibility.PrintColour(scale);
        }
        // Explicit elapsed time also permits deterministic footage and replay
        // validation. Production calls this once per rendered frame.
        public void RenderFrame(float frameDelta)
        {
            if(Simulation==null||!Ready)return;
            if(float.IsNaN(frameDelta)||float.IsInfinity(frameDelta)||frameDelta<=0)return;
            long perfAtmosphere=PerfSections.Begin();AdvanceAtmosphere(Mathf.Min(.1f,frameDelta));UpdateBowlProbes(frameDelta);
            weatherView?.Advance(Mathf.Min(.1f,frameDelta));PerfSections.End(PerfSections.Atmosphere,perfAtmosphere);
            if(GoalReplayActive){if(!Paused)AdvanceGoalReplay(frameDelta);else ReframeGoalReplayCamera();return;}
            if(CeremonyFrame(frameDelta))return; // sortie du tunnel, célébration, fin de match (MatchArenaCeremony)
            if(!Paused&&!QuietPresentation)renderBudget?.RecordMatchFrame(frameDelta,MatchCamera.targetTexture,Speed);
            frameDelta=Mathf.Min(.1f,frameDelta);
            long perfSim=PerfSections.Begin();if(!Paused){Broadcast.Advance(frameDelta,Speed);if(Broadcast.PauseRequested)Paused=true;}else Broadcast.Refresh();PerfSections.End(PerfSections.Sim,perfSim);
            var m=Simulation.State;if(m.halfTime||m.finished)Paused=true;
            // Sauvegarde : sérialiser la carrière (plusieurs Mo) bloque le jeu une fraction de
            // seconde sur téléphone. On sauve aux arrêts (pause, mi-temps, fin de match), et en
            // jeu continu seulement toutes les LiveSaveInterval secondes (la mise en veille
            // de l'application sauve aussi, voir TouchlineApp.OnApplicationPause).
            // Fin de match : l'application sauve elle-meme apres RecordMatch ; une sauvegarde ici doublait l'a-coup du coup de sifflet final.
            if(!m.finished&&AutosaveDue(Paused,savedAtStop,Time.unscaledTime-saveAt)){saveAt=Time.unscaledTime;SaveRequested?.Invoke();savedAtStop=Paused;}
            if(!Paused)savedAtStop=false;
            MatchCamera.enabled=!QuietPresentation;
            if(QuietPresentation){wasQuiet=true;ClearUnseenGoalReplay();return;}
            bool returning=wasQuiet;wasQuiet=false;
            if(returning){poseCache.Reset();exitRestart.Reset();foreach(var player in players)player.ResetPresentation();}
            if(!Paused)renderedAlpha=Mathf.Clamp01((float)(m.remainder/.1));
            else if(m.halfTime||m.finished||renderedClock!=m.clock)renderedAlpha=1;
            var alpha=renderedAlpha;renderedClock=m.clock;
            bool showingGoal=goalNet.TryPosition(Simulation,m,Simulation.GoalContact,alpha,out var goalPose);
            showingExit=!showingGoal&&exitRestart.TrySample(Simulation,m,Simulation.ExitContact,alpha,out exitSample);
            bool cutCamera=showingExit&&exitSample.repositioned&&!exitWasRepositioned;
            exitWasRepositioned=showingExit&&exitSample.repositioned;
            // Après un but, le ballon passe du filet au rond central : coupe franche plutôt qu'un balayage de 54 m juste avant l'engagement.
            cutCamera|=goalWasShown&&!showingGoal;goalWasShown=showingGoal;
            var exitPosition=showingExit?new Vector3(exitSample.pose.position.x,exitSample.pose.height,exitSample.pose.position.z):Vector3.zero;
            var goalPosition=showingGoal?new Vector3(goalPose.position.x,goalPose.height,goalPose.position.z):Vector3.zero;
            var lookAtBall=showingGoal?goalPosition:showingExit?exitPosition:KeeperBallPresentation.Position(Simulation.KeeperContact,m,alpha,release:Simulation.ReleaseContact,block:Simulation.ImpactContact);
            long perfPoses=PerfSections.Begin();perfFrame++;int perfVisible=0,perfLod0=0,perfLod1=0,perfLod2=0,perfPoseCount=0;
            for(int i=0;i<22;i++){bool visible=!m.actors[i].sentOff;if(players[i].gameObject.activeSelf!=visible)players[i].gameObject.SetActive(visible);if(!visible)continue;if(players[i].PlayerId!=m.actors[i].id)players[i].ChangeIdentity(database.Find(m.actors[i].id));
                perfVisible++;int lod=players[i].LodLevel;if(lod==0)perfLod0++;else if(lod==1)perfLod1++;else perfLod2++;
                var motion=PlayerMotionContext.From(m,m.actors[i],alpha,players[i].MotionStature);motion.restartLook=Simulation.RestartLookPoint(m.actors[i],out motion.restartPoint);bool changed=poseCache.NeedsUpdate(i,m.actors[i],lookAtBall,motion);
                float step=Paused||returning?1:frameDelta*Speed;
                // Cran de qualite 1+ : joueurs lointains (niveau de detail le plus bas, quelques pixels) animes une image sur deux ; le temps sauté est rattrape a l'image suivante.
                if(!Paused&&!returning&&PlayerView.FarStride>1&&lod==PlayerView.LodLevels-1&&(perfFrame+i)%PlayerView.FarStride!=0){farDelta[i]+=step;continue;}
                if(!Paused||changed){players[i].Render(m.actors[i],alpha,step+farDelta[i],lookAtBall,motion);farDelta[i]=0;PoseEvaluations++;perfPoseCount++;}}
            PerfSections.PlayersVisible=perfVisible;PerfSections.Lod0=perfLod0;PerfSections.Lod1=perfLod1;PerfSections.Lod2=perfLod2;PerfSections.PoseUpdates=perfPoseCount;PerfSections.End(PerfSections.Poses,perfPoses);
            UpdateReferee(m,frameDelta*Speed,Paused||returning,lookAtBall);UpdateWarmup(frameDelta*Speed,Paused||returning,lookAtBall);
            if(showTactics)for(int i=0;i<11;i++){var aim=Simulation.MovementTarget(i);tacticalLines[i].SetPosition(0,players[i].transform.position+Vector3.up*.05f);tacticalLines[i].SetPosition(1,new Vector3(aim.x,.05f,aim.z));}
            Vector3? heldPosition=null;
            for(int i=0;i<22;i++)if(m.actors[i].id==m.ball.owner&&m.ball.held&&m.actors[i].action!="place-ball")heldPosition=players[i].HeldBallPosition;
            ball.position=showingGoal?goalPosition:showingExit?exitPosition:KeeperBallPresentation.Position(Simulation.KeeperContact,m,alpha,heldPosition,Simulation.ReleaseContact,Simulation.ImpactContact);
            foreach(var ripple in netRipples)ripple?.Advance(ball.position,showingGoal,Paused?0:frameDelta*Speed);
            bool ballVisible=!showingExit||exitSample.ballVisible;if(ball.gameObject.activeSelf!=ballVisible)ball.gameObject.SetActive(ballVisible);
            bool visuallyHeld=!ExitBallIsOutgoing&&m.ball.held&&(!KeeperBallPresentation.Current(Simulation.KeeperContact,m)||alpha>=Simulation.KeeperContact.fraction);
            ballRotation.Advance(ball.position,visuallyHeld,Paused?0:frameDelta*Speed);ballVisual.rotation=ballRotation.Rotation;
            // Render the same ball path that the simulation uses; no separate
            // visual attachment that could hide a missed control or a rebound.
            bool setPiece=m.restart>0&&(m.phase=="penalty"||m.phase=="corner"||m.phase=="free-kick"&&ball.position.x*Simulation.Direction(m.restartSide)>20);
            bool portrait=MatchCamera.aspect<.8f;
            var target=tactical?new Vector3(0,.6f,0):BroadcastFraming.LiveTarget(ball.position,portrait,setPiece);
            if(!tactical&&!showingGoal&&!showingExit&&!m.ball.held)target+=BroadcastFraming.LookAhead(m.ball.velocity.x,m.ball.velocity.z);
            // A loaded match already has an action location. Establish it on
            // the first visible frame instead of panning in from midfield.
            if(!cameraHasFocus||returning||cutCamera){focus=target;velocity=Vector3.zero;cameraReset=true;cameraHasFocus=true;Grade?.Cut();}
            else focus=Vector3.SmoothDamp(focus,target,ref velocity,.5f/Mathf.Sqrt(Mathf.Max(1,Speed)),160,frameDelta);
            // Fast passes move the action window instead of pulling the camera
            // hundreds of metres away to retain its previous focus.
            if(!tactical){float aheadX=portrait?20:BroadcastFraming.LandscapeBallWindowX,aheadZ=portrait?13:BroadcastFraming.LandscapeBallWindowZ;focus.x=Mathf.Clamp(focus.x,ball.position.x-aheadX,ball.position.x+aheadX);focus.z=Mathf.Clamp(focus.z,ball.position.z-aheadZ,ball.position.z+aheadZ);}
            long perfCamera=PerfSections.Begin();ReframeCamera(frameDelta);UpdateContactShadows();PerfSections.End(PerfSections.Camera,perfCamera);
            CaptureGoalReplay(m,alpha);
            if((Viewport==null||!Viewport.Bound)&&Input.GetMouseButtonDown(0))pointerStart=Input.mousePosition;
            if((Viewport==null||!Viewport.Bound)&&Input.GetMouseButtonUp(0)&&Vector2.Distance(pointerStart,Input.mousePosition)<8&&!TouchlineApp.Instance.PointerOverInterface(Input.mousePosition)){var ray=MatchCamera.ScreenPointToRay(Input.mousePosition);if(Physics.Raycast(ray,out var hit,250)){var view=hit.collider.GetComponentInParent<PlayerView>();if(view!=null){Paused=true;PlayerSelected?.Invoke(view.PlayerId);}}}
        }
        public void CameraMode(){tactical=!tactical;cameraReset=true;PlayerPrefs.SetInt("match-camera-mode",tactical?1:0);}
        public bool TacticalOverlayVisible=>showTactics;
        public bool TacticalCamera=>tactical;
        // Plan imposé (présentation d'avant-match bord terrain) : position et point visé, en mètres.
        public Func<(Vector3 position,Vector3 look)> CinematicShot;
        public BroadcastGrade Grade{get;private set;} // étalonnage de la caméra (profondeur de champ réglée par l'interview)
        public Transform World=>world;
        public void ApplyCinematicShot(){var shot=CinematicShot();MatchCamera.transform.SetPositionAndRotation(shot.position,Quaternion.LookRotation(shot.look-shot.position,Vector3.up));}
        public void ReframeCamera(float delta=0)
        {
            MatchCamera.nearClipPlane=DefaultNearClip;
            if(CinematicShot!=null){ApplyCinematicShot();return;}
            if(Simulation==null||ball==null||QuietPresentation)return; if(GoalReplayActive){ReframeGoalReplayCamera();return;}
            int direction=ball.position.x>=0?1:-1;var center=tactical?new Vector3(0,.6f,0):focus;
            MatchCamera.fieldOfView=LiveFieldOfView(MatchCamera.aspect,tactical);
            BroadcastFraming.Apply(MatchCamera,center,ball.position,tactical,true,direction,zoom);
            float required=Vector3.Distance(MatchCamera.transform.position,center);
            // Both directions are gradual: an approaching goal must not cause a sudden pullback.
            // The second viewport pass must not advance smoothing twice per frame.
            if(cameraReset||Mathf.Abs(cameraAspect-MatchCamera.aspect)>.02f){cameraDistance=required;cameraDistanceVelocity=0;cameraReset=false;}
            else cameraDistance=BroadcastFraming.SmoothDistance(cameraDistance,required,ref cameraDistanceVelocity,delta);
            if(!tactical){center=BroadcastFraming.ConfineActionFocus(MatchCamera,center,ball.position,cameraDistance);focus=center;}
            cameraAspect=MatchCamera.aspect;MatchCamera.transform.position=center-MatchCamera.transform.forward*cameraDistance;
            // Écran plié (portrait) : la caméra recule dans l'axe jusqu'au-dessus des tribunes de but ; tout ce qui la sépare
            // de la pelouse (toit, gradins hauts) est écarté, sinon une dalle grise cache le tiers bas de la vue.
            if(!tactical&&MatchCamera.aspect<.8f)MatchCamera.nearClipPlane=Mathf.Max(DefaultNearClip,MatchCamera.transform.position.y-PortraitClipBelowHeight);
            MatchCamera.farClipPlane=Mathf.Max(270,cameraDistance+150);RenderSettings.fogStartDistance=Mathf.Max(110,cameraDistance+60)*MatchWeatherView.FogStartScale(weatherLook);RenderSettings.fogEndDistance=Mathf.Max(240,cameraDistance+180)*MatchWeatherView.FogEndScale(weatherLook); // brume : brouillard plus proche
        }
        const float DefaultNearClip=.15f,PortraitClipBelowHeight=8f; // m : joueurs et ballon restent loin au-delà
        // Désactivée : le polygone d'ombre du toit (arête dure, rectangle sombre sur le terrain) était pris pour un bug (capture Fold, vue Moments cles).
        const bool RoofShadeSimulated=false;
        public void ToggleTacticalOverlay(){showTactics=!showTactics;foreach(var line in tacticalLines)line.enabled=showTactics;}
        public void Zoom(float delta){zoom=Mathf.Clamp(zoom+delta,.8f,1.35f);cameraReset=true;PlayerPrefs.SetFloat("match-camera-zoom",zoom);}
        public void ScaleZoom(float factor){if(float.IsNaN(factor)||float.IsInfinity(factor)||factor<=0)return;zoom=Mathf.Clamp(zoom*factor,.8f,1.35f);cameraReset=true;PlayerPrefs.SetFloat("match-camera-zoom",zoom);}
        // shaded : partie à l'ombre simulée du toit, matières sans éclairage (StadiumLighting.ShadedMaterial).
        void CreatePitchSurface(bool shaded,float shadeEdge,float shadeEndX)
        {
            var go=new GameObject(shaded?"Pitch in roof shadow":"105 × 68 m pitch");go.transform.SetParent(world,false);
            var mesh=PitchTurf.Surface(shaded,shadeEdge,shadeEndX);if(shaded)stadiumMeshes.Add(mesh);else pitchMesh=mesh;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=shaded?new[]{StadiumLighting.ShadedMaterial(ShadeTurf(MatchWeatherView.Turf(LightStripe,weatherLook))/PitchTurf.MeanBrightness,turfGrain),StadiumLighting.ShadedMaterial(ShadeTurf(MatchWeatherView.Turf(DarkStripe,weatherLook))/PitchTurf.MeanBrightness,turfGrain)}:new[]{TurfMaterial(LightStripe),turf};renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=!shaded;
        }
        static readonly Color MarkingWhite=new Color(.88f,.89f,.81f),SurroundGreen=new Color(.085f,.175f,.07f);
        static readonly Color GoalFrameWhite=new Color(.93f,.93f,.91f),NetGrey=new Color(.86f,.88f,.87f);
        const float GoalFrameSmoothness=.6f;
        static readonly Color BallWhite=new Color(.94f,.94f,.92f); // ballon : blanc propre, plus vif que la peinture des lignes
        const float BallSmoothness=.62f; // cuir synthétique verni : reflet net du soleil et des projecteurs
 // peinture laquée des montants (reflet net)
        static readonly Color LightStripe=new Color(.27f,.44f,.15f),DarkStripe=new Color(.225f,.375f,.125f); // tonte (avant grain, sRGB) : vert herbe moins saturé ; écart ≈ 14 % en linéaire (photoréalisme : bandes de tonte discrètes, l'ancien écart 27 % donnait des bandes tranchées)
        // Gazon à l'ombre du toit (Unlit, sans lumière bleue du ciel) : moins saturé, sinon vert fluo une fois étalonné.
        const float ShadeTurfDesaturation=.35f; // part de gris de même luminance
        static Color ShadeTurf(Color c){float l=.3f*c.r+.59f*c.g+.11f*c.b;var r=Color.Lerp(c,new Color(l,l,l,c.a),ShadeTurfDesaturation);r.a=c.a;return r;}
        public const float BroadcastFieldOfView=34f; // ° vertical, paysage : focale plus longue (46 puis 40 avant) ; les fenetres gardees par BroadcastFraming sont resserrees d'autant, la camera ne recule pas : joueurs environ 19 % plus grands, perspective moins grand angle
        public const float PortraitFieldOfView=40f;  // ° vertical, ecran plie et vue tactique : inchange
        public static float LiveFieldOfView(float aspect,bool tactical)=>tactical||aspect<.8f?PortraitFieldOfView:BroadcastFieldOfView;
        const float DefaultZoom=.8f; // cadrage télé par défaut (minimum du pincement), serré (joueurs plus lisibles) ; réglable au pincement
        // Qualité moyenne et haute : brins en relief (PitchTurf.DetailMaterial) ; « économie » : matière Lit simple.
        Texture2D turfDetailAlbedo,turfDetailNormal;
        Material TurfMaterial(Color stripe){var colour=MatchWeatherView.Turf(stripe,weatherLook)/PitchTurf.MeanBrightness;Material m=null;
            if(BroadcastGrade.Enabled(PlayerPrefs.GetInt("render-quality",1))){
                // Herbe photo (Poly Haven) si présente ; sinon brins générés. Les textures photo appartiennent à Resources : jamais détruites.
                var photoDetail=PhotoEnvironment.Load<Texture2D>("turf_detail");var photoNormal=PhotoEnvironment.Load<Texture2D>("turf_normal");
                if(photoDetail!=null&&photoNormal!=null)m=PitchTurf.DetailMaterial(colour,turfGrain,photoDetail,photoNormal,PitchTurf.PhotoDetailTile);
                else{if(turfDetailAlbedo==null){turfDetailAlbedo=PitchTurf.DetailAlbedo();turfDetailNormal=PitchTurf.DetailNormal();}m=PitchTurf.DetailMaterial(colour,turfGrain,turfDetailAlbedo,turfDetailNormal);}}
            if(m==null)m=PlayerView.Material(colour);m.color=new Color(m.color.r,m.color.g,m.color.b,1);m.mainTexture=turfGrain;m.SetFloat("_Smoothness",MatchWeatherView.TurfSmoothness(DryTurfSmoothness,weatherLook));return m;} // pelouse mouillée : plus sombre et brillante
        const float DryTurfSmoothness=.04f;
        static readonly Color ConcreteGrey=new Color(.29f,.31f,.32f),MastSteel=new Color(.42f,.44f,.47f);
        const float PhotoConcreteSmoothness=.06f,PhotoMetalSmoothness=.32f; // béton brut (reflet très diffus), acier galvanisé
        // Béton photo (Poly Haven, relief par carte de normales) en qualité moyenne et haute ; sinon texture générée.
        Material ConcreteMaterial(Color light)
        {
            if(PhotoEnvironment.Enabled(PlayerPrefs.GetInt("render-quality",1))){var photo=PhotoEnvironment.Surface("concrete",PhotoEnvironment.Compensate(ConcreteGrey*light,PhotoEnvironment.ConcreteMean,PhotoEnvironment.ProceduralConcreteMean),PhotoConcreteSmoothness);if(photo!=null)return photo;}
            var m=PlayerView.Material(ConcreteGrey*light);m.mainTexture=concreteTexture;m.SetFloat("_Smoothness",.02f);return m;
        }
        Material MastMaterial(Material fallback)
        {
            if(!PhotoEnvironment.Enabled(PlayerPrefs.GetInt("render-quality",1)))return fallback;
            return PhotoEnvironment.Surface("metal",PhotoEnvironment.Compensate(MastSteel,PhotoEnvironment.MetalMean,PhotoEnvironment.ProceduralConcreteMean),PhotoMetalSmoothness)??fallback;
        }
        // Textures photo plaquées comme le béton (UV en mètres, StadiumSurfaceTexture.MapConcrete).
        static bool PhotoStructure(Texture t)=>t!=null&&(t==PhotoEnvironment.Load<Texture2D>("concrete_albedo")||t==PhotoEnvironment.Load<Texture2D>("metal_albedo"));
        void Surface(Mesh mesh,Material material,bool shadows,bool receiveShadows=true){if((concreteTexture!=null&&material.mainTexture==concreteTexture)||PhotoStructure(material.mainTexture))StadiumSurfaceTexture.MapConcrete(mesh);stadiumMeshes.Add(mesh);var go=new GameObject(mesh.name);go.transform.SetParent(world,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=shadows?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=receiveShadows;}
        static void DisposeArenaObject(UnityEngine.Object item){if(item==null)return;if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);}
        void OnDestroy(){var materials=new System.Collections.Generic.HashSet<Material>();foreach(var r in GetComponentsInChildren<Renderer>())if(r.GetComponentInParent<PlayerView>()==null)foreach(var material in r.sharedMaterials)if(material!=null)materials.Add(material);foreach(var material in materials)DisposeArenaObject(material);foreach(var mesh in stadiumMeshes)DisposeArenaObject(mesh);DisposeArenaObject(pitchMesh);DisposeArenaObject(turfGrain);DisposeArenaObject(concreteTexture);DisposeArenaObject(boardAtlas);DisposeArenaObject(contactTexture);DisposeArenaObject(skyTexture);DisposeArenaObject(crowdCardAtlas);DisposeCrowdJitter();DisposeArenaObject(turfDetailAlbedo);DisposeArenaObject(turfDetailNormal);if(world!=null)DisposeArenaObject(world.gameObject);}
    }
}
