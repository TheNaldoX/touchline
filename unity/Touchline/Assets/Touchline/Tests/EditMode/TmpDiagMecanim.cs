using System.Reflection;
using NUnit.Framework;
using Touchline.Core;
using UnityEngine;
namespace Touchline.Tests {
 public class TmpDiagMecanim {
  [Test] public void Report(){
   var go=new GameObject("diag");try{
    var v=go.AddComponent<PlayerView>();v.Build(new PlayerData{id="diag"},0,0,Color.yellow);
    var m=typeof(PlayerView).GetMethod("EnsureMecanimGraph",BindingFlags.Instance|BindingFlags.NonPublic);bool ok=(bool)m.Invoke(v,new object[]{true});
    var sb=new System.Text.StringBuilder($"UseMecanim={PlayerView.UseMecanim} graph={ok} ");
    var actor=new Actor{action="dive",diveSide=1,actionSequence=1,actionTarget=new Point(.8f,.3f),actionHeight=.5f};
    for(int i=0;i<=120;i++){actor.actionTime=1.2f-i*.01f;v.Render(actor,1,.01f);if(i%15==0)sb.Append($"[{i}:{go.transform.Find("Rig").localPosition.y:0.000}] ");}
    Assert.Fail(sb.ToString());
   }finally{Object.DestroyImmediate(go);}
  }
 }
}
