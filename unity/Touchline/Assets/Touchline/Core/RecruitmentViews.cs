using System.Linq;

namespace Touchline.Core
{
    // Mercato : quatre onglets (Marché, Suivis, Observation, Dossiers) au-dessus des vues existantes, et compte des filtres.
    public static class RecruitmentViews
    {
        public const string Market="Marché",Tracking="Suivis",Observation="Observation",Files="Dossiers",Lists="Listes";
        public const string Missions="Missions",Reports="Rapports",Detection="Détection",Hub="Synthèse",Analysis="Analyse",Negotiations="Négociations et prêts";
        public const int MinAge=16,MaxAge=45;
        public static readonly string[] Groups={Market,Lists,Tracking,Observation,Files};   // Listes : joueurs à vendre et en prêt de tous les clubs, mouvements, prêts du club
        public static readonly string[] ObservationViews={Missions,Reports,Detection};
        // Synthèse et Analyse ne sont plus des onglets : ce sont des cartes repliables d'Observation.
        public static bool IsFold(string view)=>view==Hub||view==Analysis;
        public static string Group(string view)=>view==Market?Market:view==Lists?Lists:view==Tracking?Tracking:IsFold(view)||view==Observation||ObservationViews.Contains(view)?Observation:Files;
        // Vue ouverte en touchant un onglet ; Observation reprend la dernière sous-vue lue.
        public static string Open(string group,string lastObservation)=>group==Observation?(ObservationViews.Contains(lastObservation)?lastObservation:Missions):group==Files?Negotiations:group;
        // Critères de la feuille « Filtres » (la recherche reste visible à part, l'ordre n'est pas un filtre).
        public static int ActiveFilters(string role,string market,string nationality,string country,string league,int minAge,int maxAge,long maxFee,long maxMonthly)=>
            new[]{role!="Tous",market!="Tous",nationality!="Tous",country!="Tous",league!="Tous",minAge!=MinAge,maxAge!=MaxAge,maxFee>0,maxMonthly>0}.Count(active=>active);
    }
}
