using UnityEngine;
using UnityEngine.Rendering;

namespace Touchline
{
    // Flashs d'appareils photo et de téléphones dans les tribunes, le soir (qualités moyenne et haute) :
    // une cinquantaine de quadrilatères face au terrain, chacun s'allume 0,08 s à intervalle irrégulier
    // (2 à 9 s), plus souvent juste après un but. Un seul maillage, un appel de rendu (matière de la
    // pluie, blanc translucide) ; blanc au-delà de 1 pour que le bloom du soir les fasse rayonner.
    public sealed class NightFlashes
    {
        public const int Count=56;
        public const float FlashSeconds=.08f,MinInterval=2f,MaxInterval=9f; // durée d'un flash, intervalle entre deux flashs d'un même appareil
        public const float Size=.7f;                                         // m : côté du flash à son maximum
        public const float TickRate=30f;                                     // mises à jour des sommets par seconde au plus
        readonly Vector3[] centres=new Vector3[Count],facings=new Vector3[Count];
        readonly float[] next=new float[Count];readonly Vector3[] vertices=new Vector3[Count*4];
        readonly Mesh mesh;float time,tick;uint state;

        public static bool Wanted(bool night,int quality)=>night&&quality>BroadcastGrade.LowQuality;
        // Durée de vie 0–1 d'un flash (impulsion brève, montée rapide) ; 0 hors flash.
        public static float Pulse(float since)=>since<0||since>FlashSeconds?0:Mathf.Sin(Mathf.PI*since/FlashSeconds);

        NightFlashes(Mesh m,uint seed){mesh=m;state=seed|1;}
        float Random01(){state^=state<<13;state^=state>>17;state^=state<<5;return (state&0xFFFFFF)/(float)0x1000000;}

        public static GameObject Create(Transform parent,out NightFlashes flashes)
        {
            flashes=null;var template=Resources.Load<Material>(NightLightShafts.MaterialPath);if(template==null)return null;
            var cards=CrowdCards.Layout();if(cards.Count==0)return null;
            var mesh=new Mesh{name="Crowd flashes"};mesh.MarkDynamic();
            var f=new NightFlashes(mesh,2463534242u);
            for(int i=0;i<Count;i++){
                var card=cards[Mathf.FloorToInt(f.Random01()*cards.Count)%cards.Count];
                var facing=Vector3.Cross(Vector3.up,card.right).normalized;
                f.centres[i]=card.foot+card.right*(f.Random01()*card.length)+Vector3.up*(.9f+f.Random01()*.4f);f.facings[i]=facing;f.next[i]=f.Random01()*MaxInterval;
            }
            var uv=new Vector2[Count*4];var triangles=new int[Count*6];
            for(int i=0;i<Count;i++){
                uv[i*4]=new Vector2(0,0);uv[i*4+1]=new Vector2(0,1);uv[i*4+2]=new Vector2(1,1);uv[i*4+3]=new Vector2(1,0);
                int v=i*4,t=i*6;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;
            }
            f.Place(0);mesh.vertices=f.vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.bounds=new Bounds(new Vector3(0,10,0),new Vector3(170,40,130));
            var texture=Dot();var material=new Material(template){name="Crowd flashes",mainTexture=texture};material.color=new Color(1.6f,1.6f,1.5f,1);material.SetFloat("_Cull",0);
            var go=new GameObject("Crowd flashes");go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            go.AddComponent<NightLightShafts.ShaftCleanup>().Set(mesh,texture,material);flashes=f;return go;
        }
        // Disque doux (alpha radial) : un point lumineux, pas un carré.
        static Texture2D Dot()
        {
            const int S=16;var texture=new Texture2D(S,S,TextureFormat.RGBA32,false){name="Flash dot",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[S*S];
            for(int y=0;y<S;y++)for(int x=0;x<S;x++){float dx=(x+.5f)/S*2-1,dy=(y+.5f)/S*2-1;float a=Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dy*dy));pixels[y*S+x]=new Color32(255,255,255,(byte)(255*a*a));}
            texture.SetPixels32(pixels);texture.Apply(false,true);return texture;
        }
        // excitement : 0–1 (CrowdReaction.Excitement) ; plus le public est excité, plus les intervalles raccourcissent.
        public void Advance(float dt,float excitement)
        {
            if(mesh==null||dt<=0||float.IsNaN(dt))return;
            time+=dt;tick+=dt;if(tick<1f/TickRate)return;tick=0;Place(Mathf.Clamp01(excitement));
            mesh.vertices=vertices;
        }
        void Place(float excitement)
        {
            for(int i=0;i<Count;i++){
                float since=time-next[i];
                if(since>FlashSeconds){next[i]=time+Mathf.Lerp(MinInterval,MaxInterval,Random01())*Mathf.Lerp(1,.35f,excitement);since=-1;}
                float size=Size*Pulse(since);var right=Vector3.Cross(Vector3.up,facings[i]);var up=Vector3.up;
                int v=i*4;var c=centres[i];
                vertices[v]=c-right*size*.5f-up*size*.5f;vertices[v+1]=c-right*size*.5f+up*size*.5f;vertices[v+2]=c+right*size*.5f+up*size*.5f;vertices[v+3]=c+right*size*.5f-up*size*.5f;
            }
        }
    }
}
