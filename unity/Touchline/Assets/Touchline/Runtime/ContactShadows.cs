using UnityEngine;

namespace Touchline
{
    // Ombres de contact : une tache douce sous chaque joueur et sous le ballon, qui
    // pose les silhouettes sur la pelouse même au-delà de la distance des ombres
    // temps réel (40–65 m selon la qualité). Un seul maillage de quads mis à jour à
    // chaque image (92 sommets), une matière en multiplication (modèle
    // Rendering/WearMultiply, comme l'usure du gazon) : un appel de rendu.
    public sealed class ContactShadows
    {
        public const int TextureSize=64;            // pixels, cote d'une case
        public const int Tiles=4;                   // cases par cote de la texture : Tiles*Tiles niveaux de force (case 0 = tache entiere)
        public const int Levels=Tiles*Tiles;
        public const float Height=.03f;             // m au-dessus du gazon (au-dessus des lignes à 0,025 m)
        public const float PlayerRadius=.7f;        // m, demi-largeur de la tache sous un joueur
        public const float NearPlayerRadius=.38f;   // m, la ou l'ombre temps reel est dessinee : simple assise sous le corps (la tache de 0,7 m s'ajoutait a l'ombre reelle, halo sombre autour des pieds)
        public const float NearShare=.7f;           // part de la distance d'ombre jusqu'a laquelle la tache reste petite ; elle grandit ensuite jusqu'a la fin des ombres reelles
        public const float BallRadius=.2f;          // m, sous le ballon posé
        public const float Darkness=.42f;           // assombrissement au centre de la tache (0–1)
        public const float Core=.3f;                // part du rayon pleinement sombre (tache lisible de loin)
        public const float FadeHeight=1.6f;         // m : au-delà, plus de tache sous un objet en l'air
        const float BallSpread=1.5f;                // élargissement de la tache par mètre de hauteur du ballon
        const float BallRest=.11f;                  // m : hauteur du centre du ballon posé (son rayon)

        readonly Mesh mesh;readonly Vector3[] vertices;readonly Vector2[] uv;readonly int[] levels;readonly int count;bool uvChanged;
        public Mesh Mesh=>mesh;
        public Vector3[] Vertices=>vertices;

