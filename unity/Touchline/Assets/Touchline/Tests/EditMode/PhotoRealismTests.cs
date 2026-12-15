using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    // Réalisme 2 (feat/graphismes-realistes) : public en imposteurs, ciel photo, panneaux à partenaires, ressources Poly Haven.
    public sealed class PhotoRealismTests
    {
        static void Dispose(Object o){if(o!=null)Object.DestroyImmediate(o);}
        [Test] public void CrowdCardsFillEveryStandWithOneCheapMesh()
        {
            var cards=new CrowdCards(7);
            try{
                Assert.AreEqual(2*(9*6+10*4)+8*6,cards.Mesh.vertexCount/4,"Une carte par rang et par bloc (latérales, virages, second anneau)");
                Assert.Less(cards.Triangles,600,"Budget : moins de 600 triangles");Assert.AreEqual(1,cards.Mesh.subMeshCount,"Un seul appel de rendu");
                Assert.Less(CrowdCards.SeatSpacing,.6f,"Places plus serrées que les supporters 3D (1,2 m)");
                var before=cards.Mesh.vertices;cards.Advance(1,1,0);var after=cards.Mesh.vertices;
                var layout=CrowdCards.Layout();int home=0,away=0;
                for(int i=0;i<layout.Count;i++){float dy=after[i*4].y-before[i*4].y;if(layout[i].visiting)Assert.Less(Mathf.Abs(dy),.1f,"Visiteurs assis sur un but du club recevant");else if(dy>.1f)home++;}
                Assert.Greater(home,layout.Count/2,"Le public du club recevant se lève sur son but");Assert.AreEqual(0,away);
            }finally{Dispose(cards.Mesh);}
        }
        [Test] public void CrowdAtlasFollowsAttendanceAndKeepsCoverageInMips()
        {
            Texture2D full=null,empty=null;
            try{
                full=CrowdCards.Atlas(Color.red,Color.blue,Color.grey,1,3,true);empty=CrowdCards.Atlas(Color.red,Color.blue,Color.grey,0,3,true);
                Assert.AreEqual(CrowdCards.AtlasWidth,full.width);Assert.AreEqual(CrowdCards.AtlasHeight,full.height);
                float Coverage(Texture2D t,int mip){var p=t.GetPixels32(mip);return p.Count(c=>c.a>=115)/(float)p.Length;}
                Assert.Greater(Coverage(full,0),Coverage(empty,0)+.1f,"Places vides : dossiers seulement");
                Assert.Greater(Coverage(full,3),Coverage(full,0)*.7f,"Silhouettes conservées au loin (mipmaps à couverture)");
                var pixels=full.GetPixels32();int strip=CrowdCards.HomeEnd*CrowdCards.StripPixels;
                int red=0;for(int y=strip;y<strip+CrowdCards.StripPixels;y++)for(int x=0;x<CrowdCards.AtlasWidth;x++){var c=pixels[y*CrowdCards.AtlasWidth+x];if(c.a>0&&c.r>2*c.g+20&&c.r>2*c.b+20)red++;}
                Assert.Greater(red,CrowdCards.AtlasWidth*CrowdCards.StripPixels/20,"Virage populaire aux couleurs du club");
            }finally{Dispose(full);Dispose(empty);}
        }
        [Test] public void PhotoSkyDomeFacesTheSunAndCoversTheVisibleSky()
        {
            float sun=PhotoEnvironment.LightAzimuth(StadiumLighting.SunRotation);var mesh=StadiumSky.PhotoDome(sun);
            try{
                var v=mesh.vertices;var uv=mesh.uv;foreach(var p in v)Assert.AreEqual(StadiumSky.Radius,p.magnitude,1e-3f);
                Assert.That(uv.All(t=>t.y>=0&&t.y<1),"Lignes de la photo dans la texture (pas de bord répété)");
                // Point du dôme au milieu de la photo (u = SunU) à l'horizon : du côté d'où vient le soleil.
                int i=System.Array.FindIndex(uv,t=>Mathf.Abs(t.x-PhotoEnvironment.SunU)<1e-3f);var toward=-(StadiumLighting.SunRotation*Vector3.forward);
                Assert.Greater(Vector3.Dot(new Vector3(v[i].x,0,v[i].z).normalized,new Vector3(toward.x,0,toward.z).normalized),.99f);
            }finally{Dispose(mesh);}
        }
        [Test] public void BoardsShowPartnerNamesInContrastingInk()
        {
            var home=new Color(.1f,.2f,.6f);Texture2D plain=null,texts=null;
            try{
                plain=StadiumAtmosphere.BoardAtlas(home,Color.white);texts=StadiumAtmosphere.BoardAtlas(home,Color.white,new[]{"CMA CGM","Uber Eats"},true);
                Assert.AreEqual(plain.width,texts.width);Assert.AreEqual(plain.height,texts.height,"Mêmes UV que les motifs");
                var p=texts.GetPixels32();int ink=0,row=StadiumAtmosphere.BoardRowPixels;
                for(int y=row/3;y<row*2/3;y++)for(int x=0;x<StadiumAtmosphere.BoardAtlasWidth;x++)if(p[y*StadiumAtmosphere.BoardAtlasWidth+x].r>200)ink++;
                Assert.Greater(ink,40,"Lettres claires sur le bleu du club");
                Assert.AreEqual(plain.width,StadiumAtmosphere.BoardAtlas(home,Color.white,new string[0]).width,"Sans partenaires : motifs d'avant");
            }finally{Dispose(plain);Dispose(texts);}
        }
        [Test] public void PhotoMaterialsKeepTheProceduralBrightness()
        {
            var c=PhotoEnvironment.Compensate(new Color(.29f,.31f,.32f),PhotoEnvironment.ConcreteMean,PhotoEnvironment.ProceduralConcreteMean);
            Assert.AreEqual(new Color(.29f,.31f,.32f).linear.g*PhotoEnvironment.ProceduralConcreteMean,c.linear.g*PhotoEnvironment.ConcreteMean.g,1e-3f);
            Assert.AreEqual(PhotoEnvironment.Sky.Night,PhotoEnvironment.Choose(true,1));Assert.AreEqual(PhotoEnvironment.Sky.Overcast,PhotoEnvironment.Choose(false,.8f));Assert.AreEqual(PhotoEnvironment.Sky.Day,PhotoEnvironment.Choose(false,.2f));
            Assert.IsFalse(PhotoEnvironment.Enabled(BroadcastGrade.LowQuality),"Économie : rendu procédural léger");
            foreach(var name in new[]{"sky_day","sky_overcast","sky_night","concrete_albedo","concrete_normal","metal_albedo","turf_detail","turf_normal"})
                Assert.IsNotNull(PhotoEnvironment.Load<Texture2D>(name),name+" (Resources/Rendering/PolyHaven)");
            foreach(var name in new[]{"refl_day","refl_overcast","refl_night"})Assert.AreEqual(UnityEngine.Rendering.TextureDimension.Cube,PhotoEnvironment.Load<Texture>(name).dimension,name+" importé en cubemap");
            Assert.IsNotNull(Resources.Load<Material>(CrowdCards.MaterialPath));Assert.IsNotNull(Resources.Load<Material>(PhotoEnvironment.NormalMaterialPath));
        }
        [Test] public void PhotoAmbientKeepsTheTopIrradiance()
        {
            var mode=RenderSettings.ambientMode;var probe=RenderSettings.ambientProbe;var sky=RenderSettings.ambientSkyColor;var eq=RenderSettings.ambientEquatorColor;var ground=RenderSettings.ambientGroundColor;
            try{
                RenderSettings.ambientSkyColor=StadiumLighting.DayAmbient;RenderSettings.ambientEquatorColor=StadiumLighting.DayEquator;RenderSettings.ambientGroundColor=StadiumLighting.DayGround;
                Assert.IsTrue(PhotoEnvironment.ApplyAmbient(PhotoEnvironment.Sky.Day,PhotoEnvironment.LightAzimuth(StadiumLighting.SunRotation)));
                var r=new Color[1];RenderSettings.ambientProbe.Evaluate(new[]{Vector3.up},r);var want=StadiumLighting.DayAmbient.linear;
                Assert.AreEqual(.2126f*want.r+.7152f*want.g+.0722f*want.b,.2126f*r[0].r+.7152f*r[0].g+.0722f*r[0].b,.01f,"Même éclairement du dessus qu'avant");
                Assert.IsFalse(PhotoEnvironment.ApplyAmbient(PhotoEnvironment.Sky.Night,0),"La nuit : ambiance des projecteurs inchangée");
            }finally{RenderSettings.ambientMode=mode;RenderSettings.ambientProbe=probe;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=eq;RenderSettings.ambientGroundColor=ground;}
        }
    }
}
