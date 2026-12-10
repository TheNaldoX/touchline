using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Transition offensive : lancé après une récupération face à un adversaire engagé, le porteur frappe plus tôt (jusqu'à 26 m) ; sans contre-attaque il fonce vers le but.
    public sealed class TransitionTests
    {
        static MatchSimulation Scenario(int side,float strikerX,out Actor striker)
        {
            var db=new Database{players=Enumerable.Range(0,40).Select(i=>new PlayerData{id="tr"+i,name="T"+i,team=i<20?"a":"b",position=i%20==0?"GB":i%20<5?"DEF":i%20<9?"MIL":"ATT",rating=85}).ToArray()};
            var c=new Career{club="a"};c.lineup=Career.Select(db,"a",c.tactic);var sim=MatchSimulation.Create(db,c,"b",73,2700);var m=sim.State;
            m.period=1;m.restart=0;m.phase="play";m.clock=100;
            foreach(var a in m.actors){a.sentOff=true;a.position=a.previous=new Point(0,30);}
            int dir=sim.Direction(side);striker=m.actors[side*11+9];var keeper=m.actors[(1-side)*11];var defender=m.actors[(1-side)*11+3];
            striker.sentOff=keeper.sentOff=defender.sentOff=false;
            keeper.position=keeper.previous=new Point(dir*51,0);
            defender.position=defender.previous=new Point(dir*(strikerX-4),3);
            striker.position=striker.previous=striker.carryTarget=new Point(dir*strikerX,0);striker.angle=dir*(float)Math.PI*.5f;
            m.possessionSide=side;m.ball=new BallState{owner=striker.id,side=side,lastTouch=side,lastTouchId=striker.id,position=striker.position+new Point(dir*.43f,0),previous=striker.position+new Point(dir*.43f,0),controlOrigin=striker.position,kind="none"};
            return sim;
        }

        [Test]
        public void CounterAttackShootsFromTwentyFiveMetresButSlowPlayDoesNot()
        {
            foreach(int side in new[]{0,1}){
                var slow=Scenario(side,27.5f,out var striker);
                slow.Tactic(1-side).mentality=.9f;slow.State.turnoverAt=-100;
                Assert.AreEqual("carry",slow.Decide(striker),"Sans contre-attaque, à 25 m seul : il fonce vers le but.");
                var counter=Scenario(side,27.5f,out striker);
                counter.Tactic(1-side).mentality=.9f;counter.State.turnoverAt=counter.State.clock-1;
                string chosen=counter.Decide(striker);
                Assert.IsTrue(chosen=="shot"||chosen=="prepare","Contre-attaque face à un bloc engagé : il frappe sans attendre ("+chosen+").");
            }
        }
    }
}
