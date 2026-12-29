using System;
using System.Collections.Generic;
using Touchline.Core;
using UnityEngine;

namespace Touchline
{
    // Apparence du joueur : carrure (taille/poids de la base), peau, visage, coiffure, barbe et
    // crampons choisis par Core/PlayerLook (graine = identifiant du joueur). Les variantes sont
    // des formes de mélange MakeHuman (Resources/Models/footballer-shapes.json, généré par
    // tools/Blender/make_player_variants.py) : le squelette et les poids de peau ne changent
    // pas, donc l'avatar Humanoid et les animations Mixamo restent identiques. Trois niveaux de
    // détail partagés (footballer, -lod1, -lod2) sont choisis selon la taille à l'écran.
    [Serializable] public class HairStyleSource{public string name;public float[] position,normal,uv;public int[] index;}
    [Serializable] public class HairStyleFile{public string source;public HairStyleSource[] styles;}
    public sealed partial class PlayerView
    {
        [Serializable] class ShapeSet { public string name; public int[] index; public int[] delta; }
        [Serializable] class ShapeSource { public float quantum; public int vertexCount; public ShapeSet[] shapes; public HumanPart beard; }
        [Serializable] class LodSource { public HumanPart[] parts; public int[] source; }

        const int HairMaterialIndex=7;
        public const int LodLevels=3;
        static readonly string[] LodResources={"Models/footballer","Models/footballer-lod1","Models/footballer-lod2"};
        // Part de la hauteur d'écran occupée par le joueur au-dessus de laquelle on garde un niveau plus détaillé.
        const float Lod0ScreenShare=.30f,Lod1ScreenShare=.10f;
        const float LodHysteresis=1.2f;      // marge avant de revenir au niveau plus détaillé (pas de clignotement)
        const float EconomyLodFactor=1.7f;   // Économie : passe plus tôt aux niveaux simplifiés
        const float PrintLodLift=.004f;      // m : flocage décollé un peu plus du tissu simplifié (par niveau)
        const float BeardLodSink=.004f;      // m : barbe cachée plus profond sous la peau simplifiée (par niveau), rendue par sa forme
        public static readonly List<Camera> LodCameras=new List<Camera>(); // caméras qui décident du niveau (vide : Camera.main)
        public static int ForcedLod=-1;      // >= 0 : niveau imposé (tests, mesures)
        public static bool EconomyLod;       // réglage « Économie » (RenderBudget)
        public int LodLevel {get;private set;}

        static Mesh[] lodMeshes;static string[] shapeNames;static readonly int[] lodTriangles=new int[LodLevels];
        static Texture2D[] skinTextures;static Texture2D eyeTexture,hairTexture;
        PlayerLook look;float[] shapeWeights;SkinnedMeshRenderer bodyRenderer;

        static readonly string[] BodyShapes={"Mince","Lourd","Muscle"};
        static readonly string[] FeatureShapes={"Visage A","Visage B","Visage C"};
        static readonly string[] FaceShapeNames={"Visage carre","Visage rond","Visage ovale","Machoire","Menton","Nez large","Nez busque","Nez court"};
        static readonly string[] HairStyleNames={null,"Coiffure Ras","Coiffure Volume","Coiffure Houppe","Coiffure Crete","Coiffure Afro","Coiffure Degrade","Coiffure Plaque","Coiffure Boucle","Coiffure Long"};
        static readonly string[] BeardNames={null,"Barbe courte","Barbe"};

        static uint AppearanceIdentity(string id){uint hash=2166136261;foreach(char c in id??"player")hash=unchecked((hash^c)*16777619);return hash;}
        public static int TrianglesAt(int level)=>lodTriangles[Mathf.Clamp(level,0,LodLevels-1)];
        public int Triangles=>bodyRenderer==null?0:TrianglesAt(LodLevel);
        public PlayerLook Look=>look;

