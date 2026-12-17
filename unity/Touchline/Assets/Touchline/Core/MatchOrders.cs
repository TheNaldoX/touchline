using System;
using System.Linq;

namespace Touchline.Core
{
    // Ordres rapides depuis le banc : un geste qui déplace plusieurs leviers tactiques d'un coup,
    // pour quelques minutes, puis les rend (sauf ceux que le manager a retouchés entre-temps).
    // Aucun tirage aléatoire ; sans ordre donné, le moteur est strictement inchangé.
    public sealed partial class MatchSimulation
    {
        public const float OrderMinutes=10f,OrderCooldownMinutes=4f;
        public static readonly string[] OrderKinds={"pressHigh","timeWaste","allOut","keepBall"};
        // Ordre des leviers : pressing, ligne, rythme, mentalité, jeu direct, largeur (échelle 0–1 de l'écran tactique).
        static readonly float[][] OrderDeltas={
            new[]{.30f,.20f,.10f,.05f,0f,0f},        // pressHigh : presser haut
            new[]{-.15f,-.15f,-.35f,-.20f,-.10f,-.10f}, // timeWaste : gagner du temps
            new[]{.10f,.15f,.15f,.30f,.05f,.10f},    // allOut : tout pour l'attaque
            new[]{-.05f,0f,-.20f,-.05f,-.30f,0f}};   // keepBall : garder le ballon
        public static string OrderLabel(string kind)=>kind switch{"pressHigh"=>"Pressez haut","timeWaste"=>"Gagnez du temps","allOut"=>"Tout pour l’attaque","keepBall"=>"Gardez le ballon",_=>kind};
        public static string OrderTradeoff(string kind)=>kind switch{
            "pressHigh"=>"Ligne et pressing plus hauts : plus de ballons gagnés haut, plus de fatigue et d’espace dans le dos.",
            "timeWaste"=>"Bloc plus bas et jeu lent : on ferme le match, mais on subit davantage.",
            "allOut"=>"Mentalité, rythme et largeur à la hausse : plus d’occasions, plus de contres concédés.",
            "keepBall"=>"Passes courtes et patientes : moins de pertes, moins de verticalité.",_=>""};
        public static float[] OrderDelta(string kind){int i=Array.IndexOf(OrderKinds,kind);if(i<0)throw new ArgumentException("Ordre inconnu.");return (float[])OrderDeltas[i].Clone();}
        static float[] Levers(Tactic t)=>new[]{t.pressing,t.line,t.tempo,t.mentality,t.directness,t.width};
        static void SetLevers(Tactic t,float[] v){t.pressing=v[0];t.line=v[1];t.tempo=v[2];t.mentality=v[3];t.directness=v[4];t.width=v[5];}
        public bool CanOrder(int side=0)
        {
            var mind=Mind(side);return mind!=null&&!State.finished&&!State.halfTime&&State.clock-mind.lastOrder>=OrderCooldownMinutes*State.SecondsPerMinute;
        }
        public void Order(string kind,int side=0)
        {
            var mind=Mind(side);if(mind==null)throw new InvalidOperationException("Les ordres rapides ne sont disponibles qu’en match de carrière.");
            var delta=OrderDelta(kind);if(!CanOrder(side))throw new InvalidOperationException("Laissez à vos joueurs le temps d’appliquer le dernier ordre.");
            var t=Tactic(side);RestoreOrder(side); // un nouvel ordre repart des réglages d'origine
            var baseline=Levers(t);var applied=new float[baseline.Length];
            for(int i=0;i<applied.Length;i++)applied[i]=Mathx.Clamp(baseline[i]+delta[i],0,1);
            SetLevers(t,applied);mind.orderBase=baseline;mind.orderApplied=applied;mind.lastOrder=State.clock;mind.lastOrderKind=kind;
            mind.orderUntil=State.clock+OrderMinutes*State.SecondsPerMinute;
            Emit("order",side,null,"Ordre depuis le banc : « "+OrderLabel(kind)+" »");
        }
        // Rend les leviers d'origine, mais seulement ceux que le manager n'a pas modifiés depuis l'ordre.
        public void RestoreOrder(int side=0)
        {
            var mind=Mind(side);if(mind==null)return;if(!mind.OrderActive){mind.orderBase=null;mind.orderApplied=null;return;}
            var t=Tactic(side);var now=Levers(t);const float Same=1e-4f;
            for(int i=0;i<now.Length;i++)if(Math.Abs(now[i]-mind.orderApplied[i])<Same)now[i]=mind.orderBase[i];
            SetLevers(t,now);mind.orderBase=null;mind.orderApplied=null;mind.orderUntil=-1;
        }
        void OrderExpiry()
        {
            var mind=Mind(0);if(mind!=null&&mind.OrderActive&&State.clock>=mind.orderUntil)RestoreOrder(0);
        }
    }
}
