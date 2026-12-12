using System;

namespace Touchline.Core
{
    public sealed partial class MatchSimulation
    {
        // Débordement : quand un ailier ou un milieu porte le ballon sur le côté d'un latéral offensif, le latéral le dépasse à l'extérieur.
        public const float OverlapOwnerLateralMin=14f;  // m : le porteur est dans le couloir (repère de l'équipe)
        public const float OverlapOwnerDepthMin=10f,OverlapOwnerDepthMax=40f; // m : abscisse du porteur (0 = ligne médiane)
        public const float OverlapReach=28f;            // m : distance maximale latéral-porteur
        public const float OverlapLead=6f,OverlapOutside=5f; // m : avance sur le porteur ; écart vers l'extérieur
        public const float OverlapMinFitness=45f;       // condition physique minimale (0-100)
        public static bool IsFullBackRole(string role)=>role=="LB"||role=="RB"||role=="LWB"||role=="RWB";
        // Retourne la cible du débordement (repère de l'équipe) ou null.
        public static Point? OverlapTarget(string role,string duty,float roleX,float fitness,Point player,Point owner,string ownerRole)
        {
            if(!IsFullBackRole(role)||duty=="defend"||IsFullBackRole(ownerRole)||fitness<OverlapMinFitness)return null;
            float flank=Math.Sign(50-roleX);if(flank==0)return null;
            float lateral=owner.z*flank;
            if(lateral<OverlapOwnerLateralMin||owner.x<OverlapOwnerDepthMin||owner.x>OverlapOwnerDepthMax)return null;
            if(player.x>owner.x+3||Point.Distance(player,owner)>OverlapReach)return null;
            return new Point(owner.x+OverlapLead,flank*Math.Min(31f,lateral+OverlapOutside));
        }
        public const float OverlapRatePerSecond=.08f,OverlapSeconds=2.8f,OverlapAttackDuty=1.6f; // départs par seconde (porteur éligible), durée d'une course (s), facteur du latéral en « attack »
        void Overlap(Actor player,Actor owner,ref Point target)
        {
            if(owner==null||player==owner||player.slot==0||owner.side!=player.side)return;
            var t=Tactic(player.side);var slot=t.withBall[player.slot];int dir=Direction(player.side);
            var o=OverlapTarget(slot.role,slot.duty,slot.x,player.fitness,new Point(player.position.x*dir,player.position.z*dir),new Point(owner.position.x*dir,owner.position.z*dir),t.withBall[owner.slot].role);
            if(o==null){player.overlap=0;return;}
            if(player.overlap<=0){
                bool taken=false;for(int i=1;i<11&&!taken;i++){var m=State.actors[player.side*11+i];if(m!=player&&m.overlap>0)taken=true;}
                if(taken||Random()>=OverlapRatePerSecond*(slot.duty=="attack"?OverlapAttackDuty:1)*Step)return;
                player.overlap=OverlapSeconds;
            }
            target=o.Value;player.intent="overlap";
        }
        void DeliverySupport(Actor player,Actor owner,ref Point target)
        {
            var ball=State.ball;var tactic=Tactic(player.side);var slot=tactic.withBall[player.slot];
            if(player==owner||player.slot==0||slot.duty=="defend")return;
            bool flying=owner==null&&(ball.kind=="cross"||ball.kind=="cutback")&&ball.side==player.side;
            if(!flying&&(owner==null||owner.side!=player.side))return;
            var origin=flying?ball.start:owner.position;int dir=Direction(player.side);float depth=origin.x*dir,lateral=origin.z*dir;
            if(depth<27||Math.Abs(lateral)<18)return;float flank=Math.Sign(lateral);
            if(slot.role=="ST"){
                bool far=(50-slot.x)*flank< -8;
                target=new Point(Mathx.Clamp(depth+(far?3:7),42,far?46.5f:48.5f),flank*(far?-5.5f:3.2f));player.intent=far?"far-post":"near-post";return;
            }
            bool winger=slot.role=="LW"||slot.role=="RW"||slot.role=="LM"||slot.role=="RM";
            if(winger&&(50-slot.x)*flank< -12){target=new Point(Mathx.Clamp(depth+3,40,46.5f),-flank*(4.5f+tactic.width*2));player.intent="far-post";return;}
            if(depth<33||(slot.role!="CM"&&slot.role!="AM"))return;
            // One midfielder arrives late. The holding players retain their
            // assigned cover and are not all pulled into the penalty area.
            int runner=-1;float best=float.MinValue;
            for(int i=1;i<11;i++){
                var candidate=State.actors[player.side*11+i];var role=tactic.withBall[i];
                if(candidate.sentOff||candidate==owner||role.duty=="defend"||(role.role!="CM"&&role.role!="AM"))continue;
                float score=role.y-Math.Abs(role.x-50)*.05f+((50-role.x)*flank>0?1:0);
                if(score>best){best=score;runner=i;}
            }
            if(player.slot==runner){target=new Point(Mathx.Clamp(depth-3,32,40),-flank*1.5f);player.intent="box-arrival";}
        }
    }
}