        // Les trois maillages partagés (construits une fois pour tous les joueurs).
        Mesh SharedMesh(int level)
        {
            if(lodMeshes==null||lodMeshes[0]==null){
                lodMeshes=new Mesh[LodLevels];
                var shapes=JsonUtility.FromJson<ShapeSource>(Resources.Load<TextAsset>("Models/footballer-shapes")?.text??"{}");
                var lods=new LodSource[LodLevels];
                for(int i=1;i<LodLevels;i++){var text=Resources.Load<TextAsset>(LodResources[i])?.text;lods[i]=text==null?null:JsonUtility.FromJson<LodSource>(text);}
                // Déplacements denses du modèle détaillé (et de la barbe) par forme, reportés sur chaque niveau.
                int total=shapes.vertexCount,beardCount=shapes.beard?.position==null?0:shapes.beard.position.Length/3;
                var dense=new List<Vector3[]>();var names=new List<string>();
                if(shapes.shapes!=null&&total==VertexCount(source.parts))foreach(var s in shapes.shapes){
                    var d=new Vector3[total+beardCount];
                    for(int k=0;k<s.index.Length;k++)d[s.index[k]]=new Vector3(s.delta[k*3],s.delta[k*3+1],s.delta[k*3+2])*shapes.quantum;
                    dense.Add(d);names.Add(s.name);
                }else beardCount=0;
                shapeNames=names.ToArray();
                for(int lod=0;lod<LodLevels;lod++){
                    var parts=lod==0?source.parts:lods[lod]?.parts;var map=lod==0?null:lods[lod]?.source;
                    if(parts==null||parts.Length==0){lodMeshes[lod]=lodMeshes[lod-1];lodTriangles[lod]=lodTriangles[lod-1];continue;}
                    lodMeshes[lod]=BuildGeometry(parts,map,lod,beardCount>0&&lod<LodLevels-1?shapes.beard:null,dense,total);
                    int tris=0;for(int s=0;s<lodMeshes[lod].subMeshCount;s++)tris+=(int)lodMeshes[lod].GetIndexCount(s)/3;
                    lodTriangles[lod]=tris+2*(int)(lod<=BootDetailMaxLod?FootballBootMesh.Detailed:FootballBootMesh.Shared).GetIndexCount(0)/3;
                }
            }
            return lodMeshes[Mathf.Clamp(level,0,LodLevels-1)];
        }
        static int VertexCount(HumanPart[] parts){int n=0;foreach(var p in parts)n+=p.position.Length/3;return n;}

