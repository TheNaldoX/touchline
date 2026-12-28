using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Front Office : tout l'état hors terrain du club (conseil, stade, supporters, revenus annexes,
    // vie du club, légendes). Sérialisé avec Career ; un champ absent d'une ancienne sauvegarde
    // reprend sa valeur par défaut, donc le chargement reste compatible (voir FrontOfficeCareer).
    [Serializable] public class BoardRequestRecord { public int day;public string kind,status,reason;public long amount; }
    [Serializable] public class StadiumWorks
    {
        // kind : "none", "expansion", "new". Les travaux avancent chaque mois tant que les mensualités sont payées.
        public string kind="none";
        public int totalMonths,paidMonths,seatsAfter,startDay,suspendedMonths;
        public long totalCost,installment,councilShare;
    }
    [Serializable] public class SupporterGroup
    {
        public string id,name;
        public float share;                // poids dans la tribune (somme = 1)
        public float priceSensitivity,resultSensitivity,traditionSensitivity;
        public float mood=70;              // 0-100
    }
    [Serializable] public class ShopCollection { public int year,monthsSold;public string style;public int unitPrice,stock,sold;public long unitCost,revenue;public bool active; }
    [Serializable] public class SponsorObjective
    {
        public string deal,slot,kind,label,status="open"; // open, achieved, missed
        public int season,target;public long bonus;
    }
    [Serializable] public class PreseasonTour { public int year;public string destination,status="none";public List<string> fixtureIds=new List<string>();public int played;public long revenue,cost,fee; }
    [Serializable] public class FoundationState { public long fund,totalGiven;public int level,projects;public float contributionPercent; }
    [Serializable] public class LegendRecord
    {
        public string id,name,group;       // group : GK, DF, MF, FW
        public int apps,goals,assists,cleanSheets,titles,firstYear,lastYear,seasons;
        public float ratingSum;public int ratedApps;   // notes de match cumulées (absentes des anciennes sauvegardes : 0)
        public bool hallOfFame;public int inductedYear;
    }
    [Serializable] public class FrontOfficeState
    {
        public int version=1,lastMonth=-1;public uint seed=4608337;
        // Conseil
        public string chairman;public float sellWill=15;public bool stakeOfferOpen;public long personalFortune;public float stakePercent;
        public bool fortuneInitialised;public string foClub;public List<BoardRequestRecord> boardRequests=new List<BoardRequestRecord>();
        // Stade
        public bool ownsGround=true;public int rentedCapacity,rentUntilDay;public long rentAnnual;
        public string stadiumName;public int namingUntilDay;public StadiumWorks works=new StadiumWorks();
        public int councilTermStart=-1;public long councilSpent;public float cityGoodwill=50;
        // Supporteurs et revenus
        public List<SupporterGroup> groups=new List<SupporterGroup>();public float fanMood=70;public long followers;
        public int statYear=-1,statMatches,statPoints,statHome;public long statAttendance,statCapacity;public int lastAttendance;
        public float recentPoints=1.4f; // points par match, moyenne glissante
        public ShopCollection shop=new ShopCollection();public List<SponsorObjective> sponsorObjectives=new List<SponsorObjective>();
        public int titlesSeen;public int lastSocialMonth=-1;
        // Vie du club
        public PreseasonTour tour=new PreseasonTour();public FoundationState foundation=new FoundationState();public int lastGestureMonth=-1;public string lastGesture;
        // Légendes
        public List<LegendRecord> legends=new List<LegendRecord>();
        // Satellites et élections (voir FrontOfficeExtras)
        public List<SatelliteClub> satellites=new List<SatelliteClub>();public ElectionState election=new ElectionState();
        // Groupe de clubs (voir ClubGroup) : absent des anciennes sauvegardes, liste vide
        public List<OwnedClub> owned=new List<OwnedClub>();
    }

    public static class FrontOfficeRng
    {
        // Générateur à graine propre au Front Office (même LCG que Career.Roll) : jamais System.Random.
        public static float Next(ref uint seed){seed=unchecked(seed*1664525u+1013904223u);return (seed>>8)/16777216f;}
    }
}
