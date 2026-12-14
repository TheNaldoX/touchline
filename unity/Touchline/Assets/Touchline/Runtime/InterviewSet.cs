using System;
using System.Collections.Generic;
using Touchline.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Touchline
{
    // Plateau 3D de l'interview d'avant-match, en zone mixte bord terrain : entraîneur (avatar humanoïde de PlayerView,
    // survêtement aux couleurs du club) face à un journaliste dont le micro porte les couleurs du diffuseur, panneau de
    // fond à motifs (textes du club, du diffuseur, de la compétition et des partenaires : aucun logo), projecteur de
    // plateau. Animation : boucles d'attente Mixamo (graphe manuel, rejouable à un instant donné) + gestes et hochements
    // procéduraux. Caméra TV : plan large, champ (entraîneur) / contrechamp (journaliste), léger tremblé à la main.
    // Repère du terrain : x le long du terrain, z en largeur ; plateau entre la ligne de touche (34 m) et les panneaux (36,5 m).
    public sealed class InterviewSet : MonoBehaviour
    {
        public const float SetX=-4f;                 // m : entre le rond central et le banc de gauche (bancs à ±11 m)
        public const float CoachZ=35.55f;            // m : entraîneur dos au panneau, face au terrain
        public const float BackdropZ=36.25f;         // m : panneau de fond, devant les panneaux publicitaires (36,5 m)
        const float BackdropWidth=4.4f,BackdropHeight=2.5f; // m
        const float JournalistGap=.9f,JournalistSide=.6f;   // m : journaliste devant l'entraîneur, à sa gauche vue de la caméra
        const float CoachFacingToCamera=.35f;        // part de l'orientation de l'entraîneur tournée vers la caméra (0 = vers le journaliste)
        const int CoachHeightCm=182,JournalistHeightCm=175;
        const float MouthBelowHead=.02f,MouthForward=.11f,HeadCentre=.1f; // m depuis l'articulation de la tête
        const float MicDistance=.2f,MicLength=.24f,MicHeadRadius=.032f,MicFlagSize=.065f; // m
        // Texture du panneau (px) : damier de mentions répétées, comme un mur de presse.
        const int BackdropPixelsX=512,BackdropPixelsY=288,BackdropColumns=3,BackdropRows=5;
        const float LetterHeight=.34f,LetterStroke=2.1f;   // hauteur des lettres (fraction de la case), demi-épaisseur du trait (px)
        // Plans (s, m, degrés).
        public const float EstablishEnd=1.2f;        // plan large d'ouverture
        public const float AskLength=2f;             // contrechamp sur le journaliste quand il pose sa question
        const float ShotHalfHeight=.42f,ShotHalfWidth=.48f;   // plan épaule : demi-hauteur et demi-largeur visibles autour de la tête
        const float HeadroomFraction=.42f;           // tête au-dessus du centre de l'image (fraction de la demi-hauteur)
        const float ChampAngle=14f;                  // caméra décalée de l'axe de l'entraîneur (trois-quarts)
        const float ShoulderBack=.4f,ShoulderSide=.32f; // contrechamp : caméra derrière l'épaule de l'entraîneur
        const float WideDistanceFrom=3.6f,WideDistanceTo=3.1f,WideHeight=1.45f; // plan large : lente poussée
        const float ShakePosition=.012f,ShakeLook=.018f,ShakeSpeed=.55f; // tremblé à la main (m, m par m de distance, Hz)
        const float FocusMargin=.7f,FocusFalloff=9f;  // profondeur de champ : net jusqu'au sujet + marge, flou maximal 9 m plus loin
        // Gestes (degrés, Hz) et fondus (s).
        const float NodAngle=7f,NodSpeed=1.6f,TalkNod=3.5f,TalkNodSpeed=3.3f,GestureSpeed=1.3f,Blend=.35f;
        const float KeyIntensity=2.2f,KeyRange=7f,KeyAngle=55f; // projecteur de plateau (URP, sans ombre)
        public const int EconomyQuality=0;           // qualité Économie : ni journaliste en 3D, ni projecteur

        sealed class Performer
        {
            public PlayerView view;public PlayableGraph graph;public AnimationClipPlayable idle;public float length,phase;
            public Transform head,upperArmR,lowerArmR,wristR,clavicleR;
            public Vector3 Head=>head.position+Vector3.up*HeadCentre;
            public Vector3 Mouth=>head.position+Vector3.up*MouthBelowHead+view.transform.forward*MouthForward;
        }

        Performer coach,journalist;Transform mic;Light key;BroadcastGrade grade;
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        public float questionAt=-1,answerAt=-1,talkUntil=-1; // horloge de la scène (s) : question posée, réponse donnée, fin de la réponse
        public int Triangles{get;private set;}
        public int DrawCalls{get;private set;}
        public bool Lightweight=>journalist==null;

        public static InterviewSet Build(Transform parent,BroadcastGrade grade,string manager,Color tracksuit,Color trim,Color broadcaster,Color broadcasterInk,Color broadcasterAccent,string code,IList<string> marks,int quality)
        {
            var set=new GameObject("Interview set").AddComponent<InterviewSet>();set.transform.SetParent(parent,false);set.grade=grade;
            try{set.Assemble(manager,tracksuit,trim,broadcaster,broadcasterInk,broadcasterAccent,code,marks,quality);}
            catch{Destroy(set.gameObject);throw;} // pas de plateau à moitié construit
            return set;
        }
        void Assemble(string manager,Color tracksuit,Color trim,Color broadcaster,Color broadcasterInk,Color broadcasterAccent,string code,IList<string> marks,int quality)
        {
            var set=this;
            set.BuildBackdrop(broadcaster,broadcasterInk,broadcasterAccent,marks);
            var coachKit=MatchKit.Plain(tracksuit);coachKit.trim=trim;coachKit.shorts=tracksuit*.7f;coachKit.socks=tracksuit*.7f;coachKit.printFill=coachKit.printOutline=tracksuit;coachKit.key="interview-coach-"+ColorUtility.ToHtmlStringRGB(tracksuit);
            set.coach=set.Cast(new PlayerData{id="coach-"+manager,name="",surname="",heightCm=CoachHeightCm,preferredFoot="Right"},coachKit,"Soccer Idle Weight Shift",new Vector3(SetX,0,CoachZ));
            if(quality>EconomyQuality){
                var suit=new Color(.16f,.17f,.2f);var jacket=MatchKit.Plain(suit);jacket.shorts=jacket.socks=new Color(.1f,.1f,.12f);jacket.printFill=jacket.printOutline=suit;
                set.journalist=set.Cast(new PlayerData{id="interview-journaliste",name="",surname="",heightCm=JournalistHeightCm,preferredFoot="Right"},jacket,"Soccer Idle",new Vector3(SetX-JournalistSide,0,CoachZ-JournalistGap));
                set.key=new GameObject("Interview key light").AddComponent<Light>();set.key.transform.SetParent(set.transform,false);set.key.type=LightType.Spot;
                set.key.intensity=KeyIntensity;set.key.range=KeyRange;set.key.spotAngle=KeyAngle;set.key.color=new Color(1,.95f,.88f);set.key.shadows=LightShadows.None;
                set.key.transform.position=new Vector3(SetX+1.3f,2.6f,CoachZ-2.4f);set.key.transform.LookAt(new Vector3(SetX-.2f,1.4f,CoachZ-.3f));
            }
            var toJournalist=new Vector3(-JournalistSide,0,-JournalistGap).normalized;
            set.coach.view.transform.rotation=Quaternion.LookRotation(Vector3.Slerp(toJournalist,Vector3.back,CoachFacingToCamera));
            if(set.journalist!=null)set.journalist.view.transform.rotation=Quaternion.LookRotation(-toJournalist);
            set.BuildMic(broadcaster,broadcasterInk,code);
            set.Measure();set.Pose(0);
        }

        Performer Cast(PlayerData data,MatchKit kit,string idleClip,Vector3 position)
        {
            var go=new GameObject("Interview "+data.id);go.transform.SetParent(transform,false);go.transform.position=position;
            var view=go.AddComponent<PlayerView>();view.Build(data,0,5,kit);
            var p=new Performer{view=view};var bones=view.RigRoot.GetComponentsInChildren<Transform>();
            Transform Bone(string n){foreach(var b in bones)if(b.name==n)return b;return null;}
            p.head=Bone("head");p.clavicleR=Bone("clavicle.R");p.upperArmR=Bone("upperarm01.R");p.lowerArmR=Bone("lowerarm01.R");p.wristR=Bone("wrist.R");
            var clip=Clip(idleClip)??Clip("Soccer Idle");
            if(clip!=null){
                var animator=view.RigRoot.gameObject.GetComponent<Animator>();if(animator==null)animator=view.RigRoot.gameObject.AddComponent<Animator>(); // pas de ?? : objet Unity
                animator.avatar=view.HumanoidAvatar();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                p.graph=PlayableGraph.Create("Interview "+data.id);p.graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output=AnimationPlayableOutput.Create(p.graph,"Body",animator);p.idle=AnimationClipPlayable.Create(p.graph,clip);p.idle.SetApplyFootIK(true);output.SetSourcePlayable(p.idle);
                p.length=Mathf.Max(.1f,clip.length);p.phase=(Mathf.Abs(data.id.GetHashCode())%97)/97f*p.length; // phase propre : pas d'attente synchronisée
            }
            return p;
        }
        static Dictionary<string,AnimationClip> clips;
        static AnimationClip Clip(string name)
        {
            if(clips==null){clips=new Dictionary<string,AnimationClip>();foreach(var c in Resources.LoadAll<AnimationClip>("Animations/Mixamo"))if(c!=null&&!c.name.StartsWith("__preview__"))clips[c.name]=c;}
            return clips.TryGetValue(name,out var clip)?clip:null;
        }

        // Panneau de fond : quad face au terrain (-z), texture de mentions en damier.
        void BuildBackdrop(Color ground,Color ink,Color accent,IList<string> marks)
        {
            var mesh=new Mesh{name="Interview backdrop"};float w=BackdropWidth*.5f;
            mesh.vertices=new[]{new Vector3(-w,0,0),new Vector3(-w,BackdropHeight,0),new Vector3(w,BackdropHeight,0),new Vector3(w,0,0)};
            mesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};mesh.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};
            mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();owned.Add(mesh);
            var texture=MarksTexture(BackdropPixelsX,BackdropPixelsY,BackdropColumns,BackdropRows,ground,ink,accent,marks);owned.Add(texture);
            var material=PlayerView.Material(Color.white);material.mainTexture=texture;material.SetTexture("_BaseMap",texture);owned.Add(material);
            var go=new GameObject("Interview backdrop");go.transform.SetParent(transform,false);go.transform.position=new Vector3(SetX,0,BackdropZ);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // Damier de mentions (lettrage à traits de ShirtLettering, mots séparés à la main : la police n'a pas d'espace).
        public static Texture2D MarksTexture(int width,int height,int columns,int rows,Color ground,Color ink,Color accent,IList<string> marks,bool readable=false)
        {
            var distance=new float[width*height];for(int i=0;i<distance.Length;i++)distance[i]=float.MaxValue;var owner=new int[width*height];
            float cellW=width/(float)columns,cellH=height/(float)rows;int k=0;
            for(int r=0;r<rows;r++)for(int c=0;c<columns;c++,k++){
                if(marks==null||marks.Count==0)break;string text=ShirtLettering.Printable(marks[k%marks.Count].Replace(' ','_'));
                var words=text.Split('_');float letter=cellH*LetterHeight,gap=letter*.45f;
                float total=0;foreach(var word in words)total+=ShirtLettering.Measure(word,ShirtLettering.Spacing)*letter;total+=gap*(words.Length-1);
                float scaleX=Mathf.Min(1,cellW*.86f/Mathf.Max(1,total));
                float x=c*cellW+(cellW-total*scaleX)*.5f,bottom=r*cellH+(cellH-letter)*.5f;
                var before=(float[])distance.Clone();
                foreach(var word in words){ShirtLettering.Trace(distance,width,height,word,x,bottom,letter,scaleX,ShirtLettering.Spacing,LetterStroke+1);x+=(ShirtLettering.Measure(word,ShirtLettering.Spacing)*letter+gap)*scaleX;}
                for(int i=0;i<distance.Length;i++)if(distance[i]<before[i])owner[i]=k;
            }
            var pixels=new Color32[width*height];
            for(int i=0;i<pixels.Length;i++){
                float coverage=1-Mathf.Clamp01(distance[i]-LetterStroke+.5f);
                int row=i/width;var bg=Color.Lerp(ground,ground*.82f,(row/(height/(float)rows))%2<1?0:1); // bandes alternées
                pixels[i]=Color.Lerp(bg,owner[i]%2==0?ink:accent,coverage);
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,true){name="Interview marks",wrapMode=TextureWrapMode.Clamp,anisoLevel=2};
            texture.SetPixels32(pixels);texture.Apply(true,!readable);return texture;
        }

        // Micro tenu par le journaliste (ou flottant à l'entrée du champ en qualité Économie) : bonnette, manche, cube du diffuseur.
        void BuildMic(Color broadcaster,Color ink,string code)
        {
            mic=new GameObject("Interview mic").transform;mic.SetParent(transform,false);
            var dark=PlayerView.Material(new Color(.06f,.06f,.07f));owned.Add(dark);var foam=PlayerView.Material(new Color(.12f,.12f,.13f));owned.Add(foam);
            var flagTexture=MarksTexture(128,64,1,1,broadcaster,ink,ink,new[]{string.IsNullOrEmpty(code)?"TV":code});owned.Add(flagTexture);
            var flag=PlayerView.Material(Color.white);flag.mainTexture=flagTexture;flag.SetTexture("_BaseMap",flagTexture);owned.Add(flag);
            void Part(PrimitiveType type,Vector3 at,Vector3 size,Material m){var go=GameObject.CreatePrimitive(type);var col=go.GetComponent<Collider>();if(col!=null)Destroy(col);go.transform.SetParent(mic,false);go.transform.localPosition=at;go.transform.localScale=size;var r=go.GetComponent<Renderer>();r.sharedMaterial=m;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
            // Axe du micro : +z local, de la main vers la bonnette.
            var handle=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(handle.GetComponent<Collider>());handle.transform.SetParent(mic,false);handle.transform.localRotation=Quaternion.Euler(90,0,0);
            handle.transform.localPosition=new Vector3(0,0,MicLength*.4f);handle.transform.localScale=new Vector3(.03f,MicLength*.5f,.03f);handle.GetComponent<Renderer>().sharedMaterial=dark;
            Part(PrimitiveType.Sphere,new Vector3(0,0,MicLength),Vector3.one*MicHeadRadius*2,foam);
            Part(PrimitiveType.Cube,new Vector3(0,0,MicLength*.62f),new Vector3(MicFlagSize,MicFlagSize*.8f,MicFlagSize),flag);
        }

        void Measure()
        {
            int triangles=0,calls=0;
            foreach(var r in GetComponentsInChildren<Renderer>()){
                Mesh mesh=r is SkinnedMeshRenderer s?s.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;if(mesh==null)continue;
                for(int i=0;i<mesh.subMeshCount;i++)triangles+=(int)mesh.GetIndexCount(i)/3;calls+=Mathf.Max(1,Mathf.Min(mesh.subMeshCount,r.sharedMaterials.Length));
            }
            Triangles=triangles;DrawCalls=calls;Debug.Log("TL_INTERVIEW triangles="+triangles+" drawcalls="+calls+(Lightweight?" economie":""));
        }

        // Pose à l'instant t de la scène (s) : rejouable dans n'importe quel ordre (films).
        public void Pose(float t)
        {
            bool asking=questionAt>=0&&t>=questionAt&&t<questionAt+AskLength&&!(answerAt>questionAt&&t>=answerAt);
            float talk=Ramp(t,answerAt,talkUntil),ask=asking?Ramp(t,questionAt,questionAt+AskLength):0;
            Animate(coach,t);Animate(journalist,t);
            // Entraîneur : écoute (hochement lent à la fin de la question), parle (petits hochements, geste de la main droite).
            float listenNod=questionAt>=0&&t>questionAt+AskLength*.6f&&t<questionAt+AskLength+.8f&&!(answerAt>questionAt&&t>=answerAt)?Mathf.Sin((t-questionAt-AskLength*.6f)*NodSpeed*Mathf.PI)*NodAngle:0;
            Nod(coach,listenNod*Mathf.Clamp01(1-talk)+talk*TalkNod*Mathf.Sin(t*TalkNodSpeed*2*Mathf.PI));
            if(talk>0){
                var body=coach.view.transform;float s=Mathf.Sin(t*GestureSpeed*2*Mathf.PI);var shoulder=coach.upperArmR.position;
                var elbow=shoulder+Vector3.down*.26f+body.forward*.06f+body.right*.08f;
                var hand=shoulder+Vector3.down*(.3f-.05f*s)+body.forward*(.3f+.04f*s)-body.right*.04f;
                Reach(coach,elbow,hand,talk);
            }
            // Micro : vers la bouche de l'entraîneur, ramené vers le journaliste quand il pose sa question.
            var coachMouth=coach.Mouth;
            if(journalist!=null){
                Nod(journalist,talk*NodAngle*.5f*Mathf.Max(0,Mathf.Sin(t*NodSpeed*Mathf.PI)));
                var own=journalist.Mouth;var target=Vector3.Lerp(coachMouth,own,ask*.75f);
                var from=journalist.upperArmR.position;var axis=(target-from).normalized;
                var handPos=target-axis*(MicDistance+MicLength);var body=journalist.view.transform;
                var elbowPos=from+Vector3.down*.24f+body.right*.12f+body.forward*.05f;
                Reach(journalist,elbowPos,handPos,1);
                mic.position=journalist.wristR.position+axis*.04f;mic.rotation=Quaternion.LookRotation(target-mic.position,Vector3.up);
            }else{ // Économie : micro seul, tenu hors champ
                var target=coachMouth+new Vector3(-.05f,-.03f,-MicDistance);mic.position=target+new Vector3(-.35f,-.25f,-.1f);mic.rotation=Quaternion.LookRotation(target-mic.position,Vector3.up);
            }
        }
        static float Ramp(float t,float from,float to)=>from<0||t<from?0:Mathf.Clamp01(Mathf.Min((t-from)/Blend,(to-t)/Blend));
        static void Animate(Performer p,float t)
        {
            if(p==null||!p.graph.IsValid())return;
            p.idle.SetTime((t+p.phase)%p.length);p.graph.Evaluate(0);
        }
        static void Nod(Performer p,float degrees)
        {
            if(p?.head==null||Mathf.Abs(degrees)<.01f)return;p.head.rotation=Quaternion.AngleAxis(degrees,p.view.transform.right)*p.head.rotation;
        }
        // Bras droit vers un coude et une main visés (orientation de chaque os seulement, longueurs inchangées).
        static void Reach(Performer p,Vector3 elbow,Vector3 hand,float weight)
        {
            if(p.upperArmR==null||p.lowerArmR==null||p.wristR==null||weight<=0)return;
            Aim(p.upperArmR,p.lowerArmR.position,elbow,weight);Aim(p.lowerArmR,p.wristR.position,hand,weight);
        }
        static void Aim(Transform bone,Vector3 child,Vector3 target,float weight)
        {
            var from=child-bone.position;var to=target-bone.position;if(from.sqrMagnitude<1e-6f||to.sqrMagnitude<1e-6f)return;
            bone.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,to),weight)*bone.rotation;
        }

        // Plan de la caméra TV à l'instant t : large, contrechamp (journaliste qui pose la question) ou champ (entraîneur).
        public (Vector3 position,Vector3 look) Shot(float t,Camera camera)
        {
            float tanV=Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad),aspect=Mathf.Max(.3f,camera.aspect);
            bool asking=journalist!=null&&questionAt>=0&&t>=questionAt&&t<questionAt+AskLength&&!(answerAt>questionAt&&t>=answerAt);
            Vector3 position,look;
            if(t<EstablishEnd){
                float k=Mathf.SmoothStep(0,1,t/EstablishEnd);var mid=(coach.Head+(journalist!=null?journalist.Head:coach.Head))*.5f;
                float d=Mathf.Lerp(WideDistanceFrom,WideDistanceTo,k)/Mathf.Min(1,aspect); // portrait : plus de recul pour garder les deux
                position=new Vector3(SetX+.9f,WideHeight,mid.z-d);look=new Vector3(mid.x,mid.y-.35f,mid.z);
            }else if(asking){
                var subject=journalist.Head;var shoulder=coach.Head+coach.view.transform.right*-ShoulderSide-coach.view.transform.forward*ShoulderBack;
                float d=Mathf.Max(Vector3.Distance(subject,shoulder),Distance(tanV,aspect));var dir=(subject-shoulder).normalized;
                position=subject-dir*d;position.z=Mathf.Min(position.z,BackdropZ-.08f);look=subject+Vector3.down*d*tanV*HeadroomFraction;
            }else{
                var subject=coach.Head;float d=Distance(tanV,aspect);var dir=Quaternion.Euler(0,-ChampAngle,0)*Vector3.forward;
                position=subject-dir*d;look=subject+Vector3.down*d*tanV*HeadroomFraction;position.y=look.y+.04f;
            }
            float n=t*ShakeSpeed,dist=Vector3.Distance(position,look);
            position+=new Vector3(Noise(n,1),Noise(n,2),Noise(n,3))*ShakePosition;look+=new Vector3(Noise(n,4),Noise(n,5),0)*ShakeLook*dist;
            grade?.Focus(dist+FocusMargin,dist+FocusMargin+FocusFalloff);
            return (position,look);
        }
        static float Distance(float tanV,float aspect)=>Mathf.Max(ShotHalfHeight/tanV,ShotHalfWidth/(tanV*aspect));
        static float Noise(float t,int seed)=>(Mathf.PerlinNoise(t,seed*7.31f)-.5f)*2;

        void OnDestroy()
        {
            grade?.ResetFocus();
            foreach(var p in new[]{coach,journalist})if(p!=null&&p.graph.IsValid())p.graph.Destroy();
            foreach(var o in owned)if(o!=null)Destroy(o);
        }
    }
}
