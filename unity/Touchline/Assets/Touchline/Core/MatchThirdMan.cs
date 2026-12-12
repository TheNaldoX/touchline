using System;

namespace Touchline.Core
{
    public sealed partial class MatchSimulation
    {
        // Troisieme homme : pendant qu'une passe voyage vers un partenaire pressé, un troisième joueur
        // lance une course vers l'espace où le receveur pourra lui remettre le ballon.
        public const float ThirdManReceiverXMin=12f,ThirdManReceiverXMax=42f; // m : abscisse du receveur (repère de l'équipe, 0 = ligne médiane)
        public const float ThirdManPressDistance=4.5f;   // m : adversaire le plus proche du receveur (receveur pressé, donc remise probable)
        public const float ThirdManRunnerMinDistance=6f,ThirdManRunnerMaxDistance=22f; // m : distance coureur-receveur
        public const float ThirdManMaxBehind=4f;         // m : le coureur peut être au plus 4 m derrière le receveur
        public const float ThirdManLead=6f,ThirdManLateral=4f,ThirdManSpaceMin=4f; // m : avance sur le receveur, écart latéral, dégagement minimal autour de la cible
        public const float ThirdManMinFitness=45f;       // condition physique minimale (0-100)
        public const float ThirdManRatePerSecond=.35f,ThirdManSeconds=2.2f; // départs par seconde (coureur éligible), durée de la course (s)
        public const float ThirdManPassMinDistance=7f;   // m : longueur minimale de la passe

        // Cible de la course (repère de l'équipe) ou null. offsideLine : abscisse de la ligne de hors-jeu (repère de l'équipe).
        public static Point? ThirdManTarget(Point passer,Point receiver,Point runner,string duty,float fitness,float receiverPressDistance,float targetSpace,float offsideLine)
        {
            if(duty=="defend"||fitness<ThirdManMinFitness)return null;
            if(receiver.x<ThirdManReceiverXMin||receiver.x>ThirdManReceiverXMax||receiverPressDistance>ThirdManPressDistance)return null;
            if(Point.Distance(passer,receiver)<ThirdManPassMinDistance)return null;
            float d=Point.Distance(runner,receiver);
            if(d<ThirdManRunnerMinDistance||d>ThirdManRunnerMaxDistance||runner.x<receiver.x-ThirdManMaxBehind)return null;
            float side=runner.z>=receiver.z?1:-1;
            var target=new Point(Math.Min(Math.Min(48f,offsideLine-.9f),receiver.x+ThirdManLead),Mathx.Clamp(receiver.z+side*ThirdManLateral,-30f,30f));
            if(target.x<receiver.x+1||targetSpace<ThirdManSpaceMin)return null;
            return target;
        }
        void ThirdMan(Actor player,ref Point target)
        {
            var ball=State.ball;
            if(player.slot==0||ball.kind!="pass"||ball.elapsed<0||!string.IsNullOrEmpty(ball.owner)||ball.side!=player.side||ball.to==null||ball.to==player.id||ball.from==player.id){player.thirdMan=0;return;}
            Actor receiver=null,passer=null;foreach(var a in State.actors){if(a.id==ball.to)receiver=a;else if(a.id==ball.from)passer=a;}
            if(receiver==null||passer==null||receiver.slot==0)return;
            int dir=Direction(player.side);var slot=Tactic(player.side).withBall[player.slot];
            var recv=new Point(receiver.position.x*dir,receiver.position.z*dir);
            float press=Space(receiver.position,1-player.side,true);
            var spot=new Point(Math.Min(48f,recv.x+ThirdManLead),recv.z);
            var o=ThirdManTarget(new Point(passer.position.x*dir,passer.position.z*dir),recv,new Point(player.position.x*dir,player.position.z*dir),slot.duty,player.fitness,press,Space(new Point(spot.x*dir,spot.z*dir),1-player.side,true),OffsideLine(player.side));
            if(o==null){if(player.thirdMan<=0)return;player.thirdMan=0;return;}
            if(player.thirdMan<=0){
                foreach(var m in State.actors)if(m.side==player.side&&m!=player&&m.thirdMan>0)return;
                if(Random()>=ThirdManRatePerSecond*Step)return;
                player.thirdMan=ThirdManSeconds;State.metrics[player.side].thirdManRuns++;
            }
            target=o.Value;player.intent="third-man";
        }
    }
}
