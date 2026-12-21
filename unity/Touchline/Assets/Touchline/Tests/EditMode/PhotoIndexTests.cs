using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class PhotoIndexTests
    {
        const string Text="#touchline-photos\t1\nB\tplayers-1.bin\t1000\nB\tvenues-1.bin\t5000\n"
            +"P\t123\tQ1\tplayers-1.bin\t0\t400\tAnn\tCC BY-SA 4.0\tA b.jpg\n"
            +"P\t124\tQ2\tplayers-1.bin\t400\t600\tBob\tCC0\tC d.jpg\n"
            +"S\t172\tQ9\tvenues-1.bin\t0\t3000\tCy\tCC BY 4.0\tStade x.jpg\tStade de l'Abbé-Deschamps\n"
            +"C\t172\tQ8\tvenues-1.bin\t3000\t2000\tDi\tPublic domain\tAuxerre.jpg\tAuxerre\n";
        [Test] public void ParsesPlayersStadiumsAndCities()
        {
            var i=PhotoIndex.Parse(Text);
            Assert.AreEqual(4,i.Count);Assert.AreEqual(0,i.Rejected);
            Assert.AreEqual("Q1",i.Player("123").qid);Assert.AreEqual(400,i.Player("123").length);
            Assert.AreEqual("Stade de l'Abbé-Deschamps",i.Stadium("172").label);Assert.AreEqual("Auxerre",i.City("172").label);
            Assert.AreEqual(2,i.CountOf('P'));
        }
        [Test] public void MissingPhotoFallsBackToNull()
        {
            var i=PhotoIndex.Parse(Text);
            Assert.IsNull(i.Player("999"));Assert.IsNull(i.Stadium("1"));Assert.IsNull(i.Player(null));
            Assert.AreEqual(0,PhotoIndex.Empty.Count);Assert.AreEqual(0,PhotoIndex.Parse(null).Count);Assert.AreEqual(0,PhotoIndex.Parse("").Count);
        }
        [Test] public void NonFreeLicencesAndBrokenLinesAreRejected()
        {
            var t=Text+"P\t1\tQ3\tplayers-1.bin\t0\t10\tEve\tCC BY-NC 4.0\tn.jpg\n"
                +"P\t2\tQ4\tplayers-1.bin\t0\t10\tEve\tCC BY-ND 2.0\tn2.jpg\n"
                +"P\t3\tQ5\tplayers-1.bin\t0\t10\tEve\tAll rights reserved\tn3.jpg\n"
                +"P\t4\tQ6\tplayers-1.bin\t0\t10\t\tCC0\tn4.jpg\n"
                +"P\t5\tQ7\tinconnu.bin\t0\t10\tEve\tCC0\tn5.jpg\n"
                +"P\t6\tQ7\tplayers-1.bin\t995\t10\tEve\tCC0\tn6.jpg\n"
                +"P\tbad\n";
            var i=PhotoIndex.Parse(t);
            Assert.AreEqual(4,i.Count);Assert.AreEqual(7,i.Rejected);
            foreach(var id in new[]{"1","2","3","4","5","6"})Assert.IsNull(i.Player(id),id);
        }
        [Test] public void LicenceFilter()
        {
            foreach(var ok in new[]{"CC0","Public domain","CC BY 4.0","CC BY-SA 3.0","CC BY-SA 4.0","PD-old"})Assert.IsTrue(PhotoLicense.IsFree(ok),ok);
            foreach(var bad in new[]{"","CC BY-NC 4.0","CC BY-ND 2.0","CC BY-NC-SA 3.0","Fair use"})Assert.IsFalse(PhotoLicense.IsFree(bad),bad);
        }
        [Test] public void CreditsAreDistinctSortedAndFilterable()
        {
            var t=Text+"P\t125\tQ1\tplayers-1.bin\t0\t400\tAnn\tCC BY-SA 4.0\tA b.jpg\n";
            var i=PhotoIndex.Parse(t);
            var all=i.Credits();Assert.AreEqual(4,all.Count);Assert.AreEqual("Ann",all[0].author);
            Assert.AreEqual(1,i.Credits("auxerre").Count);Assert.AreEqual(1,i.Credits("bob").Count);Assert.AreEqual(0,i.Credits("zzz").Count);
            Assert.AreEqual("Photo : Ann, CC BY-SA 4.0",all[0].CreditLine);
            Assert.AreEqual("https://commons.wikimedia.org/wiki/File:A_b.jpg",all[0].PageUrl);
        }
    }
}
