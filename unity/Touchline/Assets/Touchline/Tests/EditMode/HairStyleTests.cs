using System.Linq;
using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    public class HairStyleTests
    {
        static readonly string[] Converted={"afro01","short01","short02","short03","ponytail01"};
        [Test] public void ConvertedHairStylesLoadWithTexturesAndSitOnTheHead()
        {
            foreach(var name in Converted){
                var mesh=PlayerView.HairStyleGeometry(name);Assert.IsNotNull(mesh,name);Assert.AreSame(mesh,PlayerView.HairStyleGeometry(name));
                Assert.AreEqual(mesh.vertexCount,mesh.normals.Length);Assert.AreEqual(mesh.vertexCount,mesh.uv.Length);Assert.That(mesh.triangles.Length/3,Is.InRange(1500,6000),name+" : budget de triangles");
                Assert.IsNotNull(Resources.Load<Texture2D>("Models/hair-style-"+name),name+" : texture");
                // Sommets relatifs a l'os de la tete (a 1,67 m du sol) : la coiffure entoure le crane, a moins de 25 cm de part et d'autre.
                Assert.That(mesh.bounds.center.y,Is.InRange(-.2f,.2f),name);Assert.Less(mesh.bounds.extents.x,.2f,name);Assert.Greater(mesh.bounds.max.y,.12f,name+" : couvre le dessus du crane");
                Assert.That(mesh.bounds.center.x,Is.EqualTo(0).Within(.02f),name+" : centree");
            }
            Assert.IsNull(PlayerView.HairStyleGeometry("inconnue"));Assert.IsNull(PlayerView.HairStyleGeometry(null));
        }
        [Test] public void PlayersWithARealHairStyleHideTheOriginalShellAndOthersKeepIt()
        {
            var seen=new System.Collections.Generic.HashSet<string>();int shells=0;
            for(int i=0;i<60;i++){
                var go=new GameObject("Hair style player "+i);
                try{
                    string id="hair-"+i;var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id=id,heightCm=182},0,9,Color.blue);
                    var look=PlayerLook.For(id,182,0);var renderer=go.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=renderer.sharedMesh;
                    int hidden=mesh.GetBlendShapeIndex(PlayerView.HiddenHairShape);Assert.GreaterOrEqual(hidden,0,"Forme ajoutee par tools/MakeHuman/convert_hair.py");
                    var hair=go.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Hair style");
                    bool expected=look.hairStyle==2||look.hairStyle==3||look.hairStyle==5||look.hairStyle==8||look.hairStyle==9;
                    Assert.AreEqual(expected,view.HairStyleMesh!=null,"style "+look.hairStyle);
                    if(expected){
                        seen.Add(view.HairStyleMesh);Assert.AreEqual("head",hair.transform.parent.name);Assert.AreEqual(Vector3.zero,hair.transform.localPosition);
                        Assert.AreEqual(view.LodLevel<=1,view.HairStyleShown);Assert.AreEqual(view.HairStyleShown?100:0,renderer.GetBlendShapeWeight(hidden),1e-3f,"Coque rentree quand la vraie coiffure est affichee");
                        Assert.IsNotNull(hair.sharedMaterial.mainTexture);Assert.AreNotSame(renderer.sharedMaterials[5],hair.sharedMaterial);
                    }else{shells++;Assert.IsFalse(hair.enabled);Assert.IsNotNull(hair.GetComponent<MeshFilter>().sharedMesh);Assert.AreEqual(0,hair.GetComponent<MeshFilter>().sharedMesh.vertexCount);Assert.IsFalse(view.HairStyleShown);Assert.AreEqual(0,renderer.GetBlendShapeWeight(hidden),1e-3f,"Coque d'origine visible");}
                }finally{Object.DestroyImmediate(go);}
            }
            // Changement de joueur (remplacement) : l'objet de coiffure reste le meme, il n'est jamais detruit.
            var keep=new GameObject("Hair style identity");
            try{
                var view=keep.AddComponent<PlayerView>();view.Build(new PlayerData{id="hair-0",heightCm=182},0,9,Color.blue);
                var hair=keep.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Hair style").transform;
                for(int i=1;i<12;i++){view.ChangeIdentity(new PlayerData{id="hair-"+i,heightCm=182});Assert.IsTrue(hair!=null,"Transform de coiffure detruit");
                    Assert.AreSame(hair,keep.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Hair style").transform);
                    var look=PlayerLook.For("hair-"+i,182,0);Assert.AreEqual(look.hairStyle==2||look.hairStyle==3||look.hairStyle==5||look.hairStyle==8||look.hairStyle==9,view.HairStyleMesh!=null);}
            }finally{Object.DestroyImmediate(keep);}
            Assert.GreaterOrEqual(seen.Count,3,"Plusieurs coiffures differentes sur 60 joueurs");Assert.Greater(shells,10);
        }
    }
}
