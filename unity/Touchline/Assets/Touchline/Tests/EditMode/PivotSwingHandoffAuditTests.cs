using System;
using System.Reflection;
using NUnit.Framework;
using Touchline.Core;
using UnityEngine;
namespace Touchline.Tests {
 public class PivotSwingHandoffAuditTests {
  [TestCase(30)][TestCase(60)][TestCase(120)]
  public void GentleRestartFromPivotDoesNotReturnToTheOldRunningSupport(int fps){
   // PivotFootwork appartient à la pose procédurale (repli, préférence match-mecanim=0) : avec Mecanim (défaut) PlayerView.Render
   // sort avant (le yaw avance sans que le pivot démarre jamais). Ce test vise donc explicitement le repli procédural.
   bool mecanimBefore=PlayerView.UseMecanim;PlayerView.UseMecanim=false;
   var go=new GameObject("Pivot restart audit");try{
    var view=go.AddComponent<PlayerView>();view.Build(new PlayerData{id="audit-pivot",heightCm=182},0,9,Color.blue);
    var actor=new Actor{id="audit-pivot",slot=9,action="run",velocity=new Point(0,3.5f)};
    for(int frame=0;frame<fps;frame++){actor.previous=actor.position;actor.position+=actor.velocity/fps;view.Render(actor,1,1f/fps);}
    actor.previous=actor.position;actor.velocity=new Point();actor.angle=Mathf.PI*.5f;
    // Le pivot dure 0,28 s et se relance tant que le corps tourne : on s'arrête à la première image où il est actif
    // (l'ancien réglage, une demi-seconde fixe, tombait après la fin du premier pivot et avant le suivant).
    var pivotField=typeof(PlayerView).GetField("pivotTime",BindingFlags.Instance|BindingFlags.NonPublic);float pivot=0;var trace=new System.Text.StringBuilder();
    for(int frame=0;frame<fps*2&&pivot<=0;frame++){view.Render(actor,1,1f/fps);pivot=(float)pivotField.GetValue(view);if(frame<12)trace.Append($"{view.transform.eulerAngles.y:0.0} ");}
    var stop=(StopStepMotion)typeof(PlayerView).GetField("stoppingSteps",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
    TestContext.WriteLine($"fps={fps} pivotRemaining={pivot:0.000} stopPlannerActive={stop.Active}");Assert.Greater(pivot,0,"Fixture must isolate an active pivot ; yaw des premieres images : "+trace);Assert.IsFalse(stop.Active,"Do not accidentally test the stop planner's repaired anchors");
    var before=new[]{view.FootPosition(true),view.FootPosition(false)};actor.velocity=new Point(.6f,0);actor.position=actor.previous=actor.position+actor.velocity/fps;view.Render(actor,1,1f/fps);
    var after=new[]{view.FootPosition(true),view.FootPosition(false)};
    Assert.AreEqual(0,(float)typeof(PlayerView).GetField("pivotTime",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view),"Fixture must leave PivotFootwork so captured locomotion owns the restart");
    string detail=$" sauts L/R={Vector3.Distance(before[0],after[0]):0.000}/{Vector3.Distance(before[1],after[1]):0.000} m, delta L={(after[0]-before[0]):F3} R={(after[1]-before[1]):F3}, yaw={view.transform.eulerAngles.y:0.0}";for(int i=0;i<2;i++){float jump=Vector3.Distance(before[i],after[i]);TestContext.WriteLine($"fps={fps} foot{i} restartJump={jump:0.000000}m delta={(after[i]-before[i]):F6}");Assert.Less(jump,.01f+2f/fps,"A pivot-to-run handoff must consume elapsed time rather than switch airborne ankle poses instantly"+detail);}
   }finally{UnityEngine.Object.DestroyImmediate(go);PlayerView.UseMecanim=mecanimBefore;}
  }
 }
}
