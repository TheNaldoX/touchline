using System.Collections.Generic;
using UnityEngine;

namespace Touchline
{
    public static class FootballBootMesh
    {
        /// <summary>Longueur de référence du chausson (m) pour la stature du maillage source.</summary>
        public const float Length=.29f;
        static Mesh shared;
        public static Mesh Shared
        {
            get{
                if(shared!=null)return shared;
                // Rounded sections: heel/collar, instep, toe and toe cap.
                // The collar overlaps the sock around the ankle joint.
                // Longueur .29 m pour une stature de 1,82 m (~28,7 cm à 1,80 m, empreinte au sol inchangée), largeur max ~.10 m, hauteur au cou-de-pied ~.10 m.
                float[] z={-.07f,.025f,.15f,.22f},width={.040f,.050f,.048f,.022f},top={.095f,.035f,-.012f,-.02f};
                var vertices=new Vector3[34];var triangles=new List<int>(192);
                for(int section=0;section<4;section++)for(int edge=0;edge<8;edge++){
                    float angle=edge*Mathf.PI/4;float middle=(top[section]-.065f)*.5f,half=(top[section]+.065f)*.5f;
                    vertices[section*8+edge]=new Vector3(Mathf.Cos(angle)*width[section],middle+Mathf.Sin(angle)*half,z[section]);
                    if(section<3){int a=section*8+edge,b=section*8+(edge+1)%8,c=a+8,d=b+8;triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(b);triangles.Add(d);triangles.Add(c);}
                }
                vertices[32]=new Vector3(0,.02f,z[0]);vertices[33]=new Vector3(0,-.03f,z[3]);
                for(int edge=0;edge<8;edge++){triangles.Add(32);triangles.Add((edge+1)%8);triangles.Add(edge);triangles.Add(33);triangles.Add(24+edge);triangles.Add(24+(edge+1)%8);}
                shared=new Mesh{name="Football boot with ankle collar"};shared.vertices=vertices;shared.SetTriangles(triangles,0);shared.RecalculateNormals();shared.RecalculateBounds();return shared;
            }
        }

