using System;

namespace Touchline.Core
{
    // Un-contre-un : un attaquant qui a le ballon sous contrôle, sans défenseur de champ entre lui et le but,
    // fonce vers le but, frappe quand il est assez près, contourne le gardien qui sort à sa rencontre,
    // ou sert un partenaire nettement mieux placé. Les défenseurs en retard le poursuivent et le gardien sort.
    public sealed partial class MatchSimulation
    {
        const float OneOnOneMinDepth=12f;           // abscisse minimale du porteur (m, repère de l'équipe) : en dessous, ce n'est pas un un-contre-un
        const float OneOnOneMaxDistance=40f;        // distance maximale au but pour un un-contre-un (m)
        const float OneOnOneShootDistance=20f;      // le porteur frappe à partir de cette distance (m) si l'angle est ouvert (au-delà, les règles de tir lointain et de patience s'appliquent d'abord)
        const float OneOnOneMinOpening=.15f;        // angle de tir minimal (rad)
        const float OneOnOneSquareMargin=1.6f;      // la passe n'est préférée que si la chance du partenaire vaut ce multiple de celle du porteur
        const float OneOnOneMinSquareChance=.08f;   // chance de but (0–1) minimale d'un partenaire pour préférer la passe à la conduite
        const float OneOnOneRoundKeeperDistance=7f; // distance au gardien (m) à partir de laquelle le porteur le contourne plutôt que de frapper dans lui
        const float OneOnOneRoundKeeperMaxGoal=16f; // on ne contourne le gardien qu'à moins de cette distance du but (m)
        const float OneOnOneRoundKeeperCone=.25f;   // le gardien ferme l'angle si l'écart entre sa direction et celle du but est inférieur (rad)
        const float OneOnOneRoundMinDribbling=65f;  // dribble minimal (0–100) pour tenter de contourner le gardien
        const float OneOnOneCarryStep=6f;           // longueur de la cible de conduite vers le but (m)
        const float OneOnOneRoundOffset=2.8f;       // décalage latéral pour éviter le gardien (m)
        const float OneOnOneChaseRange=32f;         // distance maximale à laquelle un défenseur en retard poursuit le porteur (m)
        const int OneOnOneChasers=2;                // nombre de défenseurs qui poursuivent
        const float OneOnOneChaseLead=.5f;          // anticipation de la course du porteur (s)
        const float KeeperCloseAngleDepth=17f;      // en dessous de cette distance de sa ligne, le gardien ferme déjà l'angle (m)
        const float KeeperRushReach=26f;            // le gardien sort à partir de cette distance du porteur en un-contre-un (m)
        const float KeeperRushWidth=16f;            // écart latéral maximal du porteur (m)
        const float KeeperRushMaxAdvance=12f;       // distance maximale de sortie devant la ligne (m)

        // Le porteur est-il seul devant la ligne défensive (aucun défenseur de champ entre lui et le but) ?
        bool OneOnOneSituation(Actor p,out Actor keeper)
        {
            keeper=null;if(p.slot==0||p.sentOff)return false;
            int dir=Direction(p.side);float x=p.position.x*dir;
            if(x<OneOnOneMinDepth||Point.Distance(p.position,new Point(dir*52.5f,0))>OneOnOneMaxDistance)return false;
            foreach(var d in State.actors){
                if(d.sentOff||d.side==p.side)continue;
                if(d.slot==0){keeper=d;continue;}
                if(d.position.x*dir>x)return false;
            }
            return keeper!=null;
        }

        // "shot", "carry", ou null si la décision ordinaire s'applique (partenaire mieux placé, ou porteur trop excentré pour tirer).
        string OneOnOneVerdict(Actor p,Actor keeper,float distance,float opening,float shotWorth,float passChance,bool laneClear)
        {
            // Trop excentré pour tirer (angle fermé) : centre, retrait ou conduite habituels d'un ailier.
            if(opening<OneOnOneMinOpening||passChance>Math.Max(shotWorth*OneOnOneSquareMargin,OneOnOneMinSquareChance))return null;
            if(distance>OneOnOneShootDistance&&!(TransitionAttack(p)&&distance<=TransitionShootDistance))return "carry";
            if(distance<OneOnOneRoundKeeperMaxGoal&&Skill(p,"dribbling")>=OneOnOneRoundMinDribbling&&Point.Distance(p.position,keeper.position)<OneOnOneRoundKeeperDistance){
                var toKeeper=keeper.position-p.position;var toGoal=new Point(Direction(p.side)*52.5f,0)-p.position;
                float angle=(float)Math.Acos(Mathx.Clamp(Point.Dot(toKeeper.Normalized,toGoal.Normalized),-1,1));
                if(angle<OneOnOneRoundKeeperCone&&Point.Distance(p.position,keeper.position)<distance)return "carry";
            }
            return "shot";
        }

        // Cible de conduite : droit vers le but, décalée du côté opposé au gardien quand il est proche.
        Point OneOnOneCarryTarget(Actor p,Actor keeper)
        {
            int dir=Direction(p.side);var toGoal=(new Point(dir*52.5f,0)-p.position).Normalized;var target=p.position+toGoal*OneOnOneCarryStep;
            if(Point.Distance(p.position,keeper.position)<OneOnOneRoundKeeperDistance)target.z+=(p.position.z>=keeper.position.z?1:-1)*OneOnOneRoundOffset;
            target.x=Mathx.Clamp(target.x,-50.5f,50.5f);target.z=Mathx.Clamp(target.z,-32f,32f);return target;
        }

        // Défenseur resté derrière le porteur en un-contre-un : il le poursuit au lieu de rejoindre sa position.
        bool OneOnOneChase(Actor defender,Actor carrier,ref Point target)
        {
            if(defender.slot==0||defender.sentOff||!OneOnOneSituation(carrier,out _))return false;
            int dir=Direction(carrier.side);float d=Point.Distance(defender.position,carrier.position);
            if(d>OneOnOneChaseRange)return false;
            int closer=0;
            foreach(var other in State.actors)if(!other.sentOff&&other.side==defender.side&&other.slot>0&&other!=defender&&Point.Distance(other.position,carrier.position)<d)closer++;
            if(closer>=OneOnOneChasers)return false;
            target=carrier.position+carrier.velocity*OneOnOneChaseLead;return true;
        }

        // Le gardien sort à la rencontre d'un porteur seul devant la défense : l'avance grandit avec la distance, plafonnée.
        bool KeeperRushes(Actor keeper,Actor carrier,float depth)=>
            OneOnOneSituation(carrier,out _)&&depth<KeeperRushReach&&Math.Abs(carrier.position.z)<KeeperRushWidth;
    }
}
