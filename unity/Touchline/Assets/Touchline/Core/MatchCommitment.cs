using System;

namespace Touchline.Core
{
    // Décisions tenues (voir docs/MATCH_NATUREL.md, lot 4).
    // Avant : chaque pas recalculait sans mémoire qui presse, qui couvre et qui marque qui. Deux candidats à égalité s'échangeaient
    // le rôle d'un pas à l'autre : la destination d'un défenseur sautait de 5 à 20 m plusieurs fois par seconde (marquage, suivi du
    // coureur, forme) et il pompait entre les deux. Désormais celui qui tient un rôle le garde tant qu'un autre n'est pas nettement
    // mieux placé.
    public sealed partial class MatchSimulation
    {
        public static bool CommitEnabled=true;
        public static float MarkKeep=2.5f;        // m : avance gardée par l'adversaire déjà marqué sur un autre candidat
        public static float RunnerKeep=1.2f;      // s : un coureur suivi reste un coureur ce temps après avoir ralenti
        public static float RunnerKeepSpeed=.3f;  // m/s vers le but : en dessous, il ne l'est plus
        public static float PressKeep=2f;         // m : avance gardée par le presseur désigné
        public static float CoverKeep=1f;         // m : avance gardée par le couvreur désigné
        float PressRoleKeep(Actor p)=>!CommitEnabled?0:p.pressRole==1?PressKeep:p.pressRole==2?CoverKeep:0;
        void RememberPressRoles(int side)
        {
            for(int i=0;i<22;i++){var p=State.actors[i];if(p.side==side)p.pressRole=firstPress[side]==i?1:coverPress[side]==i?2:0;}
        }
        float MarkKept(Actor defender,Actor candidate)=>CommitEnabled&&defender.markId==candidate.id?MarkKeep:0;
        // Coureur lancé, ou coureur que ce défenseur suivait il y a un instant et qui avance encore vers le but.
        bool RunnerFor(Actor defender,Actor o,int dir)=>IsRunner(o,dir)||CommitEnabled&&defender.runnerId==o.id&&State.clock<defender.runnerUntil&&o.velocity.x*dir<-RunnerKeepSpeed;
        void RememberMark(Actor defender,Actor threat,int dir)
        {
            defender.markId=threat?.id;
            if(threat!=null&&IsRunner(threat,dir)){defender.runnerId=threat.id;defender.runnerUntil=State.clock+RunnerKeep;}
        }
    }
}
