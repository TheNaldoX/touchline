using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Allure loin du ballon : un replacement ne se fait pas a l'acceleration maximale (docs/MATCH_REEL.md).
    public class MatchCalmPaceTests
    {
        [Test] public void WhatDecidesAnActionKeepsFullAcceleration()
        {
            foreach(var intent in new[]{"receive","loose-ball","press","delay","cover","mark","track-runner","carry","keeper","recover-chase"})Assert.IsTrue(MatchSimulation.PaceSharpIntent(intent),intent);
            foreach(var intent in new[]{"shape","support","recover","zone","counter","run-behind","show-for-pass"})Assert.IsFalse(MatchSimulation.PaceSharpIntent(intent),intent);
        }
        [Test] public void FieldPlayersChangePaceHardLessThanATenthOfTheTime()
        {
            // Reel (Metrica, 2 matchs) : 1,6 % du temps de jeu a plus de 3 m/s2 ; moteur avant ce lot : 28 %.
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var clubs=db.clubs.Where(c=>c.playable).Take(2).ToArray();var career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);
            var sim=MatchSimulation.Create(db,career,clubs[1].id,9,2700);var m=sim.State;
            var v1=new float[22];var v2=new float[22];int samples=0,hard=0;
            for(int tick=0;tick<6000;tick++){
                sim.Advance(.1);
                for(int i=0;i<22;i++){var a=m.actors[i];float v=a.velocity.Length;
                    if(tick>300&&m.phase=="play"&&a.slot>0&&!a.sentOff){samples++;if(Math.Abs(v-v2[i])/(2*MatchSimulation.Step)>3)hard++;}
                    v2[i]=v1[i];v1[i]=v;}}
            Assert.Greater(samples,50000);Assert.Less(hard/(double)samples,HardPaceShare,"part du temps de jeu a plus de 3 m/s2");
        }
        const double HardPaceShare=.20;
        [Test] public void RepositioningFarFromTheBallChangesPaceGently()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var clubs=db.clubs.Where(c=>c.playable).Take(2).ToArray();var career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);
            var sim=MatchSimulation.Create(db,career,clubs[1].id,9,2700);var m=sim.State;
            var before=new Point[22];int calm=0,hard=0;
            // 8,5 m/s2 : acceleration du joueur le plus vif ; 1,25 : bonus de demi-tour (MoveActor).
            float limit=8.5f*1.25f*Math.Max(MatchSimulation.CalmAcceleration,MatchSimulation.CalmDefence)*MatchSimulation.Step+.02f;
            for(int tick=0;tick<3000;tick++){
                for(int i=0;i<22;i++)before[i]=m.actors[i].velocity;
                sim.Advance(.1);if(tick<300||m.restart>0||m.phase!="play")continue;
                for(int i=0;i<22;i++){var a=m.actors[i];
                    if(a.slot==0||a.sentOff||a.action!="run"&&a.action!="idle"||MatchSimulation.PaceSharpIntent(a.intent))continue;
                    if(a.intent!="shape"&&a.intent!="support"&&a.intent!="recover")continue;
                    if(Point.Distance(a.position,m.ball.position)<MatchSimulation.PaceCalmFull+2)continue;
                    if(Math.Abs(a.position.x)>30)continue; // pres d'une ligne de hors-jeu, le retour reste libre
                    calm++;if((a.velocity-before[i]).Length>limit)hard++;}}
            Assert.Greater(calm,5000);Assert.Less(hard/(double)calm,.02,"loin du ballon, un replacement ne se fait pas a pleine acceleration");
        }
    }
}
