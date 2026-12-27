using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    public sealed class GoalCinematicTests
    {
        const string Index="# nom duree largeur hauteur\nbut-nuit 5.167 1920 540\nabime x 1920 540\n";

        [Test] public void IndexGivesLengthAndSizeOfADeliveredClipOnly()
        {
            Assert.AreEqual(5.167f,GoalCinematic.Length(Index,"but-nuit",out int w,out int h),1e-4f);Assert.AreEqual(1920,w);Assert.AreEqual(540,h);
            Assert.AreEqual(0,GoalCinematic.Length(Index,"but-jour",out w,out h));Assert.AreEqual(0,w);
            Assert.AreEqual(0,GoalCinematic.Length(Index,"abime",out w,out h),"Une ligne illisible ne doit pas lancer de lecture");
            Assert.AreEqual(0,GoalCinematic.Length("","but-nuit",out w,out h));Assert.AreEqual(0,GoalCinematic.Length(null,"but-nuit",out w,out h));
        }
        [Test] public void EachAmbianceHasItsOwnClip()
        {
            Assert.AreEqual("but-nuit",GoalCinematic.ClipName(true));Assert.AreEqual("but-jour",GoalCinematic.ClipName(false));
        }
        // Vue plus large que la vidéo : recadrage vertical ; plus étroite : recadrage horizontal borné, puis bandes noires.
        [TestCase(16f/9f,1f,1f)] [TestCase(2.4f,1f,.7407f)] [TestCase(1.4f,.7875f,1f)] [TestCase(.43f,.62f,2.5633f)]
        public void CropFillsTheViewWithoutLosingTheSubject(float aspect,float x,float y)
        {
            var crop=GoalCinematic.Crop(aspect);Assert.AreEqual(x,crop.x,1e-3f);Assert.AreEqual(y,crop.y,1e-3f);
            Assert.GreaterOrEqual(crop.x,GoalCinematic.MinimumShownWidth-1e-5f);Assert.LessOrEqual(crop.x,1+1e-5f);
            // La part montrée garde les proportions de la vidéo : aucun étirement.
            Assert.AreEqual(aspect,crop.x*GoalCinematic.ClipAspect/crop.y,1e-3f);
        }
        [Test] public void CropOfAnInvalidViewShowsTheWholeImage()
        {
            Assert.AreEqual(Vector2.one,GoalCinematic.Crop(0));Assert.AreEqual(Vector2.one,GoalCinematic.Crop(float.NaN));
        }
        [Test] public void TintKeepsTheTrimWhenItDiffersFromTheShirt()
        {
            var red=new Color(.8f,.1f,.1f);var white=Color.white;
            Assert.AreEqual(white,GoalCinematic.Secondary(red,white));
            Assert.Greater(GoalCinematic.Secondary(red,red).grayscale,.8f,"Maillot sombre uni : secondaire claire");
            Assert.Less(GoalCinematic.Secondary(white,white).grayscale,.2f,"Maillot clair uni : secondaire sombre");
            var black=GoalCinematic.Visible(Color.black);Assert.GreaterOrEqual(black.r,.07f);Assert.AreEqual(1,black.a);
        }
        // Tout ce que l'index annonce est livré dans StreamingAssets/Cine, et reste dans le budget de taille.
        [Test] public void ShippedIndexMatchesShippedFiles()
        {
            var asset=Resources.Load<TextAsset>("Data/cine-index");Assert.IsNotNull(asset,"Resources/Data/cine-index.txt absent");
            int clips=0;long total=0;
            foreach(var raw in asset.text.Split('\n')){
                var line=raw.Trim();if(line.Length==0||line[0]=='#')continue;string name=line.Split(' ')[0];clips++;
                float seconds=GoalCinematic.Length(asset.text,name,out int w,out int h);
                Assert.That(seconds,Is.InRange(2f,12f),name);Assert.AreEqual(2*h*16/9,w,name+" : deux images 16:9 côte à côte");
                var file=new FileInfo(GoalCinematic.ClipUrl(name));Assert.IsTrue(file.Exists,file.FullName);total+=file.Length;
            }
            Assert.Greater(clips,0);Assert.Less(total,60L*1024*1024,"Cinématiques : 60 Mo au plus (budget APK)");
            Assert.Greater(GoalCinematic.Length("but-nuit",out _,out _),0,"La cinématique de nuit est livrée");
        }
    }
}
