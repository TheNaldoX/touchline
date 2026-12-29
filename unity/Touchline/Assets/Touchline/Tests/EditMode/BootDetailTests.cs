using System.Linq;
using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    public class BootDetailTests
    {
        [Test] public void DetailedBootKeepsTheFootprintOfTheContactVolume()
        {
            var simple=FootballBootMesh.Shared;var detailed=FootballBootMesh.Detailed;Assert.AreSame(detailed,FootballBootMesh.Detailed);
            Assert.AreEqual(simple.bounds.min.y,detailed.bounds.min.y,1e-4f,"Meme dessous de semelle : la chaussure detaillee ne s'enfonce pas dans le gazon");
            Assert.AreEqual(FootballBootMesh.SoleY,detailed.bounds.min.y,1e-4f);
            Assert.That(detailed.bounds.size.z,Is.InRange(.27f,.30f));Assert.That(detailed.bounds.max.z,Is.EqualTo(simple.bounds.max.z).Within(.005f));Assert.That(detailed.bounds.min.z,Is.EqualTo(simple.bounds.min.z).Within(.005f));
            Assert.LessOrEqual(detailed.bounds.max.x,simple.bounds.max.x+.004f,"Largeur du chausson, plus le debord de la semelle");Assert.AreEqual(-detailed.bounds.min.x,detailed.bounds.max.x,1e-4f,"Symetrique");
            Assert.That(detailed.bounds.max.y,Is.EqualTo(simple.bounds.max.y).Within(.005f),"Meme hauteur de col sur la cheville");
        }
        [Test] public void DetailedBootStaysCheapAndWellFormed()
        {
            var mesh=FootballBootMesh.Detailed;int triangles=(int)mesh.GetIndexCount(0)/3;
            Assert.AreEqual(1,mesh.subMeshCount,"Un seul appel de rendu par chaussure");Assert.That(triangles,Is.InRange(250,450));
            var vertices=mesh.vertices;var normals=mesh.normals;var uv=mesh.uv;var index=mesh.triangles;
            Assert.AreEqual(vertices.Length,normals.Length);Assert.AreEqual(vertices.Length,uv.Length);
            foreach(var n in normals)Assert.AreEqual(1,n.magnitude,1e-3f);
            // Chaque sommet lit le centre d'une case de la palette.
            var cells=new System.Collections.Generic.HashSet<int>();
            foreach(var t in uv){float cell=t.x*FootballBootMesh.PaletteCells-.5f;Assert.AreEqual(Mathf.Round(cell),cell,1e-4f);Assert.AreEqual(.5f,t.y,1e-5f);cells.Add(Mathf.RoundToInt(cell));}
            CollectionAssert.AreEquivalent(new[]{FootballBootMesh.UpperCell,FootballBootMesh.SoleCell,FootballBootMesh.AccentCell,FootballBootMesh.LaceCell},cells);
            // Faces orientees comme leurs normales (aucune face retournee).
            for(int i=0;i<index.Length;i+=3){
                var face=Vector3.Cross(vertices[index[i+1]]-vertices[index[i]],vertices[index[i+2]]-vertices[index[i]]);
                Assert.Greater(Vector3.Dot(face,normals[index[i]]+normals[index[i+1]]+normals[index[i+2]]),0,"Face "+i/3);
            }
            // Crampons sous la semelle, lacets au-dessus de la tige.
            Assert.IsTrue(vertices.Where((v,i)=>Mathf.Abs(v.y-FootballBootMesh.SoleY)<1e-4f).Count()>=7*4);
            Assert.Greater(FootballBootMesh.TopAt(.025f),FootballBootMesh.TopAt(.15f),"Le cou-de-pied descend vers la pointe");
        }
        [Test] public void PaletteKeepsSoleAccentAndLacesReadableOnEveryBootColour()
        {
            foreach(var upper in new[]{new Color(.045f,.055f,.065f),new Color(.92f,.93f,.94f),new Color(.98f,.42f,.08f),new Color(.10f,.40f,.95f),new Color(.80f,.95f,.15f)}){
                var palette=FootballBootMesh.Palette(upper);Assert.AreEqual(FootballBootMesh.PaletteCells,palette.Length);Assert.AreEqual(upper,palette[FootballBootMesh.UpperCell]);
                Assert.Greater(Mathf.Abs(palette[FootballBootMesh.AccentCell].grayscale-upper.grayscale),.15f,"Bout et contrefort distincts de la tige");
                Assert.Greater(Mathf.Abs(palette[FootballBootMesh.LaceCell].grayscale-upper.grayscale),.15f,"Lacets lisibles");
                Assert.Greater(Mathf.Abs(palette[FootballBootMesh.SoleCell].grayscale-upper.grayscale),.15f,"Semelle distincte");
            }
            var texture=FootballBootMesh.PaletteTexture(new Color(.98f,.42f,.08f));
            try{Assert.AreEqual(FootballBootMesh.PaletteCells,texture.width);Assert.AreEqual(1,texture.height);Assert.AreEqual(FilterMode.Point,texture.filterMode);}
            finally{Object.DestroyImmediate(texture);}
        }
        [Test] public void PlayerShowsTheDetailedBootAndKeepsTheSimpleContactVolume()
        {
            var go=new GameObject("Boot detail player");
            try{
                var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="boot-detail",heightCm=182},0,9,Color.blue);
                var boots=go.GetComponentsInChildren<MeshFilter>().Where(m=>m.name=="Football boot").ToArray();Assert.AreEqual(2,boots.Length);
                foreach(var boot in boots){
                    Assert.AreSame(FootballBootMesh.Shared,boot.sharedMesh,"Volume de contact inchange");
                    var detail=boot.transform.Find("Boot detail");Assert.IsNotNull(detail);Assert.AreSame(FootballBootMesh.Detailed,detail.GetComponent<MeshFilter>().sharedMesh);
                    Assert.AreEqual(Vector3.zero,detail.localPosition);Assert.AreEqual(Vector3.one,detail.localScale);
                    Assert.AreNotEqual(boot.GetComponent<MeshRenderer>().enabled,detail.GetComponent<MeshRenderer>().enabled,"Une seule des deux formes est dessinee");
                    Assert.AreSame(boot.GetComponent<MeshRenderer>().sharedMaterial,detail.GetComponent<MeshRenderer>().sharedMaterial);
                    Assert.IsNotNull(detail.GetComponent<MeshRenderer>().sharedMaterial.mainTexture,"Palette de teintes");
                }
                Assert.AreEqual(view.LodLevel<=1,view.BootDetailShown);
            }finally{Object.DestroyImmediate(go);}
        }
    }
}
