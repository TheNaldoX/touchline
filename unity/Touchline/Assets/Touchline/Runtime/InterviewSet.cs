using System;
using System.Collections.Generic;
using Touchline.Core;
using UnityEngine;

namespace Touchline
{
    // Plateau 3D de l'interview d'avant-match, en zone mixte bord terrain : entraîneur (avatar humanoïde de PlayerView,
    // survêtement aux couleurs du club) et journaliste debout face à face à ~1 m, micro tenu dans la main droite du
    // journaliste (os Humanoid RightHand) et pointé vers la bouche de l'entraîneur ; panneau de fond en mosaïque (logos du
    // pack de l'utilisateur, sinon textes : aucun logo dans le dépôt), projecteur de plateau. Animation : pose de repos
    // debout (jambes droites, aucun clip sportif « prêt à jouer ») + respiration et léger balancement autour des pieds (racine
    // fixe : ni glissement ni rotation), bras par IK à deux os (le long du corps, micro, gestes), regard vers l'autre, hochements. Caméra TV : plan à deux, champ / contrechamp, épaule très légère.
    // Repère du terrain : x le long du terrain, z en largeur ; plateau entre la ligne de touche (34 m) et les panneaux (36,5 m).
    public sealed class InterviewSet : MonoBehaviour
    {
        public const float SetX=-4f;                 // m : entre le rond central et le banc de gauche (bancs à ±11 m)
        public const float CoachZ=35.45f;            // m : entraîneur devant le panneau
        public const float BackdropZ=36.25f;         // m : panneau de fond, devant les panneaux publicitaires (36,5 m)
        const float BackdropWidth=4.4f,BackdropHeight=2.5f; // m
        public const float PairDistance=1f;          // m : entraîneur – journaliste (distance de conversation)
        const float PairOpening=35f;                 // degrés : axe du couple ouvert vers le terrain (caméra) depuis la ligne du panneau
        const float BreathAngle=.7f,BreathSpeed=.22f,SwayRoll=.5f,SwayPitch=.35f,SwaySpeed=.11f; // degrés, Hz : respiration (buste), balancement (autour des pieds)
        const float HangReach=.96f,HangSide=.07f,HangForward=.03f; // bras au repos : part de la longueur du bras, écart du corps (m)
        const float MicAimDrop=.06f; // m : bonnette visée sous la bouche estimée (menton)
        const float LookWeight=.6f;                  // part du regard tournée vers la tête de l'autre
        const int CoachHeightCm=182,JournalistHeightCm=175;
        const float MouthBelowHead=.02f,MouthForward=.11f,HeadCentre=.1f; // m depuis l'articulation de la tête
        const float OwnMicDrop=.1f,OwnMicForward=.14f,OwnMicShare=.6f; // micro ramené sous le menton du journaliste quand il pose sa question (m, part)
        const float MicDistance=.2f,MicLength=.24f,MicHeadRadius=.032f,MicFlagSize=.065f; // m
        // Texture du panneau (px) : damier de mentions répétées, comme un mur de presse.
        const int BackdropPixelsX=512,BackdropPixelsY=288,BackdropColumns=3,BackdropRows=5;
        const float LetterHeight=.34f,LetterStroke=2.1f;   // hauteur des lettres (fraction de la case), demi-épaisseur du trait (px)
        // Plans (s, m, degrés).
        public const float EstablishEnd=1.2f;        // plan large d'ouverture
        public const float AskLength=2f;             // contrechamp sur le journaliste quand il pose sa question
        const float ShotHalfHeight=.42f,ShotHalfWidth=.5f;    // plan épaule : demi-hauteur et demi-largeur visibles autour de la tête
        const float HeadroomFraction=.4f;            // tête au-dessus du centre de l'image (fraction de la demi-hauteur)
        const float ChampTurn=.6f,CounterTurn=.35f;  // champ / contrechamp : caméra tournée de l'axe du regard vers le terrain (part de l'angle)
        public const float WideHalfHeightFrom=1.08f,WideHalfHeightTo=.95f,WideLook=.98f,WideMargin=.55f,WideAngle=10f; // plan à deux en pied : lente poussée
        const float ShakePosition=.004f,ShakeLook=.005f,ShakeSpeed=.22f; // caméra à l'épaule très légère et lente (m, m par m de distance, Hz)
        const float FocusMargin=.7f,FocusFalloff=9f;  // profondeur de champ : net jusqu'au sujet + marge, flou maximal 9 m plus loin
        // Gestes (degrés, Hz) et fondus (s).
        const float NodAngle=5f,NodSpeed=1.2f,TalkNod=2f,TalkNodSpeed=1.4f,GestureSpeed=.45f,Blend=.45f;
        const float KeyIntensity=2.2f,KeyRange=7f,KeyAngle=55f; // projecteur de plateau (URP, sans ombre)
        public const int EconomyQuality=0;           // qualité Économie : ni journaliste en 3D, ni projecteur

