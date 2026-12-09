using System;using System.Collections.Generic;
namespace Touchline.Core {
    public sealed partial class MatchSimulation {
        // Box marking: when the ball is wide in the attacking third or a cross is
        // in flight, each defender is paired with one distinct attacker in the box
        // (nearest pairs first) instead of every defender independently picking
        // the attacker closest to its formation spot, which leaves some attackers
        // double-marked and others free.
        public const float BoxMarkMinDepth=33f;      // metres from the goal line side: x*direction above this = attacking box zone
        public const float BoxMarkHalfWidth=22f;     // metres, lateral half-width of the zone
        public const float BoxMarkWideBall=13f;      // metres, |ball z| above which a wide ball triggers assignment
        public const float BoxMarkBallDepth=28f;     // metres, ball depth (x*direction) from which assignment starts
        public const float BoxMarkPull=.78f;         // share 0-1 of the way to the goal-side mark point
        public const float BoxMarkGoalSide=1.6f;     // metres, goal-side offset behind the attacker
        public const float BoxMarkMaxPairDistance=22f; // metres, no pairing beyond this
        readonly Actor[][] boxMark=new Actor[2][]{new Actor[22],new Actor[22]};
        public const float BoxMarkMaxRoleDepth=60f;  // slot depth 0-100: forwards (>=60) do not take box marks
        readonly bool[] boxMarkActive=new bool[2];
        // Greedy nearest-pairs-first matching: returns, for each defender, the index of the
        // attacker he marks or -1. One attacker is never given to two defenders.
        public static int[] PairMarkers(Point[] defenders,Point[] attackers,float maxDistance)
        {
            var pairs=new List<(float gap,int d,int a)>();
            for(int d=0;d<defenders.Length;d++)for(int a=0;a<attackers.Length;a++){float gap=Point.Distance(defenders[d],attackers[a]);if(gap<maxDistance)pairs.Add((gap,d,a));}
            pairs.Sort((x,y)=>x.gap.CompareTo(y.gap));
            var result=new int[defenders.Length];for(int d=0;d<result.Length;d++)result[d]=-1;
            var usedAttacker=new bool[attackers.Length];
            foreach(var (gap,d,a) in pairs){if(result[d]>=0||usedAttacker[a])continue;result[d]=a;usedAttacker[a]=true;}
            return result;
        }
        void AssignBoxMarks(Actor[] actors)
        {
            var ball=State.ball;
            for(int side=0;side<2;side++){
                boxMarkActive[side]=false;Array.Clear(boxMark[side],0,22);
                int attackSide=1-side;int ad=Direction(attackSide);
                bool cross=(ball.kind=="cross"||ball.kind=="cutback")&&ball.side==attackSide;
                bool wide=ball.side==attackSide&&ball.position.x*ad>BoxMarkBallDepth&&Math.Abs(ball.position.z)>BoxMarkWideBall;
                if(!cross&&!wide)continue;
                var tactic=Tactic(side);
                var defs=new List<int>();var atts=new List<int>();
                for(int i=0;i<22;i++){var p=actors[i];if(p.sentOff||p.slot==0)continue;
                    if(p.side==side){if(tactic.withoutBall[p.slot].y<BoxMarkMaxRoleDepth&&i!=firstPress[side]&&i!=coverPress[side])defs.Add(i);}
                    else if(p.id!=ball.owner&&p.id!=ball.from&&p.position.x*ad>=BoxMarkMinDepth&&Math.Abs(p.position.z)<=BoxMarkHalfWidth)atts.Add(i);}
                var match=PairMarkers(defs.ConvertAll(i=>actors[i].position).ToArray(),atts.ConvertAll(i=>actors[i].position).ToArray(),BoxMarkMaxPairDistance);
                for(int k=0;k<match.Length;k++)if(match[k]>=0){boxMark[side][defs[k]]=actors[atts[match[k]]];boxMarkActive[side]=true;}
            }
        }
    }
}