        void ApplyAppearance(Material[] materials,PlayerData data)
        {
            if(skinTextures==null){
                skinTextures=new[]{Resources.Load<Texture2D>("Models/skin-light"),Resources.Load<Texture2D>("Models/skin-medium"),Resources.Load<Texture2D>("Models/skin-dark")};
                eyeTexture=Resources.Load<Texture2D>("Models/eyes-brown");
                hairTexture=Resources.Load<Texture2D>("Models/hair-short");
            }
            // Variantes génériques et stables : pas des scans ni des ressemblances des joueurs réels.
            look=PlayerLook.For(data.id,data.heightCm,data.weightKg);
            var texture=skinTextures[look.skinTone/2];
            if(texture!=null){materials[0].mainTexture=texture;materials[0].color=look.skinTone%2==0?Color.white:new Color(SkinShadeVariant,SkinShadeVariant,SkinShadeVariant,1);materials[0].SetFloat("_Smoothness",SkinSmoothness);}
            materials[6].mainTexture=eyeTexture;materials[6].SetFloat("_Smoothness",.52f);
            var hair=materials[7];hair.mainTexture=hairTexture;hair.color=HairShades[look.hairShade];hair.SetFloat("_Smoothness",HairSmoothness);
            hair.SetFloat("_AlphaClip",1);hair.SetFloat("_Cutoff",.42f);hair.SetFloat("_Cull",0);hair.EnableKeyword("_ALPHATEST_ON");hair.SetOverrideTag("RenderType","TransparentCutout");hair.renderQueue=2450;
            materials[5].color=Color.white;materials[5].mainTexture=BootPalette(look.bootShade);materials[5].SetFloat("_Smoothness",.6f); // chaussures vernies ; teintes (tige, semelle, bout, lacets) lues dans la palette
            shapeWeights=new float[shapeNames?.Length??0];
            for(int i=0;i<BodyShapes.Length;i++)SetShape(BodyShapes[i],i==0?look.slim:i==1?look.heavy:look.muscle);
            for(int i=0;i<FeatureShapes.Length;i++)SetShape(FeatureShapes[i],look.features[i]);
            for(int i=0;i<FaceShapeNames.Length;i++)SetShape(FaceShapeNames[i],look.face[i]);
            if(HairStyleNames[look.hairStyle]!=null)SetShape(HairStyleNames[look.hairStyle],1);
            ApplyHairStyle(materials[7]);
            if(BeardNames[look.beard]!=null)SetShape(BeardNames[look.beard],1);
            ApplyShapeWeights();
        }
        void SetShape(string name,float weight){int i=Array.IndexOf(shapeNames,name);if(i>=0)shapeWeights[i]=weight;}
        // Visage inutile au niveau le plus simple (quelques pixels) : moins de formes à calculer.
        void ApplyShapeWeights()
        {
            if(bodyRenderer==null||shapeWeights==null)return;var mesh=bodyRenderer.sharedMesh;if(mesh==null)return;
            for(int i=0;i<shapeWeights.Length&&i<mesh.blendShapeCount;i++){
                bool facial=Array.IndexOf(FaceShapeNames,shapeNames[i])>=0||Array.IndexOf(FeatureShapes,shapeNames[i])>=0;
                float weight=shapeWeights[i];
                // Vraie coiffure affichee : la coque d'origine rentre dans le crane et sa deformation de style est inutile ; au loin, l'inverse.
                if(hasHairStyle){if(i==hiddenHairShape)weight=HairStyleShown?1:0;else if(i==replacedHairShape)weight=HairStyleShown?0:1;}
                bodyRenderer.SetBlendShapeWeight(i,facial&&LodLevel==LodLevels-1?0:weight*100);
            }
        }
        const float SkinShadeVariant=.9f;  // seconde nuance de chaque texture de peau (multiplicateur)
        const float SkinSmoothness=.36f,HairSmoothness=.3f; // cheveux mats : a .58 la coque brillait comme un casque en plan proche
        // Couleurs de cheveux (indices de PlayerLook.hairShade) : noir -> blond clair.
        static readonly Color[] HairShades={
            new Color(.035f,.03f,.028f),new Color(.11f,.075f,.05f),new Color(.24f,.15f,.085f),new Color(.40f,.28f,.16f),
            new Color(.60f,.46f,.28f),new Color(.78f,.64f,.40f),new Color(.52f,.24f,.10f),new Color(.88f,.84f,.72f)};
        // Crampons (indices de PlayerLook.bootShade) : noir, blanc, puis couleurs vives.
        static readonly Color[] BootShades={
            new Color(.045f,.055f,.065f),new Color(.045f,.055f,.065f),new Color(.045f,.055f,.065f),new Color(.92f,.93f,.94f),new Color(.92f,.93f,.94f),
            new Color(.98f,.42f,.08f),new Color(.80f,.95f,.15f),new Color(.10f,.40f,.95f),new Color(.88f,.10f,.14f),new Color(.95f,.40f,.65f),new Color(.80f,.68f,.30f),new Color(.12f,.85f,.80f)};

