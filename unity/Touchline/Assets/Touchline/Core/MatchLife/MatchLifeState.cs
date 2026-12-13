using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Etat de la "vie du match" : inscriptions de joueurs, jour de cloture du mercato, presse. Persiste dans CareerWorld.matchLife ;
    // une ancienne sauvegarde n'a pas ce champ (instance vide creee par Career.MatchLife()).
    [Serializable] public class PathYears { public string key; public float years; }
    // Parcours de formation d'un joueur qui a change de club depuis le debut de la partie (les autres sont derives de leur identifiant).
    [Serializable] public class PlayerPath
    {
        public string player,club;                 // club actuel suivi ("" = libre)
        public float since;                        // age a l'arrivee au club actuel
        public List<PathYears> clubYears=new List<PathYears>(),nationYears=new List<PathYears>();   // annees cumulees entre 15 et 21 ans
    }
    [Serializable] public class SquadList
    {
        public string key;                         // "league" ou "europe"
        public List<string> players=new List<string>();
        public List<string> exempt=new List<string>();   // liste B : jeunes formes au club, inscrits d'office
        public bool touched;                       // modifiee par le manager
        public int lockedDay=-1;
    }
    [Serializable] public class TickerItem { public int day,hour;public string kind,text,player,club; }   // kind : buy, sell, offer, deal, rumour, close
    [Serializable] public class DeadlineDayState
    {
        public int day=-1,hour,offers;
        public List<TickerItem> ticker=new List<TickerItem>();
    }
    [Serializable] public class Journalist { public string id,name,outlet;public int reach;public float stance,sensational; }   // stance -100..100 envers le manager ; sensational 0..1
    [Serializable] public class MediaItem { public int day;public string kind,journalist,outlet,headline,player,club;public float strength; }
    [Serializable] public class Rumour
    {
        public int id,day,until;public string player,club,journalist;public float strength;public bool denied,unsettling;
        public bool Live(int today)=>today<=until;
    }
    [Serializable] public class MediaState
    {
        public List<Journalist> journalists=new List<Journalist>();
        public List<MediaItem> feed=new List<MediaItem>();
        public List<Rumour> rumours=new List<Rumour>();
        public List<string> unsettled=new List<string>();   // joueurs perturbes par les rumeurs
        public int nextRumour=1,lastWeek=-1;
    }
    [Serializable] public class MatchLifeState
    {
        public string club;                        // club pour lequel les listes ont ete creees
        public List<SquadList> lists=new List<SquadList>();
        public List<PlayerPath> paths=new List<PlayerPath>();
        public bool windowWasOpen;
        public DeadlineDayState deadline=new DeadlineDayState();
        public MediaState media=new MediaState();
    }
}
