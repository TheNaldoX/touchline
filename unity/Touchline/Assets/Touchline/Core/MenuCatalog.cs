using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Menus de l'interface (refonte) : groupes du menu latéral (écran déplié) et onglets de la
    // barre du bas (écran plié). Chaque page de l'application apparaît dans exactement un groupe,
    // pour qu'aucune entrée ne disparaisse ; la barre du bas renvoie le reste vers « Plus ».
    public static class MenuCatalog
    {
        public const string More="Plus";
        public static readonly (string title,string[] items)[] Groups=
        {
            ("Aujourd’hui",new[]{"Club","Messages","Calendrier","Match","Presse","Réseaux"}),
            ("Équipe",new[]{"Effectif","Tactique","Vestiaire","Staff et délégation","Formation","Santé","Équipes","Statistiques","Données"}),
            ("Mercato",new[]{"Recrutement","Fins de contrat"}),
            ("Club",new[]{"Finances","Direction","Infrastructures","Vie du match","Sélection","Histoire du club"}),
            ("Carrière",new[]{"Carrière","Succès","Coulisses","Réglages","Changer de club"}),
        };
        // Barre du bas (plié) : Accueil, Effectif, Match, Mercato, Plus.
        public static readonly string[] BottomTabs={"Club","Effectif","Match","Recrutement",More};
        // Rail (déplié, paysage) : une touche pour les écrans du quotidien, « Plus » pour tout le reste et la recherche.
        public static readonly string[] RailTabs={"Club","Messages","Effectif","Tactique","Match","Recrutement",More};
        public static IEnumerable<string> AllPages=>Groups.SelectMany(g=>g.items);
        // Menu complet : une page déjà présente dans la barre ou le rail n'y est pas répétée (moins d'entrées à parcourir).
        // La recherche et les accès récents continuent de lister toutes les pages. Un groupe vidé disparaît.
        public static (string title,string[] items)[] MenuGroups(string[] navigationTabs)=>
            Groups.Select(g=>(g.title,g.items.Where(i=>Array.IndexOf(navigationTabs,i)<0).ToArray())).Where(g=>g.Item2.Length>0).ToArray();
        // Libellé du menu (maquettes validées) ; l'identifiant de page reste inchangé.
        public static string Label(string id)=>id switch
        {
            "Club"=>"Accueil","Messages"=>"Messages","Recrutement"=>"Mercato","Formation"=>"Centre de formation","Finances"=>"Finances & partenaires",
            "Coulisses"=>"Zone grise","Staff et délégation"=>"Staff & délégation","Réseaux"=>"Fil d’actualité",_=>id
        };
        // Libellé court de la barre du bas.
        public static string TabLabel(string id)=>id switch{"Club"=>"Accueil","Recrutement"=>"Mercato","Messages"=>"Messages",_=>id};
        // Onglet actif de la barre du bas pour une page : Plus si la page n'a pas d'onglet.
        public static string ActiveTab(string page)=>ActiveTab(page,BottomTabs);
        public static string ActiveTab(string page,string[] tabs)=>page=="Fins de contrat"?"Recrutement":Array.IndexOf(tabs,page)>=0?page:More;
    }

    // Situation du manager : la sauvegarde garde un identifiant anglais, l'écran le dit en français.
    public static class ManagerStatusText
    {
        public static string French(string status)=>status switch{"employed"=>"En poste","dismissed"=>"Démis de ses fonctions",_=>"Sans club"};
    }

    // Pronostic d'avant-match affiché à l'accueil (présentation seulement : le moteur ne le lit pas).
    // Modèle de type Elo : l'écart de niveau moyen des onze les plus forts devient une espérance de
    // points, la probabilité du nul diminue quand l'écart grandit.
    public static class MatchForecast
    {
        public const float EloPerRatingPoint=25f;   // 1 point de note (0-100) ~ 25 points Elo (choix de présentation)
        public const float HomeAdvantageElo=60f;    // avantage du terrain, points Elo
        public const float BaseDraw=.28f;           // probabilité de nul entre deux équipes égales
        public const float DrawFalloffElo=450f;     // écart Elo où le nul a perdu ~63 % de sa probabilité
        public const float MinimumOutcome=.03f;     // aucune issue n'est jamais exclue
        public static (float win,float draw,float loss) Odds(float ownRating,float opponentRating,bool home,bool neutral=false)
        {
            float diff=(ownRating-opponentRating)*EloPerRatingPoint+(neutral?0:home?HomeAdvantageElo:-HomeAdvantageElo);
            float expected=1f/(1f+(float)Math.Pow(10,-diff/400f));
            float draw=BaseDraw*(float)Math.Exp(-(diff/DrawFalloffElo)*(diff/DrawFalloffElo));
            float win=Math.Max(MinimumOutcome,expected-draw/2),loss=Math.Max(MinimumOutcome,1-expected-draw/2);
            float total=win+draw+loss;return (win/total,draw/total,loss/total);
        }
        // Pourcentages entiers dont la somme fait 100.
        public static (int win,int draw,int loss) Percentages((float win,float draw,float loss) odds)
        {
            int win=(int)Math.Round(odds.win*100),loss=(int)Math.Round(odds.loss*100);return (win,100-win-loss,loss);
        }
    }
}
