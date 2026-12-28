using System;
namespace Touchline.Core
{
    public sealed partial class MatchSimulation
    {
        // Profondeur du bloc (voir docs/MATCH_REEL.md, lot 3) : part de la profondeur du poste gardee sans ballon et decalage (m), part gardee avec ballon.
        // Historique : .57, -10 et 1.
        public static float BlockDepthScale=.57f,BlockDepthOffset=-10f,AttackDepthScale=1f;
        Point DefensiveFocus(int side)
        {
            var b=State.ball;
            // Flight fixes the random endpoint during preparation; defenders cannot read it before contact.
            if(b.elapsed>=0&&string.IsNullOrEmpty(b.owner)&&b.side!=side&&!string.IsNullOrEmpty(b.to)&&b.kind!="none"&&b.kind!="loose"){
                var receiver=Find(b.to);
                if(receiver!=null&&!receiver.sentOff&&receiver.side!=side)
                    return Point.Lerp(receiver.position,b.end,.65f);
            }
            return b.position;
        }

        // Ligne défensive commune : en phase sans ballon, les défenseurs libres ne
        // s'écartent pas de plus de BackLineMaxSpread (m) du plus bas d'entre eux,
        // et les milieux libres restent à moins de DefensiveBlockMaxDepth (m) de lui.
        // Les presseurs, le marquage individuel dans la surface (paires) et les
        // réceptions gardent leur cible : seule la dérive de l'ensemble est bornée.
        public const float BackLineMaxSpread=9f;       // m : écart maximal entre défenseurs libres
        public const float DefensiveBlockMaxDepth=29f; // m : ligne arrière jusqu'au milieu libre le plus haut
        const float BackLineMaxY=38f;                  // seuil de poste (withoutBall.y) de la ligne arrière
        const float MidfieldMaxY=60f;                  // seuil de poste du milieu
        // Profondeur maximale (m, repère de l'équipe) d'un joueur libre selon son poste et le défenseur le plus bas.
        public static float DefensiveDepthCap(float deepest,float postY)=>postY<BackLineMaxY?deepest+BackLineMaxSpread:postY<MidfieldMaxY?deepest+DefensiveBlockMaxDepth:float.MaxValue;
        void HoldBackLine(Actor[] actors,int possession)
        {
            for(int side=0;side<2;side++){
                if(side==possession)continue;
                int dir=Direction(side);float deepest=999,highestFree=-999;
                for(int i=0;i<22;i++){
                    var p=actors[i];if(p.sentOff||p.side!=side||p.slot==0||Tactic(side).withoutBall[p.slot].y>=BackLineMaxY)continue;
                    float x=p.position.x*dir;deepest=Math.Min(deepest,x);
                    if(FreeToHoldLine(p,i))highestFree=Math.Max(highestFree,x);
                }
                if(deepest>900)continue;
                for(int i=0;i<22;i++){
                    var p=actors[i];if(!FreeToHoldLine(p,i))continue;
                    float y=Tactic(side).withoutBall[p.slot].y;
                    float cap=DefensiveDepthCap(deepest,y);
                    // Un défenseur plus bas que la ligne remonte vers le plus haut des défenseurs libres au lieu de reculer davantage.
                    float floor=y<BackLineMaxY?Math.Min(highestFree-BackLineMaxSpread,cap):-999;
                    float depth=Mathx.Clamp(targets[i].x*dir,floor,cap);
                    targets[i]=new Point(depth*dir,targets[i].z);
                }
            }
        }
        // Libre = ne presse pas, n'est pas apparié dans la surface, ne reçoit pas de passe.
        bool FreeToHoldLine(Actor p,int index)=>!p.sentOff&&p.slot>0&&ContactMobility(p)!=0&&(p.intent=="shape"||p.intent=="recover"||p.intent=="mark")&&boxMark[p.side][index]==null;
    }
}
