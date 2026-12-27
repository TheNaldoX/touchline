using System;

namespace Touchline.Core
{
    // Acceleration des joueurs (voir docs/MATCH_REEL.md).
    // Mesure sur des donnees de suivi reelles (Metrica Sports, 2 matchs) : un joueur de champ passe 1,6 % du temps de jeu a plus de
    // 3 m/s2 et change d'allure de 3 m/s en moins de 2,5 s cent fois par match. Le moteur : 27 % et 1 364 fois, parce que tout
    // changement d'allure se faisait a l'acceleration maximale du joueur (3 a 8,5 m/s2), meme un replacement a 30 m du ballon.
    // Deux etages :
    // 1. BodyAcceleration : part de cette acceleration selon ce que fait le joueur. Entiere pour le gardien, le ballon libre, le
    //    centre a couper et le retour d'une position de hors-jeu ; reduite pour le receveur, le pressing, la defense de sa surface ;
    //    BaseAcceleration pour tout le reste.
    // 2. PaceAcceleration : loin du ballon, un joueur qui se replace change d'allure encore plus doucement.
    // La vitesse des passes baisse avec (MatchDecisions.PassSpeedScale) : le ballon allait 1,4 fois plus vite qu'en reel, ce qui
    // compensait des joueurs trop vifs. Les parts ci-dessous sont celles qui gardent la calibration 8 x 100 dans les plages.
    public sealed partial class MatchSimulation
    {
        public static float BaseAcceleration=.6f;    // part de l'acceleration du joueur pour un deplacement ordinaire (1 = historique)
        public static float ReceiveAcceleration=.78f; // receveur d'une passe
        public static float PressAcceleration=.75f;   // presseur, temporisateur, couvreur, marquage du porteur, poursuite
        public static float BoxAcceleration=.9f;      // joueur dans sa zone de but quand le ballon y est
        public static float BoxDepth=22f;             // m depuis la ligne de but : profondeur de cette zone
        public static float CalmAcceleration=.35f;    // part gardee loin du ballon par un joueur de l'equipe qui a le ballon et se replace
        public static float CalmDefence=.55f;         // meme part pour l'equipe sans ballon : le bloc reagit plus vite que les soutiens
        public static float PaceCalmFrom=8f;          // m : distance au ballon ou cette retenue commence
        public static float PaceCalmFull=16f;         // m : distance au ballon ou elle est entiere
        public const float DodgeThreshold=.05f;       // m/s : ecart de vitesse visee a partir duquel l'evitement d'un corps est en cours
        float BodyAcceleration(Actor p)
        {
            if(p.slot==0)return 1;
            switch(p.intent)
            {
                case "receive":return ReceiveAcceleration;
                case "loose-ball":case "attack-cross":return 1;
            }
            if(State.ball.side==p.side&&p.position.x*Direction(p.side)>OffsideLine(p.side)-.5f)return 1; // position de hors-jeu : retour sans retenue
            switch(p.intent)
            {
                case "press":case "delay":case "cover":case "mark-carrier":case "recover-chase":return PressAcceleration;
            }
            float line=-52.5f*Direction(p.side);
            if(Math.Abs(State.ball.position.x-line)<BoxDepth&&Math.Abs(p.position.x-line)<BoxDepth)return BoxAcceleration;
            return BaseAcceleration;
        }
        // Intentions qui decident d'une action : jamais retenues loin du ballon.
        public static bool PaceSharpIntent(string intent)
        {
            switch(intent)
            {
                case "receive":case "loose-ball":case "press":case "delay":case "attack-cross":case "recover-chase":case "carry":case "keeper":
                case "duel":case "sweep":case "prepare-delivery":case "mark-carrier":case "cover":case "mark":case "track-runner":return true;
                default:return false;
            }
        }
        float PaceAcceleration(Actor p,Actor carrier,float acceleration)
        {
            if(p.slot==0||p==carrier||p.action!="run"&&p.action!="idle"||PaceSharpIntent(p.intent))return acceleration;
            if(carrier!=null&&carrier.side==p.side&&p.position.x*Direction(p.side)>OffsideLine(p.side)-1f)return acceleration; // hors-jeu : retour sans retenue
            float calm=Mathx.Clamp((Point.Distance(p.position,State.ball.position)-PaceCalmFrom)/(PaceCalmFull-PaceCalmFrom),0,1);
            float kept=carrier!=null&&carrier.side==p.side?CalmAcceleration:CalmDefence;
            return acceleration*(1+(kept-1)*calm);
        }
    }
}
