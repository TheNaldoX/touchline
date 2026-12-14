using UnityEngine;
using UnityEngine.Rendering;
using Touchline.Core;

namespace Touchline
{
    // Météo du match dans la scène 3D (choix des effets : Core/Original/MatchWeatherLook).
    // Ciel couvert : soleil voilé, ombres adoucies, ciel et brouillard gris. Pelouse mouillée
    // plus sombre et brillante, pelouse gelée givrée. Pluie : un seul maillage de traînées
    // (1 appel de rendu, ≤ 1 200 traînées, transparence, aucune ombre), placé devant la caméra
    // qui rend et défilé vers le bas, sans calcul par particule. Tout est réglé une fois à
    // la construction du stade ; réglage « Effets météo » (PreferenceKey) pour tout couper.
    [ExecuteAlways] // films CI (mode édition) : suivre aussi la caméra hors mode Play
    public sealed class MatchWeatherView : MonoBehaviour
    {
        public const string PreferenceKey="match-weather-effects"; // 1 actif (défaut), 0 rendu habituel
        public static bool Enabled=>PlayerPrefs.GetInt(PreferenceKey,1)==1;

        // Lumière sous ciel entièrement couvert (interpolée selon look.overcast).
        const float OvercastSunScale=.42f;          // intensité du soleil restante
        const float OvercastShadowStrength=.3f;    // ombres portées très douces
        const float RoofShadeMaxOvercast=.6f;      // au-delà : plus d'ombre du toit simulée (pas de soleil franc)
        static readonly Color OvercastSunColor=new Color(.88f,.9f,.94f);
        static readonly Color OvercastAmbient=new Color(.58f,.61f,.65f),OvercastEquator=new Color(.55f,.57f,.6f);
        static readonly Color OvercastFog=new Color(.6f,.63f,.67f);      // ciel gris de jour (brouillard, fond)
        static readonly Color NightRainFog=new Color(.08f,.09f,.11f);    // halo des projecteurs dans la pluie
        const float NightRainFogShare=.5f;
        // Ciel (texture) : désaturation vers un gris bleuté et assombrissement léger.
        const float SkyGreyShare=.9f,SkyDarken=.18f;
        // Brouillard : distances de début / fin multipliées au maximum de brume.
        const float HazeFogStart=.45f,HazeFogEnd=.6f;
        // Pelouse.
        const float WetDarken=.22f;                // assombrissement à pelouse détrempée
        const float WetSmoothness=.35f;             // brillance (reflet du ciel et du soleil) à pelouse détrempée
        static readonly Color FrostTint=new Color(.74f,.82f,.78f);
        const float FrostShare=.38f;               // part du givre dans la couleur de la pelouse gelée

        // Pluie (mètres, secondes).
        public const string RainMaterialPath="Rendering/RainStreak";
        public const int MaxStreaks=1200;          // à densité 1 (orage) ; moitié en qualité « économie »
        const float BoxNear=6f,BoxDepth=36f,BoxHeight=26f; // volume de pluie devant la caméra
        const float HalfWidthPerDepth=1.05f,WidthMargin=3f; // largeur du volume (champ de vision large du Fold déplié)
        const float StreakLength=1.1f;              // longueur d'une traînée (flou de mouvement)
        const float StreakWidthPerMetre=.0036f,MinStreakWidth=.02f; // largeur ∝ distance : ≈ 2 px partout (écran du Fold)
        const float FallSpeed=11f;                 // vitesse de défilement (m/s)
        static readonly Color DayRain=new Color(.86f,.9f,.95f,.34f),NightRain=new Color(.92f,.95f,1f,.4f);
        const float StormAlphaBoost=1.1f;

        public static bool HidesRoofShadow(MatchWeatherLook look)=>look.overcast>=RoofShadeMaxOvercast;
        public static float FogStartScale(MatchWeatherLook look)=>Mathf.Lerp(1,HazeFogStart,look.haze);
        public static float FogEndScale(MatchWeatherLook look)=>Mathf.Lerp(1,HazeFogEnd,look.haze);
        public static float SkyOvercast(MatchWeatherLook look,bool night)=>night?0:look.overcast;

        // Couleur de pelouse (bandes, abords, ombre) mouillée ou gelée.
        public static Color Turf(Color c,MatchWeatherLook look)
        {
            float a=c.a;c*=1-WetDarken*look.wetness;c=Color.Lerp(c,FrostTint*Mathf.Max(c.maxColorComponent*2.2f,.3f),FrostShare*look.frost);c.a=a;return c;
        }
        public static float TurfSmoothness(float dry,MatchWeatherLook look)=>Mathf.Lerp(dry,WetSmoothness,look.wetness);
        public static Color SkyPixel(Color c,float overcast)
        {
            if(overcast<=0)return c;float l=.3f*c.r+.59f*c.g+.11f*c.b;var grey=new Color(l*.97f,l*1.0f,l*1.06f)*(1-SkyDarken*overcast);
            var r=Color.Lerp(c,grey,SkyGreyShare*overcast);r.a=1;return r;
        }

