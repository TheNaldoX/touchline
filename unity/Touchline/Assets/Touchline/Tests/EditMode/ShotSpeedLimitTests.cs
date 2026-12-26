using System;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Aucun tir ne dépasse la vitesse maximale sur sa trajectoire réelle (avant : jusqu'à 48 m/s sur un tir croisé de près).
    public class ShotSpeedLimitTests
    {
        [Test,Category("Slow")] public void ShotsStayUnderTheSpeedLimit()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);float fastest=0;int shotSteps=0;
            foreach(uint seed in new uint[]{731,732,733}){
                var career=new Career{club="176"};career.lineup=Career.Select(db,career.club,career.tactic);var s=MatchSimulation.Create(db,career,"160",seed,2700);var m=s.State;
                while(!m.finished){
                    if(m.halfTime){s.ResumeHalf();continue;}
                    s.Advance(.1);var b=m.ball;
                    if(m.restart<=0&&b.kind=="shot"&&b.elapsed>.15f&&b.elapsed<b.duration){shotSteps++;fastest=Math.Max(fastest,Point.Distance(b.position,b.previous)/.1f);}
                }
            }
            Assert.Greater(shotSteps,60);Assert.LessOrEqual(fastest,MatchSimulation.MaxShotSpeed+.5f);
        }
    }
}
