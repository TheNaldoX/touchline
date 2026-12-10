using System;

namespace Touchline.Core
{
    // Largeur offensive au-delà des centres : une attaque large étire la défense adverse (moins de glissement vers le ballon,
    // lignes plus écartées), ouvre les demi-espaces aux joueurs axiaux et favorise le changement d'aile quand le côté du ballon est encombré.
    // Tout est neutre à largeur 0,5 ; la consigne par défaut (0,65) reste proche de l'historique.
    public sealed partial class MatchSimulation
    {
        const float WidthStretchPin=.35f;        // part du glissement défensif vers le ballon retirée à largeur +1 (0-1)
        const float WidthStretchSpread=.10f;     // élargissement relatif des lignes défensives à largeur adverse +1
        const float HalfSpaceZ=10f;              // m : axe du demi-espace (entre le couloir central et l'aile)
        const float HalfSpacePull=.5f;           // part du chemin vers le demi-espace parcourue à largeur +1 (0-1)
        const float HalfSpaceBallWide=16f;       // m : le ballon est dans le couloir quand |z| dépasse cette valeur
        const float HalfSpaceMaxLane=14f;        // m : seuls les joueurs plus axiaux que cette valeur occupent le demi-espace
        public const float SwitchWidthBonus=3f;  // points de score d'un changement d'aile à largeur +1 avec côté du ballon saturé
        const float SwitchCrowdRadius=10f;       // m autour du porteur pour juger l'encombrement du côté du ballon
        const int SwitchCrowdFull=3;
        public const float CentralCombinationScore=2.5f; // points de score d'une passe vers l'axe en attaque à largeur 0 (jeu court, une-deux)
        const float CentralLaneZ=12f;            // m : demi-largeur de l'axe où se jouent les combinaisons
        const float CentralComboMinX=10f;        // m : le receveur doit être au moins ici, vers le but adverse (0 = ligne médiane)             // adversaires dans ce rayon pour un encombrement complet

        // Étirement de -1 (largeur 0) à +1 (largeur 1) ; 0 à largeur 0,5.
        public static float WidthStretch(float width)=>Mathx.Clamp((width-.5f)*2,-1,1);
        // Facteur du glissement de la défense vers le ballon face à une attaque de largeur donnée (1 = historique).
        public static float DefensiveShiftFactor(float attackWidth)=>1-WidthStretchPin*WidthStretch(attackWidth);
        // Facteur d'écartement latéral des lignes défensives face à une attaque de largeur donnée.
        public static float DefensiveSpreadFactor(float attackWidth)=>1+WidthStretchSpread*WidthStretch(attackWidth);
        // Bonus du changement d'aile : proportionnel à la largeur et à l'encombrement (0-1) du côté du ballon.
        public static float SwitchBonus(float width,float crowd)=>SwitchWidthBonus*WidthStretch(width)*Mathx.Clamp(crowd,0,1);

        // Bonus d'une passe vers un partenaire de l'axe dans la moitié adverse : proportionnel à l'étroitesse du jeu (0 à largeur 0,5 ou plus).
        public static float CentralCombinationBonus(float width,float mateForwardX,float mateZ)=>
            mateForwardX>=CentralComboMinX&&Math.Abs(mateZ)<=CentralLaneZ?CentralCombinationScore*Math.Max(0,-WidthStretch(width)):0;

        // Position latérale d'un joueur axial qui occupe le demi-espace du côté du ballon quand l'attaque est large.
        float HalfSpaceLane(float z,float ballZ,float width)
        {
            float pull=HalfSpacePull*Math.Max(0,WidthStretch(width));
            if(pull<=0||Math.Abs(ballZ)<HalfSpaceBallWide||Math.Abs(z)>HalfSpaceMaxLane)return z;
            return z+(Math.Sign(ballZ)*HalfSpaceZ-z)*pull;
        }

        float SwitchCrowd(Actor passer)
        {
            int n=0;foreach(var o in State.actors)if(!o.sentOff&&o.side!=passer.side&&o.slot>0&&Point.Distance(o.position,passer.position)<SwitchCrowdRadius)n++;
            return Math.Min(1f,n/(float)SwitchCrowdFull);
        }
    }
}
