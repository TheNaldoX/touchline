using System.Collections.Generic;
using UnityEngine;

namespace Touchline
{
    // Public dense en imposteurs : une carte verticale par rang et par bloc de sièges, texturée
    // d'une rangée de supporters (têtes, épaules, maillots, écharpes) générée au lancement du
    // match aux couleurs des deux clubs. Les places vides montrent le dossier du siège ; leur
    // part suit l'affluence. Les supporters 3D (StadiumAtmosphere) restent devant : les cartes
    // remplissent les places entre eux (pas de 0,575 m au lieu de 1,2 m).
    // Coût : ~240 quadrilatères (≈ 480 triangles), 1 appel de rendu (Unlit, découpe alpha), une
    // texture 1024 × 256 ; vertices recalculés au plus TickRate fois par seconde (balancement,
    // levée et sauts sur un but). Qualités moyenne et haute seulement.
    public sealed class CrowdCards
    {
        public const string MaterialPath="Rendering/CrowdCard";
        public const int AtlasWidth=1024,StripPixels=64,Strips=4,AtlasHeight=StripPixels*Strips;
        public const int SeatPixels=32;                                   // largeur d'une place dans l'atlas
        public const float CardHeight=1.15f;                              // m : du dessus de la marche au sommet des têtes
        public const float SeatSpacing=CardHeight*SeatPixels/StripPixels; // m entre deux places (0,575)
        public const float StripLength=AtlasWidth/SeatPixels*SeatSpacing; // m couverts par une rangée de l'atlas (18,4)
        public const int Mixed=0,MixedAlt=1,HomeEnd=2,AwaySection=3;      // rangées de l'atlas
        public const float BehindSeat=.32f;                               // m : carte derrière le centre des supporters 3D
        const float Cutoff=.45f;                                          // seuil de découpe alpha (matière)