        sealed class Performer
        {
            public PlayerView view;public float phase;public Vector3 position;public Quaternion facing;
            public Transform[] bones;public Quaternion[] rest;
            public Transform head,chest;public readonly Transform[] upper=new Transform[2],lower=new Transform[2],hand=new Transform[2]; // 0 = droite, 1 = gauche
            public Transform upperArmR=>upper[0];public Transform wristR=>hand[0];
            public bool wrapLogged;
            public readonly Transform[,,] fingers=new Transform[2,5,3]; // [côté, doigt (pouce → auriculaire), phalange]
            public Vector3 Head=>head.position+Vector3.up*HeadCentre;
            public Vector3 Mouth=>head.position+Vector3.up*MouthBelowHead+view.transform.forward*MouthForward;
        }

        Performer coach,journalist;Transform mic;InterviewHand micHand; // main dédiée du journaliste sur le micro
        Light key;BroadcastGrade grade;
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        public float questionAt=-1,answerAt=-1,talkUntil=-1; // horloge de la scène (s) : question posée, réponse donnée, fin de la réponse
        public int Triangles{get;private set;}
        public InterviewHand Hand=>micHand;
        public int DrawCalls{get;private set;}
        public bool Lightweight=>journalist==null;

        // logos : en regard de marks (null = texte) ; micLogo : logo du diffuseur sur le cube du micro (null = code).
        public static InterviewSet Build(Transform parent,BroadcastGrade grade,string manager,Color tracksuit,Color trim,Color broadcaster,Color broadcasterInk,Color broadcasterAccent,string code,IList<string> marks,int quality,IList<Texture2D> logos=null,Texture2D micLogo=null)
        {
            var set=new GameObject("Interview set").AddComponent<InterviewSet>();set.transform.SetParent(parent,false);set.grade=grade;
            try{set.Assemble(manager,tracksuit,trim,broadcaster,broadcasterInk,broadcasterAccent,code,marks,quality,logos,micLogo);}
            catch{Destroy(set.gameObject);throw;} // pas de plateau à moitié construit
            return set;
        }
        // Positions au sol (m) : entraîneur et journaliste face à face, axe ouvert vers le terrain.
        public static Vector3 AxisToJournalist=>Quaternion.Euler(0,-PairOpening,0)*Vector3.left;
        public static Vector3 CoachSpot=>new Vector3(SetX,0,CoachZ)-AxisToJournalist*PairDistance*.5f;
        public static Vector3 JournalistSpot=>new Vector3(SetX,0,CoachZ)+AxisToJournalist*PairDistance*.5f;
        void Assemble(string manager,Color tracksuit,Color trim,Color broadcaster,Color broadcasterInk,Color broadcasterAccent,string code,IList<string> marks,int quality,IList<Texture2D> logos,Texture2D micLogo)
        {
            var set=this;
            set.BuildBackdrop(broadcaster,broadcasterInk,broadcasterAccent,marks,logos);
            // Survetement clair : sous la lumiere cle et l'exposition de retransmission, un blanc pur brule (personnage blanc sans relief).
            if(tracksuit.grayscale>.72f){float a=tracksuit.a;tracksuit*=.78f;tracksuit.a=a;}
            var coachKit=MatchKit.Plain(tracksuit);coachKit.trim=tracksuit; // haut de survêtement uni : pas de liseré de manche courte par-dessus les manches longues
            coachKit.shorts=coachKit.socks=Color.Lerp(tracksuit,Color.black,TrouserShade); // bas de survêtement plus sombre que le haut
            coachKit.printFill=coachKit.printOutline=tracksuit;coachKit.key="interview-coach-"+ColorUtility.ToHtmlStringRGB(tracksuit);
            var toJournalist=AxisToJournalist;
            set.coach=set.Cast(new PlayerData{id="coach-"+manager,name="",surname="",heightCm=CoachHeightCm,preferredFoot="Right"},coachKit,quality>EconomyQuality?CoachSpot:new Vector3(SetX,0,CoachZ),quality>EconomyQuality?toJournalist:Vector3.Slerp(toJournalist,Vector3.back,.35f),.11f);
            owned.AddRange(set.coach.view.DressCivilian(tracksuit,coachKit.shorts)); // survêtement du club : manches longues, pantalon
            if(quality>EconomyQuality){
                var jacket=MatchKit.Plain(JacketColour);jacket.trim=ShirtColour;jacket.shorts=jacket.socks=TrouserColour;jacket.printFill=jacket.printOutline=JacketColour;jacket.key="interview-journaliste";
                set.journalist=set.Cast(new PlayerData{id="interview-journaliste",name="",surname="",heightCm=JournalistHeightCm,preferredFoot="Right"},jacket,JournalistSpot,-toJournalist,.57f);
                owned.AddRange(set.journalist.view.DressCivilian(JacketColour,TrouserColour)); // veste (col et poignets de chemise : liseré), pantalon de ville
                set.key=new GameObject("Interview key light").AddComponent<Light>();set.key.transform.SetParent(set.transform,false);set.key.type=LightType.Spot;
                set.key.intensity=KeyIntensity;set.key.range=KeyRange;set.key.spotAngle=KeyAngle;set.key.color=new Color(1,.95f,.88f);set.key.shadows=LightShadows.None;
                set.key.transform.position=new Vector3(SetX+1.3f,2.6f,CoachZ-2.4f);set.key.transform.LookAt(new Vector3(SetX-.2f,1.4f,CoachZ-.3f));
            }
            set.BuildMic(broadcaster,broadcasterInk,code,micLogo);
            if(set.journalist!=null&&set.journalist.wristR!=null){set.micHand=new InterviewHand(set.transform,set.mic,MicHoldZ,set.journalist.wristR,set.journalist.view.GetComponentInChildren<SkinnedMeshRenderer>());owned.AddRange(set.micHand.Owned);}
            set.Measure();set.Pose(0);
        }

