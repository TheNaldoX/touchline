using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Touchline
{
    // Cinématiques pré-calculées : images rendues par Cycles (tools/Blender/cine), sans personnage net (ballon, filet,
    // cage, pelouse, tribune floue), jouées en vidéo à la place de la vue 3D juste après le ralenti d'un but.
    // Fichiers : StreamingAssets/Cine/<nom>.webm (VP8, deux images côte à côte : rendu | masque de teinte), liste et durées
    // dans Resources/Data/cine-index.txt. La teinte (Rendering/CineTint) donne au public et aux panneaux les couleurs de
    // l'équipe qui marque. Réglage « Cinématiques de but » (match-cinematics) ; passable d'un tap ; toute panne de lecture
    // (fichier absent, format refusé, préparation trop longue) rend la main sans bloquer le match.
    public sealed class GoalCinematic : MonoBehaviour
    {
        public const string PreferenceKey="match-cinematics";
        public const string Folder="Cine";
        public const float ClipAspect=16f/9f;
        public const float MinimumShownWidth=.62f;  // part de la largeur toujours montrée (vue étroite : bandes noires plutôt que recadrage)
        // s sans nouvelle image (préparation comprise) : au-delà, la cinématique est abandonnée et coupée jusqu'à la fin
        // de la session (un seul arrêt sur image possible si l'appareil refuse le format). Films CI : relevé.
        public static float StallTimeout=1.5f;
        public static float PlaybackSpeed=1;        // films CI : ralenti pour capturer une image (rendu logiciel lent)
        public static bool Unavailable {get;private set;}
        const int MaximumSide=1920;                 // px : plus grand côté de l'image composée
        public static bool Enabled=>PlayerPrefs.GetInt(PreferenceKey,1)==1;
        public static void SetEnabled(bool on){PlayerPrefs.SetInt(PreferenceKey,on?1:0);PlayerPrefs.Save();}
        // Une cinématique par ambiance : la nuit sous projecteurs et le jour ne se raccordent pas.
        public static string ClipName(bool floodlit)=>floodlit?"but-nuit":"but-jour";
        public static string ClipUrl(string name)=>Path.Combine(Application.streamingAssetsPath,Folder,name+".webm");

        // Index « nom durée(s) largeur hauteur » : 0 si la cinématique n'est pas livrée.
        public static float Length(string index,string name,out int width,out int height)
        {
            width=height=0;if(string.IsNullOrEmpty(index)||string.IsNullOrEmpty(name))return 0;
            foreach(var raw in index.Split('\n')){
                var line=raw.Trim();if(line.Length==0||line[0]=='#')continue;var parts=line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
                if(parts.Length<4||parts[0]!=name)continue;
                if(!float.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float seconds)||!int.TryParse(parts[2],out width)||!int.TryParse(parts[3],out height)||seconds<=0||width<=0||height<=0){width=height=0;return 0;}
                return seconds;
            }
            return 0;
        }
        static string index;
        public static float Length(string name,out int width,out int height){index??=Resources.Load<TextAsset>("Data/cine-index")?.text??"";return Length(index,name,out width,out height);}

        // Part (x, y) de l'image montrée dans une vue de rapport donné : remplit la vue en recadrant, sans jamais
        // montrer moins de MinimumShownWidth de la largeur (au-delà de 1 en y : bandes noires en haut et en bas).
        public static Vector2 Crop(float viewAspect)
        {
            if(float.IsNaN(viewAspect)||viewAspect<=0)return Vector2.one;
            if(viewAspect>=ClipAspect)return new Vector2(1,ClipAspect/viewAspect);
            float x=Mathf.Max(viewAspect/ClipAspect,MinimumShownWidth);return new Vector2(x,x*ClipAspect/viewAspect);
        }
        // Couleurs de teinte : maillot et liseré ; liseré trop proche du maillot : clair ou sombre selon le contraste.
        public static Color Secondary(Color shirt,Color trim)
        {
            if(Vector3.Distance(new Vector3(shirt.r,shirt.g,shirt.b),new Vector3(trim.r,trim.g,trim.b))>=.35f)return trim;
            return shirt.grayscale<.55f?new Color(.92f,.92f,.9f):new Color(.06f,.08f,.13f);
        }
        // Le noir pur éteindrait le public : plancher de luminosité.
        public static Color Visible(Color c)=>new Color(Mathf.Max(c.r,.07f),Mathf.Max(c.g,.07f),Mathf.Max(c.b,.07f),1);

        VideoPlayer player;RenderTexture source,output;Material material;float progressAt,length;long lastFrame;bool failed,ended,playing;
        public bool Active {get;private set;}
        public bool HasFrame {get;private set;}
        public Texture Output=>output;

        public bool Play(string name,Color primary,Color secondary,int viewWidth,int viewHeight,float now)
        {
            Stop();
            if(Unavailable)return false;
            length=Length(name,out int width,out int height);if(length<=0||viewWidth<16||viewHeight<16)return false;
            var shader=Resources.Load<Shader>("Rendering/CineTint");if(shader==null||!shader.isSupported)return false;
            if(player==null){
                player=gameObject.AddComponent<VideoPlayer>();player.playOnAwake=false;player.isLooping=false;player.source=VideoSource.Url;
                player.audioOutputMode=VideoAudioOutputMode.None;player.renderMode=VideoRenderMode.RenderTexture;player.aspectRatio=VideoAspectRatio.Stretch;
                player.skipOnDrop=true;player.waitForFirstFrame=true;
                player.errorReceived+=(p,message)=>{failed=true;Debug.LogWarning("Cinématique : "+message);};
                player.loopPointReached+=p=>ended=true;
            }
            float scale=Mathf.Min(1f,MaximumSide/(float)Mathf.Max(viewWidth,viewHeight));
            source=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32){name="Touchline cinematic source",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            output=new RenderTexture(Mathf.Max(16,Mathf.RoundToInt(viewWidth*scale)),Mathf.Max(16,Mathf.RoundToInt(viewHeight*scale)),0,RenderTextureFormat.ARGB32){name="Touchline cinematic",filterMode=FilterMode.Bilinear};
            source.Create();output.Create();
            material=new Material(shader);material.SetColor("_Primary",Visible(primary));material.SetColor("_Secondary",Visible(secondary));
            var crop=Crop(viewWidth/(float)viewHeight);material.SetVector("_Crop",new Vector4(crop.x,crop.y,0,0));
            failed=ended=playing=false;HasFrame=false;progressAt=now;lastFrame=-1;
            player.targetTexture=source;player.url=ClipUrl(name);player.playbackSpeed=PlaybackSpeed;player.Prepare();
            Active=true;return true;
        }
        // À appeler une fois par image ; faux quand la cinématique est finie ou abandonnée.
        public bool Tick(float now)
        {
            if(!Active)return false;
            if(failed){Unavailable=true;Stop();return false;}
            if(player.isPrepared&&!playing){playing=true;progressAt=now;player.Play();}
            long frame=playing?player.frame:-1;
            if(frame>=0){Graphics.Blit(source,output,material);HasFrame=true;}
            if(frame!=lastFrame){lastFrame=frame;progressAt=now;}
            if(ended){Stop();return false;}
            if(now-progressAt>StallTimeout/Mathf.Clamp(PlaybackSpeed,.01f,1)){Unavailable=true;Debug.LogWarning("Cinématique : lecture bloquée, abandon");Stop();return false;}
            return true;
        }
        public void Stop()
        {
            Active=false;HasFrame=false;
            if(player!=null){player.Stop();player.targetTexture=null;}
            if(source!=null){source.Release();Destroy(source);source=null;}
            if(output!=null){output.Release();Destroy(output);output=null;}
            if(material!=null){Destroy(material);material=null;}
        }
        void OnDestroy()=>Stop();
    }
}
