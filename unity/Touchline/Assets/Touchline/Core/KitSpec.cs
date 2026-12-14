using System;

namespace Touchline.Core
{
    // Description d'une tenue (contrat partagé entre les données des maillots et le rendu 3D des joueurs).
    // Couleurs en hexadécimal "#RRGGBB". Motifs : "uni","rayures","cerceaux","moitie","bandes-epaules","diagonale","manches".
    [Serializable] public class KitSpec
    {
        public string pattern="uni",primary="#FFFFFF",secondary="#000000",accent="#000000",shorts="#FFFFFF",socks="#FFFFFF";
        public string numberColor="#000000",sponsorText="",sponsorTextColor="#000000",sleeveSponsorText="";
    }
    // Jeu de tenues d'un club pour une saison : domicile, extérieur, third, gardien.
    [Serializable] public class ClubKits
    {
        public string clubId,season,source;
        public KitSpec home=new KitSpec(),away=new KitSpec(),third,goalkeeper=new KitSpec();
    }
}
