using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    public class BallVisibilityTests
    {
        [Test] public void BallKeepsAMinimumScreenSizeWithoutEverLookingOversized()
        {
            // Camera de diffusion paysage (34 degres) : de pres, taille reelle ; de loin, grossi jusqu'au plafond.
            Assert.AreEqual(1,BallVisibility.Scale(5,34,16f/9),1e-5f);
            Assert.AreEqual(BallVisibility.MaximumScale,BallVisibility.Scale(120,34,16f/9),1e-5f);
            float previous=1;
            for(float d=2;d<=150;d+=2){float s=BallVisibility.Scale(d,34,16f/9);Assert.GreaterOrEqual(s,previous-1e-5f,"Le grossissement ne diminue jamais quand la camera s'eloigne");Assert.LessOrEqual(s,BallVisibility.MaximumScale);previous=s;}
            // Entre les deux bornes le ballon occupe exactement la part voulue de l'image.
            float distance=30,scale=BallVisibility.Scale(distance,34,16f/9);Assert.Greater(scale,1);Assert.Less(scale,BallVisibility.MaximumScale);
            Assert.AreEqual(BallVisibility.TargetShare,BallVisibility.ScreenShare(FootballBallMesh.Diameter*scale,distance,34,16f/9),1e-5f);
        }
        [Test] public void FoldedPortraitMeasuresTheNarrowSide()
        {
            // Ecran plie (540 x 1260) : la largeur est le petit cote. A meme distance le ballon en couvre une plus grande part
            // qu'en paysage : il est donc moins grossi, jamais plus.
            float portrait=BallVisibility.ScreenShare(.22f,30,34,540f/1260),landscape=BallVisibility.ScreenShare(.22f,30,34,16f/9);
            Assert.AreEqual(landscape*1260f/540,portrait,1e-5f);Assert.LessOrEqual(BallVisibility.Scale(20,34,540f/1260),BallVisibility.Scale(20,34,16f/9));Assert.Less(BallVisibility.Scale(60,34,540f/1260),BallVisibility.Scale(60,34,16f/9));
        }
        [TestCase(0f,34f,1.7f)] [TestCase(-3f,34f,1.7f)] [TestCase(float.NaN,34f,1.7f)] [TestCase(40f,0f,1.7f)] [TestCase(40f,34f,0f)] [TestCase(float.PositiveInfinity,34f,1.7f)]
        public void InvalidCamerasLeaveTheBallAtItsRealSize(float distance,float fieldOfView,float aspect)
            =>Assert.AreEqual(1,BallVisibility.Scale(distance,fieldOfView,aspect));
        [Test] public void EnlargedBallKeepsItsLowestPoint()
        {
            Assert.AreEqual(0,BallVisibility.Lift(1));
            float radius=FootballBallMesh.Diameter*.5f;Assert.AreEqual(radius*.5f,BallVisibility.Lift(1.5f),1e-6f);
        }
        [Test] public void ShadowStaysUnderAnAirborneBallWiderAndPaler()
        {
            Assert.AreEqual(ContactShadows.BallRadius,BallVisibility.ShadowRadius(1,0),1e-6f);Assert.AreEqual(1,BallVisibility.ShadowShade(0));
            Assert.Greater(BallVisibility.ShadowRadius(1,3),BallVisibility.ShadowRadius(1,0));Assert.Greater(BallVisibility.ShadowRadius(1.5f,0),BallVisibility.ShadowRadius(1,0));
            Assert.AreEqual(BallVisibility.ShadowRadius(1,BallVisibility.AirSpreadLimit),BallVisibility.ShadowRadius(1,40),1e-6f,"Ombre bornee sous un ballon tres haut");
            Assert.Less(BallVisibility.ShadowShade(3),1);Assert.AreEqual(BallVisibility.AirMinimumShade,BallVisibility.ShadowShade(40),1e-6f);Assert.Greater(BallVisibility.AirMinimumShade,.3f,"Toujours lisible");
            var shadows=new ContactShadows(2);
            try{
                shadows.SetBallNatural(0,new Vector3(0,.11f,0),1);shadows.SetBallNatural(1,new Vector3(4,8.11f,2),1.5f);var v=shadows.Vertices;
                Assert.AreEqual(ContactShadows.BallRadius,v[2].x,1e-5f);Assert.AreEqual(0,shadows.LevelAt(0),"Au sol : tache entiere");
                Assert.AreEqual(4+BallVisibility.ShadowRadius(1.5f,8),v[6].x,1e-5f,"Sous le ballon, a la verticale");Assert.AreEqual(2-BallVisibility.ShadowRadius(1.5f,8),v[4].z,1e-5f);
                Assert.Greater(shadows.LevelAt(1),0);Assert.AreEqual(BallVisibility.AirMinimumShade,ContactShadows.LevelShare(shadows.LevelAt(1)),.5f/(ContactShadows.Levels-1));
                shadows.SetBall(1,new Vector3(4,.11f,2));Assert.AreEqual(0,shadows.LevelAt(1),"Retour a l'ancien mode : tache entiere");
            }finally{Object.DestroyImmediate(shadows.Mesh);}
        }
        [Test] public void ShadowLevelsCoverFullToNoneAndTilesNeverBleed()
        {
            Assert.AreEqual(1,ContactShadows.LevelShare(0));Assert.AreEqual(0,ContactShadows.LevelShare(ContactShadows.Levels-1));
            for(int level=0;level<ContactShadows.Levels;level++){Assert.AreEqual(level,ContactShadows.LevelFor(ContactShadows.LevelShare(level)));Assert.AreEqual(1,ContactShadows.Shade(1,ContactShadows.LevelShare(level)),1e-6f,"Bord de case sans effet");}
            Assert.AreEqual(ContactShadows.Shade(0),ContactShadows.Shade(0,1),1e-6f);Assert.Greater(ContactShadows.Shade(0,.5f),ContactShadows.Shade(0,1));
            var texture=ContactShadows.Texture();
            try{Assert.AreEqual(ContactShadows.TextureSize*ContactShadows.Tiles,texture.width);Assert.AreEqual(texture.width,texture.height);}
            finally{Object.DestroyImmediate(texture);}
        }
        [Test] public void DarkPanelsLightenOnlyWithDistance()
        {
            Assert.Less(BallVisibility.PrintColour(1).grayscale,.05f);Assert.Greater(BallVisibility.PrintColour(BallVisibility.MaximumScale).grayscale,BallVisibility.PrintColour(1).grayscale);
            Assert.Less(BallVisibility.PrintColour(BallVisibility.MaximumScale).grayscale,.5f,"Les panneaux restent sombres : le motif du ballon ne disparait pas");
        }
    }
}
