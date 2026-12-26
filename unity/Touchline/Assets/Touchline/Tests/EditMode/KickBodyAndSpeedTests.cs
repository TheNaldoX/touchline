using System;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Frappes : pas de dégagement dos au jeu en un pas, pas de tir au-dessus de la vitesse maximale.
    public class KickBodyAndSpeedTests
    {
        static float Gap(float a,float b){float d=(float)((a-b)*180/Math.PI);while(d>180)d-=360;while(d<-180)d+=360;return Math.Abs(d);}
        [Test,Category("Slow")] public void ClearancesFaceTheirTargetAndShotsStayUnderTheSpeedLimit()
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var career=new Career{club="176"};career.lineup=Career.Select(db,career.club,career.tactic);var s=MatchSimulation.Create(db,career,"160",731,2700);var m=s.State;
            var angle=new float[22];var action=new string[22];var owned=new bool[22];int clearances=0,snapped=0,shotSteps=0;float fastest=0;
            while(!m.finished){
                if(m.halfTime){s.ResumeHalf();continue;}
                for(int i=0;i<22;i++){angle[i]=m.actors[i].angle;action[i]=m.actors[i].action;owned[i]=m.ball.owner==m.actors[i].id&&!m.ball.held&&m.ball.height<=.65f;}
                bool open=m.restart<=0;s.Advance(.1);
                if(!open||m.restart>0)continue;
                // Dégagement d'un ballon tenu au pied (une reprise de volée n'a pas le temps de se retourner).
                for(int i=0;i<22;i++){var a=m.actors[i];if(a.action!="kick"||action[i]=="kick"||a.actionKind!="clearance"||!owned[i]||a.slot==0)continue;clearances++;if(Gap(a.angle,angle[i])>60.5f)snapped++;}
                var b=m.ball;if(b.kind=="shot"&&b.elapsed>.15f&&b.elapsed<b.duration){shotSteps++;fastest=Math.Max(fastest,Point.Distance(b.position,b.previous)/.1f);}
            }
            Assert.Greater(clearances,5);Assert.AreEqual(0,snapped,"dégagements partis à plus de 60 degrés du corps, sur "+clearances);
            Assert.Greater(shotSteps,20);Assert.LessOrEqual(fastest,MatchSimulation.MaxShotSpeed+.5f);
        }
    }
}