        // Atlas (sRGB) : 4 rangées de 32 places ; alpha 1 = supporter ou dossier, 0 = vide (rang de derrière visible).
        public static Texture2D Atlas(Color home,Color away,Color seat,float occupancy,uint seed,bool readable=false)
        {
            var pixels=new Color32[AtlasWidth*AtlasHeight];
            for(int strip=0;strip<Strips;strip++)for(int place=0;place<AtlasWidth/SeatPixels;place++)
                DrawPlace(pixels,strip,place,home,away,seat,occupancy,Hash(seed,(uint)(strip*977+place)));
            var texture=new Texture2D(AtlasWidth,AtlasHeight,TextureFormat.RGBA32,true){name="Crowd cards",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=2};
            texture.wrapModeV=TextureWrapMode.Clamp;
            // Niveaux de mipmap à couverture conservée : sans cela, la découpe alpha efface les supporters au loin.
            var level=pixels;int w=AtlasWidth,h=AtlasHeight;texture.SetPixels32(level,0);
            for(int mip=1;mip<texture.mipmapCount;mip++){level=Downsample(level,w,h,out w,out h);texture.SetPixels32(level,mip);}
            texture.Apply(false,!readable);return texture;
        }
        static uint Hash(uint a,uint b){uint h=a*2654435761u^b*2246822519u;h^=h>>15;h*=2246822519u;h^=h>>13;h*=3266489917u;h^=h>>16;return h;}
        static float Unit(uint h,int shift)=>((h>>shift)&255)/255f;
        static readonly Color[] Skins={new Color(.93f,.76f,.64f),new Color(.82f,.62f,.48f),new Color(.64f,.45f,.32f),new Color(.42f,.28f,.2f),new Color(.29f,.19f,.14f)};
        static readonly Color[] Hairs={new Color(.08f,.06f,.05f),new Color(.24f,.15f,.08f),new Color(.45f,.32f,.18f),new Color(.72f,.6f,.38f),new Color(.55f,.55f,.55f)};
        static readonly Color[] Neutrals={new Color(.1f,.12f,.16f),new Color(.85f,.85f,.83f),new Color(.32f,.33f,.36f),new Color(.16f,.2f,.32f),new Color(.45f,.12f,.12f),new Color(.2f,.3f,.22f),new Color(.6f,.55f,.45f),new Color(.72f,.18f,.16f),new Color(.12f,.38f,.55f),new Color(.9f,.78f,.25f),new Color(.78f,.30f,.12f),new Color(.3f,.18f,.35f),new Color(.1f,.45f,.38f)};
        // Part des supporters aux couleurs du club par rangée de l'atlas (le reste en habits neutres).
        static float ClubShare(int strip)=>strip==HomeEnd||strip==AwaySection?.75f:.36f;
        static void DrawPlace(Color32[] pixels,int strip,int place,Color home,Color away,Color seat,float occupancy,uint h)
        {
            int x0=place*SeatPixels,y0=strip*StripPixels;
            void Put(int x,int y,Color c,float shade){x=Mathf.Clamp(x,0,SeatPixels-1)+x0;if(y<0||y>=StripPixels)return;c*=shade;c.a=1;pixels[(y0+y)*AtlasWidth+x]=c;}
            // Dossier du siège (visible aux places vides et autour des épaules).
            int backLeft=4,backRight=SeatPixels-4,backTop=26;
            for(int y=6;y<backTop;y++)for(int x=backLeft;x<backRight;x++){if(y>=backTop-2&&(x==backLeft||x==backRight-1))continue;Put(x,y,seat,.85f+.15f*(y-6)/(backTop-6f));}
            if(Unit(h,0)>=occupancy)return;
            bool club=Unit(h,8)<ClubShare(strip);var clubColor=strip==AwaySection?away:home;
            if(strip<HomeEnd&&club&&Unit(h,16)<.15f)clubColor=away; // quelques visiteurs dispersés dans les tribunes latérales
            var shirt=club?clubColor:Neutrals[(int)(Unit(h,16)*Neutrals.Length)%Neutrals.Length];
            var skin=Skins[(int)(Unit(h,24)*Skins.Length)%Skins.Length];var hair=Hairs[(int)(Unit(Hash(h,7),0)*Hairs.Length)%Hairs.Length];
            uint h2=Hash(h,11);
            int lean=Mathf.RoundToInt((Unit(h2,0)-.5f)*6);          // px : penché à gauche ou à droite
            int shoulders=10+(int)(Unit(h2,8)*4);                    // demi-largeur des épaules (px)
            int torsoTop=34+(int)(Unit(h2,16)*6);                    // px : taille assis
            int cx=SeatPixels/2+lean;
            if(CrowdBank.Available){ // sprites rendus sous Blender (CrowdBank), recomposés aux couleurs du jeu ; sinon dessin procédural ci-dessous
                int variant=(int)(Hash(h,29)%(uint)CrowdBank.Variants);var cloth=shirt;var neutral=new Color(.16f,.16f,.18f);
                for(int y=0;y<StripPixels;y++)for(int x=0;x<SeatPixels;x++){
                    if(!CrowdBank.Sample(variant,x,y,SeatPixels,StripPixels,cloth,hair,skin,neutral,out var c,out float alpha))continue;
                    int px=x0+Mathf.Clamp(x+lean/3,0,SeatPixels-1),index=(y0+y)*AtlasWidth+px;var under=pixels[index];
                    float u=under.a/255f,total=alpha+u*(1-alpha);
                    var blended=total<=0?Color.clear:(c*alpha+new Color(under.r/255f,under.g/255f,under.b/255f)*(u*(1-alpha)))/total;
                    pixels[index]=new Color32((byte)(Mathf.Clamp01(blended.r)*255),(byte)(Mathf.Clamp01(blended.g)*255),(byte)(Mathf.Clamp01(blended.b)*255),(byte)(Mathf.Clamp01(Mathf.Max(total,u))*255));
                }
                if(strip==HomeEnd&&Unit(Hash(h,17),0)<.2f)for(int y=StripPixels-5;y<StripPixels-1;y++)for(int x=0;x<SeatPixels;x++)Put(x,y,(x/4)%2==0?home:Color.Lerp(Color.white,home,.25f),.95f);
                return;
            }
            // Buste : épaules arrondies, plus clair en haut, côtés ombrés (volume).
            for(int y=10;y<=torsoTop;y++){
                float t=(y-10f)/(torsoTop-10f);int half=Mathf.RoundToInt(Mathf.Lerp(shoulders-2,shoulders,t));
                if(y>torsoTop-3)half-=(y-(torsoTop-3))*2;
                for(int x=-half;x<=half;x++){float side=1-.42f*Mathf.Abs(x)/(float)Mathf.Max(1,half);Put(cx+x,y,shirt,(.62f+.42f*t)*side);}
            }
            // Bras le long du corps (plus sombres que le buste : séparent les silhouettes) et col en V.
            for(int y=12;y<=torsoTop-7;y++){int half=Mathf.RoundToInt(Mathf.Lerp(shoulders-2,shoulders,(y-10f)/(torsoTop-10f)));
                for(int d=1;d<=2;d++){Put(cx-half-d,y,shirt,.5f);Put(cx+half+d,y,shirt,.5f);}}
            for(int k=0;k<3;k++)for(int x=-2+k;x<=2-k;x++)Put(cx+x,torsoTop-k,skin,.85f);
            // Cou et tête (ellipse), cheveux sur le haut ; quelques casquettes aux couleurs du club.
            for(int y=torsoTop+1;y<=torsoTop+2;y++)for(int x=-2;x<=2;x++)Put(cx+x,y,skin,.8f);
            float hx=cx+Mathf.Round((Unit(h2,24)-.5f)*2),hy=torsoTop+9;const float rx=5.2f,ry=6.4f;
            uint h3=Hash(h,13);bool cap=club&&Unit(h3,0)<.2f;
            float hairCut=Unit(h3,8)<.12f?2:-.15f+Unit(h3,16)*.35f; // dy (−1 bas, 1 haut) au-dessus duquel on voit les cheveux ; 12 % sans cheveux visibles
            for(int y=(int)(hy-ry);y<=(int)(hy+ry+1);y++)for(int x=(int)(hx-rx-1);x<=(int)(hx+rx+1);x++){
                float dx=(x+.5f-hx)/rx,dy=(y+.5f-hy)/ry;if(dx*dx+dy*dy>1)continue;
                var c=cap&&dy>.1f?clubColor:dy>hairCut?hair:skin;Put(x,y,c,1-.18f*Mathf.Max(0,dx));
            }
            // Virage populaire : écharpe tendue au-dessus de la tête pour un supporter sur cinq.
            if(strip==HomeEnd&&Unit(Hash(h,17),0)<.2f)for(int y=StripPixels-5;y<StripPixels-1;y++)for(int x=0;x<SeatPixels;x++)Put(x,y,(x/4)%2==0?home:Color.Lerp(Color.white,home,.25f),.95f);
        }
        // Réduction 2 × 2 : couleur moyenne des pixels opaques, alpha relevé (couverture) pour que la découpe garde les silhouettes.
        const float CoverageBoost=1.35f;
        static Color32[] Downsample(Color32[] src,int w,int h,out int nw,out int nh)
        {
            nw=Mathf.Max(1,w/2);nh=Mathf.Max(1,h/2);var dst=new Color32[nw*nh];
            for(int y=0;y<nh;y++)for(int x=0;x<nw;x++){
                int r=0,g=0,b=0,a=0,n=0;
                for(int j=0;j<2;j++)for(int i=0;i<2;i++){var c=src[Mathf.Min(h-1,y*2+j)*w+Mathf.Min(w-1,x*2+i)];a+=c.a;if(c.a>0){r+=c.r;g+=c.g;b+=c.b;n++;}}
                byte alpha=(byte)Mathf.Clamp(Mathf.RoundToInt(a/4f*CoverageBoost),0,255);
                dst[y*nw+x]=n==0?new Color32(0,0,0,0):new Color32((byte)(r/n),(byte)(g/n),(byte)(b/n),alpha);
            }
            return dst;
        }