        // Avatar existant (PlayerView.Build) en pose de repos, os Humanoid trouvés par l'avatar (RightHand, etc.), racine fixe.
        Performer Cast(PlayerData data,MatchKit kit,Vector3 position,Vector3 facing,float phase)
        {
            var go=new GameObject("Interview "+data.id);go.transform.SetParent(transform,false);
            var rotation=Quaternion.LookRotation(new Vector3(facing.x,0,facing.z),Vector3.up);go.transform.SetPositionAndRotation(position,rotation);
            var view=go.AddComponent<PlayerView>();view.Build(data,0,5,kit);
            var p=new Performer{view=view,position=position,facing=rotation,phase=phase};
            var body=view.RigRoot;var animator=body.GetComponent<Animator>();if(animator==null)animator=body.gameObject.AddComponent<Animator>();
            animator.avatar=view.HumanoidAvatar();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            p.bones=body.GetComponentsInChildren<Transform>(true);p.rest=new Quaternion[p.bones.Length];for(int i=0;i<p.bones.Length;i++)p.rest[i]=p.bones[i].localRotation;
            p.head=animator.GetBoneTransform(HumanBodyBones.Head);p.chest=animator.GetBoneTransform(HumanBodyBones.Chest)??animator.GetBoneTransform(HumanBodyBones.Spine);
            p.upper[0]=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);p.lower[0]=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);p.hand[0]=animator.GetBoneTransform(HumanBodyBones.RightHand);
            p.upper[1]=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);p.lower[1]=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);p.hand[1]=animator.GetBoneTransform(HumanBodyBones.LeftHand);
            for(int side=0;side<2;side++)for(int f=0;f<5;f++)for(int j=0;j<3;j++)p.fingers[side,f,j]=animator.GetBoneTransform((side==0?HumanBodyBones.RightThumbProximal:HumanBodyBones.LeftThumbProximal)+f*3+j);
            animator.enabled=false; // seulement pour la table des os Humanoid : la pose est écrite ici
            return p;
        }

        // Panneau de fond : quad face au terrain (-z), texture de mentions en damier.
        void BuildBackdrop(Color ground,Color ink,Color accent,IList<string> marks,IList<Texture2D> logos)
        {
            var mesh=new Mesh{name="Interview backdrop"};float w=BackdropWidth*.5f;
            mesh.vertices=new[]{new Vector3(-w,0,0),new Vector3(-w,BackdropHeight,0),new Vector3(w,BackdropHeight,0),new Vector3(w,0,0)};
            mesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};mesh.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};
            mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();owned.Add(mesh);
            var texture=MarksTexture(BackdropPixelsX,BackdropPixelsY,BackdropColumns,BackdropRows,ground,ink,accent,marks,false,logos);owned.Add(texture);
            var material=PlayerView.Material(Color.white);material.mainTexture=texture;material.SetTexture("_BaseMap",texture);owned.Add(material);
            var go=new GameObject("Interview backdrop");go.transform.SetParent(transform,false);go.transform.position=new Vector3(SetX,0,BackdropZ);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // Damier de mentions (lettrage à traits de ShirtLettering, mots séparés à la main : la police n'a pas d'espace).
        // Une case dont la mention a un logo du pack (logos[i] non nul et lisible) affiche ce logo à la place du texte.
        public static Texture2D MarksTexture(int width,int height,int columns,int rows,Color ground,Color ink,Color accent,IList<string> marks,bool readable=false,IList<Texture2D> logos=null)
        {
            Texture2D LogoOf(int mark){if(logos==null||marks==null||marks.Count==0)return null;int i=mark%marks.Count;var l=i<logos.Count?logos[i]:null;return l!=null&&l.isReadable&&l.width>1?l:null;}
            var distance=new float[width*height];for(int i=0;i<distance.Length;i++)distance[i]=float.MaxValue;var owner=new int[width*height];
            float cellW=width/(float)columns,cellH=height/(float)rows;int k=0;
            for(int r=0;r<rows;r++)for(int c=0;c<columns;c++,k++){
                if(marks==null||marks.Count==0)break;if(LogoOf(k)!=null)continue;string text=ShirtLettering.Printable(marks[k%marks.Count].Replace(' ','_'));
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
            k=0;if(marks!=null&&marks.Count>0)for(int r=0;r<rows;r++)for(int c=0;c<columns;c++,k++){
                var logo=LogoOf(k);if(logo==null)continue;
                // Logo ajusté (proportions gardées) dans 80 % de la case, posé sur le fond selon sa transparence.
                float cw=width/(float)columns,ch=height/(float)rows,fit=Mathf.Min(cw*.8f/logo.width,ch*.8f/logo.height);
                int lw=Mathf.Max(1,Mathf.RoundToInt(logo.width*fit)),lh=Mathf.Max(1,Mathf.RoundToInt(logo.height*fit));
                int x0=Mathf.RoundToInt(c*cw+(cw-lw)*.5f),y0=Mathf.RoundToInt(r*ch+(ch-lh)*.5f);
                for(int y=0;y<lh;y++)for(int x=0;x<lw;x++){
                    int px=x0+x,py=y0+y;if(px<0||py<0||px>=width||py>=height)continue;
                    var src=logo.GetPixelBilinear((x+.5f)/lw,(y+.5f)/lh);int i=py*width+px;pixels[i]=Color.Lerp(pixels[i],new Color(src.r,src.g,src.b,1),src.a);
                }
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,true){name="Interview marks",wrapMode=TextureWrapMode.Clamp,anisoLevel=2};
            texture.SetPixels32(pixels);texture.Apply(true,!readable);return texture;
        }

        // Micro tenu par le journaliste (ou flottant à l'entrée du champ en qualité Économie) : bonnette, manche, cube du diffuseur.
        void BuildMic(Color broadcaster,Color ink,string code,Texture2D logo)
        {
            mic=new GameObject("Interview mic").transform;mic.SetParent(transform,false);
            var dark=PlayerView.Material(new Color(.06f,.06f,.07f));owned.Add(dark);var foam=PlayerView.Material(new Color(.12f,.12f,.13f));owned.Add(foam);
            var flagTexture=MarksTexture(128,64,1,1,broadcaster,ink,ink,new[]{string.IsNullOrEmpty(code)?"TV":code},false,logo!=null?new[]{logo}:null);owned.Add(flagTexture);
            var flag=PlayerView.Material(Color.white);flag.mainTexture=flagTexture;flag.SetTexture("_BaseMap",flagTexture);owned.Add(flag);
            void Part(PrimitiveType type,Vector3 at,Vector3 size,Material m){var go=GameObject.CreatePrimitive(type);var col=go.GetComponent<Collider>();if(col!=null)Discard(col);go.transform.SetParent(mic,false);go.transform.localPosition=at;go.transform.localScale=size;var r=go.GetComponent<Renderer>();r.sharedMaterial=m;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
            // Axe du micro : +z local, de la main vers la bonnette.
            var handle=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Discard(handle.GetComponent<Collider>());handle.transform.SetParent(mic,false);handle.transform.localRotation=Quaternion.Euler(90,0,0);
            handle.transform.localPosition=new Vector3(0,0,MicLength*.4f);handle.transform.localScale=new Vector3(.03f,MicLength*.5f,.03f);handle.GetComponent<Renderer>().sharedMaterial=dark;
            Part(PrimitiveType.Sphere,new Vector3(0,0,MicLength),Vector3.one*MicHeadRadius*2,foam);
            Part(PrimitiveType.Cube,new Vector3(0,0,MicLength*.62f),new Vector3(MicFlagSize,MicFlagSize*.8f,MicFlagSize),flag);
        }

        static void Discard(UnityEngine.Object o){if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);} // tests EditMode : pas de Destroy hors jeu
        void Measure()
        {
            int triangles=0,calls=0;
            foreach(var r in GetComponentsInChildren<Renderer>()){
                Mesh mesh=r is SkinnedMeshRenderer s?s.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;if(mesh==null)continue;
                for(int i=0;i<mesh.subMeshCount;i++)triangles+=(int)mesh.GetIndexCount(i)/3;calls+=Mathf.Max(1,Mathf.Min(mesh.subMeshCount,r.sharedMaterials.Length));
            }
            Triangles=triangles;DrawCalls=calls;Debug.Log("TL_INTERVIEW triangles="+triangles+" drawcalls="+calls+(Lightweight?" economie":""));
        }

        // Pose à l'instant t de la scène (s) : rejouable dans n'importe quel ordre (films). Clip évalué à t, puis couches procédurales.
        public void Pose(float t)
        {
            micHand?.Restore(); // main d'origine dépliée le temps des calculs de la prise
            bool asking=questionAt>=0&&t>=questionAt&&t<questionAt+AskLength&&!(answerAt>questionAt&&t>=answerAt);
            float talk=Ramp(t,answerAt,talkUntil),ask=asking?Ramp(t,questionAt,questionAt+AskLength):0;
            Animate(coach,t);Animate(journalist,t);
            if(journalist!=null){Look(coach,journalist.Head);Look(journalist,coach.Head);}
            // Entraîneur : écoute (hochement lent à la fin de la question), parle (petits hochements, main droite mesurée devant le buste).
            float listenNod=questionAt>=0&&t>questionAt+AskLength*.6f&&t<questionAt+AskLength+.8f&&!(answerAt>questionAt&&t>=answerAt)?Mathf.Sin((t-questionAt-AskLength*.6f)*NodSpeed*Mathf.PI)*NodAngle:0;
            Nod(coach,listenNod*Mathf.Clamp01(1-talk)+talk*TalkNod*Mathf.Sin(t*TalkNodSpeed*2*Mathf.PI));
            if(talk>0){
                var body=coach.view.transform;float s=Mathf.Sin(t*GestureSpeed*2*Mathf.PI),u=Mathf.Sin(t*GestureSpeed*1.3f*2*Mathf.PI+1);var shoulder=coach.upperArmR.position;
                var hand=shoulder+Vector3.down*(.34f-.03f*u)+body.forward*(.26f+.03f*s)-body.right*.06f;
                Reach(coach,0,hand,Vector3.down+body.right*.6f-body.forward*.3f,talk);
            }
            Speak(coach,talk,t); // pas d'os de mâchoire ni de forme « bouche ouverte » : mâchoire suggérée par la tête
            // Mains au repos : doigts légèrement fléchis (jamais tendus, ni écartés).
            for(int side=0;side<2;side++)Curl(coach,side,RelaxedCurl,RelaxedThumb);
            // Micro (dans la main droite du journaliste) : vers la bouche de l'entraîneur, ramené vers le journaliste quand il pose sa question.
            var coachMouth=coach.Mouth;
            if(journalist!=null){
                Nod(journalist,talk*NodAngle*.4f*Mathf.Max(0,Mathf.Sin(t*NodSpeed*Mathf.PI)));Speak(journalist,ask,t);
                var own=journalist.Mouth+Vector3.down*OwnMicDrop+journalist.view.transform.forward*OwnMicForward;var target=Vector3.Lerp(coachMouth+Vector3.down*MicAimDrop,own,ask*OwnMicShare);
                var body=journalist.view.transform;
                // Prise en poing : manche dans la paume, axe du micro le long des jointures (auriculaire → index), bonnette au-dessus du pouce,
                // micro incliné vers l'avant (MicTilt) ; poignet visé sous la prise, avant-bras presque horizontal.
                float tilt=Mathf.Lerp(MicTilt,MicTiltAsking,ask)*Mathf.Deg2Rad;var micDir=(body.forward*Mathf.Cos(tilt)+Vector3.up*Mathf.Sin(tilt)).normalized;
                var grip=target-micDir*(MicDistance+MicLength-MicHoldZ);
                Reach(journalist,0,grip-body.forward*WristToGrip+body.right*WristSide,Vector3.down+body.right*.8f-body.forward*.2f,1);
                OrientHand(journalist,0,micDir);GripPoint=Palm(journalist,0,micDir);
                Wrap(journalist,0,GripPoint,micDir);Curl(journalist,1,RelaxedCurl,RelaxedThumb);
                mic.rotation=Quaternion.LookRotation(micDir,-Palm(journalist,0,micDir,true));mic.position=GripPoint-micDir*MicHoldZ; // placé à chaque image (pas d'enfant de l'os : il est replié)
                micHand?.Attach(mic,journalist.wristR.position-journalist.lower[0].position);
            }else{ // Économie : micro seul, tenu hors champ
                var target=coachMouth+new Vector3(-.05f,-.03f,-MicDistance);mic.position=target+new Vector3(-.35f,-.25f,-.1f);mic.rotation=Quaternion.LookRotation(target-mic.position,Vector3.up);
            }
        }
        // Prise du micro : manche tenu à MicHoldZ de sa base (m, axe local +z), inclinaison au-dessus de l'horizontale (degrés).
        const float TrouserShade=.65f; // part de noir du pantalon de survêtement (haut aux couleurs du club)
        const float MicHoldZ=.045f,MicTilt=50f,MicTiltAsking=70f;
        const float WristToGrip=.07f,WristSide=.02f;   // m : poignet visé derrière et à droite de la prise (l'IK aligne l'avant-bras)
        const float HandleRadius=.015f,PalmPad=.012f,GripBack=.012f; // m : rayon du manche, épaisseur de paume, recul vers la paume depuis les jointures
        // Mains au repos : flexion par phalange (degrés : proximale, intermédiaire, distale).
        static readonly float[] RelaxedCurl={14,22,12},RelaxedThumb={6,10,6};
        const float SpeakAngle=2.2f,SyllableRate=4.6f; // mâchoire suggérée : menton abaissé (degrés) au rythme des syllabes (Hz)
        static readonly Color JacketColour=new Color(.16f,.17f,.2f),ShirtColour=new Color(.82f,.86f,.92f),TrouserColour=new Color(.1f,.1f,.12f); // tenue civile du journaliste
        public Vector3 GripPoint{get;private set;}   // centre de la prise (films : gros plan de la main)
        public bool handCloseUp;                     // films : gros plan de la main sur le micro au lieu du plan TV

        // Axe des jointures (auriculaire → index) et direction des doigts de la main d'un côté (0 = droite).
        static (Vector3 across,Vector3 along) HandAxes(Performer p,int side)
        {
            var w=p.hand[side];var index=p.fingers[side,1,0];var little=p.fingers[side,4,0];var middle=p.fingers[side,2,0];
            return ((index.position-little.position).normalized,(middle.position-w.position).normalized);
        }
        // Normale de la paume (côté intérieur de la main) : main droite = doigts × jointures, main gauche en miroir.
        static Vector3 PalmNormal(int side,Vector3 along,Vector3 across)=>Vector3.Cross(along,across).normalized*(side==0?1:-1);
        // Oriente la main pour que l'axe des jointures suive `across`, les doigts prolongeant l'avant-bras (poignet le moins cassé possible).
        static void OrientHand(Performer p,int side,Vector3 across)
        {
            var w=p.hand[side];if(w==null||p.fingers[side,1,0]==null||p.fingers[side,4,0]==null)return;
            var (a,f)=HandAxes(p,side);var forearm=(w.position-p.lower[side].position).normalized;
            var wantedAlong=Vector3.ProjectOnPlane(forearm,across);if(wantedAlong.sqrMagnitude<1e-4f)return;
            var current=Quaternion.LookRotation(Vector3.ProjectOnPlane(f,a),a);var wanted=Quaternion.LookRotation(wantedAlong.normalized,across);
            w.rotation=wanted*Quaternion.Inverse(current)*w.rotation;
        }
        // Fléchit les quatre doigts autour de l'axe des jointures, vers la paume, et le pouce vers la paume.
        static void Curl(Performer p,int side,float[] curl,float[] thumb)
        {
            if(p==null||p.hand[side]==null||p.fingers[side,1,0]==null||p.fingers[side,4,0]==null)return;
            var (a,f)=HandAxes(p,side);var n=PalmNormal(side,f,a);
            float sign=Vector3.Dot(Quaternion.AngleAxis(10,a)*f,n)>0?1:-1;
            for(int finger=1;finger<5;finger++)for(int j=0;j<3;j++){var bone=p.fingers[side,finger,j];if(bone!=null)bone.rotation=Quaternion.AngleAxis(sign*curl[j],a)*bone.rotation;}
            for(int j=0;j<3;j++){
                var bone=p.fingers[side,0,j];if(bone==null)continue;var next=j<2?p.fingers[side,0,j+1]:null;
                var dir=next!=null?next.position-bone.position:bone.position-p.fingers[side,0,j-1].position;var axis=Vector3.Cross(dir,n);if(axis.sqrMagnitude<1e-8f)continue;
                bone.rotation=Quaternion.AngleAxis(thumb[j],axis.normalized)*bone.rotation; // rotation positive autour de dir × n : dir tourne vers n
            }
        }
        // Doigts enroulés autour du manche (axe `axis` passant par `centre`) : chaque phalange visée vers le point du cercle
        // d'enroulement situé à sa longueur d'arc ; doigts côté paume, pouce en sens inverse par-dessus (cercle plus large).
        static void Wrap(Performer p,int side,Vector3 centre,Vector3 axis)
        {
            var (a,f)=HandAxes(p,side);var n=PalmNormal(side,f,a);
            for(int finger=0;finger<5;finger++){
                var chain=new Transform[3];for(int j=0;j<3;j++)chain[j]=p.fingers[side,finger,j];if(chain[0]==null||chain[1]==null||chain[2]==null)continue;
                bool thumb=finger==0;float radius=HandleRadius+(thumb?ThumbLayer:FingerHalfThickness);
                for(int j=0;j<3;j++){
                    var bone=chain[j];var child=j<2?chain[j+1].position:bone.position+(bone.position-chain[1].position).normalized*DistalLength;
                    float length=Vector3.Distance(bone.position,child);
                    var c=centre+axis*Vector3.Dot(bone.position-centre,axis);var r=bone.position-c;if(r.sqrMagnitude<1e-8f)r=-n;
                    // Sens d'enroulement : doigts partant vers l'avant de la main (f), pouce partant vers la paume (n) puis par-dessus.
                    var tangent=thumb?n:f;float sense=Vector3.Dot(Vector3.Cross(axis,r),tangent)>=0?1:-1;
                    float step=Mathf.Min(length/Mathf.Max(radius,r.magnitude),MaxWrapStep)*Mathf.Rad2Deg;
                    var next=c+Quaternion.AngleAxis(sense*step,axis)*r.normalized*radius;
                    Aim(bone,child,next,1);
                }
            }
            if(p.wrapLogged)return;p.wrapLogged=true; // contrôle des films : distance du bout des doigts à l'axe du manche
            var tip=p.fingers[side,2,2];var thumbTip=p.fingers[side,0,2];
            float D(Transform t)=>t==null?-1:Vector3.Cross(t.position-centre,axis).magnitude;
            Debug.Log("TL_GRIP majeur="+D(tip).ToString("0.000")+" pouce="+D(thumbTip).ToString("0.000")+" jointures="+D(p.fingers[side,2,0]).ToString("0.000")+" m de l'axe");
        }
        const float FingerHalfThickness=.009f,ThumbLayer=.022f,DistalLength=.022f,MaxWrapStep=1.4f; // m ; pas d'arc maximal (rad)
        // Centre de la prise : devant les jointures, côté paume, à un rayon de manche (ou la normale de la paume si `normal`).
        static Vector3 Palm(Performer p,int side,Vector3 across,bool normal=false)
        {
            var w=p.hand[side];var knuckle=p.fingers[side,2,0];if(w==null||knuckle==null)return normal?Vector3.up:w!=null?w.position:Vector3.zero;
            var f=(knuckle.position-w.position).normalized;var n=PalmNormal(side,f,across);
            return normal?n:knuckle.position+n*(HandleRadius+PalmPad)-f*GripBack;
        }
        // Parole : menton qui s'abaisse au rythme des syllabes tant que le sous-titre de la personne est affiché (weight > 0).
        static void Speak(Performer p,float weight,float t)
        {
            if(p?.head==null||weight<=0)return;float syllable=Mathf.Abs(Mathf.Sin(t*SyllableRate*Mathf.PI))*(.6f+.4f*Mathf.PerlinNoise(t*2,p.phase*10));
            Nod(p,SpeakAngle*weight*syllable);
        }
        static float Ramp(float t,float from,float to)=>from<0||t<from?0:Mathf.Clamp01(Mathf.Min((t-from)/Blend,(to-t)/Blend));
        // Pose de repos à l'instant t : racine replacée (aucun glissement ni lacet), balancement autour des pieds, respiration, bras le long du corps.
        static void Animate(Performer p,float t)
        {
            if(p==null)return;var root=p.view.transform;root.SetPositionAndRotation(p.position,p.facing);
            for(int i=0;i<p.bones.Length;i++)p.bones[i].localRotation=p.rest[i];
            var body=p.view.RigRoot;body.localPosition=Vector3.zero;float w=2*Mathf.PI,ph=p.phase*w;
            body.localRotation=Quaternion.Euler(SwayPitch*Mathf.Sin(t*SwaySpeed*w*.8f+ph),0,SwayRoll*Mathf.Sin(t*SwaySpeed*w+ph*1.7f));
            if(p.chest!=null)p.chest.rotation=Quaternion.AngleAxis(BreathAngle*Mathf.Sin(t*BreathSpeed*w+ph),root.right)*p.chest.rotation;
            for(int side=0;side<2;side++){
                if(p.upper[side]==null||p.lower[side]==null||p.hand[side]==null)continue;float sign=side==0?1:-1;
                float length=Vector3.Distance(p.upper[side].position,p.lower[side].position)+Vector3.Distance(p.lower[side].position,p.hand[side].position);
                var hand=p.upper[side].position+Vector3.down*length*HangReach+root.right*sign*HangSide+root.forward*HangForward;
                Reach(p,side,hand,-root.forward+root.right*sign*.3f,1);
            }
        }
        // Tête tournée vers celle de l'autre (part LookWeight), depuis l'orientation du corps.
        static void Look(Performer p,Vector3 other)
        {
            if(p?.head==null)return;var dir=other-p.Head;if(dir.sqrMagnitude<1e-4f)return;
            p.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(p.view.transform.forward,dir.normalized),LookWeight)*p.head.rotation;
        }
        static void Nod(Performer p,float degrees)
        {
            if(p?.head==null||Mathf.Abs(degrees)<.01f)return;p.head.rotation=Quaternion.AngleAxis(degrees,p.view.transform.right)*p.head.rotation;
        }
        // IK à deux os d'un bras (0 = droit, 1 = gauche) : main vers `hand` (ramenée à portée), coude du côté de `pole`.
        static void Reach(Performer p,int side,Vector3 hand,Vector3 pole,float weight)
        {
            var up=p.upper[side];var low=p.lower[side];var wrist=p.hand[side];
            if(up==null||low==null||wrist==null||weight<=0)return;
            var s=up.position;float a=Vector3.Distance(s,low.position),b=Vector3.Distance(low.position,wrist.position);
            var dir=hand-s;float d=Mathf.Clamp(dir.magnitude,Mathf.Abs(a-b)+.01f,(a+b)*.995f);dir=dir.sqrMagnitude>1e-6f?dir.normalized:Vector3.down;hand=s+dir*d;
            var bend=Vector3.ProjectOnPlane(pole,dir);if(bend.sqrMagnitude<1e-6f)bend=Vector3.ProjectOnPlane(Vector3.down,dir);bend.Normalize();
            float cos=Mathf.Clamp((a*a+d*d-b*b)/(2*a*d),-1,1);var elbow=s+dir*a*cos+bend*a*Mathf.Sqrt(1-cos*cos);
            Aim(up,low.position,elbow,weight);Aim(low,wrist.position,hand,weight);
        }
        static void Aim(Transform bone,Vector3 child,Vector3 target,float weight)
        {
            var from=child-bone.position;var to=target-bone.position;if(from.sqrMagnitude<1e-6f||to.sqrMagnitude<1e-6f)return;
            bone.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(from,to),weight)*bone.rotation;
        }

        // Plan de la caméra TV à l'instant t : plan à deux en pied, contrechamp (journaliste qui pose la question) ou champ (entraîneur).
        // Champ / contrechamp : caméra sur l'axe du regard du sujet, tournée vers le terrain (trois-quarts face), cadrage épaule.
        public (Vector3 position,Vector3 look) Shot(float t,Camera camera)
        {
            float tanV=Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad),aspect=Mathf.Max(.3f,camera.aspect);
            bool asking=journalist!=null&&questionAt>=0&&t>=questionAt&&t<questionAt+AskLength&&!(answerAt>questionAt&&t>=answerAt);
            Vector3 position,look;
            if(handCloseUp&&journalist!=null){ // gros plan de la main : depuis l'extérieur, côté pouce, légèrement au-dessus
                var body=journalist.view.transform;look=GripPoint+Vector3.up*CloseUpLift;position=look+(body.right*CloseUpSide-body.forward*CloseUpBack+Vector3.up*CloseUpHeight).normalized*CloseUpDistance;
                grade?.Focus(CloseUpDistance,CloseUpDistance+FocusFalloff);return (position,look);
            }
            if(t<EstablishEnd){
                float k=Mathf.SmoothStep(0,1,t/EstablishEnd);var a=coach.position;var b=journalist!=null?journalist.position:a;var mid=(a+b)*.5f;
                float halfWidth=Mathf.Abs(a.x-b.x)*.5f+WideMargin;
                float d=Mathf.Max(Mathf.Lerp(WideHalfHeightFrom,WideHalfHeightTo,k)/tanV,halfWidth/(tanV*aspect));
                look=new Vector3(mid.x,WideLook,mid.z);position=look+Quaternion.Euler(0,-WideAngle,0)*Vector3.back*d;
            }else{
                var subject=asking?journalist:coach;var head=subject.Head;float d=Distance(tanV,aspect);
                var dir=Vector3.Slerp(subject.view.transform.forward,Vector3.back,asking?CounterTurn:ChampTurn);dir.y=0;dir.Normalize();
                position=head+dir*d;position.z=Mathf.Min(position.z,BackdropZ-.1f);look=head+Vector3.down*d*tanV*HeadroomFraction;position.y=look.y+.04f;
            }
            float n=t*ShakeSpeed,dist=Vector3.Distance(position,look);
            position+=new Vector3(Noise(n,1),Noise(n,2),Noise(n,3))*ShakePosition;look+=new Vector3(Noise(n,4),Noise(n,5),0)*ShakeLook*dist;
            grade?.Focus(dist+FocusMargin,dist+FocusMargin+FocusFalloff);
            return (position,look);
        }
        const float CloseUpDistance=.42f,CloseUpLift=.05f,CloseUpSide=1f,CloseUpBack=.25f,CloseUpHeight=.35f; // m, puis direction (parts)
        static float Distance(float tanV,float aspect)=>Mathf.Max(ShotHalfHeight/tanV,ShotHalfWidth/(tanV*aspect));
        static float Noise(float t,int seed)=>(Mathf.PerlinNoise(t,seed*7.31f)-.5f)*2;

        void OnDestroy()
        {
            grade?.ResetFocus();
            foreach(var o in owned)if(o!=null)Destroy(o);
        }
    }
}
