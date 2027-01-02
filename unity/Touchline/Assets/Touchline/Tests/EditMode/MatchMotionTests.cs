using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Loi de déplacement par enjeu (MatchMotion) et rôles défensifs tenus (MatchCommitment) : voir docs/MATCH_NATUREL.md, lot 4.
    public class MatchMotionTests
    {
        const float Jolt=3f;      // m/s2 : variation d'allure au-delà de laquelle un pas compte comme un à-coup (mesure sur 0,2 s)
        const float FarBall=16f;  // m : au-delà de MotionStakeFar, un déplacement n'a plus d'enjeu
        static MatchSimulation NewMatch(uint seed)
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var clubs=db.clubs.Where(c=>c.playable).Take(2).ToArray();var career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);
            return MatchSimulation.Create(db,career,clubs[1].id,seed,2700);
        }
        [Test] public void PlayersFarFromTheBallChangePaceGently()
        {
            var sim=NewMatch(9);var v1=new float[22];var v2=new float[22];int all=0,allJolts=0,far=0,farJolts=0;
            for(int tick=0;tick<6000;tick++){sim.Advance(.1);var m=sim.State;
                for(int i=0;i<22;i++){var a=m.actors[i];float v=a.velocity.Length;
                    if(tick>300&&m.phase=="play"&&m.restart<=0&&a.slot>0&&!a.sentOff){
                        bool jolt=Math.Abs(v-v2[i])/.2f>Jolt;all++;if(jolt)allJolts++;
                        if((a.action=="run"||a.action=="idle")&&(a.intent=="mark"||a.intent=="shape"||a.intent=="support"||a.intent=="recover")&&Point.Distance(a.position,m.ball.position)>FarBall){far++;if(jolt)farJolts++;}
                    }
                    v2[i]=v1[i];v1[i]=v;}}
            Assert.Greater(far,20000);
            // Sur ce match, avant la loi de déplacement : 16,8 % de tous les pas (8,8 après), 6,7 % loin du ballon (1,1 après).
            Assert.Less(allJolts/(double)all,.12,$"part des pas à plus de 3 m/s2, tous joueurs de champ ({allJolts}/{all})");
            Assert.Less(farJolts/(double)far,.03,$"loin du ballon, un joueur qui se place ne change pas d'allure par à-coups ({farJolts}/{far})");
        }
        [Test] public void CarrierKeepsHisPaceTowardsHisCarryPoint()
        {
            var sim=NewMatch(9);int carries=0,sawteeth=0;var last=new float[22];var lastIntent=new string[22];
            for(int tick=0;tick<6000;tick++){sim.Advance(.1);var m=sim.State;
                for(int i=0;i<22;i++){var a=m.actors[i];float v=a.velocity.Length;
                    // Dent de scie : le porteur, lancé et toujours en conduite, freine à plus de 3 m/s2 sans geste ni contact (28 % des pas avant, 0,2 % après).
                    if(m.phase=="play"&&a.slot>0&&a.intent=="carry"&&lastIntent[i]=="carry"&&a.action=="run"&&last[i]>3.5f){carries++;if(last[i]-v>.3f)sawteeth++;}
                    last[i]=v;lastIntent[i]=a.intent;}}
            Assert.Greater(carries,300);
            Assert.Less(sawteeth/(double)carries,.10,$"le porteur ne freine pas sur son point de conduite pour repartir aussitôt ({sawteeth}/{carries})");
        }
        [Test] public void TrackedRunnerStaysTrackedWhenHeSlowsDown()
        {
            // Coureur qui vient de ralentir sous le seuil de « coureur lancé » : sans mémoire le défenseur retournait à son poste, puis repartait.
            var runner=new Actor{side=1,slot=9,position=new Point(12,0),velocity=new Point(-MatchSimulation.RunnerMinSpeed+1f,0)};
            var defender=new Actor{side=0,slot=3,position=new Point(9,1)};var post=new Point(10,0);
            Assert.IsFalse(MatchSimulation.IsRunner(runner,1));
            Assert.AreEqual(post.x,MatchSimulation.RunnerInterception(defender,runner,post,1,false).x,.001f,"sans suivi en cours, il garde son poste");
            var held=MatchSimulation.RunnerInterception(defender,runner,post,1,false,true);
            Assert.AreEqual("track-runner",defender.intent);Assert.Greater(Point.Distance(held,post),.3f,"suivi en cours : il reste sur le coureur");
            Assert.Greater(MatchSimulation.RunnerKeep,.5f);Assert.Greater(MatchSimulation.MarkKeep,1f);Assert.Greater(MatchSimulation.PressKeep,MatchSimulation.CoverKeep);
        }
        [Test] public void MotionCapsStayUnderTheVisibleJoltThreshold()
        {
            Assert.Less(MatchSimulation.MotionCalmAccel,Jolt);Assert.Less(MatchSimulation.MotionOffBallAccel,Jolt);
            Assert.Less(MatchSimulation.MotionCoverAccel,Jolt);Assert.Less(MatchSimulation.MotionCarryAccel,Jolt);
            Assert.Less(MatchSimulation.MotionStakeNear,MatchSimulation.MotionStakeFar);
        }
            [Test] public void RunningPasserKeepsMovingThroughAGroundPass()
        {
            // Passe dans la foulée : un joueur de champ lancé (plus de 2 m/s) qui passe au sol ne s'arrête plus pendant le geste.
            // Sur ce match : 80 % des passeurs lancés tombaient sous 1 m/s avant la règle (StrideDeliveryMaxSpeed=0), moins de 2 % après.
            (int launched,int stopped) Measure(float strideSpeed)
            {
                float kept=MatchSimulation.StrideDeliveryMaxSpeed;MatchSimulation.StrideDeliveryMaxSpeed=strideSpeed;
                try{
                    var sim=NewMatch(9);var sequence=new int[22];var lowest=new float[22];var watching=new bool[22];int launched=0,stopped=0;
                    for(int i=0;i<22;i++)sequence[i]=-1;
                    for(int tick=0;tick<27000&&!sim.State.halfTime;tick++){sim.Advance(.1);var m=sim.State; // une mi-temps
                        for(int i=0;i<22;i++){var a=m.actors[i];float v=a.velocity.Length;
                            bool pass=a.action=="kick"&&a.actionTime>0&&(a.actionKind=="pass"||a.actionKind=="through"||a.actionKind=="cutback")&&a.actionHeight<.3f;
                            if(watching[i]){if(pass&&a.actionSequence==sequence[i])lowest[i]=Math.Min(lowest[i],v);else{watching[i]=false;launched++;if(lowest[i]<1)stopped++;}}
                            if(pass&&a.actionSequence!=sequence[i]){sequence[i]=a.actionSequence;if(m.phase=="play"&&m.restart<=0&&a.slot>0&&v>2.2f){watching[i]=true;lowest[i]=v;}}
                        }}
                    return (launched,stopped);
                }finally{MatchSimulation.StrideDeliveryMaxSpeed=kept;}
            }
            var before=Measure(0);var after=Measure(3.4f);
            Assert.Greater(before.launched,40);Assert.Greater(after.launched,40);
            Assert.Greater(before.stopped/(double)before.launched,.5,$"sans la règle, le passeur lancé s'arrête ({before.stopped}/{before.launched})");
            Assert.Less(after.stopped/(double)after.launched,.05,$"avec la règle, le passeur lancé garde son allure ({after.stopped}/{after.launched})");
        }
}
}
