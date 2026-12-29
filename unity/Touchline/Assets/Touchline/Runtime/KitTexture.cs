using System.Collections.Generic;
using UnityEngine;

namespace Touchline
{
    // Texture de maillot générée en code, partagée par tous les joueurs d'une
    // équipe : le motif (rayures, cerceaux, écharpe…) est calculé à partir de la
    // position 3D (pose de repos, mètres) de chaque texel du maillot, donc continu
    // d'une pièce de tissu à l'autre malgré le découpage des UV.
    public static class KitTexture
    {
        public const int Width=512,Height=256;
        // Les UV du maillot MakeHuman occupent v ∈ [0,595 ; 0,98] : la texture ne
        // couvre que cette bande (meilleure résolution), recalée par _BaseMap_ST.
        public const float VMin=.58f;
        public static readonly Vector2 Scale=new Vector2(1,1/(1-VMin)),Offset=new Vector2(0,-VMin/(1-VMin));
        const float SleeveU=.70f;            // les manches sont les îlots UV au-delà de u = 0,70
        const float StripeWidth=.055f;       // m, largeur d'une rayure verticale
        const float HoopHeight=.075f;        // m, hauteur d'un cerceau
        const float SashHalfWidth=.05f;      // m, demi-largeur de l'écharpe diagonale
        const float SashSlope=.8f;           // m de décalage latéral par m de hauteur
        const float SashCentre=1.27f;        // m, hauteur où l'écharpe croise l'axe du corps
        const float BandHalfWidth=.06f;      // m, demi-largeur de la bande centrale
        const float NeckTrim=.013f,CuffTrim=.016f; // m, largeur du liseré au col et aux manches
        const float EdgeSoftness=.004f;      // m, adoucissement des bords de motif (≈ 1 texel)
        static readonly Vector3 CrestCentre=new Vector3(-.085f,1.39f,0); // m, écusson côté cœur (−x = gauche du joueur)
        const float CrestRadius=.026f,CrestInner=.015f; // m
        const int CacheSize=8;               // textures conservées (2 équipes + 2 gardiens par match)

        static Vector3[] positions;static byte[] regions; // 0 vide, 1 torse, 2 manche
        static float[] trimNeck,trimCuff;static HumanPart prepared;
        static readonly Dictionary<string,Texture2D> cache=new Dictionary<string,Texture2D>();
        static readonly List<string> order=new List<string>();

        public static Texture2D For(MatchKit kit,HumanPart shirt)
        {
            if(cache.TryGetValue(kit.key,out var cached)&&cached!=null){order.Remove(kit.key);order.Add(kit.key);return cached;}
            Prepare(shirt);
            var pixels=new Color32[Width*Height];var fallback=(Color32)kit.shirt;bool plain=kit==MatchKit.WhiteShirt; // tenue unie : texture blanche des plis, teinte (et ramenee) par la couleur du materiau
            var front=TextMask.Of(kit.sponsor,-SponsorHalfWidth,SponsorBottom,2*SponsorHalfWidth,SponsorTop-SponsorBottom);
            var side=TextMask.Of(kit.sleeveSponsor,SleeveSponsorZ-SleeveSponsorHalfWidth,SleeveSponsorX-SleeveSponsorHalfHeight,2*SleeveSponsorHalfWidth,2*SleeveSponsorHalfHeight);
            for(int i=0;i<pixels.Length;i++){
                if(regions[i]==0){pixels[i]=fallback;continue;}
                bool sleeve=regions[i]==2;var p=positions[i];
                float secondary=Secondary(kit.pattern,p,sleeve);
                var colour=Color.Lerp(kit.shirt,kit.trim,secondary);
                float neck=Mathf.Clamp01(.5f+(NeckTrim-trimNeck[i])/EdgeSoftness),cuff=Mathf.Clamp01(.5f+(CuffTrim-trimCuff[i])/EdgeSoftness);
                colour=Color.Lerp(colour,kit.trim,neck);
                colour=Color.Lerp(colour,kit.pattern==KitPattern.Sleeves?kit.shirt:kit.trim,cuff);
                if(!sleeve&&p.z>.02f){float r=new Vector2(p.x-CrestCentre.x,p.y-CrestCentre.y).magnitude;
                    colour=Color.Lerp(colour,kit.trim,Mathf.Clamp01(.5f+(CrestRadius-r)/EdgeSoftness)*(1-Mathf.Clamp01(.5f+(CrestInner-r)/EdgeSoftness)));}
                if(front!=null&&!sleeve&&p.z>.02f)colour=Color.Lerp(colour,kit.sponsorColour,front.Ink(-p.x,p.y));
                if(side!=null&&sleeve&&p.x<0&&p.y>SleeveCentreY)colour=Color.Lerp(colour,kit.sponsorColour,side.Ink(-p.z,p.x));
                colour=(plain?colour:Tone(colour))*(FabricShade(p)*FoldCavity(p,sleeve)*Shade((i%Width+.5f)/Width,VMin+(i/Width+.5f)/Height*(1-VMin)));colour.a=1;pixels[i]=colour;
            }
            var texture=new Texture2D(Width,Height,TextureFormat.RGB24,true,false){name="Kit "+kit.key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2};
            texture.SetPixels32(pixels);texture.Apply(true,true);
            cache[kit.key]=texture;order.Remove(kit.key);order.Add(kit.key);
            while(order.Count>CacheSize){var old=order[0];order.RemoveAt(0);if(cache.TryGetValue(old,out var t)&&t!=null){if(Application.isPlaying)Object.Destroy(t);else Object.DestroyImmediate(t);}cache.Remove(old);}
            return texture;
        }

