using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Touchline
{
    // Banque de sprites de spectateurs rendus sous Blender (tools/Blender/make_crowd_bank.py, voir docs/RENDU.md) :
    // masque (R tissu, G cheveux, B peau, A couverture) et ombrage (gris, occlusion ambiante). CrowdCards.Atlas les recompose aux
    // couleurs du jeu. Chargé une seule fois (Resources/Rendering/CrowdBank/crowd_bank.bytes, ~120 Ko gzip) ; absent ou invalide :
    // Available vaut faux et CrowdCards garde son dessin procédural (repli).
    public static class CrowdBank
    {
        public const string ResourcePath="Rendering/CrowdBank/crowd_bank";
        public static int Variants{get;private set;}
        public static int SpriteWidth{get;private set;}
        public static int SpriteHeight{get;private set;}
        static int columns,rows,sheetWidth;static byte[] mask,shade;static bool loaded;
        public static bool Available{get{Load();return mask!=null;}}
        static void Load()
        {
            if(loaded)return;loaded=true;
            var asset=Resources.Load<TextAsset>(ResourcePath);if(asset==null)return;
            try{
                using var gz=new GZipStream(new MemoryStream(asset.bytes),CompressionMode.Decompress);using var r=new BinaryReader(gz);
                if(r.ReadByte()!='T'||r.ReadByte()!='L'||r.ReadByte()!='C'||r.ReadByte()!='B')return;
                columns=r.ReadInt32();rows=r.ReadInt32();SpriteWidth=r.ReadInt32();SpriteHeight=r.ReadInt32();
                if(columns<=0||rows<=0||SpriteWidth<=0||SpriteHeight<=0||columns*SpriteWidth>4096||rows*SpriteHeight>4096)return;
                sheetWidth=columns*SpriteWidth;int pixels=sheetWidth*rows*SpriteHeight;
                var m=r.ReadBytes(pixels*4);var s=r.ReadBytes(pixels);if(m.Length!=pixels*4||s.Length!=pixels)return;
                mask=m;shade=s;Variants=columns*rows;
            }catch(System.Exception){mask=shade=null;}
        }
        // Couleur d'un pixel de l'atlas (place de 32 x 64 px) pour la variante donnée : moyenne des 2 x 2 pixels du sprite (64 x 128).
        // x, y : pixel de la place (origine en bas à gauche) ; renvoie faux si le sprite est transparent ici.
        // Valeurs sRGB comme le reste de l'atlas ; l'ombrage (0-1) multiplie la couleur composée.
        public static bool Sample(int variant,int x,int y,int placeWidth,int placeHeight,Color cloth,Color hair,Color skin,Color neutral,out Color color,out float alpha)
        {
            color=default;alpha=0;if(!Available)return false;
            variant=((variant%Variants)+Variants)%Variants;int col=variant%columns,row=variant/columns;
            int sx=SpriteWidth/placeWidth,sy=SpriteHeight/placeHeight;float r=0,g=0,b=0,a=0;
            for(int j=0;j<sy;j++)for(int i=0;i<sx;i++){
                int px=col*SpriteWidth+x*sx+i,py=row*SpriteHeight+y*sy+j;int index=py*sheetWidth+px;
                float ca=mask[index*4+3]/255f,mr=mask[index*4]/255f,mg=mask[index*4+1]/255f,mb=mask[index*4+2]/255f,sh=shade[index]/255f;
                if(ca<=0)continue;float rest=Mathf.Clamp01(1-mr-mg-mb);
                var c=cloth*mr+hair*mg+skin*mb+neutral*rest;
                r+=c.r*sh*ca;g+=c.g*sh*ca;b+=c.b*sh*ca;a+=ca;
            }
            if(a<=1e-3f)return false;
            int n=sx*sy;alpha=a/n;color=new Color(Mathf.Clamp01(r/a),Mathf.Clamp01(g/a),Mathf.Clamp01(b/a),1);return true;
        }
    }
}
