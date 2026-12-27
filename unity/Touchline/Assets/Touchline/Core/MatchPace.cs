using System;

namespace Touchline.Core
{
    // Allure des joueurs loin du ballon (voir docs/MATCH_REEL.md).
    // Mesure sur des donnees de suivi reelles (Metrica Sports, 2 matchs) : un joueur de champ passe 1,6 % du temps de jeu a plus de
    // 3 m/s2 ; le moteur 28 %, parce que tout changement d'allure, meme un replacement a 30 m du ballon, se faisait a l'acceleration
    // maximale du joueur (3 a 8,5 m/s2). Un joueur qui se replace loin du ballon change maintenant d'allure a une fraction de cette
    // acceleration. Tout ce qui decide d'une action garde l'acceleration entiere : porteur, receveur, pressing, couverture, marquage,
    // ballon libre, gardien, attaquant qui revient d'une position de hors-jeu, et tout joueur a moins de PaceCalmFrom du ballon.
    // Essais retires (calibration hors plage) : meme retenue pour le marquage (buts 4,0), retenue selon la seule distance au ballon
    // (buts 3,4, hors-jeu 5,4), anticipation de la vitesse de la destination (tirs 33), acceleration decroissante avec la vitesse (fautes 17,7).
    public sealed partial class MatchSimulation
    {
        public static float CalmAcceleration=.4f;  // part de l'acceleration gardee par un joueur qui se replace loin du ballon (1 = historique)
        public static bool RecoverSharpOwnHalf=true; // vrai : le repli garde l'acceleration entiere quand le ballon est dans le camp du joueur
        public static float PaceCalmFrom=8f;       // m : distance au ballon ou la retenue commence
        public static float PaceCalmFull=16f;      // m : distance au ballon ou la retenue est entiere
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
            if(CalmAcceleration>=1||p.slot==0||p==carrier||p.action!="run"&&p.action!="idle"||PaceSharpIntent(p.intent))return acceleration;
            if(carrier!=null&&carrier.side==p.side&&p.position.x*Direction(p.side)>OffsideLine(p.side)-1f)return acceleration; // hors-jeu : retour sans retenue
            if(RecoverSharpOwnHalf&&p.intent=="recover"&&State.ball.position.x*Direction(p.side)<0)return acceleration; // repli avec le ballon dans son camp : sans retenue
            float calm=Mathx.Clamp((Point.Distance(p.position,State.ball.position)-PaceCalmFrom)/(PaceCalmFull-PaceCalmFrom),0,1);
            return acceleration*(1+(CalmAcceleration-1)*calm);
        }
    }
}
