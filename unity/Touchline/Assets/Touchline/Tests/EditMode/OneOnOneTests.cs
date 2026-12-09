using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Un-contre-un : seul devant la ligne défensive, l'attaquant frappe de près, fonce vers le but de loin,
    // sert un partenaire nettement mieux placé, et le gardien sort à sa rencontre.
    public sealed class OneOnOneTests
    {
        static MatchSimulation Scenario(int side,float strikerX,float keeperX,out Actor striker,out Actor keeper)
        {
            var db=new Database{players=Enumerable.Range(0,40).Select(i=>new PlayerData{id="oo"+i,name="O"+i,team=i<20?"a":"b",position=i%20==0?"GB":i%20<5?"DEF":i%20<9?"MIL":"ATT",rating=85}).ToArray()};
            var c=new Career{club="a"};c.lineup=Career.Select(db,"a",c.tactic);var sim=MatchSimulation.Create(db,c,"b",73,2700);var m=sim.State;
            m.period=1;m.restart=0;m.phase="play";m.clock=100;
            foreach(var a in m.actors){a.sentOff=true;a.position=a.previous=new Point(0,30);}
            int dir=sim.Direction(side);striker=m.actors[side*11+9];keeper=m.actors[(1-side)*11];var defender=m.actors[(1-side)*11+3];
            striker.sentOff=keeper.sentOff=defender.sentOff=false;
            keeper.position=keeper.previous=new Point(dir*keeperX,0);
            defender.position=defender.previous=new Point(dir*(strikerX-4),3);
            striker.position=striker.previous=striker.carryTarget=new Point(dir*strikerX,0);striker.angle=dir*(float)Math.PI*.5f;
            m.possessionSide=side;m.ball=new BallState{owner=striker.id,side=side,lastTouch=side,lastTouchId=striker.id,position=striker.position+new Point(dir*.43f,0),previous=striker.position+new Point(dir*.43f,0),controlOrigin=striker.position,kind="none"};
            return sim;
        }

        static float Advance(MatchSimulation sim,Actor keeper)
        {
            var target=(Point)typeof(MatchSimulation).GetMethod("KeeperTarget",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(sim,new object[]{keeper});
            return 52.5f-Math.Abs(target.x); // distance devant sa ligne de but (m)
        }

        [Test]
        public void LoneForwardShootsCloseRunsAtGoalFarAndKeeperComesOut()
        {
            foreach(int side in new[]{0,1}){
                var close=Scenario(side,36,51,out var striker,out var keeper);
                string chosen=close.Decide(striker);
                Assert.IsTrue(chosen=="shot"||chosen=="prepare","Seul à 16 m du but : il frappe, il ne repasse pas ("+chosen+").");

                var far=Scenario(side,20,51,out striker,out keeper);int dir=far.Direction(side);
                chosen=far.Decide(striker);
                Assert.AreEqual("carry",chosen,"Seul à 32 m : il fonce vers le but.");
                Assert.Greater((striker.carryTarget.x-striker.position.x)*dir,3f,"La cible de conduite est vers le but.");
                Assert.AreEqual(0,far.State.shots[side],"Aucune frappe lointaine.");

                // Le gardien sort quand le porteur est seul ; avec un défenseur entre eux il reste près de sa ligne.
                var rush=Scenario(side,32,51,out striker,out keeper);
                float lone=Advance(rush,keeper);
                var defender=rush.State.actors[(1-side)*11+3];defender.position=defender.previous=new Point(rush.Direction(side)*40,3);
                float covered=Advance(rush,keeper);
                Assert.Greater(lone,6f,"Le gardien sort à la rencontre du porteur seul.");
                Assert.Less(covered,4f,"Avec un défenseur devant le porteur, le gardien garde sa position.");
            }
        }
    }
}
