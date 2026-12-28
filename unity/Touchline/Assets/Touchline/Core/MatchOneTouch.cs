using System;

namespace Touchline.Core
{
    // Jeu en une touche (voir docs/MATCH_REEL.md, lot 3).
    // Mesure sur des donnees de suivi reelles : 26 % des passes repartent moins de 0,6 s apres la reception ; le moteur : 2 %, parce
    // que la premiere decision d'un receveur attendait toujours plus de la moitie de son intervalle de decision (0,8 s environ).
    // Un joueur de champ qui recoit une passe au sol d'un partenaire peut decider de la rejouer des que son controle est fait. Cette
    // decision rapide ne retient qu'une passe au sol jouable sans se retourner ; sinon il garde le ballon et decide comme avant.
    public sealed partial class MatchSimulation
    {
        public static float OneTouchChance=.55f;        // part des receptions ou le joueur cherche a rejouer tout de suite (joueur moyen, tempo 0,5)
        public static float OneTouchPerSkill=.004f;     // par point de (vision + passes courtes)/2 au-dessus de 65
        public static float OneTouchPerTempo=.3f;       // par point de tempo au-dessus de 0,5
        public static float OneTouchPressed=.15f;       // en plus quand un adversaire est a moins de OneTouchPressure m
        public static float OneTouchPressure=4f;        // m
        public static float OneTouchBonus=5f;           // points de score ajoutes a une passe au sol jouable sans se retourner
        public static float OneTouchMaxLength=22f;      // m : au-dela, une passe se prepare
        public static float OneTouchError=1.25f;        // facteur d'erreur d'execution d'une passe en une touche
        public const float OneTouchMaxHeight=.5f;       // m : hauteur du ballon a la reception
        // Dans l'etat sauvegarde : le joueur attend sa decision rapide entre la reception et le pas suivant ; un match recharge a cet instant divergeait.
        string oneTouchId{get=>State.oneTouchId;set=>State.oneTouchId=value;}
        bool oneTouchPass;
        void PlanOneTouch(Actor p,bool passed)
        {
            oneTouchId=null;oneTouchPass=false;
            if(!passed||p.slot==0)return;
            float chance=OneTouchChance+((Skill(p,"vision")+Skill(p,"shortPassing"))*.5f-65)*OneTouchPerSkill+(Tactic(p.side).tempo-.5f)*OneTouchPerTempo+(Space(p.position,1-p.side,true)<OneTouchPressure?OneTouchPressed:0);
            if(Random()>=chance)return;
            oneTouchId=p.id;State.decision=p.controlTime;
        }
        // Vrai pendant la decision rapide qui suit la reception.
        public const float OneTouchWindow=.45f;            // s apres la reception : au-dela, ce n est plus une decision rapide
        bool OneTouchDecision(Actor p)=>oneTouchId!=null&&oneTouchId==p.id&&State.ball.owner==p.id&&State.carryTime<OneTouchWindow;
    }
}
