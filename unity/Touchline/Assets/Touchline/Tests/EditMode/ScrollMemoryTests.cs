using System.Collections.Generic;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class ScrollMemoryTests
    {
        [Test] public void EachPageAndListKeepsItsOwnPosition()
        {
            var memory=new ScrollMemory();memory.Remember("Recrutement/Marché","#recruit-list","wide",0,240,900);memory.Remember("Effectif/","#squad-list","wide",0,80,300);
            Assert.IsTrue(memory.TryGet("Recrutement/Marché","#recruit-list",out var market));Assert.AreEqual(240f,market.y);
            Assert.IsTrue(memory.TryGet("Effectif/","#squad-list",out var squad));Assert.AreEqual(80f,squad.y);
            Assert.IsFalse(memory.TryGet("Recrutement/Rapports","#recruit-list",out _));
            memory.Clear();Assert.IsFalse(memory.TryGet("Effectif/","#squad-list",out _));
        }
        [Test] public void AListThatAppearsDoesNotShiftTheOthers()
        {
            string Id(bool banner){var seen=new Dictionary<string,int>();if(banner)ScrollMemory.Identify(null,new[]{"tl-tabs"},seen);return ScrollMemory.Identify("squad-list",new[]{"scroll"},seen);}
            Assert.AreEqual(Id(false),Id(true));
            var twice=new Dictionary<string,int>();Assert.AreNotEqual(ScrollMemory.Identify("",new[]{"scroll"},twice),ScrollMemory.Identify("",new[]{"scroll"},twice));
        }
        [Test] public void FoldingKeepsTheProportionRead()
        {
            var place=new ScrollMemory.Place{y=300,maxY=600,format="wide"};
            Assert.AreEqual(300f,ScrollMemory.TargetY(place,"wide",1200),1e-3f);
            Assert.AreEqual(600f,ScrollMemory.TargetY(place,"narrow",1200),1e-3f);
            Assert.AreEqual(300f,ScrollMemory.TargetY(place,"narrow",0),1e-3f);
        }
    }
}
