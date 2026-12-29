using System;

namespace Touchline.Core
{
    // Cadrage du porteur (voir docs/MATCH_REEL.md, lot 3).
    // Mesure sur des donnees de suivi reelles : l'adversaire le plus proche du porteur est a 5,0 m en mediane et a moins de 2 m 16 % du
    // temps ; dans le moteur 2,1 m et 48 %. L'ecart ne vient pas de la reception (4,4 m contre 4,8 m) : il se creuse ensuite, parce que
    // le presseur visait toujours un point a 0,65 m du ballon et y restait colle (intentions press et delay : 72 % des cas, 1,6 m).
    // Regle : loin de son but, le presseur cadre le porteur a distance, cote but, et recule avec lui. Il ne va au contact que par
    // sequences (engagement tire a un rythme par seconde, plus frequent sur un porteur dos au jeu), sur un controle a sa portee, en
    // contre-pressing, ou des que le porteur approche de la zone de tir. La duree restante d'un engagement est dans Actor.pressCommit,
    // enregistree avec le match.
    public sealed partial class MatchSimulation
    {
        public static bool JockeyEnabled=true;
        public static float JockeyDistance=4f;       // m : distance de cadrage a pressing neutre (0,5)
        public static float JockeyPerPressing=2f;    // m retires a pressing 1, ajoutes a pressing 0
        public static float JockeyDangerFar=36f;     // m du but defendu : au-dela, cadrage a pleine distance
        public static float JockeyDangerNear=25.5f;   // m du but defendu : en deca, contact comme avant
        public static float JockeyCommitRate=.2f;    // engagements par seconde, pressing et agressivite neutres
        public static float JockeyBackTurned=2.5f;   // facteur du rythme quand le porteur tourne le dos au but vise
        public static float JockeyCommitTime=1.5f;   // s : duree d'un engagement au contact
        public static float JockeyTouchRange=1.6f;   // m : un controle du porteur a cette portee declenche l'engagement
        public static float JockeyArrived=1.5f;      // m : le presseur ne tire son engagement qu'une fois a cette marge de sa distance de cadrage
        public static float JockeyCommitHazard=5.5f; // facteur du risque de perte et du rythme de tacle face a un presseur engage : il joue le ballon, la ou le presseur colle d'avant pesait en continu
        public static float JockeyTouchline=3f;      // m de la ligne de touche : en deca, contact
        public const float JockeyMinimum=1f;         // m : sous cette distance de cadrage, le contact habituel

        // Distance de cadrage du presseur de ce camp face a ce porteur ; 0 = contact.
        float JockeyStand(int side,Actor carrier)
        {
            if(!JockeyEnabled||carrier==null||carrier.side==side||carrier.slot==0)return 0;
            var t=Tactic(side);
            if(t.counterPress&&State.clock-State.turnoverAt<5)return 0;
            if(Math.Abs(carrier.position.z)>34-JockeyTouchline)return 0; // porteur le long de la touche : la ligne ferme un cote, on va au contact
            return JockeyStandDistance(t.pressing,Point.Distance(carrier.position,new Point(-Direction(side)*52.5f,0)));
        }
        // Distance de cadrage (m) selon la consigne de pressing (0-1) et la distance (m) du porteur au but defendu ; 0 = contact.
        public static float JockeyStandDistance(float pressing,float toGoal)
        {
            float stand=(JockeyDistance-(pressing-.5f)*JockeyPerPressing)*Mathx.Clamp((toGoal-JockeyDangerNear)/(JockeyDangerFar-JockeyDangerNear),0,1);
            return stand<JockeyMinimum?0:stand;
        }
        // Couvreur : derriere le porteur sur la ligne du but comme avant ; quand le presseur cadre a distance, il recule d'autant et se
        // decale vers l'axe du terrain, pour couvrir l'interieur sans se tenir derriere le presseur sur la meme ligne de course.
        public static float JockeyCoverInside=.6f; // part de la distance de cadrage reportee vers l'axe
        public static Point JockeyCoverTarget(Point focus,int dir,float depth,float stand)
        {
            var toGoal=(new Point(-dir*52.5f,0)-focus).Normalized;
            var target=focus+toGoal*(depth+stand);
            if(stand<=0)return target;
            var side=new Point(-toGoal.z,toGoal.x);if(side.z*focus.z>0)side=side*-1; // vers l'axe (z = 0)
            return target+side*(stand*JockeyCoverInside);
        }
        // Destination du presseur : le point de contact habituel s'il s'engage, sinon le point de cadrage entre le porteur et son but.
        Point JockeyTarget(Actor presser,Actor carrier,Point contact)
        {
            float stand=JockeyStand(presser.side,carrier);
            if(stand<=0||presser.pressCommit>0)return contact;
            var goal=new Point(-Direction(presser.side)*52.5f,0);var toGoal=(goal-carrier.position).Normalized;
            float gap=Point.Distance(presser.position,carrier.position);
            bool commit=carrier.controlTime>0&&gap<JockeyTouchRange;
            if(!commit&&gap<stand+JockeyArrived){
                var t=Tactic(presser.side);
                var facing=new Point((float)Math.Sin(carrier.angle),(float)Math.Cos(carrier.angle));
                float rate=JockeyCommitRate*(ChallengePressingBase+t.pressing*ChallengePressingSlope)*(.75f+Skill(presser,"aggression")*.005f);
                if(Point.Dot(facing,toGoal)<-.2f)rate*=JockeyBackTurned;
                commit=Random()<1-(float)Math.Exp(-rate*Step);
            }
            if(commit){presser.pressCommit=JockeyCommitTime;return contact;}
            return carrier.position+toGoal*stand;
        }
    }
}