        // Après StadiumLighting.Apply : voile la lumière, grise l'ambiance ; renvoie la couleur du fond / brouillard.
        public static Color ApplyLighting(Transform world,bool night,MatchWeatherLook look,Color sky)
        {
            if(look.IsNeutral)return sky;
            if(!night&&look.overcast>0){
                foreach(var light in world.GetComponentsInChildren<Light>())if(light.type==LightType.Directional){
                    light.intensity*=Mathf.Lerp(1,OvercastSunScale,look.overcast);light.shadowStrength=Mathf.Lerp(1,OvercastShadowStrength,look.overcast);light.color=Color.Lerp(light.color,OvercastSunColor,look.overcast);
                }
                RenderSettings.ambientSkyColor=Color.Lerp(RenderSettings.ambientSkyColor,OvercastAmbient,look.overcast);
                RenderSettings.ambientEquatorColor=Color.Lerp(RenderSettings.ambientEquatorColor,OvercastEquator,look.overcast);
                sky=Color.Lerp(sky,OvercastFog,look.overcast);
            }
            if(night&&look.rain>0)sky=Color.Lerp(sky,NightRainFog,NightRainFogShare*look.rain);
            sky.a=1;RenderSettings.fogColor=sky;return sky;
        }

        // Pluie (null sans pluie ou sans matériau).
        public static MatchWeatherView Create(Transform parent,MatchWeatherLook look,bool night,int quality)
        {
            if(look.rain<=0)return null;
            var template=Resources.Load<Material>(RainMaterialPath);if(template==null)return null;
            var go=new GameObject("Rain");go.transform.SetParent(parent,false);
            var view=go.AddComponent<MatchWeatherView>();
            int count=Mathf.RoundToInt(MaxStreaks*look.rain*(quality<=BroadcastGrade.LowQuality?.5f:1f));
            view.mesh=Streaks(count,look.slant);view.texture=StreakTexture();view.slant=look.slant;
            view.material=new Material(template){name="Rain streaks",mainTexture=view.texture};
            var color=night?NightRain:DayRain;color.a=Mathf.Min(1,color.a*(look.rain>=1?StormAlphaBoost:1));view.material.color=color;
            go.AddComponent<MeshFilter>().sharedMesh=view.mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=view.material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return view;
        }

        Mesh mesh;Texture2D texture;Material material;float fall,slant;
        public void Advance(float dt){if(dt>0&&!float.IsNaN(dt))fall=(fall+dt*FallSpeed)%BoxHeight;}
        void OnEnable()=>RenderPipelineManager.beginCameraRendering+=Follow;
        void OnDisable()=>RenderPipelineManager.beginCameraRendering-=Follow;
        // Volume tourné vers la caméra (lacet seulement : la pluie reste verticale) et défilé vers le bas.
        void Follow(ScriptableRenderContext context,Camera camera)
        {
            if(camera==null||camera.cameraType!=CameraType.Game)return;
            var forward=camera.transform.forward;forward.y=0;if(forward.sqrMagnitude<1e-4f)forward=Vector3.forward;forward.Normalize();
            var rotation=Quaternion.LookRotation(forward,Vector3.up);var origin=camera.transform.position+forward*BoxNear;origin.y=0;
            transform.SetPositionAndRotation(origin+rotation*new Vector3(fall*slant,-fall,0),rotation);
        }
        void OnDestroy(){Dispose(mesh);Dispose(texture);Dispose(material);}
        static void Dispose(Object o){if(o==null)return;if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}

        // Traînées dans le volume, en deux exemplaires décalés d'une période (BoxHeight, et slant × BoxHeight en x) :
        // le défilement modulo BoxHeight ne laisse aucun trou.
        static Mesh Streaks(int count,float slant)
        {
            var random=new System.Random(0x5EED);
            var vertices=new Vector3[count*8];var uv=new Vector2[count*8];var triangles=new int[count*12];
            var down=new Vector3(slant,-1,0).normalized;var side=new Vector3(-down.y,down.x,0);
            for(int i=0;i<count;i++){
                float z=(float)random.NextDouble()*BoxDepth,y=(float)random.NextDouble()*BoxHeight;
                float halfWidth=HalfWidthPerDepth*(z+BoxNear)+WidthMargin,x=((float)random.NextDouble()*2-1)*halfWidth;
                float w=Mathf.Max(MinStreakWidth,StreakWidthPerMetre*(z+BoxNear))*.5f;
                for(int copy=0;copy<2;copy++){
                    var c=new Vector3(x+copy*slant*BoxHeight,y+copy*BoxHeight,z);int v=(i*2+copy)*4,t=(i*2+copy)*6;
                    vertices[v]=c-down*StreakLength*.5f-side*w;vertices[v+1]=c-down*StreakLength*.5f+side*w;vertices[v+2]=c+down*StreakLength*.5f+side*w;vertices[v+3]=c+down*StreakLength*.5f-side*w;
                    uv[v]=new Vector2(0,1);uv[v+1]=new Vector2(1,1);uv[v+2]=new Vector2(1,0);uv[v+3]=new Vector2(0,0);
                    triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;
                }
            }
            var mesh=new Mesh{name="Rain streaks"};if(vertices.Length>65000)mesh.indexFormat=IndexFormat.UInt32;
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;
            // Bornes larges : le maillage suit la caméra, jamais écarté par le découpage.
            mesh.bounds=new Bounds(new Vector3(0,BoxHeight,BoxDepth*.5f),new Vector3(200,BoxHeight*4,BoxDepth*2));
            mesh.UploadMeshData(true);return mesh;
        }
        // Traînée : bords doux en largeur, extrémités effilées en longueur (alpha), blanc.
        static Texture2D StreakTexture()
        {
            const int W=4,H=32;var texture=new Texture2D(W,H,TextureFormat.RGBA32,false){name="Rain streak",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[W*H];
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){float across=1-Mathf.Abs((x+.5f)/W*2-1),along=Mathf.Sin(Mathf.PI*(y+.5f)/H);pixels[y*W+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(across*1.4f)*along));}
            texture.SetPixels32(pixels);texture.Apply(false,true);return texture;
        }
    }
}