        // ---- Vraies coiffures (MakeHuman, CC0 ; tools/MakeHuman/convert_hair.py) ----
        // Maillage rigide lie a l'os de la tete, a la place de la coque d'origine deformee, pour cinq styles. Affiche aux niveaux
        // de detail 0 et 1 ; au niveau 2 (plan large) la coque deformee d'origine suffit et ne coute rien de plus.
        // Style de PlayerLook (0-9) -> coiffure MakeHuman ; null : coque d'origine (court, ras, crete, degrade, plaque).
        static readonly string[] HairStyleMeshes={null,null,"short02","short03",null,"afro01",null,null,"short01","ponytail01"};
        public const string HiddenHairShape="Coiffure Masquee";
        const int HairStyleMaxLod=1;
        const float HairStyleSmoothness=.3f;   // cheveux mats, comme la coque
        const float HairStyleTint=2f;          // les textures converties ont une luminance moyenne de .5 : la teinte du joueur est doublee
        static System.Collections.Generic.Dictionary<string,Mesh> hairStyleMeshes;static System.Collections.Generic.Dictionary<string,Texture2D> hairStyleTextures;
        MeshRenderer hairStyleRenderer;Material hairStyleMaterial;int hiddenHairShape=-1,replacedHairShape=-1;bool hasHairStyle;
        static Mesh noHairStyle;static Mesh NoHairStyle{get{if(noHairStyle==null)noHairStyle=new Mesh{name="No hair style"};return noHairStyle;}}
        public bool HairStyleShown=>hairStyleRenderer!=null&&hairStyleRenderer.enabled;
        public string HairStyleMesh=>hasHairStyle?hairStyleRenderer.GetComponent<MeshFilter>().sharedMesh.name:null;
        public static Mesh HairStyleGeometry(string name)
        {
            if(hairStyleMeshes==null){
                hairStyleMeshes=new System.Collections.Generic.Dictionary<string,Mesh>();hairStyleTextures=new System.Collections.Generic.Dictionary<string,Texture2D>();
                var text=Resources.Load<TextAsset>("Models/hair-styles")?.text;var file=text==null?null:JsonUtility.FromJson<HairStyleFile>(text);
                if(source==null)source=JsonUtility.FromJson<HumanSource>(Resources.Load<TextAsset>("Models/footballer").text);
                Vector3 head=Vector3.zero;foreach(var b in source.bones)if(b.name=="head")head=Vector(b.head);
                if(file?.styles!=null)foreach(var style in file.styles){
                    int count=style.position.Length/3;var vertices=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];
                    for(int i=0;i<count;i++){vertices[i]=new Vector3(style.position[i*3],style.position[i*3+1],style.position[i*3+2])-head;normals[i]=new Vector3(style.normal[i*3],style.normal[i*3+1],style.normal[i*3+2]);uv[i]=new Vector2(style.uv[i*2],style.uv[i*2+1]);}
                    var mesh=new Mesh{name=style.name};mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=style.index;mesh.RecalculateBounds();hairStyleMeshes[style.name]=mesh;
                    hairStyleTextures[style.name]=Resources.Load<Texture2D>("Models/hair-style-"+style.name);
                }
            }
            return name!=null&&hairStyleMeshes.TryGetValue(name,out var found)?found:null;
        }
        // Pose (ou retire) la vraie coiffure du joueur ; hairMaterial est la matiere de la coque, dont on reprend les reglages de decoupe.
        // L'objet « Hair style » est cree une fois pour chaque joueur et jamais detruit (un changement de joueur ne retire aucun
        // Transform : le ralenti des buts garde ceux du joueur en memoire) ; sans vraie coiffure il reste vide et masque.
        void ApplyHairStyle(Material hairMaterial)
        {
            if(!bones.TryGetValue("head",out var head))return;
            if(hairStyleRenderer==null){
                var go=new GameObject("Hair style");go.transform.SetParent(head,false);go.AddComponent<MeshFilter>();hairStyleRenderer=go.AddComponent<MeshRenderer>();
                hairStyleMaterial=new Material(hairMaterial);hairStyleRenderer.sharedMaterial=hairStyleMaterial;hairStyleRenderer.enabled=false;
            }
            string wanted=HairStyleMeshes[Mathf.Clamp(look.hairStyle,0,HairStyleMeshes.Length-1)];var mesh=HairStyleGeometry(wanted);
            hiddenHairShape=shapeNames==null?-1:Array.IndexOf(shapeNames,HiddenHairShape);replacedHairShape=shapeNames==null?-1:Array.IndexOf(shapeNames,HairStyleNames[look.hairStyle]);
            Texture2D texture=null;if(mesh!=null)hairStyleTextures.TryGetValue(wanted,out texture);
            hasHairStyle=mesh!=null&&texture!=null&&hiddenHairShape>=0;
            hairStyleRenderer.GetComponent<MeshFilter>().sharedMesh=hasHairStyle?mesh:NoHairStyle; // jamais nul : des outils lisent les sommets de tous les maillages du joueur
            if(hasHairStyle){
                hairStyleMaterial.CopyPropertiesFromMaterial(hairMaterial);hairStyleMaterial.mainTexture=texture;hairStyleMaterial.SetFloat("_Smoothness",HairStyleSmoothness);
                var tint=HairShades[look.hairShade]*HairStyleTint;hairStyleMaterial.color=new Color(Mathf.Min(1,tint.r),Mathf.Min(1,tint.g),Mathf.Min(1,tint.b),1);
            }
            ShowHairStyle();
        }
        void ShowHairStyle(){if(hairStyleRenderer==null)return;bool show=hasHairStyle&&LodLevel<=HairStyleMaxLod;if(hairStyleRenderer.enabled!=show)hairStyleRenderer.enabled=show;}