        // ---- Chaussure detaillee (plans proches) ----
        // Meme encombrement que le chausson simple ci-dessus, qui reste le volume de contact (appuis, tests) : tige galbee,
        // semelle, sept crampons, bout et contrefort d'une autre teinte, lacets. Forme generique, sans motif de marque.
        // Une seule matiere : chaque sommet lit sa teinte dans une palette de PaletteCells cases (texture 4 x 1).
        public const int PaletteCells=4,UpperCell=0,SoleCell=1,AccentCell=2,LaceCell=3;
        public const float SoleY=-.065f;        // m : dessous des crampons, comme le chausson simple
        const float StudHeight=.012f,PlateThickness=.008f; // m
        const float UpperBase=SoleY+StudHeight+PlateThickness; // m : bas de la tige
        const int Ring=12;                      // points par section de la tige
        // Sections de la tige, du talon a la pointe : position (z), demi-largeur, hauteur du dessus (m).
        static readonly float[] SectionZ={-.066f,-.050f,-.020f,.025f,.060f,.100f,.150f,.190f,.214f};
        static readonly float[] SectionWidth={.030f,.040f,.042f,.050f,.050f,.050f,.048f,.038f,.022f};
        static readonly float[] SectionTop={.085f,.095f,.090f,.035f,.012f,-.004f,-.014f,-.024f,-.034f};
        const int ToeCapFrom=6;                 // bandes a partir de celle-ci : bout d'une autre teinte
        const int HeelBands=2;                  // bandes du talon dont la moitie basse forme le contrefort
        static readonly float[] LaceZ={.040f,.062f,.084f,.106f}; // m : barrettes de lacets sur le cou-de-pied
        static readonly Vector2[] Studs={new Vector2(.026f,.150f),new Vector2(-.026f,.150f),new Vector2(.028f,.095f),new Vector2(-.028f,.095f),new Vector2(0,.185f),new Vector2(.020f,-.040f),new Vector2(-.020f,-.040f)}; // (x,z) en m
        static Mesh detailed;
        public static Mesh Detailed
        {
            get{
                if(detailed!=null)return detailed;
                var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();
                int sections=SectionZ.Length;var grid=new Vector3[sections,Ring];var gridNormal=new Vector3[sections,Ring];
                for(int i=0;i<sections;i++)for(int k=0;k<Ring;k++)grid[i,k]=RingPoint(i,k);
                // Normales lisses de la tige : differences centrees le long de la chaussure et autour de la section.
                for(int i=0;i<sections;i++)for(int k=0;k<Ring;k++){
                    var along=grid[Mathf.Min(i+1,sections-1),k]-grid[Mathf.Max(i-1,0),k];var around=grid[i,(k+1)%Ring]-grid[i,(k+Ring-1)%Ring];
                    var n=Vector3.Cross(around,along).normalized;var outward=grid[i,k]-new Vector3(0,(SectionTop[i]+UpperBase)*.5f,SectionZ[i]);
                    gridNormal[i,k]=Vector3.Dot(n,outward)<0?-n:n;
                }
                for(int i=0;i<sections-1;i++)for(int k=0;k<Ring;k++){
                    int next=(k+1)%Ring;bool lower=k>=Ring/2; // k = 6..11 : moitie basse de la section
                    int cell=i>=ToeCapFrom?AccentCell:i<HeelBands&&lower?AccentCell:UpperCell;
                    var centre=new Vector3(0,(SectionTop[i]+UpperBase)*.5f,(SectionZ[i]+SectionZ[i+1])*.5f);
                    Smooth(grid[i,k],grid[i,next],grid[i+1,k],gridNormal[i,k],gridNormal[i,next],gridNormal[i+1,k],centre,cell,vertices,normals,uv);
                    Smooth(grid[i,next],grid[i+1,next],grid[i+1,k],gridNormal[i,next],gridNormal[i+1,next],gridNormal[i+1,k],centre,cell,vertices,normals,uv);
                }
                // Fermetures : talon (teinte du contrefort) et pointe (teinte du bout).
                var heel=new Vector3(0,.02f,-.07f);var toe=new Vector3(0,-.04f,.22f);var inside=new Vector3(0,0,.07f);
                for(int k=0;k<Ring;k++){
                    Flat(heel,grid[0,k],grid[0,(k+1)%Ring],inside,k>=Ring/2?AccentCell:UpperCell,vertices,normals,uv);
                    Flat(toe,grid[sections-1,k],grid[sections-1,(k+1)%Ring],inside,AccentCell,vertices,normals,uv);
                }
                // Lacets : barrettes en travers du cou-de-pied.
                foreach(float z in LaceZ){float top=TopAt(z);Box(new Vector3(0,top+.001f,z),new Vector3(.019f,.003f,.0045f),LaceCell,vertices,normals,uv);}
                // Semelle : plaque qui suit le contour de la tige, un peu plus large.
                float plateTop=UpperBase,plateBottom=SoleY+StudHeight;const float Lip=.002f;
                for(int i=0;i<sections-1;i++){
                    float w0=SectionWidth[i]+Lip,w1=SectionWidth[i+1]+Lip,z0=SectionZ[i],z1=SectionZ[i+1];var centre=new Vector3(0,(plateTop+plateBottom)*.5f,(z0+z1)*.5f);
                    for(int side=-1;side<=1;side+=2)Quad(new Vector3(side*w0,plateTop,z0),new Vector3(side*w1,plateTop,z1),new Vector3(side*w1,plateBottom,z1),new Vector3(side*w0,plateBottom,z0),centre,SoleCell,vertices,normals,uv);
                    Quad(new Vector3(-w0,plateBottom,z0),new Vector3(w0,plateBottom,z0),new Vector3(w1,plateBottom,z1),new Vector3(-w1,plateBottom,z1),centre,SoleCell,vertices,normals,uv);
                }
                {float w=SectionWidth[0]+Lip,z=SectionZ[0];Quad(new Vector3(-w,plateTop,z),new Vector3(w,plateTop,z),new Vector3(w,plateBottom,z),new Vector3(-w,plateBottom,z),inside,SoleCell,vertices,normals,uv);
                 w=SectionWidth[sections-1]+Lip;z=SectionZ[sections-1];Quad(new Vector3(-w,plateTop,z),new Vector3(w,plateTop,z),new Vector3(w,plateBottom,z),new Vector3(-w,plateBottom,z),inside,SoleCell,vertices,normals,uv);}
                // Crampons : troncs de pyramide sous la plaque.
                foreach(var stud in Studs){
                    const float Base=.008f,Tip=.005f;var centre=new Vector3(stud.x,(plateBottom+SoleY)*.5f,stud.y);
                    var top=new Vector3[4];var bottom=new Vector3[4];
                    for(int c=0;c<4;c++){float sx=c==0||c==3?-1:1,sz=c<2?-1:1;top[c]=new Vector3(stud.x+sx*Base,plateBottom,stud.y+sz*Base);bottom[c]=new Vector3(stud.x+sx*Tip,SoleY,stud.y+sz*Tip);}
                    for(int c=0;c<4;c++)Quad(top[c],top[(c+1)%4],bottom[(c+1)%4],bottom[c],centre,SoleCell,vertices,normals,uv);
                    Quad(bottom[0],bottom[1],bottom[2],bottom[3],centre,SoleCell,vertices,normals,uv);
                }
                var triangles=new int[vertices.Count];for(int i=0;i<triangles.Length;i++)triangles[i]=i;
                detailed=new Mesh{name="Detailed football boot"};detailed.SetVertices(vertices);detailed.SetNormals(normals);detailed.SetUVs(0,uv);detailed.SetTriangles(triangles,0);detailed.RecalculateBounds();return detailed;
            }
        }
        // Section de la tige : plus carree vers la semelle qu'une ellipse (exposants < 1), dessus arrondi.
        static Vector3 RingPoint(int section,int k)
        {
            float angle=k*2*Mathf.PI/Ring,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            float middle=(SectionTop[section]+UpperBase)*.5f,half=(SectionTop[section]-UpperBase)*.5f;
            return new Vector3(Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.7f)*SectionWidth[section],middle+Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),s<0?.6f:.9f)*half,SectionZ[section]);
        }
        // Hauteur du dessus de la tige a la position z (interpolation entre sections).
        public static float TopAt(float z)
        {
            for(int i=0;i<SectionZ.Length-1;i++)if(z<=SectionZ[i+1])return Mathf.Lerp(SectionTop[i],SectionTop[i+1],Mathf.InverseLerp(SectionZ[i],SectionZ[i+1],z));
            return SectionTop[SectionTop.Length-1];
        }
        static Vector2 CellUv(int cell)=>new Vector2((cell+.5f)/PaletteCells,.5f);
        // Triangle a normales fournies ; l'ordre des sommets est retourne si la face regarde vers inside.
        static void Smooth(Vector3 a,Vector3 b,Vector3 c,Vector3 na,Vector3 nb,Vector3 nc,Vector3 inside,int cell,List<Vector3> vertices,List<Vector3> normals,List<Vector2> uv)
        {
            bool flip=Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3-inside)<0;
            vertices.Add(a);normals.Add(na);if(flip){vertices.Add(c);normals.Add(nc);vertices.Add(b);normals.Add(nb);}else{vertices.Add(b);normals.Add(nb);vertices.Add(c);normals.Add(nc);}
            var cellUv=CellUv(cell);uv.Add(cellUv);uv.Add(cellUv);uv.Add(cellUv);
        }
        static void Flat(Vector3 a,Vector3 b,Vector3 c,Vector3 inside,int cell,List<Vector3> vertices,List<Vector3> normals,List<Vector2> uv)
        {
            var n=Vector3.Cross(b-a,c-a);if(n.sqrMagnitude<1e-14f)return;n.Normalize();if(Vector3.Dot(n,(a+b+c)/3-inside)<0)n=-n;
            Smooth(a,b,c,n,n,n,inside,cell,vertices,normals,uv);
        }
        static void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 inside,int cell,List<Vector3> vertices,List<Vector3> normals,List<Vector2> uv){Flat(a,b,c,inside,cell,vertices,normals,uv);Flat(a,c,d,inside,cell,vertices,normals,uv);}
        static void Box(Vector3 centre,Vector3 half,int cell,List<Vector3> vertices,List<Vector3> normals,List<Vector2> uv)
        {
            for(int axis=0;axis<3;axis++)for(int sign=-1;sign<=1;sign+=2){
                var n=Vector3.zero;n[axis]=sign;var u=Vector3.zero;u[(axis+1)%3]=half[(axis+1)%3];var v=Vector3.zero;v[(axis+2)%3]=half[(axis+2)%3];var face=centre+n*half[axis];
                Quad(face-u-v,face+u-v,face+u+v,face-u+v,centre,cell,vertices,normals,uv);
            }
        }
        // Teintes de la palette pour une chaussure de couleur upper : tige, semelle, bout et contrefort, lacets.
        public static Color[] Palette(Color upper)
        {
            float luma=upper.grayscale;
            if(luma<.2f)return new[]{upper,new Color(.72f,.73f,.75f),new Color(.9f,.9f,.9f),new Color(.9f,.9f,.9f)};          // noire : semelle grise, bout et lacets blancs
            if(luma>.8f&&Mathf.Max(upper.r,upper.g,upper.b)-Mathf.Min(upper.r,upper.g,upper.b)<.1f)
                return new[]{upper,new Color(.06f,.065f,.075f),new Color(.1f,.11f,.13f),new Color(.1f,.11f,.13f)};            // blanche : semelle, bout et lacets noirs
            var laces=luma>.6f?new Color(.08f,.085f,.1f):new Color(.92f,.92f,.92f); // lacets sombres sur une teinte claire, blancs sinon
            return new[]{upper,new Color(.06f,.065f,.075f),new Color(upper.r*.38f,upper.g*.38f,upper.b*.38f),laces}; // vive : semelle noire, bout ton sur ton
        }
        public static Texture2D PaletteTexture(Color upper)
        {
            var texture=new Texture2D(PaletteCells,1,TextureFormat.RGBA32,false){name="Boot palette",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};
            texture.SetPixels(Palette(upper));texture.Apply(false,true);return texture;
        }
    }
}
