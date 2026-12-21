using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Lot « match naturel » 1 : regard des joueurs sans ballon.
    public class MatchFacingTests
    {
        [Test] public void SlowPlayersOffTheBallFaceTheBall()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var clubs=db.clubs.Where(c=>c.playable).Take(2).ToArray();var career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);
            var sim=MatchSimulation.Create(db,career,clubs[1].id,5,2700);
            double err=0;int n=0;
            for(int tick=0;tick<3000;tick++){sim.Advance(.1);if(tick<400||sim.State.restart>0)continue;var ball=sim.State.ball.position;
                foreach(var a in sim.State.actors){if(a.slot==0||a.sentOff||a.velocity.Length>=MatchSimulation.FaceBallMaxSpeed-.3f||a.id==sim.State.ball.owner||a.action!="idle"&&a.action!="run")continue;
                    var to=ball-a.position;if(to.Length<MatchSimulation.FaceBallMinDistance+1||to.Length>MatchSimulation.FaceBallMaxDistance-5)continue;var face=new Point((float)Math.Sin(a.angle),(float)Math.Cos(a.angle));
                    float c=Mathx.Clamp(Point.Dot(face,to.Normalized),-1,1);err+=Math.Acos(c)*57.29578;n++;}}
            Assert.Greater(n,500);Assert.Less(err/n,40,"les joueurs lents regardent le jeu (écart moyen en degrés)");
        }
    }
}
