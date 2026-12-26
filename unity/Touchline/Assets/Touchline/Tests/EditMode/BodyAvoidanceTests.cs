using System;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Un joueur sans ballon freine ou contourne le corps qui est sur sa route au lieu de le percuter.
    public class BodyAvoidanceTests
    {
        // Le réglage statique BodyAvoidanceEnabled n'est pas basculé ici : les tests tournent en parallèle et partagent le moteur.
        Database db;
        [SetUp] public void Setup(){db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);}
        // Chocs loin du ballon sur un match : un joueur de champ dont la vitesse change de plus de 1,6 m/s en un pas, à moins de 0,75 m d'un autre corps et à plus de 2 m du ballon.
        int OffBallShocks()
        {
            var career=new Career{club="176"};career.lineup=Career.Select(db,career.club,career.tactic);var s=MatchSimulation.Create(db,career,"160",731);var m=s.State;
            var last=new Point[22];bool have=false;int shocks=0;
            while(!m.finished){
                if(m.halfTime){s.ResumeHalf();have=false;continue;}
                s.Advance(.1);
                if(have&&m.restart<=0)for(int i=0;i<22;i++){var a=m.actors[i];if(a.sentOff||a.slot==0||(a.velocity-last[i]).Length<=1.6f||Point.Distance(a.position,m.ball.position)<=2)continue;
                    foreach(var o in m.actors)if(o!=a&&!o.sentOff&&Point.Distance(o.position,a.position)<.75f&&Point.Distance(o.position,m.ball.position)>2){shocks++;break;}}
                for(int i=0;i<22;i++)last[i]=m.actors[i].velocity;have=true;
            }
            return shocks;
        }
        [Test,Category("Slow")] public void PlayersAwayFromTheBallRarelyCollide()
        {
            // Sans évitement ce match en compte 143 (mesure du 26 décembre, même graine).
            int shocks=OffBallShocks();Assert.Less(shocks,60,"chocs loin du ballon : "+shocks);
        }
        [Test] public void RunnerStopsBesideAStandingBodyOnHisPath()
        {
            var career=new Career{club="176"};career.lineup=Career.Select(db,career.club,career.tactic);var s=MatchSimulation.Create(db,career,"160",731);var m=s.State;
            float worst=0;
            // Dix secondes de jeu : aucun joueur de champ loin du ballon ne subit de saut de vitesse supérieur à l'accélération maximale d'un pas contre un corps immobile.
            var last=new Point[22];
            for(int step=0;step<100;step++){for(int i=0;i<22;i++)last[i]=m.actors[i].velocity;s.Advance(.1);
                for(int i=0;i<22;i++){var a=m.actors[i];if(a.slot==0||Point.Distance(a.position,m.ball.position)<=2||a.action!="run")continue;
                    foreach(var o in m.actors)if(o!=a&&o.velocity.Length<.3f&&Point.Distance(o.position,a.position)<.75f&&Point.Distance(o.position,m.ball.position)>2)worst=Math.Max(worst,(a.velocity-last[i]).Length);}}
            Assert.LessOrEqual(worst,1.6f);
        }
    }
}
