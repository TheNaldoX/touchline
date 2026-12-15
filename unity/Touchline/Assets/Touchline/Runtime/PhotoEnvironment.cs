using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Touchline
{
    // Ressources photo-scannées Poly Haven (licence CC0, voir docs/ressources-poly-haven.md) :
    // ciels HDRI (jour, couvert, nuit), béton, métal, gazon. Téléchargées par la CI
    // (tools/PolyHaven, workflow polyhaven.yml) dans Resources/Rendering/PolyHaven, réduites pour le mobile.
    // Utilisées seulement en qualité moyenne et haute ; en « Économie », ou si un fichier manque,
    // le rendu procédural d'avant reste en place. Coût à l'exécution : textures seulement (aucune passe,
    // aucun appel de rendu en plus) ; ambiance et reflets sont calculés une fois à la construction du stade.
    public static class PhotoEnvironment
    {
        public const string Folder="Rendering/PolyHaven/";
        public enum Sky{Day,Overcast,Night}
        public const float OvercastPhoto=.5f; // part de ciel couvert (MatchWeatherView.SkyOvercast) dès laquelle le ciel photo couvert remplace le ciel ensoleillé
        public static bool Enabled(int quality)=>quality>BroadcastGrade.LowQuality;
        public static Sky Choose(bool night,float overcast)=>night?Sky.Night:overcast>=OvercastPhoto?Sky.Overcast:Sky.Day;
        public static string Slot(Sky sky)=>sky==Sky.Day?"day":sky==Sky.Overcast?"overcast":"night";

        static readonly Dictionary<string,UnityEngine.Object> cache=new Dictionary<string,UnityEngine.Object>();
        // Ressource chargée une fois (null si absente). Ne jamais la détruire : elle appartient à Resources.
        public static T Load<T>(string name) where T:UnityEngine.Object
        {
            if(cache.TryGetValue(name,out var known)&&known!=null)return known as T;
            var asset=Resources.Load<T>(Folder+name);cache[name]=asset;return asset;
        }
        public static Texture2D SkyTexture(Sky sky)=>Load<Texture2D>("sky_"+Slot(sky));
        public static Texture Reflection(Sky sky)=>Load<Texture>("refl_"+Slot(sky));

        // Ciel photo (équirectangulaire, tools/PolyHaven/fetch.py) : 360° en largeur, de SkyLow à SkyLow + SkySpan en hauteur ;
        // soleil de l'HDRI au milieu de l'image (u = SunU).
        public const float SkyLow=-10f,SkySpan=90f,SunU=.5f; // degrés, degrés, part de la largeur

        // Azimut (rad, plan XZ, 0 = +Z, sens de +X) d'où vient la lumière d'une lampe directionnelle.
        public static float LightAzimuth(Quaternion lightRotation){var toward=-(lightRotation*Vector3.forward);return Mathf.Atan2(toward.x,toward.z);}

        [Serializable] sealed class LightTable{public int width,height;public float sunElevation;public float[] rgb;}
        // Radiance linéaire de l'HDRI (32 × 16, ligne 0 = zénith), normalisée par fetch.py (ciel médian du jeu).
        static LightTable Table(Sky sky)
        {
            var text=Load<TextAsset>("light_"+Slot(sky));if(text==null)return null;
            var table=JsonUtility.FromJson<LightTable>(text.text);
            return table!=null&&table.rgb!=null&&table.rgb.Length==table.width*table.height*3?table:null;
        }

        // Au-dessous de StandOcclusion degrés, un spectateur au bord du terrain voit les tribunes, pas le ciel :
        // radiance = couleur d'horizon du jeu (ambientEquatorColor) ; sous l'horizon : la pelouse (ambientGroundColor).
        public const float StandOcclusion=18f;
        // Ambiance en harmoniques sphériques (L2) : ciel photo au-dessus des tribunes, tribunes et pelouse en dessous.
        // Normalisée pour que le dessus des surfaces garde exactement l'éclairement d'avant (ambientSkyColor) :
        // seules la couleur et la direction changent (ciel plus clair côté soleil, nuages). Sans effet la nuit
        // (la lumière d'ambiance vient des projecteurs, pas du ciel). Renvoie false si rien n'a été appliqué.
        public static bool ApplyAmbient(Sky sky,float sunAzimuth)
        {
            if(sky==Sky.Night)return false;var table=Table(sky);if(table==null)return false;
            Color top=RenderSettings.ambientSkyColor.linear,horizon=RenderSettings.ambientEquatorColor.linear,ground=RenderSettings.ambientGroundColor.linear;
            var photo=new SphericalHarmonicsL2();var surround=new SphericalHarmonicsL2();
            float cellArea=(2*Mathf.PI/table.width)*(Mathf.PI/table.height);
            for(int y=0;y<table.height;y++){
                float elevation=90-(y+.5f)*180f/table.height,e=elevation*Mathf.Deg2Rad,solid=cellArea*Mathf.Cos(e);
                for(int x=0;x<table.width;x++){
                    float a=((x+.5f)/table.width-SunU)*2*Mathf.PI+sunAzimuth;
                    var dir=new Vector3(Mathf.Cos(e)*Mathf.Sin(a),Mathf.Sin(e),Mathf.Cos(e)*Mathf.Cos(a));
                    if(elevation>=StandOcclusion){int i=(y*table.width+x)*3;photo.AddDirectionalLight(dir,new Color(table.rgb[i],table.rgb[i+1],table.rgb[i+2]),solid/Mathf.PI);}
                    else surround.AddDirectionalLight(dir,elevation>=0?horizon:ground,solid/Mathf.PI);
                }
            }
            var up=new[]{Vector3.up};var a0=new Color[1];var b0=new Color[1];photo.Evaluate(up,a0);surround.Evaluate(up,b0);
            float Luma(Color c)=>.2126f*c.r+.7152f*c.g+.0722f*c.b;
            float photoUp=Luma(a0[0]);if(photoUp<=1e-5f)return false;
            float scale=Mathf.Max(0,(Luma(top)-Luma(b0[0]))/photoUp);
            RenderSettings.ambientMode=AmbientMode.Skybox; // sonde fournie ici (aucun ciel Unity) : URP lit RenderSettings.ambientProbe
            RenderSettings.ambientProbe=photo*scale+surround;return true;
        }
        // Reflets (béton mouillé, ballon, montants, pelouse sous la pluie) : cubemap du ciel photo, convoluée à l'import.
        public static bool ApplyReflections(Sky sky)
        {
            var cube=Reflection(sky);if(cube==null||cube.dimension!=TextureDimension.Cube)return false;
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=cube;RenderSettings.reflectionIntensity=1;return true;
        }

        // Matière Lit avec carte de normales (Resources/Rendering/LitNormal garde la variante _NORMALMAP dans l'APK).
        public const string NormalMaterialPath="Rendering/LitNormal";
        public const float StructureNormalScale=.8f; // relief du béton et du métal (1 = carte d'origine)
        public static Material Surface(string slot,Color color,float smoothness)
        {
            var albedo=Load<Texture2D>(slot+"_albedo");var normal=Load<Texture2D>(slot+"_normal");var template=Resources.Load<Material>(NormalMaterialPath);
            if(albedo==null||normal==null||template==null)return null;
            var m=new Material(template){name="Photo "+slot};color.a=1;m.color=color;m.mainTexture=albedo;
            m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",StructureNormalScale);m.SetFloat("_Smoothness",smoothness);return m;
        }
        // Moyenne linéaire des albédos photo (mesurée sur les fichiers de fetch.py) : la couleur de la matière
        // est divisée par elle pour garder la luminosité moyenne de la texture procédurale d'avant.
        public static readonly Color ConcreteMean=new Color(.2011f,.1696f,.1159f),MetalMean=new Color(.4033f,.4506f,.4276f);
        public const float ProceduralConcreteMean=.79f; // StadiumSurfaceTexture.Concrete (≈ 0,90 sRGB) en linéaire
        // Couleur (sRGB) à donner à la matière photo pour retrouver base × texture procédurale en moyenne, teinte neutre.
        public static Color Compensate(Color baseColor,Color photoMean,float proceduralMean)
        {
            var lin=baseColor.linear;var c=new Color(lin.r*proceduralMean/photoMean.r,lin.g*proceduralMean/photoMean.g,lin.b*proceduralMean/photoMean.b,1);
            return c.gamma;
        }
    }
}
