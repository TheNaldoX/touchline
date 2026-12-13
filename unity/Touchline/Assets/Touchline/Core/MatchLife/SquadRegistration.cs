using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Reglement d'une liste de joueurs inscrits pour une competition. Chiffres simplifies, inspires des reglements reels (voir docs/MATCH_LIFE.md).
    public sealed class SquadRule
    {
        public string key,label;
        public int max,homegrown,clubTrained;      // max 0 = pas de plafond ; clubTrained compte dans homegrown
        public bool Applies=>max>0||homegrown>0;
    }
    public sealed class RegistrationCheck
    {
        public string key,label;
        public int count,max,capacity,homegrown,homegrownRequired,clubTrained,clubTrainedRequired,listB,shortfall;
        public bool valid;public List<string> issues=new List<string>();
    }

    // Inscriptions : liste de 25 joueurs (competitions continentales, certains championnats) dont des joueurs formes localement ("homegrown").
    // Forme au club / dans la nation = annees passees entre 15 et 21 ans. Les joueurs non inscrits ne jouent pas la competition concernee.
    public partial class Career
    {
        public const float TrainingAgeFrom=15,TrainingAgeTo=21;   // ans : fenetre de formation
        public const float TrainedYearsRequired=3;                // annees dans la fenetre pour etre "forme" au club ou dans la nation
        public const int ListBMaxAge=21,ListBClubYears=2;         // jeunes (<= 21 ans) au club depuis 2 ans dans la fenetre : inscrits d'office, hors plafond
        public const int RegistrationWarningDays=7;               // jours avant la cloture : premier message du secretariat
        public const string LeagueKey="league",EuropeKey="europe";

        static readonly string[] RuleCountries={"Italie","Angleterre","Allemagne","Espagne"};
        // Pays (nom francais de la base de clubs) -> nationalite (nom anglais de la base de joueurs).
        static readonly Dictionary<string,string> NationOfCountry=new Dictionary<string,string>(StringComparer.Ordinal){
            ["Angleterre"]="England",["Écosse"]="Scotland",["Allemagne"]="Germany",["Espagne"]="Spain",["Italie"]="Italy",["Pays-Bas"]="Netherlands",
            ["Belgique"]="Belgium",["Brésil"]="Brazil",["Argentine"]="Argentina",["Colombie"]="Colombia",["Japon"]="Japan",["Turquie"]="Turkey",
            ["Suisse"]="Switzerland",["Autriche"]="Austria",["Grèce"]="Greece",["Russie"]="Russia",["Pologne"]="Poland",["Danemark"]="Denmark",
            ["Suède"]="Sweden",["Norvège"]="Norway",["Mexique"]="Mexico",["Chili"]="Chile",["États-Unis / Canada"]="United States"};
        public static string NationKey(string country)=>string.IsNullOrEmpty(country)?"":NationOfCountry.TryGetValue(country,out var n)?n:country;

        public static SquadRule RuleFor(string key,string leagueCountry)
        {
            if(key==EuropeKey)return new SquadRule{key=key,label="Compétition européenne",max=25,homegrown=8,clubTrained=4};
            switch(leagueCountry){
                case "Italie":return new SquadRule{key=key,label="Championnat · Italie",max=25,homegrown=8,clubTrained=4};
                case "Angleterre":return new SquadRule{key=key,label="Championnat · Angleterre",max=25,homegrown=8,clubTrained=0};
                case "Allemagne":return new SquadRule{key=key,label="Championnat · Allemagne",max=0,homegrown=8,clubTrained=4};
                case "Espagne":return new SquadRule{key=key,label="Championnat · Espagne",max=25,homegrown=3,clubTrained=0};
                default:return new SquadRule{key=key,label="Championnat"};
            }
        }
        public static string KeyOfCompetition(string league)=>string.IsNullOrEmpty(league)||league=="friendly"?null:league=="ucl"||league=="uel"||league=="uecl"?EuropeKey:LeagueKey;

        MatchLifeState MatchLife(){if(world==null)return null;return world.matchLife??=new MatchLifeState();}
        string ClubCountry(Database db,string clubId)=>db.clubs?.FirstOrDefault(c=>c.id==clubId)?.country;
        public SquadRule RegistrationRule(Database db,string key)
        {
            var c=db.clubs?.FirstOrDefault(x=>x.id==club);var lg=db.leagues?.FirstOrDefault(l=>l.id==c?.league);
            return RuleFor(key,lg?.country??c?.country);
        }
        // Competitions pour lesquelles le club gere doit inscrire une liste.
        public List<string> RegistrationKeys(Database db)
        {
            var keys=new List<string>();
            if(RegistrationRule(db,LeagueKey).Applies)keys.Add(LeagueKey);
            if(world?.cups?.Any(c=>c.european&&c.entrants.Contains(club))==true)keys.Add(EuropeKey);
            return keys;
        }

        // ---- formation : annees entre 15 et 21 ans ----
        static float WindowOverlap(float from,float to)=>Math.Max(0,Math.Min(to,TrainingAgeTo)-Math.Max(from,TrainingAgeFrom));
        static float AgeNow(PlayerData p)=>p.age+.5f;
        static string RealClub(Database db,string team)
        {
            if(string.IsNullOrEmpty(team)||team=="free"||team=="retired")return null;
            if(team.StartsWith("academy-",StringComparison.Ordinal)){string parent=team.Substring(8);return db.clubs?.Any(c=>c.id==parent)==true?parent:null;}
            return team;
        }
        // Parcours inconnu (aucun transfert suivi) : derive de l'identifiant, donc stable et sans tirage du generateur de carriere.
        void Origin(Database db,PlayerData p,out float arrival,out string nation)
        {
            uint h=MixedIdentity("origin/"+p.id);float age=AgeNow(p);bool academy=p.team!=null&&p.team.StartsWith("academy-",StringComparison.Ordinal);
            float stay=age<=21?.75f:age<=24?.45f:.25f;     // part des joueurs formes dans leur club actuel
            arrival=academy||h%1000/1000f<stay?TrainingAgeFrom-1:Math.Min(age,TrainingAgeFrom+(h>>10)%1000/1000f*Math.Max(0,age-TrainingAgeFrom));
            uint n=(h>>20)%100;
            nation=n<86?p.nationality:n<94?NationKey(ClubCountry(db,RealClub(db,p.team))):"other";   // 86 % formes dans leur pays, 8 % arrives jeunes, 6 % ailleurs
        }
        static float Years(List<PathYears> list,string key)=>list.Where(y=>y.key==key).Sum(y=>y.years);
        static void AddYears(List<PathYears> list,string key,float years)
        {
            if(years<=0||string.IsNullOrEmpty(key))return;
            var y=list.FirstOrDefault(x=>x.key==key);if(y==null){y=new PathYears{key=key};list.Add(y);}
            y.years=Math.Min(TrainingAgeTo-TrainingAgeFrom,y.years+years);
        }
        PlayerPath PathOf(string id)=>MatchLife()?.paths.FirstOrDefault(x=>x.player==id);

        public float YearsTrainedAtClub(Database db,PlayerData p,string clubId)
        {
            var path=PathOf(p.id);
            if(path!=null)return Math.Min(TrainingAgeTo-TrainingAgeFrom,Years(path.clubYears,clubId)+(path.club==clubId?WindowOverlap(path.since,AgeNow(p)):0));
            if(RealClub(db,p.team)!=clubId)return 0;
            Origin(db,p,out float arrival,out _);return WindowOverlap(arrival,AgeNow(p));
        }
        public float YearsTrainedInNation(Database db,PlayerData p,string nationKey)
        {
            if(string.IsNullOrEmpty(nationKey))return 0;var path=PathOf(p.id);
            if(path!=null)return Math.Min(TrainingAgeTo-TrainingAgeFrom,Years(path.nationYears,nationKey)+(!string.IsNullOrEmpty(path.club)&&NationKey(ClubCountry(db,path.club))==nationKey?WindowOverlap(path.since,AgeNow(p)):0));
            Origin(db,p,out _,out string nation);return nation==nationKey?WindowOverlap(TrainingAgeFrom,AgeNow(p)):0;
        }
        public bool IsClubTrained(Database db,PlayerData p,string clubId)=>YearsTrainedAtClub(db,p,clubId)>=TrainedYearsRequired;
        public bool IsAssociationTrained(Database db,PlayerData p,string clubId)=>YearsTrainedInNation(db,p,NationKey(ClubCountry(db,clubId)))>=TrainedYearsRequired;
        public bool IsHomegrown(Database db,PlayerData p,string clubId)=>IsClubTrained(db,p,clubId)||IsAssociationTrained(db,p,clubId);
        // Liste B : jeune forme au club (au moins deux ans), inscrit sans compter dans le plafond.
        public bool IsListB(Database db,PlayerData p,string clubId)=>p.age<=ListBMaxAge&&YearsTrainedAtClub(db,p,clubId)>=ListBClubYears;

        // Suivi quotidien des changements de club : seuls les joueurs qui bougent recoivent un parcours enregistre.
        [NonSerialized] Dictionary<string,string> lastTeams;[NonSerialized] PlayerData[] lastTeamsSource;
        void TrainingScan(Database db)
        {
            if(lastTeams==null||!ReferenceEquals(lastTeamsSource,db.players)){lastTeams=new Dictionary<string,string>(db.players.Length,StringComparer.Ordinal);lastTeamsSource=db.players;foreach(var p in db.players)lastTeams[p.id]=p.team;return;}
            foreach(var p in db.players){
                lastTeams.TryGetValue(p.id,out var before);if(string.Equals(before,p.team,StringComparison.Ordinal))continue;
                string from=RealClub(db,before),to=RealClub(db,p.team);lastTeams[p.id]=p.team;if(from==to)continue;
                var ml=MatchLife();var path=ml.paths.FirstOrDefault(x=>x.player==p.id);
                if(path==null){   // premier mouvement : on fige le parcours derive de l'identifiant
                    var old=new PlayerData{id=p.id,team=before,age=p.age,nationality=p.nationality};Origin(db,old,out float arrival,out string nation);
                    path=new PlayerPath{player=p.id,club=from??"",since=from==null?AgeNow(p):arrival};ml.paths.Add(path);
                    AddYears(path.nationYears,nation,WindowOverlap(TrainingAgeFrom,AgeNow(p)));
                }
                if(!string.IsNullOrEmpty(path.club)){float years=WindowOverlap(path.since,AgeNow(p));AddYears(path.clubYears,path.club,years);AddYears(path.nationYears,NationKey(ClubCountry(db,path.club)),years);}
                path.club=to??"";path.since=AgeNow(p);
            }
        }

        // ---- listes ----
        SquadList ListFor(string key)=>MatchLife().lists.FirstOrDefault(l=>l.key==key);
        public bool IsRegistered(string key,string id){var l=ListFor(key);return l!=null&&(l.players.Contains(id)||l.exempt.Contains(id));}
        public IList<string> RegisteredIds(string key)=>ListFor(key)?.players??new List<string>();
        public bool RegistrationLocked=>!WindowOpen;   // les listes ne bougent que pendant le mercato

        // Controle d'une liste (peut etre hypothetique) : decompte, plafond reduit par le manque de joueurs formes localement, problemes.
        public RegistrationCheck CheckRegistration(Database db,string clubId,SquadRule rule,IEnumerable<string> ids)
        {
            var res=new RegistrationCheck{key=rule.key,label=rule.label,max=rule.max,homegrownRequired=rule.homegrown,clubTrainedRequired=rule.clubTrained};
            var squad=new HashSet<string>(db.Squad(clubId).Select(p=>p.id));
            foreach(var id in ids.Distinct()){
                var p=db.Find(id);if(p==null||!squad.Contains(id))continue;
                if(IsListB(db,p,clubId)){res.listB++;continue;}
                res.count++;if(IsClubTrained(db,p,clubId))res.clubTrained++;if(IsHomegrown(db,p,clubId))res.homegrown++;
            }
            res.shortfall=Math.Max(0,Math.Max(rule.homegrown-res.homegrown,rule.clubTrained-res.clubTrained));
            res.capacity=rule.max>0?Math.Max(0,rule.max-res.shortfall):int.MaxValue;
            if(rule.max>0&&res.count>res.capacity)res.issues.Add(res.shortfall>0?"Liste trop longue : "+res.count+" joueurs pour "+res.capacity+" places (manque de joueurs formés localement)":"Liste trop longue : "+res.count+" joueurs pour "+rule.max+" places");
            if(rule.max<=0&&res.shortfall>0)res.issues.Add("Joueurs formés localement insuffisants : "+res.homegrown+"/"+rule.homegrown+(res.clubTrained<rule.clubTrained?" dont "+res.clubTrained+"/"+rule.clubTrained+" formés au club":""));
            res.valid=res.issues.Count==0;return res;
        }
        public RegistrationCheck CheckManagedRegistration(Database db,string key)
        {
            EnsureSquadLists(db);var l=ListFor(key);return CheckRegistration(db,club,RegistrationRule(db,key),l?.players??new List<string>());
        }

        // Selection automatique (secretariat et clubs IA) : quotas de formes au club, puis de formes localement, puis les meilleurs.
        public List<string> AutoSelect(Database db,string clubId,SquadRule rule,IEnumerable<string> keep=null)
        {
            var chosen=new List<string>();var squad=db.Squad(clubId).OrderByDescending(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            var pool=squad.Where(p=>!IsListB(db,p,clubId)).ToList();int cap=rule.max>0?rule.max:int.MaxValue;
            void Take(PlayerData p){if(chosen.Count<cap&&!chosen.Contains(p.id))chosen.Add(p.id);}
            foreach(var id in keep??Enumerable.Empty<string>()){var p=pool.FirstOrDefault(x=>x.id==id);if(p!=null)Take(p);}
            foreach(var p in pool.Where(p=>IsClubTrained(db,p,clubId)))if(chosen.Count(id=>IsClubTrained(db,db.Find(id),clubId))<rule.clubTrained)Take(p);
            foreach(var p in pool.Where(p=>IsHomegrown(db,p,clubId)))if(chosen.Count(id=>IsHomegrown(db,db.Find(id),clubId))<rule.homegrown)Take(p);
            if(!chosen.Any(id=>db.Find(id).Goalkeeper)){var gk=pool.FirstOrDefault(p=>p.Goalkeeper);if(gk!=null)Take(gk);}
            foreach(var p in pool)Take(p);
            // Plafond reduit par un quota non atteint : on retire les moins bons non indispensables.
            var check=CheckRegistration(db,clubId,rule,chosen);
            while(rule.max>0&&check.count>check.capacity){var drop=chosen.Select(db.Find).Where(p=>!IsListB(db,p,clubId)).OrderBy(p=>IsHomegrown(db,p,clubId)?1:0).ThenBy(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).First();chosen.Remove(drop.id);check=CheckRegistration(db,clubId,rule,chosen);}
            return chosen;
        }
        // Liste d'un club IA : calculee a la demande (aucun etat sauvegarde).
        public List<string> AiRegistration(Database db,string clubId,string key)
        {
            var c=db.clubs?.FirstOrDefault(x=>x.id==clubId);var lg=db.leagues?.FirstOrDefault(l=>l.id==c?.league);var rule=RuleFor(key,lg?.country??c?.country);
            return rule.Applies?AutoSelect(db,clubId,rule):db.Squad(clubId).Select(p=>p.id).ToList();
        }

        public void EnsureSquadLists(Database db)
        {
            var ml=MatchLife();if(ml==null||db==null||world.managerStatus!="employed")return;
            if(ml.club!=club){ml.lists.Clear();ml.club=club;}
            foreach(var key in RegistrationKeys(db)){
                var l=ListFor(key);if(l==null){l=new SquadList{key=key};ml.lists.Add(l);l.players=AutoSelect(db,club,RegistrationRule(db,key));}
                l.players.RemoveAll(id=>db.Find(id)?.team!=club);
            }
            ml.lists.RemoveAll(l=>!RegistrationKeys(db).Contains(l.key));
            foreach(var l in ml.lists)l.exempt=db.Squad(club).Where(p=>IsListB(db,p,club)).Select(p=>p.id).ToList();
        }

        void CheckRegistrationEdit(Database db,string key)
        {
            OffPitch();if(!RegistrationKeys(db).Contains(key))throw new InvalidOperationException("Aucune inscription n’est demandée pour cette compétition.");
            if(RegistrationLocked)throw new InvalidOperationException("Les inscriptions sont closes : elles rouvrent avec le prochain mercato.");
            EnsureSquadLists(db);
        }
        public void RegisterPlayer(Database db,string key,string id)
        {
            CheckRegistrationEdit(db,key);var l=ListFor(key);var p=db.Find(id);
            if(p==null||p.team!=club)throw new InvalidOperationException("Ce joueur n’appartient pas à votre effectif.");
            if(l.exempt.Contains(id))throw new InvalidOperationException("Ce jeune est inscrit d’office (liste B).");
            if(l.players.Contains(id))return;
            var after=l.players.Concat(new[]{id});var check=CheckRegistration(db,club,RegistrationRule(db,key),after);
            if(check.count>check.capacity)throw new InvalidOperationException("Liste complète : "+Math.Min(check.capacity,check.max)+" places. Retirez un joueur d’abord.");
            l.players.Add(id);l.touched=true;
        }
        public void UnregisterPlayer(Database db,string key,string id)
        {
            CheckRegistrationEdit(db,key);var l=ListFor(key);if(l.players.Remove(id))l.touched=true;
        }
        public void AutoRegisterManaged(Database db,string key)
        {
            CheckRegistrationEdit(db,key);var l=ListFor(key);l.players=AutoSelect(db,club,RegistrationRule(db,key),l.players);l.touched=true;
        }

        // Jour de match : un joueur non inscrit ne joue pas la competition (amicaux et competitions sans reglement : toujours autorise).
        [NonSerialized] string regNextKey;
        public bool RegistrationAllows(string id)
        {
            if(regNextKey==null||world==null)return true;var l=ListFor(regNextKey);
            return l==null||l.players.Contains(id)||l.exempt.Contains(id);
        }
        // Cle d'inscription de la prochaine rencontre du club ; recalculee chaque jour et apres un match.
        public void RefreshRegistrationFocus(Database db)
        {
            regNextKey=null;if(world==null||world.managerStatus!="employed")return;
            var key=KeyOfCompetition(NextFixture()?.league);if(key!=null&&RegistrationKeys(db).Contains(key)&&ListFor(key)!=null)regNextKey=key;
        }

        // Tick quotidien : suivi des parcours, creation/ajustement des listes, rappels et cloture avec le mercato.
        void RegistrationDay(Database db)
        {
            if(world==null||life==null||db==null)return;var ml=MatchLife();TrainingScan(db);
            if(world.managerStatus=="employed"){
                EnsureSquadLists(db);
                if(WindowOpen){
                    int left=CloseDayOfWindow-life.day;
                    if(left==RegistrationWarningDays||left==1||IsDeadlineDay&&DeadlineHourNow==DeadlineOpeningHour)
                        foreach(var key in RegistrationKeys(db)){var check=CheckManagedRegistration(db,key);var l=ListFor(key);int outside=db.Squad(club).Count(p=>!l.players.Contains(p.id)&&!l.exempt.Contains(p.id));
                            if(!check.valid||outside>0)Mail("Secrétariat","Inscriptions · "+check.label,left<=0?"Dernier jour pour modifier la liste.":"Clôture dans "+left+" jour(s). "+(check.valid?outside+" joueur(s) non inscrit(s) ne pourront pas jouer cette compétition.":string.Join(" ",check.issues)),null,"registration");}
                }else if(ml.windowWasOpen)FinalizeRegistration(db);
            }
            ml.windowWasOpen=WindowOpen;RefreshRegistrationFocus(db);
        }
        // Cloture : le secretariat repare une liste invalide et complete les places libres avec les meilleurs joueurs.
        void FinalizeRegistration(Database db)
        {
            foreach(var key in RegistrationKeys(db)){
                var l=ListFor(key);if(l==null)continue;int before=l.players.Count;var rule=RegistrationRule(db,key);
                var repaired=AutoSelect(db,club,rule,l.players);bool changed=repaired.Count!=before||repaired.Except(l.players).Any();
                l.players=repaired;l.lockedDay=life.day;
                if(changed)Mail("Secrétariat","Liste close · "+rule.label,"Le secrétariat a complété ou corrigé votre liste avant la clôture ("+repaired.Count+" joueurs inscrits).",null,"registration");
            }
            EnsureSquadLists(db);
        }
        public void RegistrationDayForTests(Database db)=>RegistrationDay(db);
    }
}