        // Albedo des tenues ramene a celui d'un tissu reel sous l'exposition du match : un blanc a 0,9 sortait sature
        // (aucun modele d'ombre lisible sur un maillot clair) ; les couleurs sombres ne changent presque pas.
        public const float ToneKnee=2f;      // compression : albedo lineaire L -> L / (1 + ToneKnee * L)
        public static float ToneScale(float linearLuminance)=>Mathf.LinearToGammaSpace(1/(1+ToneKnee*Mathf.Max(0,linearLuminance)));
        public static Color Tone(Color c){float k=ToneScale(c.linear.r*.2126f+c.linear.g*.7152f+c.linear.b*.0722f);return new Color(c.r*k,c.g*k,c.b*k,c.a);}
        // Ombrage cuit des tenues (Resources/Models/kit-shade.png, tools/Blender/make_player_look.py) : occlusion ambiante
        // du maillot, du short et des chaussettes dans leur atlas d'UV commun. Absent : pas d'ombrage (1).
        public const string ShadePath="Models/kit-shade";
        static Texture2D shadeTexture;static Color32[] shade;static int shadeSize;static bool shadeLoaded;
        public static Texture2D ShadeTexture{get{
            if(!shadeLoaded){shadeLoaded=true;shadeTexture=Resources.Load<Texture2D>(ShadePath);
                if(shadeTexture!=null&&shadeTexture.isReadable&&shadeTexture.width==shadeTexture.height){shade=shadeTexture.GetPixels32();shadeSize=shadeTexture.width;}}
            return shadeTexture;}}
        public static float Shade(float u,float v)
        {
            if(ShadeTexture==null||shade==null)return 1;
            float x=Mathf.Clamp(u*shadeSize-.5f,0,shadeSize-1),y=Mathf.Clamp(v*shadeSize-.5f,0,shadeSize-1);
            int x0=(int)x,y0=(int)y,x1=Mathf.Min(shadeSize-1,x0+1),y1=Mathf.Min(shadeSize-1,y0+1);float fx=x-x0,fy=y-y0;
            float low=Mathf.Lerp(shade[y0*shadeSize+x0].r,shade[y0*shadeSize+x1].r,fx),high=Mathf.Lerp(shade[y1*shadeSize+x0].r,shade[y1*shadeSize+x1].r,fx);
            return Mathf.Lerp(low,high,fy)/255f;
        }
        // Rest-space fabric: continuous across UV islands, baked once per kit.
        // Fine knit is mip-filtered; broad seams remain readable in close replays.
        public static float FabricShade(Vector3 p)
        {
            const float knitMetres=.008f,panelMetres=.055f;
            float knit=.5f+.5f*Mathf.Sin(p.x/knitMetres*Mathf.PI*2)*Mathf.Sin(p.y/knitMetres*Mathf.PI*2);
            float panel=.5f+.5f*Mathf.Sin(p.x/panelMetres*Mathf.PI*2+p.y*3);
            float side=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.21f,Mathf.Abs(p.x)));
            return (.96f+.04f*knit)*(.97f+.03f*panel)*(1-.045f*side);
        }
        // Part de couleur secondaire (0–1) au point p du maillot (pose de repos, m).
        public static float Secondary(KitPattern pattern,Vector3 p,bool sleeve)
        {
            switch(pattern){
                case KitPattern.Stripes:return sleeve?0:Wave(p.x/StripeWidth+.5f,StripeWidth);
                case KitPattern.Hoops:return Wave((p.y-1f)/HoopHeight,HoopHeight);
                case KitPattern.Sleeves:return sleeve?1:0;
                case KitPattern.Sash:if(sleeve)return 0;return Mathf.Clamp01(.5f+(SashHalfWidth-Mathf.Abs(p.x-(p.y-SashCentre)*SashSlope)/Mathf.Sqrt(1+SashSlope*SashSlope))/EdgeSoftness);
                case KitPattern.Halves:return Mathf.Clamp01(.5f+p.x/EdgeSoftness); // moitié droite du joueur (+x) en couleur secondaire
                case KitPattern.ShoulderStripes:return ShoulderStripes(p);
                case KitPattern.CentreBand:return sleeve?0:Mathf.Clamp01(.5f+(BandHalfWidth-Mathf.Abs(p.x))/EdgeSoftness);
                default:return 0;
            }
        }
        // Sponsor en texte simple (police à traits ShirtLettering, aucun logo) : devant sur la poitrine
        // (u = -x, lu depuis l'avant), et sur le dessus de la manche gauche (u = -z, v = x vers l'épaule :
        // lisible de côté quand le bras tombe).
        const float SponsorHalfWidth=.115f,SponsorBottom=1.19f,SponsorTop=1.275f; // m
        const float SleeveSponsorX=-.265f,SleeveSponsorHalfHeight=.02f,SleeveSponsorZ=.015f,SleeveSponsorHalfWidth=.045f,SleeveCentreY=1.375f; // m
        const float TextPixelsPerMetre=900;   // résolution du tracé du texte (≈ 1,1 mm)
        const float TextStroke=.17f;          // épaisseur du trait, en hauteurs de glyphe
        const float MinimumTextSqueeze=.5f;   // compression horizontale maximale d'un long sponsor
        sealed class TextMask
        {
            float[] distance;int width,height;float left,bottom,half;
            public static TextMask Of(string text,float left,float bottom,float widthMetres,float heightMetres)
            {
                if(string.IsNullOrEmpty(text))return null;
                var m=new TextMask{left=left,bottom=bottom,width=Mathf.CeilToInt(widthMetres*TextPixelsPerMetre),height=Mathf.CeilToInt(heightMetres*TextPixelsPerMetre)};
                float glyph=m.height*(1-TextStroke);m.half=TextStroke*m.height*.5f;float spacing=ShirtLettering.Spacing+TextStroke;
                float used=ShirtLettering.Measure(text,spacing)*glyph;float squeeze=used>m.width?Mathf.Max(MinimumTextSqueeze,m.width/used):1;
                if(used*squeeze>m.width){float shrink=m.width/(used*squeeze);glyph*=shrink;m.half*=shrink;}
                used=ShirtLettering.Measure(text,spacing)*glyph*squeeze;
                m.distance=new float[m.width*m.height];for(int i=0;i<m.distance.Length;i++)m.distance[i]=float.MaxValue;
                ShirtLettering.Trace(m.distance,m.width,m.height,text,(m.width-used)*.5f,(m.height-glyph)*.5f,glyph,squeeze,spacing,m.half+2);
                return m;
            }
            // Couverture du texte (0–1) au point (u, v) en mètres.
            public float Ink(float u,float v)
            {
                int x=Mathf.FloorToInt((u-left)*TextPixelsPerMetre),y=Mathf.FloorToInt((v-bottom)*TextPixelsPerMetre);
                if(x<0||y<0||x>=width||y>=height)return 0;float d=distance[y*width+x];
                return d==float.MaxValue?0:Mathf.Clamp01(half-d+.5f);
            }
        }
        // Plis légers du maillot (carte de normales dans l'espace UV du maillot, partagée par toutes les tenues) :
        // vagues horizontales à la taille, plis obliques sous les aisselles, anneaux aux manches.
        const float FoldStrength=1.5f;        // force des normales de plis ; 3,4 donnait des bandes sombres en zigzag (periodes 3-5 cm) sur les maillots clairs, visibles sur Fold et en interview
        const float WaistFoldPeriod=.045f,WaistFoldTop=1.16f,WaistFoldBottom=1.0f; // m
        const float ArmpitFoldPeriod=.05f,SleeveFoldPeriod=.03f;                     // m
        static Texture2D folds;static HumanPart foldsFor;
        // Hauteur de pli (sans unité, environ -1..1) au point p du maillot : taille, aisselles, manches,
        // plus des plis de drapé obliques de l'aisselle vers le sternum et un drapé large sur le ventre.
        public static float FoldHeight(Vector3 p,bool sleeve)
        {
            float h=0;
            if(sleeve)h=.5f*Mathf.Sin(Mathf.Abs(p.x)/SleeveFoldPeriod*Mathf.PI*2)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.30f,Mathf.Abs(p.x)));
            else{
                float ax=Mathf.Abs(p.x);
                float waist=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(WaistFoldBottom,WaistFoldTop,p.y));
                h+=waist*Mathf.Sin((p.y+.01f*Mathf.Sin(p.x*40))/WaistFoldPeriod*Mathf.PI*2);
                float armpit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.18f,ax))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.22f,1.36f,p.y));
                h+=.7f*armpit*Mathf.Sin((p.y+ax*.9f)/ArmpitFoldPeriod*Mathf.PI*2);
                // Drapé de poitrine : 3 à 4 plis qui descendent en oblique, d'amplitude irrégulière.
                float chest=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.10f,1.20f,p.y))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.34f,1.42f,p.y)))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f,.08f,ax))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.20f,ax)));
                float irregular=.55f+.45f*Mathf.Sin(ax*31+p.y*17+1.3f);
                h+=1.2f*chest*irregular*Mathf.Sin((p.y+ax*1.4f)/.032f*Mathf.PI*2);
                // Drapé large du ventre : deux ondulations de 9 cm de période, qui se creusent vers les hanches.
                float belly=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.98f,1.08f,p.y))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.20f,1.28f,p.y)));
                h+=.8f*belly*Mathf.Sin((p.y*1.0f-p.x*2.4f)/.09f*Mathf.PI*2);
            }
            return h;
        }
        const float CavityDepth=.16f;        // assombrissement maximal au creux d'un pli
        // Occlusion de cuvette cuite dans la couleur : visible de loin, quand la carte de normales ne l'est plus.
        public static float FoldCavity(Vector3 p,bool sleeve)=>1-CavityDepth*Mathf.Clamp01(.5f-.5f*FoldHeight(p,sleeve));
        public static Texture2D FoldNormals(HumanPart shirt)
        {
            if(folds!=null&&foldsFor==shirt)return folds;
            Prepare(shirt);foldsFor=shirt;var height=new float[Width*Height];
            for(int i=0;i<height.Length;i++){if(regions[i]==0)continue;height[i]=FoldHeight(positions[i],regions[i]==2)*.5f;}
            folds=PlayerView.NormalTexture(height,Width,Height,FoldStrength,"Shirt folds",TextureWrapMode.Clamp,regions);return folds;
        }
        // Trois bandes fines sur le dessus de l'épaule, du col au bout de la manche.
        const float ShoulderStripeGap=.016f,ShoulderStripeHalfWidth=.0045f; // m
        const float ShoulderRidgeY=1.50f,ShoulderRidgeX=.08f,ShoulderRidgeSlope=.5f,ShoulderBandDepth=.035f; // m, m, m/m, m
        static float ShoulderStripes(Vector3 p)
        {
            float ax=Mathf.Abs(p.x);if(ax<ShoulderRidgeX)return 0;
            float ridge=ShoulderRidgeY-(ax-ShoulderRidgeX)*ShoulderRidgeSlope;if(p.y<ridge-ShoulderBandDepth)return 0;
            float best=float.MaxValue;for(int k=-1;k<=1;k++)best=Mathf.Min(best,Mathf.Abs(p.z-k*ShoulderStripeGap));
            return Mathf.Clamp01(.5f+(ShoulderStripeHalfWidth-best)/EdgeSoftness);
        }
        // Bandes alternées : 1 sur les bandes impaires, transition douce sur EdgeSoftness.
        static float Wave(float s,float period)=>Mathf.Clamp01(.5f-Mathf.Sin(Mathf.PI*s)*period/(Mathf.PI*EdgeSoftness));

        static void Prepare(HumanPart shirt)
        {
            if(prepared==shirt&&positions!=null)return;
            prepared=shirt;int n=Width*Height;positions=new Vector3[n];regions=new byte[n];trimNeck=new float[n];trimCuff=new float[n];
            int count=shirt.position.Length/3;var P=new Vector3[count];var U=new Vector2[count];
            for(int v=0;v<count;v++){P[v]=new Vector3(shirt.position[v*3],shirt.position[v*3+1],shirt.position[v*3+2]);U[v]=new Vector2(shirt.uv[v*2]*Width-.5f,(shirt.uv[v*2+1]-VMin)/(1-VMin)*Height-.5f);}
            var index=shirt.index;
            for(int t=0;t<index.Length;t+=3){
                int a=index[t],b=index[t+1],c=index[t+2];var ua=U[a];var ub=U[b];var uc=U[c];
                byte region=(byte)((shirt.uv[a*2]+shirt.uv[b*2]+shirt.uv[c*2])/3>SleeveU?2:1);
                float area=(ub.x-ua.x)*(uc.y-ua.y)-(uc.x-ua.x)*(ub.y-ua.y);if(Mathf.Abs(area)<1e-9f)continue;
                int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ua.x,Mathf.Min(ub.x,uc.x)))),x1=Mathf.Min(Width-1,Mathf.CeilToInt(Mathf.Max(ua.x,Mathf.Max(ub.x,uc.x))));
                int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ua.y,Mathf.Min(ub.y,uc.y)))),y1=Mathf.Min(Height-1,Mathf.CeilToInt(Mathf.Max(ua.y,Mathf.Max(ub.y,uc.y))));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    float w1=((x-ua.x)*(uc.y-ua.y)-(uc.x-ua.x)*(y-ua.y))/area,w2=((ub.x-ua.x)*(y-ua.y)-(x-ua.x)*(ub.y-ua.y))/area,w0=1-w1-w2;
                    if(w0<-.02f||w1<-.02f||w2<-.02f)continue;
                    int i=y*Width+x;positions[i]=P[a]*w0+P[b]*w1+P[c]*w2;regions[i]=region;
                }
            }
            // Dilatation : quelques texels autour des îlots évitent les coutures sombres au filtrage.
            for(int pass=0;pass<4;pass++){var snapshot=(byte[])regions.Clone();
                for(int y=0;y<Height;y++)for(int x=0;x<Width;x++){int i=y*Width+x;if(snapshot[i]!=0)continue;
                    for(int k=0;k<4;k++){int nx=x+(k==0?1:k==1?-1:0),ny=y+(k==2?1:k==3?-1:0);if(nx<0||ny<0||nx>=Width||ny>=Height)continue;int j=ny*Width+nx;if(snapshot[j]!=0){positions[i]=positions[j];regions[i]=snapshot[j];break;}}}}
            // Bords libres du maillot : col (près de l'axe, en haut) et poignets (bout des manches).
            var edges=new Dictionary<long,int>();
            for(int t=0;t<index.Length;t+=3)for(int k=0;k<3;k++){int a=index[t+k],b=index[t+(k+1)%3];long key=a<b?((long)a<<32)|(uint)b:((long)b<<32)|(uint)a;edges.TryGetValue(key,out int used);edges[key]=used+1;}
            var neck=new List<Vector3>();var cuff=new List<Vector3>();
            foreach(var e in edges){if(e.Value!=1)continue;var a=P[(int)(e.Key>>32)];var b=P[(int)(e.Key&0xffffffff)];
                if(Mathf.Abs(a.x)<.16f&&Mathf.Abs(b.x)<.16f&&a.y>1.46f&&b.y>1.46f){neck.Add(a);neck.Add(b);}
                else if(Mathf.Abs(a.x)>.29f&&Mathf.Abs(b.x)>.29f){cuff.Add(a);cuff.Add(b);}}
            for(int i=0;i<n;i++){var p=positions[i];trimNeck[i]=trimCuff[i]=1;if(regions[i]==0)continue;
                if(p.y>1.40f&&Mathf.Abs(p.x)<.22f)trimNeck[i]=Nearest(p,neck);
                if(Mathf.Abs(p.x)>.26f)trimCuff[i]=Nearest(p,cuff);}
        }
        static float Nearest(Vector3 p,List<Vector3> segments)
        {
            float best=1;
            for(int s=0;s<segments.Count;s+=2){var a=segments[s];var ab=segments[s+1]-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,ab)/Mathf.Max(1e-8f,ab.sqrMagnitude));best=Mathf.Min(best,(a+ab*t-p).magnitude);}
            return best;
        }
    }
}
