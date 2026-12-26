using UnityEngine;
using UnityEngine.Rendering;

namespace Touchline
{
    // Rayons lumineux légers des quatre projecteurs d'angle, le soir, en qualité haute seulement :
    // quatre cônes translucides (un seul maillage, un seul appel de rendu, matière de la pluie)
    // dont l'opacité s'efface de la lampe vers le sol. Aucune passe volumétrique : l'effet est
    // dans la géométrie, donc sans coût de remplissage notable sur mobile.
    public static class NightLightShafts
    {
        public const string MaterialPath=MatchWeatherView.RainMaterialPath; // matière transparente existante (shader inclus dans l'APK)
        public const int Sides=10;                    // facettes d'un cône
        public const float ApexRadius=.8f,BaseRadius=15f; // m : à la lampe, au sol
        public const float PeakAlpha=.10f;           // opacité maximale du rayon (0–1), près de la lampe
        // Part de l'axe lampe-sol couverte par le rayon. A 1 (avant), les cones descendaient jusqu'a la pelouse et traversaient
        // le champ de la camera de diffusion : voile blanc et traits verticaux sur l'image. A 0,3 ils restent un halo sous les lampes,
        // au-dessus de 15 m et hors de l'aplomb du terrain.
        public const float Reach=.3f;
        public static Vector3 Ground(int x,int z){var head=StadiumGeometry.MastHead(x,z);return new Vector3(head.x*AimInward,0,head.z*AimInward);}
        public static Vector3 ShaftEnd(int x,int z)=>Vector3.Lerp(StadiumGeometry.MastHead(x,z),Ground(x,z),Reach);
        public static float EndRadius=>Mathf.Lerp(ApexRadius,BaseRadius,Reach);
        const float AimInward=.25f;                   // fraction de la position du mât visée au sol (vers le centre du terrain)

        // Visible seulement le soir et en qualité haute.
        public static bool Wanted(bool night,int quality)=>night&&quality>=BroadcastGrade.HighQuality;

        public static GameObject Create(Transform parent)
        {
            var template=Resources.Load<Material>(MaterialPath);if(template==null)return null;
            var vertices=new System.Collections.Generic.List<Vector3>();var uv=new System.Collections.Generic.List<Vector2>();var triangles=new System.Collections.Generic.List<int>();
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                var head=StadiumGeometry.MastHead(x,z);var ground=Ground(x,z);var end=ShaftEnd(x,z);
                var axis=(ground-head).normalized;var right=Vector3.Cross(axis,Vector3.up).normalized;var up=Vector3.Cross(right,axis);
                int first=vertices.Count;
                for(int i=0;i<=Sides;i++){
                    float a=i/(float)Sides*Mathf.PI*2;var ring=right*Mathf.Cos(a)+up*Mathf.Sin(a);
                    vertices.Add(head+axis*1.5f+ring*ApexRadius);uv.Add(new Vector2(i/(float)Sides,0));
                    vertices.Add(end+ring*EndRadius);uv.Add(new Vector2(i/(float)Sides,1));
                }
                for(int i=0;i<Sides;i++){int v=first+i*2;triangles.AddRange(new[]{v,v+1,v+2,v+1,v+3,v+2});}
            }
            var mesh=new Mesh{name="Floodlight shafts"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.bounds=new Bounds(new Vector3(0,15,0),new Vector3(140,60,100));
            var texture=Texture();var material=new Material(template){name="Floodlight shafts",mainTexture=texture};
            material.color=new Color(1,.96f,.86f,PeakAlpha);material.SetFloat("_Cull",0);
            var go=new GameObject("Floodlight shafts");go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            go.AddComponent<ShaftCleanup>().Set(mesh,texture,material);return go;
        }
        // Alpha le long du rayon : fort près de la lampe, nul au sol (courbe douce) ; léger bruit autour du cône pour éviter un aplat.
        public static float Fade(float along)=>Mathf.Pow(1-Mathf.Clamp01(along),2.2f);
        static Texture2D Texture()
        {
            const int W=8,H=64;var texture=new Texture2D(W,H,TextureFormat.RGBA32,false){name="Shaft fade",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[W*H];
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){float v=Fade((y+.5f)/H)*Mathf.Lerp(.7f,1f,Mathf.PerlinNoise(x*.9f,y*.2f));pixels[y*W+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(v)));}
            texture.SetPixels32(pixels);texture.Apply(false,true);return texture;
        }
        public sealed class ShaftCleanup:MonoBehaviour
        {
            Mesh mesh;Texture2D texture;Material material;
            public void Set(Mesh m,Texture2D t,Material mat){mesh=m;texture=t;material=mat;}
            void OnDestroy(){Free(mesh);Free(texture);Free(material);}
            static void Free(Object o){if(o==null)return;if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
        }
    }
}
