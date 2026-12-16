using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    public class InterviewSetTests
    {
        // Le panneau de fond porte bien des lettres (encre) sur le fond du diffuseur, sans logo : texte seulement.
        [Test]
        public void BackdropMarksAreLetteredOnBroadcasterGround()
        {
            var ground=new Color(.1f,.2f,.6f);var ink=Color.white;var accent=Color.yellow;
            var texture=InterviewSet.MarksTexture(256,144,2,3,ground,ink,accent,new[]{"Olympique de Marseille","Ligue 1","CMA CGM"},true);
            try{
                var pixels=texture.GetPixels32();int inked=0,background=0;
                foreach(var p in pixels){if(p.r>230&&p.g>230)inked++;else if(p.b>110&&p.r<40)background++;}
                Assert.Greater(inked,pixels.Length/100,"lettres visibles");
                Assert.Greater(background,pixels.Length/2,"fond du diffuseur dominant");
            }finally{Object.DestroyImmediate(texture);}
        }
        // Pack de logos : une mention dont le logo est fourni l'affiche (mosaïque) ; sans logo (ou illisible), repli sur le texte.
        [Test]
        public void BackdropShowsUserLogoOtherwiseFallsBackToText()
        {
            var ground=new Color(.1f,.2f,.6f);var marks=new[]{"Olympique de Marseille","CMA CGM"};
            var logo=new Texture2D(8,8,TextureFormat.RGBA32,false);var red=new Color32[64];for(int i=0;i<64;i++)red[i]=new Color32(255,0,0,255);logo.SetPixels32(red);logo.Apply();
            Texture2D with=null,without=null;
            try{
                with=InterviewSet.MarksTexture(256,144,2,2,ground,Color.white,Color.yellow,marks,true,new Texture2D[]{null,logo});
                without=InterviewSet.MarksTexture(256,144,2,2,ground,Color.white,Color.yellow,marks,true,new Texture2D[]{null,null});
                int Red(Texture2D t){int n=0;foreach(var p in t.GetPixels32())if(p.r>200&&p.g<60&&p.b<60)n++;return n;}
                int Ink(Texture2D t){int n=0;foreach(var p in t.GetPixels32())if(p.r>230&&p.g>230)n++;return n;}
                Assert.Greater(Red(with),with.width*with.height/10,"logo du sponsor affiché");
                Assert.Greater(Ink(with),0,"mention sans logo toujours en lettres");
                Assert.AreEqual(0,Red(without),"aucun logo : texte seulement");
                Assert.Greater(Ink(without),Ink(with),"les cases du sponsor redeviennent du texte");
            }finally{Object.DestroyImmediate(logo);if(with!=null)Object.DestroyImmediate(with);if(without!=null)Object.DestroyImmediate(without);}
        }
        // Tenue civile : manches longues et pantalon pris sur la peau des bras et des jambes d'une copie du maillage ;
        // le maillage partagé des joueurs garde sa peau intacte, mains et visage restent en peau.
        [Test]
        public void CivilianOutfitCoversArmsAndLegsWithoutTouchingPlayerMesh()
        {
            var player=new GameObject("joueur");var dressed=new GameObject("entraineur");System.Collections.Generic.List<Object> made=null;
            try{
                var p=player.AddComponent<PlayerView>();p.Build(new PlayerData{id="tenue-joueur",heightCm=180,preferredFoot="Right"},0,9,Color.white);
                var c=dressed.AddComponent<PlayerView>();c.Build(new PlayerData{id="tenue-coach",heightCm=180,preferredFoot="Right"},0,9,Color.white);
                var shared=p.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;int skinBefore=shared.GetTriangles(0).Length;
                made=c.DressCivilian(Color.blue,Color.black);
                var mesh=c.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;int n=mesh.subMeshCount;
                Assert.AreNotSame(shared,mesh,"copie propre à l'avatar");
                Assert.AreEqual(skinBefore,shared.GetTriangles(0).Length,"peau des joueurs intacte");
                Assert.Greater(mesh.GetTriangles(n-2).Length,skinBefore/20,"manches longues");
                Assert.Greater(mesh.GetTriangles(n-1).Length,skinBefore/40,"pantalon");
                Assert.Greater(mesh.GetTriangles(0).Length,skinBefore/5,"visage et mains restent en peau");
                Assert.AreEqual(n,c.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials.Length,"un matériau par sous-maillage");
            }finally{Object.DestroyImmediate(player);Object.DestroyImmediate(dressed);if(made!=null)foreach(var o in made)Object.DestroyImmediate(o);}
        }
        // Placement : face à face à distance de conversation, au sol, devant le panneau.
        [Test]
        public void CoachAndJournalistStandFaceToFace()
        {
            var c=InterviewSet.CoachSpot;var j=InterviewSet.JournalistSpot;
            Assert.That(Vector3.Distance(c,j),Is.InRange(.9f,1.1f));Assert.AreEqual(0,c.y);Assert.AreEqual(0,j.y);
            Assert.Less(c.z,InterviewSet.BackdropZ-.3f);Assert.Less(j.z,c.z,"journaliste côté terrain (caméra)");
        }
        // Main du journaliste : main dédiée à doigts séparés autour du manche, main MPFB (moufle) repliée, paume raccordée au poignet.
        [Test]
        public void JournalistHoldsTheMicWithSeparateFingers()
        {
            var root=new GameObject("Interview test");
            try{
                var set=InterviewSet.Build(root.transform,null,"Test",Color.blue,Color.white,Color.black,Color.white,Color.red,"TV",new[]{"TOUCHLINE"},2);
                set.Pose(3);
                Assert.IsNotNull(set.Hand,"main dédiée");Assert.Greater(set.Hand.Triangles,1000,"quatre doigts, pouce, paume");
                Assert.Less(set.Hand.HiddenScale,.01f,"main d'origine repliée dans le poignet");
                Assert.That(set.Hand.PalmLength,Is.InRange(.04f,.15f),"paume tendue du poignet aux jointures");
                set.Pose(3.5f);Assert.Less(set.Hand.HiddenScale,.01f,"toujours repliée à l'image suivante");
            }finally{Object.DestroyImmediate(root);}
        }
    }
}
