using NUnit.Framework;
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
        // Placement : face à face à distance de conversation, au sol, devant le panneau.
        [Test]
        public void CoachAndJournalistStandFaceToFace()
        {
            var c=InterviewSet.CoachSpot;var j=InterviewSet.JournalistSpot;
            Assert.That(Vector3.Distance(c,j),Is.InRange(.9f,1.1f));Assert.AreEqual(0,c.y);Assert.AreEqual(0,j.y);
            Assert.Less(c.z,InterviewSet.BackdropZ-.3f);Assert.Less(j.z,c.z,"journaliste côté terrain (caméra)");
        }
    }
}
