using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Recherche globale (menus, joueurs, clubs), parcours « premiers pas », messages d'erreur lisibles et accès discret au signalement.
    public sealed partial class TouchlineApp
    {
        const int SearchMinimumLetters=2,SearchPlayerResults=6,SearchClubResults=4; // lettres avant de chercher ; résultats affichés par catégorie
        const string FirstStepsDonePrefix="first-steps-done-";

        // Ajoute sous la liste de menus les joueurs et clubs dont le nom contient la requête ; chaque résultat ouvre sa fiche.
        void AppendEntityResults(VisualElement list,string query,Action beforeOpen=null)
        {
            if(Database==null||Career==null||query==null||query.Trim().Length<SearchMinimumLetters)return;
            query=query.Trim();
            var players=new List<PlayerData>();
            if(Database.players!=null)foreach(var p in Database.players){if(p?.name==null||!DirectoryMatches(p.name,query))continue;players.Add(p);if(players.Count>=SearchPlayerResults*4)break;}
            // Le club géré d'abord, puis les noms qui commencent par la requête.
            var shown=players.OrderBy(p=>p.team==Career.club?0:1).ThenBy(p=>p.name.StartsWith(query,StringComparison.CurrentCultureIgnoreCase)?0:1).Take(SearchPlayerResults).ToArray();
            if(shown.Length>0){Text(list,"JOUEURS","tl-nav-caption");
                foreach(var p in shown){var id=p.id;var b=ListItem(list,p.name,ClubName(p.team)+" · "+FrenchFootballPositions.Label(p.position),()=>{beforeOpen?.Invoke();PlayerProfile(id);},null,PositionShort(p),null,null,"search-player-"+id);b.AddToClassList("search-result");}}
            if(Career.world!=null&&Database.clubs!=null){
                var clubs=Database.clubs.Where(c=>c?.name!=null&&!c.reserve&&DirectoryMatches(c.name,query)).OrderBy(c=>c.name.StartsWith(query,StringComparison.CurrentCultureIgnoreCase)?0:1).Take(SearchClubResults).ToArray();
                if(clubs.Length>0){Text(list,"CLUBS","tl-nav-caption");
                    foreach(var c in clubs){var id=c.id;var b=ListItem(list,c.name,c.country??"",()=>{beforeOpen?.Invoke();ClubProfile(id);},null,c.name.Substring(0,1),null,null,"search-club-"+id);b.AddToClassList("search-result");}}}
        }

        // Bouton discret « Signaler un problème » (gabarit tactile 48 px), repris dans le menu latéral et le menu complet.
        Button ReportButton(VisualElement parent)
        {
            var b=Button(parent,"Signaler un problème",ReportProblem);b.name="shell-report-problem";b.AddToClassList("report-link");b.tooltip="Capture, journal et informations de l’appareil, à envoyer en un geste";return b;
        }

        // Parcours « premiers pas » : quatre étapes courtes sur l'accueil d'une carrière commencée il y a peu, masquable et mémorisé par club.
        bool FirstStepsVisible=>Career?.life!=null&&Career.club!=null&&Career.world!=null&&PlayerPrefs.GetInt(FirstStepsDonePrefix+Career.club,0)==0&&!Career.world.fixtures.Any(f=>f.played&&(f.home==Career.club||f.away==Career.club)); // tant qu'aucun match du club n'a été joué
        void FirstStepsGuide(VisualElement parent)
        {
            if(!FirstStepsVisible)return;
            var card=Card(parent,"first-steps");card.name="first-steps";card.AddToClassList("tl-card");
            Text(card,"PREMIERS PAS","eyebrow");Text(card,"Préparer votre première rencontre","section-title");
            var steps=new[]{("1. Vérifier l’effectif","Effectif","Joueurs disponibles, blessés et forme."),("2. Choisir la composition","Tactique","Placez votre onze et réglez les consignes."),("3. Regarder le calendrier","Calendrier","Date et adversaire du prochain match."),("4. Avancer jour par jour","Club","Touchez Continuer en haut à droite ; le match arrive à sa date.")};
            foreach(var (label,page,hint) in steps){var target=page;var b=ListItem(card,label,hint,target==this.page?(Action)null:(()=>Navigate(target)),null,null,null,null,"first-step-"+target);b.AddToClassList("first-step");}
            var actions=Row(card,"manager-card-actions");Button(actions,"Compris, masquer",()=>{PlayerPrefs.SetInt(FirstStepsDonePrefix+Career.club,1);PlayerPrefs.Save();Build();}).name="first-steps-dismiss";
        }

        // Texte affichable d'une exception : message français du jeu conservé, message technique anglais ou clé interne remplacé.
        static readonly string[] TechnicalMessageStarts={"Sequence contains","Object reference","Index was","Collection was","The given key","Value cannot be null","Specified argument","Unable to cast","Arithmetic operation","Input string","Nullable object","Operation is not valid","Argument ","The specified","Enumeration "};
        public static string FriendlyError(Exception e)
        {
            var text=e?.Message;
            bool technical=string.IsNullOrWhiteSpace(text)||e is NullReferenceException||e is KeyNotFoundException||e is IndexOutOfRangeException||e is ArgumentOutOfRangeException||e is InvalidCastException||e is FormatException||e is OverflowException
                ||TechnicalMessageStarts.Any(s=>text.StartsWith(s,StringComparison.Ordinal))||(text.IndexOf('_')>0&&text.IndexOf(' ')<0);
            if(!technical)return text;
            Debug.LogWarning("Action refusée : "+e);
            return "Cette action n’a pas pu aboutir. Réessayez ; si le problème revient, utilisez « Signaler un problème » dans les réglages ou le menu.";
        }
    }
}