        // Carte : bas au milieu (pied), direction de la rangée (right), longueur, rangée de l'atlas, phase de balancement.
        public struct Card{public Vector3 foot,right;public float length;public int strip;public bool visiting,home;public float phase;}
        // Emplacements reprenant les rangs de StadiumGeometry et StadiumAtmosphere (tribunes latérales, virages, second anneau).
        public static List<Card> Layout()
        {
            var cards=new List<Card>();uint n=0;
            void Add(Vector3 foot,Vector3 right,float length,int strip,bool visiting){uint h=Hash(0x5eed,n++);cards.Add(new Card{foot=foot,right=right,length=length,strip=strip,visiting=visiting,home=!visiting,phase=Unit(h,0)*2*Mathf.PI});}
            for(int side=-1;side<=1;side+=2){
                for(int row=0;row<SideRows;row++)for(int block=0;block<SideBlocks;block++)
                    Add(new Vector3(-47+block*18.8f,row*SideRise+SideTread,side*(39+row*SideDepth+BehindSeat)),side>0?Vector3.right:Vector3.left,SideBlockLength,(row+block)%2==0?Mixed:MixedAlt,false);
                for(int row=0;row<EndRows;row++)for(int block=0;block<EndBlocks;block++){
                    bool away=side==1&&block==3;
                    Add(new Vector3(side*(60+row*EndDepth+BehindSeat),row*EndRise+EndTread,-31.5f+block*21),side>0?Vector3.back:Vector3.forward,EndBlockLength,side==StadiumAtmosphere.HomeEndSide?HomeEnd:away?AwaySection:Mixed,away);
                }
            }
            for(int row=0;row<StadiumGeometry.UpperTierRows;row++)for(int part=0;part<UpperParts;part++)
                Add(new Vector3(-57.6f+(part+.5f)*UpperPartLength,StadiumGeometry.UpperTierBase+row*StadiumGeometry.UpperRowRise,-(StadiumGeometry.UpperTierFront+row*StadiumGeometry.UpperRowDepth+BehindSeat)),Vector3.left,UpperPartLength,(row+part)%2==0?Mixed:MixedAlt,false);
            return cards;
        }
        const int SideRows=9,SideBlocks=6,EndRows=10,EndBlocks=4,UpperParts=6;
        const float SideRise=.65f,SideDepth=1.1f,SideTread=.3f,SideBlockLength=17.1f; // m (StadiumGeometry.Stand)
        const float EndRise=.7f,EndDepth=1.15f,EndTread=.325f,EndBlockLength=17.4f;    // m (StadiumGeometry.EndStand)
        const float UpperPartLength=19.2f;                                             // m : 115,2 m de second anneau en 6 cartes

