using System;

namespace Touchline.Core
{
    // Tenue des joueurs pendant un arrêt de jeu (mesure : tools/Calibration --trajectory, voir docs/QA_MATCH_COMPLET.md). Aucun tirage du générateur.
    // Avant : le tireur gardait l'orientation de sa course d'approche et pivotait d'un coup (jusqu'à 180 °) en frappant ou en lançant ;
    // plusieurs joueurs recevaient la même place et restaient l'un dans l'autre pendant tout l'arrêt.
    public sealed partial class MatchSimulation
    {
        public static bool RestartPostureEnabled=true;
        // Places écartées : seul réglage de ce fichier qui change la simulation. Coupé tant que la victoire du favori n'est pas confirmée dans sa plage
        // (62,8 % +- 2,3 sur 3200 matchs, plage 52 à 62, contre 61,4 % sans ; voir docs/MATCH_TACTIQUE.md, lot 4).
        public static bool RestartSpreadEnabled=false;
        const float RestartTurnRange=2f;     // m : le tireur s'oriente vers sa cible en arrivant sur le ballon
        public const float RestartSpacing=1.2f; // m : écart minimal entre deux places d'un arrêt de jeu
        readonly Point[] restartSpots=new Point[22];

        // Partenaire qui reçoit l'engagement : le plus proche du tireur, à plus de 2 m.
        Actor KickoffSupport(Actor starter)
        {
            Actor support=null;float best=float.MaxValue;
            foreach(var p in State.actors){if(p.sentOff||p.side!=starter.side||p==starter||p.slot==0)continue;float d=Point.Distance(p.position,starter.position);if(d>2&&d<best){support=p;best=d;}}
            return support;
        }
        // Point que le tireur va viser, avec les mêmes critères que RestartKick (aperçu : le choix final reste celui du coup de pied).
        Point RestartAim(Actor taker)
        {
            var m=State;int attack=Direction(taker.side);var goal=new Point(attack*52.5f,0);
            if(m.phase=="kickoff"||m.phase=="goal")return KickoffSupport(taker)?.position??new Point();
            if(m.phase=="penalty"||m.phase=="free-kick"&&!m.indirectRestart&&DirectFreeKick(taker))return goal;
            if(m.phase=="corner"){
                // La combinaison « mixte » est tirée par le moteur : la lire seulement si elle l'a déjà été, ne jamais la tirer d'ici.
                bool drawn=Routine(taker.side).corner!="mixed"||!string.IsNullOrEmpty(m.cornerPlan)&&m.cornerPlanSide==taker.side;
                if(!drawn)return new Point(attack*43,0);
                if(CornerPlan(taker.side)!="short")return CornerAim(taker);
            }
            if(m.phase=="free-kick"&&Routine(taker.side).freeKick=="cross"&&m.ball.position.x*attack>=20)return new Point(attack*43,0);
            Actor target=null;float best=float.MinValue;float line=m.phase=="free-kick"?OffsideLine(taker.side)+.1f:float.MaxValue;
            foreach(var a in m.actors){if(a.sentOff||GroundedAction(a)||a.side!=taker.side||a==taker||a.position.x*attack>line)continue;
                float distance=Point.Distance(a.position,taker.position);if(distance<2)continue;
                float score=(m.phase=="corner"?0:Space(a.position,1-taker.side)*.6f)-distance;if(score>best){best=score;target=a;}}
            return target?.position??goal;
        }
        // Point regardé pendant l'arrêt, pour l'affichage seulement (PlayerView) : l'angle du moteur ne change pas, donc le match non plus.
        // Tireur arrivé sur le ballon : sa cible. Faux (tous les autres) : orientation du moteur.
        public bool RestartLookPoint(Actor p,out Point point)
        {
            point=default;var m=State;if(!RestartPostureEnabled||m.restart<=0||p.sentOff||p.action!="run"&&p.action!="idle")return false;
            bool kickoff=m.phase=="kickoff"||m.phase=="goal";
            bool taker=kickoff?p==KickoffTaker(m.restartSide):p.id==m.restartTaker;
            if(!taker||Point.Distance(p.position,kickoff?new Point():m.ball.position)>=RestartTurnRange)return false; // après un but le ballon est encore dans le filet
            point=RestartAim(p);return true;
        }
        // Places de l'arrêt de jeu, écartées d'au moins RestartSpacing le long de la largeur (la profondeur, donc le hors-jeu, ne change pas).
        // Tireur, mur et gardiens gardent leur place ; un adversaire repoussé trop près du ballon garde la sienne.
        void AssignRestartSpots(Actor taker)
        {
            var m=State;for(int i=0;i<m.actors.Length;i++)if(!m.actors[i].sentOff)restartSpots[i]=RestartPosition(m.actors[i],taker);
            SpreadRestartSpots(taker,m.restartSide,m.phase=="throw-in"?2.2f:9.5f);
        }
        void SpreadRestartSpots(Actor taker,int side,float minimum)
        {
            var m=State;if(!RestartSpreadEnabled)return;
            for(int i=0;i<m.actors.Length;i++){
                var p=m.actors[i];if(p.sentOff||p==taker||p.slot==0||m.restartWall.Contains(p.id))continue;
                var origin=restartSpots[i];float centre=origin.z>0?-1:1; // vers l'axe d'abord : jamais hors du terrain
                for(int attempt=0;attempt<=12;attempt++){
                    var spot=new Point(origin.x,origin.z+(attempt+1)/2*RestartSpacing*(attempt%2==1?centre:-centre));
                    if(Math.Abs(spot.z)>33||attempt>0&&p.side!=side&&Point.Distance(spot,m.ball.position)<minimum)continue;
                    if(!RestartSpotFree(i,spot,taker))continue;
                    restartSpots[i]=spot;break;
                }
            }
        }
        // Deux joueurs qui se croisent pendant l'arrêt s'écartent en douceur. Un joueur arrivé à sa place (tireur et mur compris) n'est jamais poussé :
        // la reprise ne peut pas être retardée.
        const float RestartNudge=.12f,RestartPlaced=.35f; // m par pas ; m : distance à sa place en dessous de laquelle un joueur est installé
        void SeparateDuringRestart(Actor taker)
        {
            if(!RestartSpreadEnabled)return;var actors=State.actors;
            for(int i=0;i<actors.Length;i++)for(int j=i+1;j<actors.Length;j++){
                var a=actors[i];var b=actors[j];if(a.sentOff||b.sentOff)continue;
                var delta=a.position-b.position;float distance=delta.Length;if(distance>=BodySeparation)continue;
                bool fixedA=a==taker||GroundedAction(a)||Point.Distance(a.position,restartSpots[i])<RestartPlaced,fixedB=b==taker||GroundedAction(b)||Point.Distance(b.position,restartSpots[j])<RestartPlaced;
                if(fixedA&&fixedB)continue;
                var normal=distance>.05f?delta/distance:new Point(0,(i+j)%2==0?1:-1);float push=Math.Min(RestartNudge,BodySeparation-distance);
                if(!fixedA)a.position=ContactBounds(a.position+normal*(fixedB?push:push*.5f));
                if(!fixedB)b.position=ContactBounds(b.position-normal*(fixedA?push:push*.5f));
            }
        }
        void AssignKickoffSpots(Actor taker,int side)
        {
            for(int i=0;i<State.actors.Length;i++)if(!State.actors[i].sentOff)restartSpots[i]=KickoffPosition(State.actors[i],taker,side);
            SpreadRestartSpots(taker,side,9.2f);
        }
        // Libre par rapport aux places déjà fixées : numéros précédents, tireur, mur et gardiens.
        bool RestartSpotFree(int index,Point spot,Actor taker)
        {
            var m=State;for(int j=0;j<m.actors.Length;j++){
                var o=m.actors[j];if(j==index||o.sentOff||j>index&&o!=taker&&o.slot>0&&!m.restartWall.Contains(o.id))continue;
                if(Point.Distance(restartSpots[j],spot)<RestartSpacing-.01f)return false;}
            return true;
        }
    }
}
