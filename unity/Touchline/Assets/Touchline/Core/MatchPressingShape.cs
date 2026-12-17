using System;
namespace Touchline.Core
{
    // Pressing ordonné (style FM) : un presseur et un couvreur suffisent sur le porteur.
    // Quand les deux sont déjà à portée, les autres défenseurs gardent leur adversaire
    // direct au lieu de converger à trois ou quatre sur le ballon (audit --diag :
    // « pressing désordonné », troisième homme presque toujours un marqueur qui choisissait le porteur).
    public sealed partial class MatchSimulation
    {
        public const float CarrierDoubledRange=6f; // m : presseur et couvreur à moins de cette distance du porteur = porteur déjà doublé
        readonly bool[] carrierDoubled=new bool[2];
        bool CarrierDoubled(int side,Actor owner)
        {
            if(owner==null||owner.side==side||owner.slot==0)return false;
            int first=firstPress[side],cover=coverPress[side];if(first<0||cover<0)return false;
            var a=State.actors[first];var c=State.actors[cover];
            return !a.sentOff&&!c.sentOff&&Point.Distance(a.position,owner.position)<CarrierDoubledRange&&Point.Distance(c.position,owner.position)<CarrierDoubledRange;
        }
    }
}
