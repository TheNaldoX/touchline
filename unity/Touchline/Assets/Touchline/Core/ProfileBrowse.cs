namespace Touchline.Core
{
    // Fiche joueur : onglets (cinq, plus les sources en lien) et parcours de la liste d'origine.
    public static class ProfileBrowse
    {
        public const string Overview="overview",Attributes="attributes",Season="season",Career="career",Contract="contract",Sources="sources";
        // Accepte les clés ci-dessus et les anciens libellés d'onglets (liens directs, parcours QA).
        public static string Tab(string requested)
        {
            switch(requested){
                case Attributes:case "Attributs":return Attributes;
                case Season:case "Saison":case "Statistiques":case "Notes":return Season;
                case Career:case "Carrière":return Career;
                case Contract:case "Contrat":case "Relations":return Contract;
                case Sources:case "Sources":return Sources;
                default:return Overview;
            }
        }
        // Joueur précédent (-1) ou suivant (+1) dans la liste ; null aux extrémités ou si le joueur n'y est pas.
        public static string Neighbour(string[] ids,string id,int step)
        {
            if(ids==null)return null;int at=System.Array.IndexOf(ids,id),next=at+step;
            return at<0||next<0||next>=ids.Length?null:ids[next];
        }
    }
}