        // Chaussure detaillee (FootballBootMesh.Detailed) affichee aux niveaux 0 et 1 ; au loin le chausson simple suffit.
        // L'objet « Football boot » garde le chausson simple : volume de contact des appuis, jamais remplace.
        const int BootDetailMaxLod=1;
        static readonly Texture2D[] bootPalettes=new Texture2D[BootShades.Length];
        readonly System.Collections.Generic.List<MeshRenderer> bootSimple=new System.Collections.Generic.List<MeshRenderer>(2),bootDetail=new System.Collections.Generic.List<MeshRenderer>(2);
        static Texture2D BootPalette(int shade){shade=Mathf.Clamp(shade,0,BootShades.Length-1);if(bootPalettes[shade]==null)bootPalettes[shade]=FootballBootMesh.PaletteTexture(BootShades[shade]);return bootPalettes[shade];}
        void AddBootDetail(Transform boot,MeshRenderer simple,Material material)
        {
            var detail=new GameObject("Boot detail");detail.transform.SetParent(boot,false);detail.AddComponent<MeshFilter>().sharedMesh=FootballBootMesh.Detailed;
            var renderer=detail.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;bootSimple.Add(simple);bootDetail.Add(renderer);ShowBootDetail();
        }
        void ShowBootDetail(){bool detailed=LodLevel<=BootDetailMaxLod;foreach(var r in bootDetail)if(r!=null&&r.enabled!=detailed)r.enabled=detailed;foreach(var r in bootSimple)if(r!=null&&r.enabled==detailed)r.enabled=!detailed;}
        public bool BootDetailShown=>bootDetail.Count>0&&bootDetail[0]!=null&&bootDetail[0].enabled;

        public static Color HairColour(string id)=>HairShades[PlayerLook.For(id,0,0).hairShade];
        public static Color BootColour(string id)=>BootShades[PlayerLook.For(id,0,0).bootShade];

