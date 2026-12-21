using System;

namespace Touchline.Core
{
    // Lot « match naturel » 1 : regard des joueurs sans ballon (voir docs/MATCH_NATUREL.md).
    // Avant, un joueur lent sans ballon regardait dans le sens de sa vitesse (écart moyen de 76 degrés au ballon pour les joueurs à moins de 2 m/s) ;
    // il balaie maintenant le jeu. Aucun tirage du générateur.
    public sealed partial class MatchSimulation
    {
        public const float FaceBallMaxSpeed=2f;       // m/s : en dessous, un joueur sans ballon regarde le jeu au lieu de son déplacement
        public static float FaceBallMinDistance=12f;  // m : plus près, l'orientation du corps décide des blocs préparés et dégagements (MatchBall) ; le comportement historique reste
        public const float FaceBallMaxDistance=45f;   // m : au-delà, le jeu est trop loin pour que le corps s'oriente vers lui
        public static bool FaceBallEnabled=true;

        // Un joueur lent sans ballon, entre 12 et 45 m du ballon, regarde le jeu.
        bool FacesBall(Actor p)
        {
            if(!FaceBallEnabled||p.slot==0||p.sentOff||p.velocity.Length>=FaceBallMaxSpeed)return false;
            if(p.action!="run"&&p.action!="idle")return false;
            if(PreparingFootDelivery(p)||State.ball.owner==p.id)return false;
            float d=Point.Distance(p.position,State.ball.position);return d>=FaceBallMinDistance&&d<FaceBallMaxDistance;
        }
    }
}
