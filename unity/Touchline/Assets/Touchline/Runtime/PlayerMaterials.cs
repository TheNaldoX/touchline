using UnityEngine;

namespace Touchline
{
    // Matières du joueur. Peau : shader Touchline/PlayerSkin (Resources/Rendering/PlayerSkin.shader,
    // éclairage PBR d'URP + diffusion sous la surface approchée, un seul échantillon de plus que Lit) ;
    // repli sur URP/Lit s'il n'est pas pris en charge. Tissus : URP/Lit avec une carte de normales
    // de plis (maillot, calculée sur la géométrie du maillot) et un détail de maille répété (normales
    // + albédo neutre), textures générées en code (aucun fichier, aucune licence tierce).
    public sealed partial class PlayerView
    {
        const int KnitSize=64;              // px, motif de maille répété
        const float KnitTiling=140;         // répétitions de la maille par unité d'UV (~6 mm par motif sur le maillot)
        const float KnitStrength=.8f;      // force des normales de maille (0–1)
        const float ClothSmoothness=.10f;
        const float FoldStrength=1.6f;      // force de la carte de normales des plis du maillot (1 = d'origine)
        static Shader skinShader;static bool skinShaderChecked;static Material clothTemplate;static Texture2D knitNormal,neutralDetail;

        static Material SkinMaterial(Color color)
        {
            if(!skinShaderChecked){skinShaderChecked=true;skinShader=Resources.Load<Shader>("Rendering/PlayerSkin");if(skinShader!=null&&!skinShader.isSupported)skinShader=null;}
            if(skinShader==null)return Material(color);
            var m=new Material(skinShader){name="Player skin"};m.color=color;m.SetFloat("_Smoothness",SkinSmoothness);
            var pores=PoreNormal;if(pores!=null){ // pores : normales de détail répétées (hauteur générée sous Blender, tools/Blender/make_skin_pores.py)
                m.SetTexture("_DetailNormalMap",pores);m.SetTexture("_DetailAlbedoMap",NeutralDetail);m.SetTextureScale("_DetailAlbedoMap",Vector2.one*PoreTiling);
                m.SetFloat("_DetailNormalMapScale",PoreStrength);m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_DETAIL_MULX2");}
            return m;
        }
        public static Material ClothMaterial(Color color)
        {
            if(clothTemplate==null)clothTemplate=Resources.Load<Material>("Rendering/PlayerClothMaterial");
            var m=clothTemplate!=null?new Material(clothTemplate):Material(color);m.name="Player cloth";m.color=color;m.SetFloat("_Smoothness",ClothSmoothness);
            m.SetTexture("_DetailNormalMap",KnitNormal);m.SetTexture("_DetailAlbedoMap",NeutralDetail);m.SetTextureScale("_DetailAlbedoMap",Vector2.one*KnitTiling);
            m.SetFloat("_DetailNormalMapScale",KnitStrength);m.SetFloat("_BumpScale",FoldStrength);m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_DETAIL_MULX2");
            return m;
        }
        // Maille piquée : petites alvéoles (normales en espace tangent, encodage Unity standard).
        public static Texture2D KnitNormal{get{
            if(knitNormal!=null)return knitNormal;
            var height=new float[KnitSize*KnitSize];
            for(int y=0;y<KnitSize;y++)for(int x=0;x<KnitSize;x++){
                float u=x/(float)KnitSize*Mathf.PI*2,v=y/(float)KnitSize*Mathf.PI*2;
                height[y*KnitSize+x]=Mathf.Sin(u*2)*Mathf.Sin(v*2)*.6f+Mathf.Sin(u*4+v*2)*.25f; // alvéoles + léger biais de tricot
            }
            knitNormal=NormalTexture(height,KnitSize,KnitSize,1.2f,"Knit normal",TextureWrapMode.Repeat);return knitNormal;}}
        const float PoreTiling=14,PoreStrength=.7f; // répétitions de la carte sur l'atlas de peau ; force des normales de pores
        static Texture2D poreNormal;static bool poreChecked;
        static Texture2D PoreNormal{get{
            if(poreChecked)return poreNormal;poreChecked=true;
            var asset=Resources.Load<TextAsset>("Models/skin-pores");if(asset==null||asset.bytes==null)return null;
            var bytes=asset.bytes;int n=Mathf.RoundToInt(Mathf.Sqrt(bytes.Length));if(n*n!=bytes.Length)return null;
            var height=new float[bytes.Length];for(int i=0;i<bytes.Length;i++)height[i]=bytes[i]/255f;
            poreNormal=NormalTexture(height,n,n,2.2f,"Skin pores normal",TextureWrapMode.Repeat);return poreNormal;}}
        static Texture2D NeutralDetail{get{
            if(neutralDetail!=null)return neutralDetail;
            neutralDetail=new Texture2D(4,4,TextureFormat.RGBA32,false,true){name="Neutral detail albedo",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color32[16];for(int i=0;i<16;i++)pixels[i]=new Color32(128,128,128,255); // ×2 en linéaire = blanc : couleur du club inchangée
            neutralDetail.SetPixels32(pixels);neutralDetail.Apply(false,true);return neutralDetail;}}
        // Hauteurs -> normales en espace tangent (tangente = +u, bitangente = +v), texture linéaire.
        public static Texture2D NormalTexture(float[] height,int width,int rows,float strength,string name,TextureWrapMode wrap,byte[] valid=null)
        {
            var pixels=new Color32[width*rows];
            for(int y=0;y<rows;y++)for(int x=0;x<width;x++){
                int i=y*width+x;if(valid!=null&&valid[i]==0){pixels[i]=new Color32(128,128,255,255);continue;}
                int xl=wrap==TextureWrapMode.Repeat?(x+width-1)%width:Mathf.Max(0,x-1),xr=wrap==TextureWrapMode.Repeat?(x+1)%width:Mathf.Min(width-1,x+1);
                int yd=wrap==TextureWrapMode.Repeat?(y+rows-1)%rows:Mathf.Max(0,y-1),yu=wrap==TextureWrapMode.Repeat?(y+1)%rows:Mathf.Min(rows-1,y+1);
                float Sample(int sx,int sy){int j=sy*width+sx;return valid!=null&&valid[j]==0?height[i]:height[j];}
                var n=new Vector3(-(Sample(xr,y)-Sample(xl,y))*strength,-(Sample(x,yu)-Sample(x,yd))*strength,1).normalized;
                pixels[i]=new Color32((byte)Mathf.RoundToInt((n.x*.5f+.5f)*255),(byte)Mathf.RoundToInt((n.y*.5f+.5f)*255),(byte)Mathf.RoundToInt((n.z*.5f+.5f)*255),255);
            }
            var texture=new Texture2D(width,rows,TextureFormat.RGBA32,true,true){name=name,wrapMode=wrap,filterMode=FilterMode.Trilinear,anisoLevel=2};
            texture.SetPixels32(pixels);texture.Apply(true,true);return texture;
        }
    }
}
