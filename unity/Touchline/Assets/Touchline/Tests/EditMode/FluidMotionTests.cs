using System;
using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    // A-coups articulaires : aucune articulation ne change de vitesse de plus de 1500 degres/s d'une image a la suivante (seuil de l'audit de match).
    public class FluidMotionTests
    {
        const int Fps=30;const float JoltLimit=1500; // degres/s par image, comme CiMatchAudit
        static readonly string[] Joints={"upperleg01.L","upperleg01.R","upperarm01.L","upperarm01.R","spine02"};
        // Plus gros a-coup d'un scenario ecrit (script : etat du joueur a l'instant t), avec ou sans les corrections.
        static float WorstJolt(bool fluid,float seconds,Action<Actor,float> script,bool carrying)
        {
            bool mecanim=PlayerView.UseMecanim,before=PlayerView.FluidLayers;var root=new GameObject("Fluid");
            try{
                PlayerView.UseMecanim=true;PlayerView.FluidLayers=fluid;var view=root.AddComponent<PlayerView>();view.Build(new PlayerData{id="fluid",heightCm=182},0,9,Color.blue);Assert.IsTrue(PlayerView.MecanimReady);
                var actor=new Actor{id="fluid",slot=9,action="run"};script(actor,0);float clock=0,worst=0;var last=new Quaternion[Joints.Length];var speed=new float[Joints.Length];
                for(int f=0;f<seconds*Fps;f++){
                    float t=f/(float)Fps;
                    while(clock+MatchSimulation.Step<=t+1e-4f){clock+=MatchSimulation.Step;actor.previous=actor.position;script(actor,clock);actor.position=actor.previous+actor.velocity*MatchSimulation.Step;}
                    var ball=new Vector3(actor.position.x+Mathf.Sin(actor.angle)*.6f,.11f,actor.position.z+Mathf.Cos(actor.angle)*.6f);
                    view.Render(actor,Mathf.Clamp01((t-clock)/MatchSimulation.Step),f==0?0:1f/Fps,ball,new PlayerMotionContext{carrying=carrying});
                    for(int j=0;j<Joints.Length;j++){var now=view.Bone(Joints[j]).rotation;float angular=f==0?0:Quaternion.Angle(last[j],now)*Fps;if(f>2)worst=Mathf.Max(worst,Mathf.Abs(angular-speed[j]));speed[j]=angular;last[j]=now;}
                }
                return worst;
            }finally{PlayerView.UseMecanim=mecanim;PlayerView.FluidLayers=before;UnityEngine.Object.DestroyImmediate(root);}
        }
        static void Compare(float seconds,Action<Actor,float> script,bool carrying)
        {
            float before=WorstJolt(false,seconds,script,carrying),after=WorstJolt(true,seconds,script,carrying);
            TestContext.WriteLine($"a-coup maximal {before:0} -> {after:0} degres/s");
            Assert.Greater(before,JoltLimit,"temoin : sans les corrections, l'a-coup existe");Assert.Less(after,JoltLimit);
        }
        [Test] public void SprintTurnHasNoJointJolt()=>Compare(2.4f,(a,t)=>{float heading=t<1f?0:50*Mathf.Deg2Rad;a.angle=heading;a.velocity=new Point(Mathf.Sin(heading),Mathf.Cos(heading))*5.2f;},false);
        // Meme scenario que « acceleration » du film proto : trot, sprint, puis freinage (les boucles d'allure ne sont pas en phase).
        [Test] public void ChangingGaitHasNoJointJolt()=>Compare(3f,(a,t)=>{a.velocity=new Point(0,t<1?3f:t<2?Mathf.Min(5.4f,3f+(t-1)*7f):Mathf.Max(2.6f,5.4f-(t-2)*7f));},false);
    }
}