        public ContactShadows(int casters)
        {
            count=casters;vertices=new Vector3[casters*4];
            uv=new Vector2[casters*4];levels=new int[casters];var triangles=new int[casters*6];
            for(int i=0;i<casters;i++){
                WriteLevel(i,0);
                int v=i*4,t=i*6;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;
            }
            mesh=new Mesh{name="Contact shadows"};mesh.MarkDynamic();mesh.vertices=vertices;mesh.uv=uv;uvChanged=false;mesh.triangles=triangles;
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(140,4,100)); // tout le terrain et ses abords
        }
        // Tache radiale : 1 (aucun effet en multiplication) au bord, 1 − Darkness dans le cœur.
        public static float Shade(float distanceFromCentre)=>Shade(distanceFromCentre,1);
        // Meme tache, assombrissement multiplie par share (0-1) : ombre plus pale d'un objet en l'air.
        public static float Shade(float distanceFromCentre,float share)=>1-Darkness*Mathf.Clamp01(share)*Mathf.SmoothStep(1,0,Mathf.InverseLerp(Core,1,distanceFromCentre));
        // Force de la case level : 1 (case 0) a 0 (derniere case), par pas egaux.
        public static float LevelShare(int level)=>1-Mathf.Clamp(level,0,Levels-1)/(float)(Levels-1);
        public static int LevelFor(float share)=>Mathf.Clamp(Mathf.RoundToInt((1-Mathf.Clamp01(share))*(Levels-1)),0,Levels-1);
        public int LevelAt(int index)=>index>=0&&index<count?levels[index]:0;
        void WriteLevel(int index,int level)
        {
            float size=1f/Tiles,u=(level%Tiles)*size,v=(level/Tiles)*size;int i=index*4;levels[index]=level;uvChanged=true;
            uv[i]=new Vector2(u,v);uv[i+1]=new Vector2(u,v+size);uv[i+2]=new Vector2(u+size,v+size);uv[i+3]=new Vector2(u+size,v);
        }
        // Texture LINEAIRE (dernier argument) : en espace colorimetrique lineaire, une texture sRGB de valeur .45 serait lue a .17 et la
        // multiplication noircirait le sol (disque noir autour des pieds, constate sur Fold). Valeur lue = valeur voulue.
        public static Texture2D Texture()
        {
            // Une case par niveau de force. Chaque case vaut 1 (aucun effet) a son bord : deux cases voisines ne deteignent pas l'une sur l'autre.
            int side=TextureSize*Tiles;
            var texture=new Texture2D(side,side,TextureFormat.RGB24,true,true){name="Contact shadow",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[side*side];
            for(int y=0;y<side;y++)for(int x=0;x<side;x++){
                float dx=(x%TextureSize+.5f)/TextureSize*2-1,dy=(y%TextureSize+.5f)/TextureSize*2-1;
                float s=Shade(Mathf.Sqrt(dx*dx+dy*dy),LevelShare(y/TextureSize*Tiles+x/TextureSize));pixels[y*side+x]=new Color(s,s,s,1);
            }
            texture.SetPixels32(pixels);texture.Apply(true,true);return texture;
        }
        // Taille relative (0–1) de la tache d'un objet dont le bas est à height m du sol :
        // la matière en multiplication ne s'atténue pas, la tache rétrécit donc en l'air.
        public static float Strength(float height)=>Mathf.Clamp01(1-height/FadeHeight);
        // Demi-largeur de la tache d'un joueur a cameraDistance m de la camera, les ombres temps reel portant a shadowDistance m
        // (0 : aucune ombre reelle, tache entiere partout).
        public static float PlayerRadiusAt(float cameraDistance,float shadowDistance)
            =>shadowDistance<=0?PlayerRadius:Mathf.Lerp(NearPlayerRadius,PlayerRadius,Mathf.SmoothStep(0,1,Mathf.InverseLerp(shadowDistance*NearShare,shadowDistance,cameraDistance)));
        // Place la tache index sous position ; radius en m ; strength 0 la masque (quad réduit à un point).
        public void Set(int index,Vector3 position,float radius,float strength)
        {
            if(index<0||index>=count)return;if(levels[index]!=0)WriteLevel(index,0);Place(index,position,radius*Mathf.Clamp01(strength));
        }
        void Place(int index,Vector3 position,float radius)
        {
            int v=index*4;
            vertices[v]=new Vector3(position.x-radius,Height,position.z-radius);vertices[v+1]=new Vector3(position.x-radius,Height,position.z+radius);
            vertices[v+2]=new Vector3(position.x+radius,Height,position.z+radius);vertices[v+3]=new Vector3(position.x+radius,Height,position.z-radius);
        }
        public void SetBall(int index,Vector3 ball)
        {
            float lift=Mathf.Max(0,ball.y-BallRest);Set(index,ball,BallRadius*(1+lift*BallSpread),Strength(lift));
        }
        // Mode Naturel : la tache reste sous le ballon a toute hauteur, plus large et plus pale en l'air ; scale = grossissement du ballon affiche.
        public void SetBallNatural(int index,Vector3 ball,float scale)
        {
            if(index<0||index>=count)return;float lift=Mathf.Max(0,ball.y-BallRest);
            Place(index,ball,BallVisibility.ShadowRadius(scale,lift));int level=LevelFor(BallVisibility.ShadowShade(lift));if(levels[index]!=level)WriteLevel(index,level);
        }
        public void Apply(){mesh.vertices=vertices;if(uvChanged){mesh.uv=uv;uvChanged=false;}}
    }
}