        // Niveau de détail : taille du joueur à l'écran (caméra la plus favorable), avec hystérésis.
        void UpdateLod()
        {
            if(bodyRenderer==null)return;int wanted;
            if(ForcedLod>=0)wanted=Mathf.Min(ForcedLod,LodLevels-1);
            else{
                float share=0;bool seen=false;
                if(LodCameras.Count>0){foreach(var c in LodCameras)if(c!=null){share=Mathf.Max(share,ScreenShare(c));seen=true;}}
                else{var c=Camera.main;if(c!=null){share=ScreenShare(c);seen=true;}}
                if(!seen)wanted=0;
                else{
                    float factor=EconomyLod?EconomyLodFactor:1;
                    float up0=Lod0ScreenShare*factor,up1=Lod1ScreenShare*factor;
                    wanted=share>=up0?0:share>=up1?1:2;
                    // Retour vers plus de détail seulement au-delà du seuil x hystérésis.
                    if(wanted<LodLevel&&share<(wanted==0?up0:up1)*LodHysteresis)wanted=LodLevel;
                }
            }
            if(wanted==LodLevel&&bodyRenderer.sharedMesh==SharedMesh(wanted))return;
            LodLevel=wanted;bodyRenderer.sharedMesh=SharedMesh(wanted);ShowHairStyle();ApplyShapeWeights();ShowBootDetail();
        }
        // Niveau que choisirait cette caméra seule (sans hystérésis) : mesures de budget.
        public int LevelFor(Camera c){if(c==null)return 0;float share=ScreenShare(c),factor=EconomyLod?EconomyLodFactor:1;return share>=Lod0ScreenShare*factor?0:share>=Lod1ScreenShare*factor?1:2;}
        // Appels de rendu du joueur (sous-maillages non vides + crampons + gants), hors passe d'ombre.
        public int DrawCalls{get{var mesh=bodyRenderer!=null?bodyRenderer.sharedMesh:null;if(mesh==null)return 0;int n=2;for(int s=0;s<mesh.subMeshCount;s++)if(mesh.GetIndexCount(s)>0)n++;if(keeperGloves!=null&&keeperGloves.enabled)n+=2;if(HairStyleShown)n++;return n;}}
        float ScreenShare(Camera c)
        {
            if(c.orthographic)return MotionStature/Mathf.Max(.01f,2*c.orthographicSize);
            float distance=Vector3.Distance(c.transform.position,transform.position+Vector3.up*.9f);
            return MotionStature/Mathf.Max(.01f,2*distance*Mathf.Tan(c.fieldOfView*.5f*Mathf.Deg2Rad));
        }