        public readonly Mesh Mesh;readonly List<Card> cards;readonly Vector3[] vertices;float time,tick,homeLevel,awayLevel;
        public CrowdCards(uint seed)
        {
            cards=Layout();vertices=new Vector3[cards.Count*4];var uv=new Vector2[vertices.Length];var normals=new Vector3[vertices.Length];var triangles=new int[cards.Count*6];
            for(int i=0;i<cards.Count;i++){
                var c=cards[i];float v0=c.strip/(float)Strips,v1=(c.strip+1)/(float)Strips;
                float u0=Unit(Hash(seed,(uint)i),0),u1=u0+c.length/StripLength;
                uv[i*4]=new Vector2(u0,v0);uv[i*4+1]=new Vector2(u0,v1);uv[i*4+2]=new Vector2(u1,v1);uv[i*4+3]=new Vector2(u1,v0);
                var facing=Vector3.Cross(Vector3.up,c.right);for(int k=0;k<4;k++)normals[i*4+k]=facing;
                triangles[i*6]=i*4;triangles[i*6+1]=i*4+1;triangles[i*6+2]=i*4+2;triangles[i*6+3]=i*4;triangles[i*6+4]=i*4+2;triangles[i*6+5]=i*4+3;
            }
            Place(0,0);
            Mesh=new Mesh{name="Crowd cards"};Mesh.MarkDynamic();Mesh.vertices=vertices;Mesh.uv=uv;Mesh.normals=normals;Mesh.triangles=triangles;
            Mesh.bounds=new Bounds(Vector3.zero,new Vector3(170,40,130)); // stade entier : jamais écarté par le frustum pendant un saut
        }
        public int Triangles=>cards.Count*2;
        // Hauteur (m) d'une carte : balancement léger, levée et sauts quand son camp marque (CrowdReaction).
        public const float SwayHeight=.045f,SwayRate=.5f;      // m, oscillations par seconde
        public const float TickRate=20f;                        // mises à jour par seconde au plus
        public static float Lift(Card card,float time,float homeExcitement,float awayExcitement)
        {
            float excite=card.visiting?awayExcitement:homeExcitement;
            float sway=SwayHeight*Mathf.Sin(2*Mathf.PI*SwayRate*time+card.phase);
            float jump=CrowdReaction.JumpHeight*Mathf.Abs(Mathf.Sin(Mathf.PI*CrowdReaction.JumpRate*time+card.phase));
            return sway+excite*(CrowdReaction.StandLift+jump);
        }
        void Place(float homeExcitement,float awayExcitement)
        {
            for(int i=0;i<cards.Count;i++){
                var c=cards[i];var half=c.right*(c.length*.5f);var foot=c.foot+Vector3.up*Lift(c,time,homeExcitement,awayExcitement);
                vertices[i*4]=foot-half;vertices[i*4+1]=foot-half+Vector3.up*CardHeight;vertices[i*4+2]=foot+half+Vector3.up*CardHeight;vertices[i*4+3]=foot+half;
            }
        }
        public void Advance(float delta,float homeExcitement,float awayExcitement)
        {
            time+=delta;tick+=delta;if(tick<1f/TickRate)return;
            // Se lever prend CrowdReaction.RiseTime : approche lissée de l'excitation (pas de saut instantané de 0,3 m).
            float k=Mathf.Clamp01(tick/CrowdReaction.RiseTime);tick=0;
            homeLevel+=(Mathf.Clamp01(homeExcitement)-homeLevel)*k;awayLevel+=(Mathf.Clamp01(awayExcitement)-awayLevel)*k;
            Place(homeLevel,awayLevel);Mesh.vertices=vertices;
        }
        public static Material Material(Texture2D atlas,Color light)
        {
            var template=Resources.Load<Material>(MaterialPath);if(template==null)return null;
            var m=new Material(template){name="Crowd cards"};light.a=1;m.color=light;m.mainTexture=atlas;m.SetFloat("_Cutoff",Cutoff);m.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Off);return m;
        }
    }
}
