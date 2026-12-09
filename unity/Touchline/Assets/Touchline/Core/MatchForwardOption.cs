using System;
namespace Touchline.Core {
    public sealed partial class MatchSimulation {
        // A carrier in the final third must have a teammate offering a forward
        // option. When nobody is ahead of him within reach and the offside line
        // leaves room, the nearest non-defensive teammate steps into that space.
        public const float ForwardOptionMinDepth=17.5f;   // metres, carrier depth (x*direction) from which an option is required
        public const float ForwardOptionMaxDepth=40f;     // metres, beyond this the box logic takes over
        public const float ForwardOptionReach=20f;        // metres, an existing teammate this close and ahead already counts
        public const float ForwardOptionAhead=9f;         // metres ahead of the carrier for the offered spot
        public const float ForwardOptionMinGain=1.5f;     // metres, minimum gain of the spot over the carrier to be legal and useful
        public const float ForwardOptionLateralShare=.6f; // share 0-1 of the carrier's lateral offset kept by the spot
        readonly int[] forwardOptionRunner=new int[2]{-1,-1};
        readonly Point[] forwardOptionSpot=new Point[2];
        void AssignForwardOption(Actor owner)
        {
            forwardOptionRunner[0]=forwardOptionRunner[1]=-1;
            if(owner==null||owner.sentOff||owner.slot==0)return;
            int side=owner.side,ad=Direction(side);float depth=owner.position.x*ad;
            if(depth<ForwardOptionMinDepth||depth>=ForwardOptionMaxDepth)return;
            float spotDepth=Math.Min(depth+ForwardOptionAhead,OffsideLine(side)-.9f);
            if(spotDepth-depth<ForwardOptionMinGain)return;
            var tactic=Tactic(side);var actors=State.actors;int best=-1;float bestGap=float.MaxValue;
            var spot=new Point(spotDepth,owner.position.z*ad*ForwardOptionLateralShare);
            var world=new Point(spot.x*ad,spot.z*ad);
            for(int i=0;i<22;i++){var mate=actors[i];
                if(mate.sentOff||mate.side!=side||mate==owner||mate.slot==0)continue;
                if((mate.position.x-owner.position.x)*ad>1f&&Point.Distance(mate.position,owner.position)<ForwardOptionReach)return;
                if(tactic.withBall[mate.slot].duty=="defend")continue;
                float gap=Point.Distance(mate.position,world);if(gap<bestGap){bestGap=gap;best=i;}}
            if(best<0)return;
            forwardOptionRunner[side]=best;forwardOptionSpot[side]=spot;
        }
    }
}
