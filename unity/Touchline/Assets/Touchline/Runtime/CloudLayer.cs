using UnityEngine;
using UnityEngine.Rendering;

namespace Touchline
{
    // Couche de nuages qui défile lentement au-dessus des tribunes (jour, qualités moyenne et haute) : un dôme translucide
    // (matière de la pluie, un appel de rendu) texturé d'un bruit fractal périodique, tournant de CloudDegreesPerSecond.
    // Visible aux plans bas et larges, aux ralentis et au ciel au-dessus du toit ; sans effet sur le reste de l'image.
    public sealed class CloudLayer:MonoBehaviour
    {
        public const int TextureSize=256;
        public const float Radius=76f,MinElevation=6f;         // m, ° : sous le dôme du ciel (80 m)
        public const float CloudDegreesPerSecond=.35f;         // dérive du ciel (~17 min par tour)
        public const float Coverage=.5f,Softness=.22f;         // part du ciel couverte, douceur des bords (0–1)
        public const float PeakAlpha=.8f;                      // opacité d'un cœur de nuage
        public static bool Wanted(bool night,int quality,float overcast)=>!night&&quality>BroadcastGrade.LowQuality&&overcast<.85f;
        // Densité 0–1 du nuage au point (x,y) de la texture périodique (4 octaves de bruit de valeur).
        public static float Density(int x,int y)
        {
            float n=0,amp=.5f,sum=0;int cells=4;
            for(int o=0;o<4;o++){n+=amp*Value(x,y,cells,(uint)(31+o*7));sum+=amp;amp*=.5f;cells*=2;}
            n/=sum;return Mathf.SmoothStep(0,1,Mathf.InverseLerp(1-Coverage-Softness,1-Coverage+Softness,n));
        }
        static float Value(int x,int y,int cells,uint seed)
        {
            float cell=(float)TextureSize/cells;float fx=x/cell,fy=y/cell;int x0=Mathf.FloorToInt(fx),y0=Mathf.FloorToInt(fy);float tx=fx-x0,ty=fy-y0;tx=tx*tx*(3-2*tx);ty=ty*ty*(3-2*ty);
            float Lattice(int i,int j){i=((i%cells)+cells)%cells;j=((j%cells)+cells)%cells;uint h=(uint)i*73856093u^(uint)j*19349663u^seed*83492791u;h^=h>>13;h*=1274126177u;h^=h>>16;return (h&65535)/65535f;}
            return Mathf.Lerp(Mathf.Lerp(Lattice(x0,y0),Lattice(x0+1,y0),tx),Mathf.Lerp(Lattice(x0,y0+1),Lattice(x0+1,y0+1),tx),ty);
        }
        Mesh mesh;Texture2D texture;Material material;
        public static GameObject Create(Transform parent,Color tint)
        {
            var template=Resources.Load<Material>(NightLightShafts.MaterialPath);if(template==null)return null;
            var go=new GameObject("Cloud layer");go.transform.SetParent(parent,false);var layer=go.AddComponent<CloudLayer>();
            layer.mesh=StadiumSky.Dome();layer.mesh.name="Cloud dome";
            var vertices=layer.mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=vertices[i].normalized*Radius;layer.mesh.vertices=vertices;
            var pixels=new Color32[TextureSize*TextureSize];
            for(int y=0;y<TextureSize;y++)for(int x=0;x<TextureSize;x++){
                float d=Density(x,y);float shade=Mathf.Lerp(1,.82f,Mathf.Clamp01(d*1.2f-.2f)); // cœur un peu plus gris, bords blancs
                pixels[y*TextureSize+x]=new Color(shade,shade,shade*1.02f,d*PeakAlpha);
            }
            layer.texture=new Texture2D(TextureSize,TextureSize,TextureFormat.RGBA32,true){name="Cloud layer",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            layer.texture.SetPixels32(pixels);layer.texture.Apply(true,true);
            layer.material=new Material(template){name="Cloud layer",mainTexture=layer.texture};layer.material.color=tint;
            layer.material.renderQueue=1001;layer.material.SetFloat("_Cull",(float)CullMode.Off);
            go.AddComponent<MeshFilter>().sharedMesh=layer.mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=layer.material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return go;
        }
        float yaw;
        void OnEnable()=>RenderPipelineManager.beginCameraRendering+=Follow;
        void OnDisable()=>RenderPipelineManager.beginCameraRendering-=Follow;
        void Update(){yaw=(yaw+Time.deltaTime*CloudDegreesPerSecond)%360;}
        void Follow(ScriptableRenderContext context,Camera camera){if(camera!=null&&camera.cameraType==CameraType.Game)transform.SetPositionAndRotation(camera.transform.position,Quaternion.Euler(0,yaw,0));}
        void OnDestroy(){Free(mesh);Free(texture);Free(material);}
        static void Free(Object o){if(o==null)return;if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
    }
}
