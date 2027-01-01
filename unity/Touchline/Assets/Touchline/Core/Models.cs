using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    [Serializable] public class AttributeValue { public string key; public float value; }
    [Serializable] public class PlayerIdentityEvidence { public string birthDate; }
    [Serializable] public class PlayerData
    {
        public string id, name, team, position, nationality, preferredFoot, photo,source,assessment,salarySource,valueSource,rosterSource,rosterAsOf;
        public string surname,givenNames,birthDate;
        public PlayerIdentityEvidence evidence;
        public string[] positions;
        // Familiarite par poste, un caractere (N, A, C) par entree de positions ; vide = ancien format (voir PositionFamiliarity).
        public string positionLevels;
        public int age, number, unavailableDays,heightCm,weightKg;
        public string physiqueSource;
        // Transfermarkt (importeur DbImport) : identifiant, echeance de contrat (AAAA-MM-JJ), selections et buts en equipe nationale, propension aux blessures (0 = inconnue, 1 = moyenne).
        public string tmId,contractUntil;
        public int caps,capGoals;
        public float injuryProneness;
        public float development, performanceModifier;
        public float rating, potential, fitness = 100, morale = 75;
        public long value, wage;
        public AttributeValue[] attributes;
        [NonSerialized] public string birthParsedFrom;[NonSerialized] public DateTime birthParsed; // PlayerChronology cache of birthDate
        public PlayerData Copy()
        {
            var copy=(PlayerData)MemberwiseClone();
            copy.positions=positions?.ToArray();
            copy.attributes=attributes?.Select(a=>a==null?null:new AttributeValue{key=a.key,value=a.value}).ToArray();
            copy.evidence=evidence==null?null:new PlayerIdentityEvidence{birthDate=evidence.birthDate};
            return copy;
        }
        // Instantané de sauvegarde : valeurs et tableaux de petite taille copiés, attributs laissés à null (copiés à part, voir BinarySave).
        public PlayerData CopyWithoutAttributes()
        {
            var copy=(PlayerData)MemberwiseClone();
            copy.positions=positions?.ToArray();
            copy.evidence=evidence==null?null:new PlayerIdentityEvidence{birthDate=evidence.birthDate};
            copy.attributes=null;
            return copy;
        }
        public float Attribute(string key)
        {
            if (attributes != null) foreach (var a in attributes) if (a.key == key) return Math.Min(99,a.value+development);
            return Math.Min(99,rating+development);
        }
        public bool Goalkeeper => FootballPositions.Matches(this, "GK");
        // Niveau de familiarite avec un poste : N, A, C, ou '\0' si le poste n'est pas dans le repertoire.
        public char Familiarity(string role)
        {
            role = FootballPositions.Canonical(role);
            if (string.IsNullOrEmpty(role)) return '\0';
            if (positions != null)
                for (int i = 0; i < positions.Length; i++)
                    if (FootballPositions.Canonical(positions[i]) == role)
                        return !string.IsNullOrEmpty(positionLevels) && i < positionLevels.Length ? positionLevels[i] : i == 0 ? PositionFamiliarity.Natural : PositionFamiliarity.Accomplished;
            return FootballPositions.Canonical(position) == role ? PositionFamiliarity.Natural : '\0';
        }
        public float Fit(string role)
        {
            // Compare aliases at the boundary without rewriting imported or saved positions.
            role = FootballPositions.Canonical(role);
            float known = PositionFamiliarity.FitOf(Familiarity(role));
            if (known > 0) return known;
            if (Goalkeeper || role == "GK") return .25f;
            var group = role == "ST" || role == "LW" || role == "RW" ? "ATT" : role == "CB" || role == "LB" || role == "RB" ? "DEF" : "MIL";
            return position == group ? .86f : .65f;
        }
    }
    [Serializable] public class ClubData { public string id, name, league, country,countrySource,countryAsOf, color, logo, financeSource,stadium,stadiumSource,capacitySource,sourceSeason,rosterSource,rosterAsOf,referenceSeason,referenceFinanceSource; public long annualRevenue,referenceRevenue;public int stadiumCapacity; public bool playable,reserve; public ClubData Copy()=>(ClubData)MemberwiseClone(); }
    [Serializable] public class LeagueData { public string id, name, country, format, calendarSource,rulesSource,rulesNote; public int tier=1; public bool scoutingOnly; public bool outsideEurope; }
    // Pret deja en cours dans la base importee (joueur prete par `parent` au club `team` de PlayerData jusqu'a `until`, AAAA-MM-JJ).
    [Serializable] public class InitialLoan { public string player,parent,until; }
    [Serializable] public class Database
    {
        public int schema;
        public string importedAt, provenance;
        public PlayerData[] players;
        public ClubData[] clubs;
        public LeagueData[] leagues;
        public Fixture[] fixtures;
        public PyramidRule[] pyramidRules;
        public FreeAgentReference[] freeAgents;public int freeAgentCatalogVersion;
        public InitialLoan[] initialLoans;
        [NonSerialized] PlayerData[] indexedPlayers;
        [NonSerialized] Dictionary<string,int> playerIndex;
        public PlayerData Find(string id)
        {
            if(id==null||players==null)return null;
            if(playerIndex==null||!ReferenceEquals(indexedPlayers,players))IndexPlayers();
            if(playerIndex.TryGetValue(id,out var at)&&players[at]?.id==id)return players[at];
            // Support replacement inside an existing array too. Career growth
            // normally replaces the array, which rebuilds this derived index.
            for(int i=0;i<players.Length;i++)if(players[i]?.id==id){playerIndex[id]=i;return players[i];}
            return null;
        }
        void IndexPlayers()
        {
            indexedPlayers=players;playerIndex=new Dictionary<string,int>(players.Length,StringComparer.Ordinal);
            for(int i=0;i<players.Length;i++)if(players[i]?.id!=null&&!playerIndex.ContainsKey(players[i].id))playerIndex.Add(players[i].id,i);
        }
        public List<PlayerData> Squad(string club) => players.Where(p => p.team == club).ToList();
    }
    [Serializable] public struct Point
    {
        public float x, z;
        public Point(float x, float z) { this.x = x; this.z = z; }
        public float Length => (float)Math.Sqrt(x * x + z * z);
        public Point Normalized => Length > .0001f ? this / Length : new Point();
        public static Point operator +(Point a, Point b) => new Point(a.x + b.x, a.z + b.z);
        public static Point operator -(Point a, Point b) => new Point(a.x - b.x, a.z - b.z);
        public static Point operator *(Point a, float b) => new Point(a.x * b, a.z * b);
        public static Point operator /(Point a, float b) => new Point(a.x / b, a.z / b);
        public static float Dot(Point a, Point b) => a.x * b.x + a.z * b.z;
        public static float Distance(Point a, Point b) => (a - b).Length;
        public static Point Lerp(Point a, Point b, float t) => a + (b - a) * t;
    }
    [Serializable] public class Slot { public string role, duty="support"; public float x, y;
        // Consigne individuelle (PlayerInstructions) : lue sur le poste sans ballon. Vide = aucune.
        public string instruction="";
        // Rôle du joueur ("" = rôle standard du poste, sans effet) et consignes
        // de frappe et de risque (-1, 0, +1), voir TacticalRoles.
        public string playerRole=""; public int shooting, risk;
        public Slot(string r, float x, float y) { role = r; this.x = x; this.y = y; }
        public Slot Copy()=>(Slot)MemberwiseClone(); }
    [Serializable] public class Tactic
    {
        public string formation = "4-3-3";
        public float width = .65f, line = .45f, tempo = .5f, pressing = .5f, directness = .5f;
        public float defensiveWidth=.45f, mentality=.5f;
        public bool counterPress, counterAttack, workIntoBox;
        // Consignes de phase (valeurs neutres par défaut = comportement historique) : hauteur du pressing (0 bas - 1 haut),
        // piège du hors-jeu, relance du gardien (mixed | short | long).
        public float pressHeight=.5f;public bool offsideTrap;public string keeperDistribution="mixed";
        // Système défensif optionnel ("" = le même) et ses postes rangés dans l'ordre des postes avec ballon.
        public string defensiveFormation="";public Slot[] defensiveSlots;
        public const float PressHeightRange=10f,OffsideTrapAdvance=2.5f; // m : décalage du bloc haut, avance de la ligne avec piège
        public string attackFocus="balanced",crossing="mixed";
        public Slot[] withBall, withoutBall;
        public SetPieceRoutine setPieces=new SetPieceRoutine();
        // Décalage (m) de la ligne arrière entre une ligne 0 et une ligne 1 : plus il est grand, plus la hauteur de ligne pèse sur le territoire.
        public const float LineHeightRange=17f;
        public Tactic() { SetFormation("4-3-3"); }
        public Tactic Copy(){var copy=(Tactic)MemberwiseClone();copy.withBall=withBall?.Select(s=>s?.Copy()).ToArray();copy.withoutBall=withoutBall?.Select(s=>s?.Copy()).ToArray();copy.setPieces=(setPieces??new SetPieceRoutine()).Copy();copy.defensiveSlots=defensiveSlots?.Select(s=>s?.Copy()).ToArray();return copy;}
        public void SetFormation(string shape)
        {
            formation = shape;
            withoutBall = shape == "4-4-2" ? new[] {new Slot("GK",50,5),new Slot("LB",13,28),new Slot("CB",37,25),new Slot("CB",63,25),new Slot("RB",87,28),new Slot("LM",14,53),new Slot("CM",38,49),new Slot("CM",62,49),new Slot("RM",86,53),new Slot("ST",35,79),new Slot("ST",65,79)} : new[] {new Slot("GK",50,5),new Slot("LB",13,28),new Slot("CB",37,25),new Slot("CB",63,25),new Slot("RB",87,28),new Slot("CM",25,52),new Slot("DM",50,43),new Slot("CM",75,52),new Slot("LW",15,78),new Slot("ST",50,81),new Slot("RW",85,78)};
            withBall = withoutBall.Select((s,i) => new Slot(s.role,s.x,Math.Min(91,s.y+(i==0?2:i==1||i==4?17:9)))).ToArray();
            if(shape=="4-2-3-1")withoutBall=new[]{new Slot("GK",50,5),new Slot("LB",13,28),new Slot("CB",37,25),new Slot("CB",63,25),new Slot("RB",87,28),new Slot("DM",35,43),new Slot("DM",65,43),new Slot("LW",15,66),new Slot("AM",50,64),new Slot("RW",85,66),new Slot("ST",50,82)};
            if(shape=="3-4-2-1")withoutBall=new[]{new Slot("GK",50,5),new Slot("CB",24,25),new Slot("CB",50,24),new Slot("CB",76,25),new Slot("LM",8,48),new Slot("CM",36,46),new Slot("CM",64,46),new Slot("RM",92,48),new Slot("AM",32,68),new Slot("AM",68,68),new Slot("ST",50,83)};
            var extra=Formations.Extra(shape);if(extra!=null)withoutBall=extra;
            withBall=withoutBall.Select((s,i)=>new Slot(s.role,s.x,Math.Min(91,s.y+(i==0?2:s.role=="LB"||s.role=="RB"?17:9))){duty=s.role=="CB"||s.role=="DM"?"defend":s.role=="ST"?"attack":"support"}).ToArray();
            RefreshDefensiveShape();
        }
        // Choisit le système utilisé sans ballon ("" ou le système principal : aucun).
        public void SetDefensiveFormation(string shape){defensiveFormation=shape==formation||!Formations.IsKnown(shape)?"":shape;RefreshDefensiveShape();}
        void RefreshDefensiveShape()
        {
            if(string.IsNullOrEmpty(defensiveFormation)||defensiveFormation==formation||!Formations.IsKnown(defensiveFormation)){defensiveFormation="";defensiveSlots=null;return;}
            var other=Formations.WithoutBall(defensiveFormation);var map=Formations.MatchShapes(withoutBall,other);
            defensiveSlots=new Slot[withoutBall.Length];for(int i=0;i<defensiveSlots.Length;i++)defensiveSlots[i]=other[map[i]];
        }
        public const float MentalityDepthShift=1.5f; // m : avancée du bloc avec le ballon par unité de mentalité (0-1)
        public Point Position(int slot, bool possession, float ballX)
        {
            var p = (possession ? withBall : defensiveSlots!=null&&defensiveSlots.Length==withoutBall.Length ? defensiveSlots : withoutBall)[slot];
            var baseX=-52.5f+p.y*1.05f;
            // Board depth is 0–100. Defenders follow the line fully; midfield
            // follows progressively less, while forwards keep their engagement
            // position. Raising the line must compress, not translate, the block.
            const float DefensiveBandEnd=35,MidfieldBandEnd=55;
            float lineShare=Mathx.Clamp((MidfieldBandEnd-p.y)/(MidfieldBandEnd-DefensiveBandEnd),0,1);
            var x=possession?baseX*MatchSimulation.AttackDepthScale+ballX*.38f+(mentality-.5f)*MentalityDepthShift:baseX*MatchSimulation.BlockDepthScale+MatchSimulation.BlockDepthOffset+(line-.45f)*LineHeightRange*lineShare+ballX*.24f+(pressHeight-.5f)*PressHeightRange*(1-lineShare)+(offsideTrap?OffsideTrapAdvance*lineShare:0);
            if(possession&&slot>0)x=Math.Min(x,ballX+24);
            // Board left is the player's left while facing the opposing goal.
            // Local attack is +X, whose left-hand flank is world +Z. Rotate
            // both axes once for the opposing team and the second half.
            return new Point(Mathx.Clamp(slot==0?-48:x,-49,48),(50-p.x)*.68f*(possession?.48f+width*.8f:.52f+defensiveWidth*.48f));
        }
    }
    public static class Mathx { public static float Clamp(float v,float a,float b) => Math.Max(a,Math.Min(b,v)); }
    [Serializable] public partial class Career
    {
        public const int ImportedRosterYear=2026;
        // Zero preserves legacy careers; new imported careers start intakes next season.
        public int youthGenerationFromYear;
        // Surcharge de l'éditeur (JSON de DatabaseOverrides) appliquée à la base de cette carrière ; vide = base d'origine.
        public string dbOverrides="";
        public int schema = 1;
        public string manager = "Victor", club = "176";
        public Tactic tactic = new Tactic();
        public string[] lineup;
        public MatchState match;
        public bool revealAttributes;
        public void BindMatchTactic(){if(match!=null&&match.homeSquad.Count>0)return;if(match!=null&&(match.actors==null||match.actors.Length!=22))match=null;if(match!=null)match.homeTactic=tactic;}
        public static string[] Select(Database db, string club, Tactic tactic)=>SelectFrom(db.Squad(club),tactic);
        // Meme choix a partir d'une liste de joueurs quelconque (selection nationale) ; la liste donnee n'est pas modifiee.
        public static string[] SelectFrom(IEnumerable<PlayerData> pool, Tactic tactic)
        {
            var available = pool.ToList(); var ids = new List<string>();
            foreach(var slot in tactic.withoutBall) { var p=available.OrderByDescending(x=>x.rating*x.Fit(slot.role)*(.65f+x.fitness/285)).FirstOrDefault();if(p==null)throw new InvalidOperationException("Effectif insuffisant.");ids.Add(p.id);available.Remove(p); }
            return ids.ToArray();
        }
    }
    [Serializable] public class Actor
    {
        public float keeperLaunchRemaining;
        public bool sentOff,injured;public int yellows;
        public string id; public int side, slot; public Point position, velocity, previous;
        public float angle, stride, actionTime, fitness=100;
        public float duelCooldown, controlTime, diveSide=1;
        public Point supportGoal;public bool supportGoalOn;public float supportGoalClock; // destination de soutien lissée (MatchArrival), enregistrée pour qu'une reprise de match soit identique
        public Point goalSeen,goalVelocity;public float goalClock; // destination du pas précédent et sa vitesse estimée (MatchMotion), enregistrées pour qu'une reprise de match soit identique
        public string markId,runnerId;public float runnerUntil;public int pressRole; // rôles défensifs tenus (MatchCommitment) : adversaire marqué, coureur suivi, 1 = presseur, 2 = couvreur
        public float runBehind; // secondes restantes d'un appel en profondeur
        public float overlap; // secondes restantes d'un débordement de latéral
        public float thirdMan; // secondes restantes d'une course de troisième homme
        public float pressCommit; // secondes restantes d'un engagement au contact du presseur (MatchJockey)
        public Point carryTarget,actionTarget;public float actionHeight=.11f,actionContactTime;public int actionSequence;
        public string actionKind;
        public string tackleOpponent;
        public float tackleWithdrawFrom;
        public string intent="shape";
        public string action="idle";
        // Derived caches for MatchSimulation (not part of the saved state).
        [NonSerialized] public object cachedRoster;[NonSerialized] public string cachedDataId;[NonSerialized] public PlayerData cachedData;
        [NonSerialized] public string[] fitPositions;[NonSerialized] public string fitLevels,fitPosition;[NonSerialized] public PlayerData fitData;[NonSerialized] public string fitRole;[NonSerialized] public float fitValue;
    }
    [Serializable] public class BallState
    { public float keeperScreenDelay; /* s : retard de réaction du gardien masqué sur la frappe en cours (0 hors tir) */
        public Point position, previous, start, end, setupStart, velocity, controlOrigin;
        public float verticalVelocity, controlElapsed, controlDuration;
        public float height=.11f, previousHeight=.11f, startHeight=.11f, endHeight=.11f, elapsed, duration, loft, setupHeight=.11f, releaseDelay=.18f;
        public bool unreceivedPass; // la passe a fini son vol sans être reprise : roule moins loin (PassRollDragFactor), remis à faux au contact suivant
        public string owner, from, to, lastTouchId, kind="none";
        public int offsidePlayersMask;
        public int side, lastTouch; public bool offside, penalty, restartExemption, directThrow, passEligible,fixedStart,held,keeperDistribution;
        public bool goalAttempt, freeKickShot, shotOnTarget, onTargetCounted,saveCredited;
        public int shotSide,saveSide;
    }
    [Serializable] public class MatchEvent { public string kind, player, receiver, text; public float time, xg; public int side; public Point position; public string assist; /* passeur décisif d'un but (id), null sinon ; absent des anciennes sauvegardes */ public string keyPass; /* passeur d'un tir (id), null sinon ; absent des anciennes sauvegardes */ public bool hasOutgoingFitness; public float observedOutgoingFitness; }
    [Serializable] public class PendingSubstitution { public int side;public string outgoing,incoming; }
    [Serializable] public class TeamMetrics
    {
        public float possessionSeconds, passDistance, forwardPassDistance, widthSum, lineSum, shapeSamples, defensiveSamples, pressingSeconds, distanceRun, xg, possessionChain, chainSeconds, transitionProgress, transitionSeconds;
        public int recoveries, highRecoveries, counters, crosses, throughBalls, longPasses, shotsOnTarget, saves, corners, throwIns, fouls, offsides, pressuredLosses, miscontrols, ownGoals, keeperClaims;
        public int leftAttackPasses,rightAttackPasses,lowCrosses,aerialCrosses,thirdManRuns,freeKickShots,freeKickGoals;
        public float AveragePassLength(int passes)=>passes>0?passDistance/passes:0;
        public float AverageWidth=>shapeSamples>0?widthSum/shapeSamples:0;
        public float AverageLine=>defensiveSamples>0?lineSum/defensiveSamples:0;
    }
    [Serializable] public class MatchState
    {
        public string home, away;
        public string oneTouchId; // receveur qui cherche a rejouer en une touche (MatchOneTouch), entre sa reception et sa decision
        // Match de selections : les 23 de chaque camp (vide pour un match de clubs, ou l'appartenance se lit sur PlayerData.team).
        public List<string> homeSquad=new List<string>(), awaySquad=new List<string>();
        public bool BelongsTo(PlayerData p,int side)
        {
            var squad=side==0?homeSquad:awaySquad;
            return homeSquad.Count>0||awaySquad.Count>0?squad.Contains(p.id):p.team==(side==0?home:away);
        }
        public uint seed=731;
        public float homeForm,awayForm; // forme du jour de chaque équipe (multiplicateur −/+, 0 = neutre)
        public string homeCountry,awayCountry; // pays des deux clubs (météo) ; vide dans les anciennes sauvegardes
        public MatchWeather weather; // null = temps neutre (anciennes sauvegardes, simulations sans calendrier)
        public int venueSide=-1; // côté qui reçoit (0 = club dirigé, 1 = adversaire, -1 = neutre ; ancienne sauvegarde : neutre)
        public double remainder;
        public float clock, restart=2, decision=.7f, carryTime;
        public int period=1, restartSide;
        // Zero is the legacy save format: preserve its 360-second periods.
        // New career fixtures explicitly choose the full 2700-second clock.
        public int periodSeconds;
        public int HalfDuration=>periodSeconds==2700?2700:360;
        public float SecondsPerMinute=>HalfDuration/45f;
        public float LegacyTimeScale=>360f/HalfDuration;
        public int MinuteAt(float time)=>Math.Min(90,Math.Max(0,(int)((time+.001f)/SecondsPerMinute)));
        public bool halfTime, finished, professionalRules;
        public float nextMedicalCheck=8;
        public string phase="kickoff";
        public string restartTaker;
        public bool indirectRestart;
        public List<string> restartWall=new List<string>();
        // Corner en cours : plan tiré au sort ("" = pas encore tiré) et zones des défenseurs. Sauvegardés pour qu'un match restauré
        // pendant un corner ne retire pas le plan (ce tirage consommait la graine : match différent après restauration).
        public string cornerPlan;public int cornerPlanSide=-1;public float cornerZoneUntil;
        public List<int> cornerZoneGuards=new List<int>();public List<Point> cornerZoneSpots=new List<Point>();
        public int engineVersion=2, possessionSide=-1;
        public float turnoverAt=-100, shotXg;
        public string assistFrom,assistTo;public float assistAt=-100;public int assistSide; // dernière passe vers un partenaire (passeur, receveur, instant, camp) pour créditer la passe décisive
        public int turnoverPassed; // adversaires de champ derrière le ballon au moment de la dernière récupération (voir OutnumberedDefence)
        public bool turnoverCounter; // le dernier ballon récupéré l'a été face à un bloc dépassé (contre-attaque, voir MatchTransition)
        // Explicit match delegation only; persisted so a resumed stoppage is not reviewed twice.
        public float delegatedReviewAt, delegatedStopUntil=-1; public bool delegatedHalfReviewed;
        public float awayReviewAt=480, awayBaseLine=.45f, awayBaseTempo=.5f, awayBaseRisk=.5f;
        public float awayTacticalReviewAt=120,awayBaseDefensiveWidth=.45f,awayBasePress=.5f;
        public int awayObservedCrosses,awayObservedThrough;
        // L'adversaire exploite une ligne haute observée (OpponentCoach) ; valeurs d'origine à restaurer.
        public bool awayExploitingLine,awayBaseCounter;public float awayBaseDirectness=-1;
        public string awayPlan="balanced";
        public TeamMetrics[] metrics={new TeamMetrics(),new TeamMetrics()};
        public MatchDataCapture data;   // Centre des données : relevé passif (chaleur, passes, coups de pied arrêtés) ; absent des anciennes sauvegardes, créé au premier pas
        public Actor[] actors;
        public BallState ball = new BallState();
        public Tactic homeTactic, awayTactic;
        public int[] score = new int[2], shots = new int[2], passes = new int[2], completedPasses=new int[2], substitutions=new int[2];
        public List<string> used = new List<string>();
        public List<PendingSubstitution> pendingSubstitutions=new List<PendingSubstitution>();
        public List<float> homeWindows=new List<float>(), awayWindows=new List<float>();
        public List<MatchEvent> events=new List<MatchEvent>();
        // État mental et automatismes des deux équipes (TeamMindset). Absent ou vide :
        // moteur neutre, identique aux anciennes sauvegardes et à la calibration.
        public TeamMindset[] mindset;
        public int Minute => MinuteAt(clock);
    }
}