        // Maillage d'un niveau : pièces MakeHuman, flocage du dos (dernier sous-maillage) et barbe
        // (ajoutée au sous-maillage des cheveux, cachée sous la peau tant que sa forme vaut 0).
        Mesh BuildGeometry(HumanPart[] parts,int[] sourceMap,int level,HumanPart beard,List<Vector3[]> dense,int detailedCount)
        {
            int count=0;foreach(var part in parts)count+=part.position.Length/3;
            HumanPart shirtPart=parts[0];foreach(var part in parts)if(part.material==ShirtMaterial)shirtPart=part;
            ShirtPrint.Patch(shirtPart,out var printPositions,out var printNormals,out var printUv,out var printWeights,out var printTriangles);int printStart=count;count+=printPositions.Length;
            for(int v=0;v<printPositions.Length;v++)printPositions[v]+=printNormals[v]*PrintLodLift*level;
            int beardStart=count,beardCount=beard?.position==null?0:beard.position.Length/3;count+=beardCount;
            var mesh=new Mesh{name="Footballer anatomy LOD"+level,indexFormat=count<65536?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32};
            var vertices=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];var weights=new BoneWeight[count];var indices=new int[parts.Length+1][];var origin=new int[count];int offset=0;int hairPart=-1;
            void Copy(HumanPart p,int length,int at){
                for(int v=0;v<length;v++){vertices[at+v]=new Vector3(p.position[v*3],p.position[v*3+1],p.position[v*3+2]);weights[at+v]=new BoneWeight{boneIndex0=p.skinIndex[v*4],boneIndex1=p.skinIndex[v*4+1],boneIndex2=p.skinIndex[v*4+2],boneIndex3=p.skinIndex[v*4+3],weight0=p.skinWeight[v*4],weight1=p.skinWeight[v*4+1],weight2=p.skinWeight[v*4+2],weight3=p.skinWeight[v*4+3]};
                    if(p.normal?.Length==length*3)normals[at+v]=new Vector3(p.normal[v*3],p.normal[v*3+1],p.normal[v*3+2]);if(p.uv?.Length==length*2)uv[at+v]=new Vector2(p.uv[v*2],p.uv[v*2+1]);}
            }
            for(int i=0;i<parts.Length;i++){
                var p=parts[i];int length=p.position.Length/3;Copy(p,length,offset);
                for(int v=0;v<length;v++)origin[offset+v]=sourceMap!=null&&offset+v<sourceMap.Length?sourceMap[offset+v]:offset+v;
                if(p.material==HairMaterialIndex)hairPart=i;
                indices[i]=new int[p.index.Length];for(int j=0;j<p.index.Length;j++)indices[i][j]=p.index[j]+offset;offset+=length;
            }
            // Flocage : suit le sommet de maillot le plus proche pour les formes de carrure.
            for(int v=0;v<printPositions.Length;v++){vertices[printStart+v]=printPositions[v];normals[printStart+v]=printNormals[v];uv[printStart+v]=printUv[v];weights[printStart+v]=printWeights[v];origin[printStart+v]=Nearest(vertices,origin,parts,ShirtMaterial,printPositions[v]);}
            indices[parts.Length]=new int[printTriangles.Length];for(int j=0;j<printTriangles.Length;j++)indices[parts.Length][j]=printTriangles[j]+printStart;
            if(beardCount>0&&hairPart>=0){
                Copy(beard,beardCount,beardStart);for(int v=0;v<beardCount;v++){origin[beardStart+v]=detailedCount+v;vertices[beardStart+v]-=normals[beardStart+v]*BeardLodSink*level;}
                var merged=new int[indices[hairPart].Length+beard.index.Length];indices[hairPart].CopyTo(merged,0);
                for(int j=0;j<beard.index.Length;j++)merged[indices[hairPart].Length+j]=beard.index[j]+beardStart;indices[hairPart]=merged;
            }
            var bind=new Matrix4x4[skeleton.Length];for(int i=0;i<bind.Length;i++)bind[i]=skeleton[i].worldToLocalMatrix*body.localToWorldMatrix;
            mesh.vertices=vertices;mesh.boneWeights=weights;mesh.bindposes=bind;mesh.subMeshCount=indices.Length;for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i);
            mesh.uv=uv;mesh.normals=normals;mesh.RecalculateTangents();mesh.RecalculateBounds();
            // Formes de mélange : déplacement du sommet d'origine du modèle détaillé.
            var delta=new Vector3[count];
            for(int s=0;s<dense.Count;s++){
                var d=dense[s];
                bool beardShape=Array.IndexOf(BeardNames,shapeNames[s])>=0;
                for(int v=0;v<count;v++){int k=origin[v];delta[v]=k>=0&&k<d.Length?d[k]:Vector3.zero;if(beardShape&&v>=beardStart)delta[v]+=normals[v]*BeardLodSink*level;}
                mesh.AddBlendShapeFrame(shapeNames[s],100,delta,null,null);
            }
            return mesh;
        }
        static int Nearest(Vector3[] vertices,int[] origin,HumanPart[] parts,int material,Vector3 point)
        {
            int offset=0,best=-1;float bestDistance=float.MaxValue;
            foreach(var p in parts){int length=p.position.Length/3;
                if(p.material==material)for(int v=offset;v<offset+length;v++){float d=(vertices[v]-point).sqrMagnitude;if(d<bestDistance){bestDistance=d;best=v;}}
                offset+=length;}
            return best<0?-1:origin[best];
        }
    }
}
