using System.Collections.Generic;
using UnityEngine;

namespace Touchline
{
    // Main droite du journaliste sur le micro : la main du corps MPFB n'a pas de doigts séparés (moufle grossière), elle est donc
    // repliée dans le poignet (os RightHand mis à l'échelle quasi nulle) et remplacée par une main simple dédiée : quatre doigts
    // de trois phalanges enroulés autour du manche avec une courbure propre à chaque phalange, pouce opposé par-dessus l'index,
    // paume et poignet raccordés à l'avant-bras à chaque image. Peau = matière de peau du journaliste (texel pris sur sa main).
    // Repère du micro : +z le long du manche (vers la bonnette), +y côté paume, doigts partant vers +x (InterviewSet.BuildMic).
    public sealed class InterviewHand
    {
        const float HandleRadius=.015f;                // m : rayon du manche (InterviewSet)
        const int Sides=10,Rings=3;                    // finesse des phalanges
        const float CollapsedScale=.001f;              // échelle de l'os de la main d'origine (cachée dans le poignet)
        // Articulations d'un doigt autour du manche : angle depuis +y vers +x (degrés) et distance à l'axe (m),
        // jointure → interphalangienne proximale → distale → bout. Phalanges : ~44, ~31, ~24 mm (index).
        static readonly float[] JointAngle={-10,80,150,205};
        static readonly float[] JointRadius={.034f,.028f,.027f,.026f};
        // Doigts (index → auriculaire) : position le long du manche (m, depuis le centre de la prise), épaisseur (m), longueur relative.
        static readonly float[] FingerZ={.024f,.004f,-.015f,-.032f},FingerRadius={.0092f,.0096f,.009f,.0078f},FingerScale={1,1.04f,.97f,.84f};
        // Pouce : base sur la paume côté index, puis par-dessus l'index autour du manche (m, repère du micro centré sur la prise).
        static readonly Vector3[] Thumb={new Vector3(-.036f,.03f,.03f),new Vector3(-.031f,.002f,.037f),new Vector3(-.012f,-.022f,.037f),new Vector3(.008f,-.028f,.034f)};
        const float ThumbRadius=.0105f;
        static readonly Vector3 Knuckles=new Vector3(-.004f,.032f,-.004f); // m : milieu des jointures (raccord de la paume)
        const float PalmWidth=.08f,PalmThickness=.03f,WristRadius=.025f,WristLength=.05f; // m

        readonly Transform fingers,palm,wrist,bone;readonly Vector3 boneScale;readonly float holdZ;
        public readonly List<Object> Owned=new List<Object>();
        public int Triangles{get;private set;}
        public float PalmLength{get;private set;}    // m : du poignet aux jointures (dernière image)
        public float HiddenScale=>bone!=null&&boneScale.x>0?bone.localScale.x/boneScale.x:1;

