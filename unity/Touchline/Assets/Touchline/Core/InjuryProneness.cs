namespace Touchline.Core
{
    // Fragilité physique d'un joueur (PlayerData.injuryProneness, tirée des jours de blessure par an de Transfermarkt) appliquée aux risques de blessure.
    public static class InjuryProneness
    {
        // Part de l'écart à la moyenne (1,0) qui joue sur le risque : 0 = ignoré, 1 = proportionnel. Avec 0,5, une fragilité de 0,6 à 1,6 donne un risque x0,8 à x1,3.
        public const float Weight=.5f;
        // Multiplicateur de risque. 0 ou moins = inconnu (joueur sans donnée Transfermarkt) : neutre.
        public static float Factor(float proneness)=>proneness<=0f?1f:1f+Weight*(proneness-1f);
        public static float Factor(PlayerData p)=>p==null?1f:Factor(p.injuryProneness);
    }
}
