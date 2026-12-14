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
    }
}