        // mic : micro (repère ci-dessus) ; holdZ : centre de la prise sur l'axe du micro (m) ; hand : os RightHand du journaliste.
        public InterviewHand(Transform parent,Transform mic,float holdZ,Transform hand,SkinnedMeshRenderer body)
        {
            this.holdZ=holdZ;bone=hand;boneScale=hand.localScale;
            var material=body!=null&&body.sharedMaterials.Length>0?body.sharedMaterials[0]:PlayerView.Material(new Color(.62f,.45f,.36f));
            var uv=SkinTexel(body,hand);
            var v=new List<Vector3>();var t=new List<int>();
            for(int f=0;f<4;f++){
                var joints=new Vector3[4];
                for(int j=0;j<4;j++){float a=JointAngle[j]*Mathf.Deg2Rad,r=HandleRadius+(JointRadius[j]-HandleRadius)*(j==0?1:FingerScale[f]);joints[j]=new Vector3(Mathf.Sin(a)*r,Mathf.Cos(a)*r,FingerZ[f]+holdZ);}
                // Auriculaire plus court : bout ramené vers la phalange précédente.
                joints[3]=joints[2]+(joints[3]-joints[2])*FingerScale[f];
                for(int j=0;j<3;j++)Capsule(v,t,joints[j],joints[j+1],FingerRadius[f]*(1-.08f*j));
            }
            for(int j=0;j<3;j++)Capsule(v,t,Thumb[j]+Vector3.forward*holdZ,Thumb[j+1]+Vector3.forward*holdZ,ThumbRadius*(j==0?1.25f:1-.06f*j));
            fingers=Part("Interview hand fingers",mic,Build("Interview hand fingers",v,t,uv),material);
            v.Clear();t.Clear();Box(v,t);palm=Part("Interview hand palm",parent,Build("Interview hand palm",v,t,uv),material);
            v.Clear();t.Clear();Capsule(v,t,new Vector3(0,0,-.25f),new Vector3(0,0,.25f),.25f);wrist=Part("Interview hand wrist",parent,Build("Interview hand wrist",v,t,uv),material);
        }
        Transform Part(string name,Transform parent,Mesh mesh,Material material)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Triangles+=mesh.triangles.Length/3;return go.transform;
        }
        Mesh Build(string name,List<Vector3> v,List<int> t,Vector2 uv)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(v);var uvs=new Vector2[v.Count];for(int i=0;i<uvs.Length;i++)uvs[i]=uv;mesh.uv=uvs;
            mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();Owned.Add(mesh);return mesh;
        }

        // Os d'origine remis à l'échelle avant les calculs de la pose (les doigts d'origine servent à orienter la prise).
        public void Restore(){if(bone!=null)bone.localScale=boneScale;}
        // Après la pose : main d'origine repliée dans le poignet, paume et poignet tendus de l'avant-bras aux jointures.
        public void Attach(Transform mic,Vector3 forearm)
        {
            if(bone==null)return;var w=bone.position;
            // La main se place du côté du poignet réel (miroir si l'avant-bras arrive de l'autre côté du manche).
            var local=mic.InverseTransformPoint(w);fingers.localScale=new Vector3(local.x<=0?1:-1,local.y>=0?1:-1,1);
            var k=mic.TransformPoint(Vector3.Scale(Knuckles+Vector3.forward*holdZ,fingers.localScale));var along=k-w;float length=along.magnitude;PalmLength=length;
            if(length>1e-4f){
                var up=mic.TransformDirection(Vector3.Scale(Vector3.up,fingers.localScale));
                palm.SetPositionAndRotation((w+k)*.5f,Quaternion.LookRotation(along/length,up));palm.localScale=new Vector3(PalmWidth,PalmThickness,length+.012f);
            }
            var dir=forearm.sqrMagnitude>1e-6f?forearm.normalized:(length>1e-4f?along/length:Vector3.forward);
            wrist.SetPositionAndRotation(w-dir*WristLength*.25f,Quaternion.LookRotation(dir,Vector3.up));wrist.localScale=new Vector3(WristRadius*4,WristRadius*3.2f,WristLength); // capsule unité : ±0,25 en largeur, ±0,5 en longueur
            bone.localScale=boneScale*CollapsedScale;
        }

        // Texel de peau de la main d'origine : UV du sommet le plus central parmi ceux portés par l'os de la main.
        static Vector2 SkinTexel(SkinnedMeshRenderer body,Transform hand)
        {
            var mesh=body!=null?body.sharedMesh:null;if(mesh==null)return new Vector2(.5f,.5f);
            int index=System.Array.IndexOf(body.bones,hand);var weights=mesh.boneWeights;var uv=mesh.uv;if(index<0||weights.Length!=uv.Length||uv.Length==0)return new Vector2(.5f,.5f);
            var picked=new List<Vector2>();for(int i=0;i<weights.Length;i++)if(weights[i].boneIndex0==index&&weights[i].weight0>.8f)picked.Add(uv[i]);
            if(picked.Count==0)return uv[0];var mean=Vector2.zero;foreach(var p in picked)mean+=p;mean/=picked.Count;
            var best=picked[0];foreach(var p in picked)if((p-mean).sqrMagnitude<(best-mean).sqrMagnitude)best=p;return best;
        }
        // Capsule (phalange) de a à b, rayon r.
        static void Capsule(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,float r)
        {
            var axis=b-a;if(axis.sqrMagnitude<1e-10f)axis=Vector3.forward*1e-4f;var n=axis.normalized;
            var u=Vector3.Cross(n,Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right).normalized;var w=Vector3.Cross(n,u);
            int first=v.Count,rows=2*Rings+2;
            for(int i=0;i<rows;i++){
                bool start=i<=Rings;float phi=start?-Mathf.PI*.5f+i*Mathf.PI*.5f/Rings:(i-Rings-1)*Mathf.PI*.5f/Rings;var c=start?a:b;
                for(int s=0;s<Sides;s++){float ang=2*Mathf.PI*s/Sides;v.Add(c+n*r*Mathf.Sin(phi)+(u*Mathf.Cos(ang)+w*Mathf.Sin(ang))*r*Mathf.Cos(phi));}
            }
            for(int i=0;i<rows-1;i++)for(int s=0;s<Sides;s++){int p=first+i*Sides+s,q=first+i*Sides+(s+1)%Sides;t.AddRange(new[]{p,q+Sides,p+Sides,p,q,q+Sides});}
        }
        // Paume : boîte aux arêtes arrondies (superellipsoïde) dans le cube unité centré.
        static void Box(List<Vector3> v,List<int> t)
        {
            const int Lat=8,Lon=12;const float Exponent=.45f; // plus petit : plus carré
            int first=v.Count;
            for(int i=0;i<=Lat;i++){float th=-Mathf.PI*.5f+Mathf.PI*i/Lat;
                for(int j=0;j<Lon;j++){float ph=2*Mathf.PI*j/Lon;
                    float ct=Pow(Mathf.Cos(th)),st=Pow(Mathf.Sin(th)),cp=Pow(Mathf.Cos(ph)),sp=Pow(Mathf.Sin(ph));
                    v.Add(new Vector3(ct*cp,ct*sp,st)*.5f);}}
            for(int i=0;i<Lat;i++)for(int j=0;j<Lon;j++){int p=first+i*Lon+j,q=first+i*Lon+(j+1)%Lon;t.AddRange(new[]{p,q+Lon,p+Lon,p,q,q+Lon});}
            float Pow(float x)=>Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),Exponent);
        }
    }
}
