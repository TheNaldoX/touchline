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
        [Test] public void PressRoleIsNotSwappedBackAndForth()
        {
            var sim=NewMatch(9);var first=new int[]{-1,-1};var before=new int[]{-1,-1};var since=new float[2];int changes=0,flips=0;
            for(int tick=0;tick<6000;tick++){sim.Advance(.1);var m=sim.State;if(m.phase!="play"||m.restart>0)continue;
                for(int side=0;side<2;side++){
                    int now=-1;for(int i=0;i<22;i++)if(m.actors[i].side==side&&m.actors[i].pressRole==1)now=i;
                    if(now!=first[side]&&first[side]>=0&&now>=0){changes++;if(now==before[side]&&m.clock-since[side]<1f)flips++;before[side]=first[side];since[side]=m.clock;}
                    first[side]=now;}}
            Assert.Greater(changes,100);
            // Sur ce match, sans mémoire du rôle : 10,6 % des changements de presseur revenaient au précédent en moins de 1 s (5,5 % après).
            Assert.Less(flips/(double)changes,.08,$"le presseur désigné ne change pas d'avis d'un pas à l'autre ({flips}/{changes})");
        }
        [Test] public void MotionCapsStayUnderTheVisibleJoltThreshold()
        {
            Assert.Less(MatchSimulation.MotionCalmAccel,Jolt);Assert.Less(MatchSimulation.MotionOffBallAccel,Jolt);
            Assert.Less(MatchSimulation.MotionCoverAccel,Jolt);Assert.Less(MatchSimulation.MotionCarryAccel,Jolt);
            Assert.Less(MatchSimulation.MotionStakeNear,MatchSimulation.MotionStakeFar);
        }
    }
}
