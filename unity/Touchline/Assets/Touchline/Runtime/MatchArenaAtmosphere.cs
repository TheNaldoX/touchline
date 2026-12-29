using UnityEngine;

namespace Touchline
{
    // Vie des tribunes pendant le match : réactions du public (CrowdReaction) et
    // drapeaux qui flottent (StadiumFlags). Avancé à chaque image, y compris pendant
    // le ralenti d'un but (la tribune continue de célébrer).
    public sealed partial class MatchArena
    {
        NightFlashes nightFlashes;Material boardMaterial;float boardClock;const float BoardRotateSeconds=7f;CrowdReaction crowdReaction;StadiumFlags flags;ContactShadows contactShadows;Texture2D contactTexture;
        const int ContactCasters=23; // 22 joueurs + ballon
        public CrowdReaction CrowdLife=>crowdReaction;
        void BuildAtmosphere(Mesh crowd,CrowdRig rig,Material[] crowdMaterials)
        {
            crowdReaction=new CrowdReaction(crowd,rig);crowdReaction.Observe(Simulation,false);
            flags=new StadiumFlags();stadiumMeshes.Add(flags.Mesh);
            var go=new GameObject(flags.Mesh.name);go.transform.SetParent(world,false);go.AddComponent<MeshFilter>().sharedMesh=flags.Mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=new[]{crowdMaterials[0],crowdMaterials[1],crowdMaterials[2]};
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        // Second anneau : se lève et saute aussi sur un but du club recevant (pas de bras : cartes simples).
        // Coût CPU pendant la réaction seulement (≈ 6 k sommets à 20 Hz) ; absent en qualité basse.
        CrowdReaction upperReaction;
        void BuildUpperReaction(Mesh upper,CrowdRig rig)
        {
            upperReaction=null;if(!BroadcastGrade.Enabled(PlayerPrefs.GetInt("render-quality",1)))return;
            upperReaction=new CrowdReaction(upper,rig);upperReaction.Observe(Simulation,false);
        }
        // Public dense en imposteurs (CrowdCards) : qualités moyenne et haute ; densité selon l'affluence du club géré
        // à domicile (taux de remplissage de la saison), sinon StadiumAtmosphere.DefaultOccupancy.
        CrowdCards crowdCards;Texture2D crowdCardAtlas;
        const float CardDaylight=.92f;        // multiplicateur (Unlit) : supporters à l'ombre des toits, moins vifs que la pelouse au soleil
        const float MinimumOccupancy=.15f;    // tribunes jamais vides à l'écran
        void BuildCrowdCards(Color home,Color away,bool night,Color far)
        {
            crowdCards=null;if(!BroadcastGrade.Enabled(PlayerPrefs.GetInt("render-quality",1)))return;
            var career=TouchlineApp.Instance!=null?TouchlineApp.Instance.Career:null;var fo=career?.frontOffice;
            float occupancy=career!=null&&career.club==Simulation.State.home&&fo!=null&&fo.statCapacity>0?Mathf.Clamp((float)fo.statAttendance/fo.statCapacity,MinimumOccupancy,1):StadiumAtmosphere.DefaultOccupancy;
            uint seed=2166136261;foreach(char c in Simulation.State.home+"|"+Simulation.State.away){seed^=c;seed*=16777619;}
            var seat=StadiumAtmosphere.SeatTone(home); // sièges aux couleurs du club recevant (comme StadiumModules)
            crowdCardAtlas=CrowdCards.Atlas(home,away,seat,occupancy,seed);var material=CrowdCards.Material(crowdCardAtlas,far*CardDaylight);
            if(material==null){DisposeArenaObject(crowdCardAtlas);crowdCardAtlas=null;return;}
            crowdCards=new CrowdCards(seed);stadiumMeshes.Add(crowdCards.Mesh);
            var go=new GameObject(crowdCards.Mesh.name);go.transform.SetParent(world,false);go.AddComponent<MeshFilter>().sharedMesh=crowdCards.Mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
        // Textes des panneaux : partenaires du match (carrière), sinon noms des deux clubs (texte, aucun logo).
        string[] BannerTexts(Touchline.Core.Career career,Touchline.Core.Fixture fixture,Touchline.Core.ClubData home,Touchline.Core.ClubData away)
        {
            try{if(career!=null&&fixture!=null){var texts=career.MatchBannerTexts(database,fixture);if(texts!=null&&texts.Length>0)return texts;}}catch(System.Exception){} // panneaux sans partenaires plutôt qu'un match qui ne démarre pas
            var names=new System.Collections.Generic.List<string>();if(!string.IsNullOrEmpty(home?.name))names.Add(home.name);if(!string.IsNullOrEmpty(away?.name))names.Add(away.name);return names.ToArray();
        }
        // Public : variation de teinte par supporter (StadiumAtmosphere.JitterTexture), mêmes matières et appels de rendu.
        Texture2D[] crowdJitter;
        Material[] CrowdMaterials(Color[] palette,Color light)
        {
            crowdJitter??=new[]{StadiumAtmosphere.JitterTexture(false),StadiumAtmosphere.JitterTexture(true)};
            var materials=new Material[palette.Length];
            for(int i=0;i<palette.Length;i++){bool hue=StadiumAtmosphere.HueJitter(i);var c=palette[i]*light/StadiumAtmosphere.JitterMean(hue);c.a=1;var m=PlayerView.Material(c);m.mainTexture=crowdJitter[hue?1:0];materials[i]=m;}
            return materials;
        }
        void DisposeCrowdJitter(){if(crowdJitter==null)return;foreach(var t in crowdJitter)DisposeArenaObject(t);crowdJitter=null;}
        // Taches sombres sous les joueurs et le ballon (ContactShadows), un appel de rendu.
        void BuildContactShadows()
        {
            var template=Resources.Load<Material>(PitchTurf.WearMaterialPath);if(template==null)return;
            contactShadows=new ContactShadows(ContactCasters);stadiumMeshes.Add(contactShadows.Mesh);contactTexture=ContactShadows.Texture();
            var material=new Material(template){name="Contact shadows"};material.mainTexture=contactTexture;material.color=Color.white;
            var go=new GameObject(contactShadows.Mesh.name);go.transform.SetParent(world,false);go.AddComponent<MeshFilter>().sharedMesh=contactShadows.Mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        void UpdateContactShadows()
        {
            FitBallTo(MatchCamera);
            if(contactShadows==null)return;
            var urp=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            float shadowReach=urp!=null?urp.shadowDistance:0;var eye=MatchCamera!=null?MatchCamera.transform.position:Vector3.zero;
            for(int i=0;i<players.Length&&i<ContactCasters-1;i++){var p=players[i].transform.position;contactShadows.Set(i,p,ContactShadows.PlayerRadiusAt(MatchCamera!=null?Vector3.Distance(eye,p):float.MaxValue,shadowReach),players[i].gameObject.activeInHierarchy?ContactShadows.Strength(p.y):0);}
            if(ball.gameObject.activeInHierarchy){if(BallDisplay==MatchBallDisplay.Natural)contactShadows.SetBallNatural(ContactCasters-1,ball.position,BallScaleFor(MatchCamera));else contactShadows.SetBall(ContactCasters-1,ball.position);}else contactShadows.Set(ContactCasters-1,ball.position,0,0);
            contactShadows.Apply();
        }
        void AdvanceAtmosphere(float frameDelta)
        {
            if(crowdReaction==null)return;
            crowdReaction.Observe(Simulation,!QuietPresentation);upperReaction?.Observe(Simulation,!QuietPresentation);
            if(QuietPresentation)return;
            if(boardMaterial!=null){boardClock+=frameDelta;if(boardClock>=BoardRotateSeconds){boardClock=0;var offset=boardMaterial.mainTextureOffset;offset.y=(offset.y+1f/StadiumAtmosphere.BoardDesigns)%1f;boardMaterial.mainTextureOffset=offset;}} // panneaux LED : les messages défilent d'un cran
            crowdReaction.Advance(frameDelta);upperReaction?.Advance(frameDelta);flags.Advance(frameDelta,crowdReaction.Excitement(0));
            crowdCards?.Advance(frameDelta,crowdReaction.Excitement(0),crowdReaction.Excitement(1));nightFlashes?.Advance(frameDelta,Mathf.Max(crowdReaction.Excitement(0),crowdReaction.Excitement(1)));
        }
    }
}
