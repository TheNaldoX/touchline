using System;

namespace Touchline.Core
{
    // Soutien proche du porteur (voir docs/MATCH_REEL.md, lot 3).
    // Mesure sur des donnees de suivi reelles : au depart d'une passe, les trois partenaires les plus proches du passeur sont a 9,3,
    // 12,6 et 15,9 m (medianes) ; dans le moteur 11,0, 15,8 et 20,7 m. Le choix du receveur est le meme des deux cotes (le plus proche
    // 33 % contre 32 %, le deuxieme 23 % contre 27 %) : s'il y a 12 % de passes de moins de 10 m contre 27 %, c'est que personne ne s'y trouve.
    // Regle : les deux partenaires de champ les plus proches du porteur (hors ligne arriere), s'ils sont en soutien, rapprochent leur
    // destination de lui, sans descendre sous la distance de soutien. Le reste du bloc ne bouge pas.
    public sealed partial class MatchSimulation
    {
        public static bool CloseSupportEnabled=true;
        public static float CloseSupportRange=7f;  // m : distance au porteur en deca de laquelle un soutien ne se rapproche plus
        public static float CloseSupportPull=4f;   // m : rapprochement maximal de la destination
        public const int CloseSupportCount=2;      // partenaires concernes
        const float CloseSupportBackLineY=36f;     // profondeur de poste (0-100) : en dessous, ligne arriere, laissee en place
        readonly int[] closeSupport=new int[CloseSupportCount];
        // Les partenaires de champ les plus proches du joueur vise (porteur, ou receveur d'une passe en vol).
        void AssignCloseSupport(Actor focus)
        {
            for(int k=0;k<CloseSupportCount;k++)closeSupport[k]=-1;
            if(!CloseSupportEnabled||focus==null||focus.slot==0)return;
            var t=Tactic(focus.side);var best=new float[CloseSupportCount];for(int k=0;k<CloseSupportCount;k++)best[k]=float.MaxValue;
            for(int i=0;i<State.actors.Length;i++){
                var p=State.actors[i];if(p==focus||p.sentOff||p.side!=focus.side||p.slot==0||t.withBall[p.slot].y<CloseSupportBackLineY)continue;
                float d=Point.Distance(p.position,focus.position);
                for(int k=0;k<CloseSupportCount;k++)if(d<best[k]){for(int j=CloseSupportCount-1;j>k;j--){best[j]=best[j-1];closeSupport[j]=closeSupport[j-1];}best[k]=d;closeSupport[k]=i;break;}
            }
        }
        bool CloseSupporter(int index){for(int k=0;k<CloseSupportCount;k++)if(closeSupport[k]==index)return true;return false;}
        public static Point CloseSupportTarget(Point focus,Point target)
        {
            float d=Point.Distance(target,focus);
            if(d<=CloseSupportRange)return target;
            return target+(focus-target)/d*Math.Min(d-CloseSupportRange,CloseSupportPull);
        }
    }
}
