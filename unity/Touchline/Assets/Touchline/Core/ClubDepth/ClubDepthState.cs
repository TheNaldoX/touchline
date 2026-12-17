using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Etat de la "profondeur du club" : equipes reserve et U19, fin de contrat, secondes carrieres.
    // Absent des anciennes sauvegardes : CareerWorld.clubDepth est alors une instance vide (regle JsonUtility).
    // Aucun tirage du generateur de carriere : les decisions utilisent MixedIdentity (voir ReserveTeams.DepthUnit).
    public static class DepthTeams
    {
        public const string First="first",Reserve="reserve",U19="u19";
        public static readonly string[] All={First,Reserve,U19};
        public static string Label(string team)=>team==First?"Première":team==Reserve?"Réserve U21":team==U19?"U19":team;
    }
    [Serializable] public class DepthAssignment { public string player,team; }
    [Serializable] public class DepthResult { public string league;public int round;public string home,away;public int hg,ag; }
    // Statistiques estimees : minutes, buts et passes d'une simulation rapide, jamais un match joue par le moteur.
    [Serializable] public class DepthStat { public string player,team;public int year,apps,starts,minutes,goals,assists;public float ratingSum; public float Rating=>apps>0?ratingSum/apps:0; }
    [Serializable] public class DepthSeasonSummary { public int year,rank,teams,points;public string team;public int gf,ga; }
    [Serializable] public class ContractApproach { public string player,club,status="open";public int day,until,deadline;public long wage; }
    [Serializable] public class ContractReminder { public string player;public int until,stage; }
    [Serializable] public class SecondCareer { public string player,name,role,kind,formerClub,personality,staffId;public int day;public bool legend; }
    [Serializable] public class ClubDepthState
    {
        public int year=-1,nextReserveRound,nextU19Round,lastWeek=-1;
        public string leagueId;
        public List<string> leagueClubs=new List<string>();
        public List<DepthAssignment> assignments=new List<DepthAssignment>();
        public List<DepthResult> results=new List<DepthResult>();
        public List<DepthStat> stats=new List<DepthStat>();
        public List<DepthSeasonSummary> seasons=new List<DepthSeasonSummary>();
        public List<ContractApproach> approaches=new List<ContractApproach>();
        public List<ContractReminder> reminders=new List<ContractReminder>();
        public List<SecondCareer> secondCareers=new List<SecondCareer>();
        public YouthAcademyState academy=new YouthAcademyState();   // centre de formation (YouthAcademy.cs) : absent des anciennes sauvegardes
        public void Normalize()
        {
            leagueClubs??=new List<string>();assignments??=new List<DepthAssignment>();results??=new List<DepthResult>();stats??=new List<DepthStat>();seasons??=new List<DepthSeasonSummary>();
            approaches??=new List<ContractApproach>();reminders??=new List<ContractReminder>();secondCareers??=new List<SecondCareer>();academy??=new YouthAcademyState();
        }
    }
}
