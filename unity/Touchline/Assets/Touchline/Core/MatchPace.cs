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
        public static float CalmAcceleration=.35f; // part de l'acceleration gardee par un joueur de l'equipe qui a le ballon et se replace loin de lui (1 = historique)
        public static float CalmDefence=.55f;      // meme part pour l'equipe sans ballon : le bloc reagit plus vite que les soutiens
        public static float AccelAll=1f;           // facteur sur l'acceleration de tous les joueurs de champ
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
        public static float BallAccel=1f;
        public static float LooseAccel=1f,BoxDepth=0f,BoxAccel=1f;
        public static string BallIntents="receive";
        public static float PressAccel=1f;
        public static string PressIntents="press;delay;cover;mark-carrier;recover-chase";
        float BodyAcceleration(Actor p)
        {
            if(p.slot==0)return 1;
            if((";"+BallIntents+";").Contains(";"+p.intent+";"))return BallAccel;
            if(p.intent=="loose-ball"||p.intent=="attack-cross")return LooseAccel;
            if((";"+PressIntents+";").Contains(";"+p.intent+";"))return PressAccel;
            if(BoxDepth>0){int dir=Direction(p.side);float line=-52.5f*dir;if(Math.Abs(State.ball.position.x-line)<BoxDepth&&Math.Abs(p.position.x-line)<BoxDepth)return BoxAccel;}
            return AccelAll;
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
