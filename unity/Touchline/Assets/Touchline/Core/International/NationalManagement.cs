using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Selections nationales, partie manager : offres et candidatures, liste de 23, matchs (moteur ou simulation), attentes de la federation, licenciement.
    public partial class Career
    {
        public const float FederationTrustPerResult=12f;   // points de confiance par (resultat - resultat attendu d'apres l'Elo)
        public const float FederationDismissalThreshold=20f;
        public const int FederationGraceDays=60,JobOfferDays=21,JobApplicationDays=7,JobCooldownAfterSackDays=90,MinNationalSquad=14,NationalAutoDefenders=7,NationalAutoMidfielders=7,NationalAutoForwards=6;
        public const float JobOfferChance=.4f,SackedReputationLoss=3f;
        public const int QualifyTrustGain=10,MustQualifyPenalty=40,ShouldQualifyPenalty=25,OtherQualifyPenalty=10,TournamentStagePoints=12;   // confiance de la federation

        public bool ManagesNation=>world?.national!=null&&world.national.managed.Length>0;
        public string ManagedNation=>world?.national?.managed??"";
        public NationalFixture PendingNationalFixture()=>ManagesNation?world.national.fixtures.Where(f=>!f.played&&f.day<=life.day&&(f.home==world.national.managed||f.away==world.national.managed)).OrderBy(f=>f.day).ThenBy(f=>f.id,StringComparer.Ordinal).FirstOrDefault():null;
        public NationalFixture NextNationalFixture()=>ManagesNation?world.national.fixtures.Where(f=>!f.played&&(f.home==world.national.managed||f.away==world.national.managed)).OrderBy(f=>f.day).ThenBy(f=>f.id,StringComparer.Ordinal).FirstOrDefault():null;
        public bool NationalMatchBlocking()=>PendingNationalFixture()!=null;
        public NationalState NationalStateView=>Nat;

        // ---- exigences de la federation ----
        public int NationalRequirement(string nation)
        {
            int count=Math.Max(2,Nat.ratings.Count),rank=Math.Max(1,NationalRank(nation));
            return (int)Math.Round(25+(1-(rank-1f)/(count-1f))*65);
        }
        void UpdateNationalObjective(Database db)
        {
            var n=Nat;if(n.managed=="")return;string confed=NationConfederation(n.managed);int quota=TournamentKinds(world.year+1).Max(k=>QualifierQuota(k,confed));
            int rank=ConfedNations(confed).IndexOf(n.managed)+1;n.mustQualify=quota<=0||rank<=0?0:rank<=quota*.6f?2:rank<=quota*1.3f?1:0;
            int world_=NationalRank(n.managed);n.expectedStage=world_<=3?4:world_<=8?3:world_<=20?2:1;
        }
        public string NationalObjectiveText()
        {
            var n=Nat;if(n.managed=="")return "";
            string qualify=n.mustQualify==2?"Qualification exigée : la fédération ne tolérerait pas un échec.":n.mustQualify==1?"Qualification attendue.":"Qualification non exigée : progression et résultats honorables.";
            return qualify+" Objectif en phase finale : "+StageLabel(n.expectedStage).ToLowerInvariant()+".";
        }
        void ReviewQualification(Database db,NationalCompetition c)
        {
            var n=Nat;bool ok=c.qualified.Contains(n.managed);
            n.federationTrust=Mathx.Clamp(n.federationTrust+(ok?QualifyTrustGain:-(n.mustQualify==2?MustQualifyPenalty:n.mustQualify==1?ShouldQualifyPenalty:OtherQualifyPenalty)),0,100);
            Mail("Fédération",ok?NationLabel(n.managed)+" qualifiée pour "+TournamentLabel(c.kind)+" "+c.year:"Qualification manquée pour "+TournamentLabel(c.kind)+" "+c.year,
                ok?"La fédération salue la qualification. Confiance : "+n.federationTrust.ToString("0")+" %.":"Votre sélection ne participera pas à la phase finale. Confiance de la fédération : "+n.federationTrust.ToString("0")+" %"+(n.mustQualify==2?" (échec jugé inacceptable)":"")+".",null,"national");
            CheckFederationSack(db);
        }
        void ReviewTournament(Database db,NationalCompetition c)
        {
            var n=Nat;int stage=NationalStageReached(c,n.managed);int delta=(int)Mathx.Clamp((stage-n.expectedStage)*TournamentStagePoints,-30,30);
            n.federationTrust=Mathx.Clamp(n.federationTrust+delta,0,100);
            Mail("Fédération",TournamentLabel(c.kind)+" "+c.year+" : "+StageLabel(stage),"Objectif fixé : "+StageLabel(n.expectedStage).ToLowerInvariant()+". Résultat : "+StageLabel(stage).ToLowerInvariant()+". Confiance de la fédération : "+n.federationTrust.ToString("0")+" %.",null,"national");
            life.reputation=Mathx.Clamp(life.reputation+(stage-n.expectedStage)*.8f,0,100);
            CheckFederationSack(db);
        }
        void CheckFederationSack(Database db)
        {
            var n=Nat;if(n.managed==""||n.federationTrust>=FederationDismissalThreshold||life.day-n.appointedDay<FederationGraceDays)return;
            string nation=n.managed;n.managed="";n.squad.Clear();n.lineup.Clear();n.sackedDay=life.day;n.jobs.RemoveAll(j=>j.status=="open");life.reputation=Mathx.Clamp(life.reputation-SackedReputationLoss,0,100);
            AddNationalNews("La fédération met fin au contrat du sélectionneur de "+NationLabel(nation)+".");
            Mail("Fédération","Fin de votre mandat de sélectionneur","La fédération de "+NationLabel(nation)+" ne renouvelle pas sa confiance après des résultats en dessous des attentes. Votre mandat de sélectionneur prend fin immédiatement.",null,"national");
        }

        // ---- offres, candidatures, nomination ----
        void NationalManagementDay(Database db)
        {
            var n=Nat;
            foreach(var j in n.jobs.Where(j=>j.kind=="application"&&j.status=="pending"&&j.until<=life.day).ToArray()){
                float chance=Mathx.Clamp(.5f+(life.reputation-j.requirement)/40f,.05f,.95f);bool yes=NatRoll("app/"+j.nation+"/"+j.offered)<chance;
                j.status=yes?"open":"declined";j.until=life.day+JobOfferDays;
                Mail("Fédération",yes?"Candidature retenue : "+NationLabel(j.nation):"Candidature refusée : "+NationLabel(j.nation),yes?"La fédération vous propose le poste de sélectionneur. Vous avez trois semaines pour accepter depuis l’écran Sélection.":"La fédération a choisi un autre profil.",null,"national");
            }
            int month=life.day/30;if(month==n.lastReviewMonth)return;n.lastReviewMonth=month;
            foreach(var j in n.jobs.Where(j=>j.status=="open"&&j.until<life.day))j.status="expired";
            if(n.jobs.Count>20)n.jobs.RemoveRange(0,n.jobs.Count-20);
            if(n.managed!=""){CheckFederationSack(db);return;}
            if(life.day-n.sackedDay<JobCooldownAfterSackDays||n.jobs.Any(j=>j.status=="open"||j.status=="pending"))return;
            var candidates=NationalRanking().Select(r=>r.nation).Where(x=>NationConfederation(x)!=""&&life.reputation>=NationalRequirement(x)-5&&life.reputation<=NationalRequirement(x)+25).OrderByDescending(NationalRequirement).Take(5).ToList();
            if(candidates.Count==0||NatRoll("job/"+month)>=JobOfferChance)return;
            string nation=candidates[(int)(NatRoll("jobpick/"+month)*candidates.Count)];
            n.jobs.Add(new NationalJob{nation=nation,kind="offer",offered=life.day,until=life.day+JobOfferDays,requirement=NationalRequirement(nation),reason="Réputation "+life.reputation.ToString("0")+" : la fédération cherche un sélectionneur."});
            Mail("Fédération","Offre de la sélection de "+NationLabel(nation),"La fédération vous propose le poste de sélectionneur ("+NationalRank(nation)+"e au classement mondial). Réponse attendue dans trois semaines depuis l’écran Sélection. Vous pouvez la cumuler avec votre club.",null,"national");
        }
        public void ApplyForNationalJob(Database db,string nation)
        {
            var n=Nat;if(RatingOf(nation)==null||NationConfederation(nation)=="")throw new InvalidOperationException("Cette nation n’a pas de sélection à diriger.");
            if(n.managed!="")throw new InvalidOperationException("Vous dirigez déjà une sélection.");if(n.jobs.Any(j=>j.status=="pending"))throw new InvalidOperationException("Une candidature est déjà en cours.");
            if(life.day-n.sackedDay<JobCooldownAfterSackDays)throw new InvalidOperationException("La fédération attend avant de recevoir de nouvelles candidatures.");
            int requirement=NationalRequirement(nation);if(life.reputation<requirement-15)throw new InvalidOperationException("Votre réputation ("+life.reputation.ToString("0")+") est trop basse pour ce poste (environ "+requirement+" attendus).");
            n.jobs.Add(new NationalJob{nation=nation,kind="application",status="pending",offered=life.day,until=life.day+JobApplicationDays,requirement=requirement});
            Mail("Secrétariat sportif","Candidature envoyée : "+NationLabel(nation),"La fédération répondra sous une semaine.",null,"national");
        }
        public void AcceptNationalJob(Database db,string nation)
        {
            var n=Nat;if(n.managed!="")throw new InvalidOperationException("Vous dirigez déjà une sélection.");
            var job=n.jobs.LastOrDefault(j=>j.nation==nation&&j.status=="open"&&j.until>=life.day)??throw new InvalidOperationException("Cette offre n’est plus ouverte.");
            job.status="accepted";AppointNationalManager(db,nation);
        }
        public void AppointNationalManager(Database db,string nation)
        {
            var n=Nat;if(RatingOf(nation)==null)throw new InvalidOperationException("Nation inconnue.");
            SetTacticContext(false);n.managed=nation;n.tactic=tactic.Copy();n.alone=world.managerStatus!="employed";n.appointedDay=life.day;n.federationTrust=60;n.squad.Clear();n.lineup.Clear();
            UpdateNationalObjective(db);FillManagedFriendlies(db);AddNationalNews("Vous êtes nommé sélectionneur de "+NationLabel(nation)+".");
            Mail("Fédération","Bienvenue, sélectionneur de "+NationLabel(nation),"Classement mondial : "+NationalRank(nation)+"e. "+NationalObjectiveText()+" Composez votre liste de 23 depuis l’écran Sélection avant chaque fenêtre internationale.",null,"national");
        }
        public void ResignNationalJob()
        {
            var n=Nat;if(n.managed=="")return;string nation=n.managed;n.managed="";n.squad.Clear();n.lineup.Clear();n.sackedDay=life.day-JobCooldownAfterSackDays;
            Mail("Fédération","Démission acceptée","Vous quittez la sélection de "+NationLabel(nation)+".",null,"national");
        }
        void FillManagedFriendlies(Database db)
        {
            var n=Nat;if(n.managed=="")return;
            foreach(int d in NationalMatchdays(world.year).Where(d=>d>life.day)){
                if(n.fixtures.Any(f=>f.day==d&&(f.home==n.managed||f.away==n.managed)))continue;
                var busy=new HashSet<string>(n.fixtures.Where(f=>f.day==d).SelectMany(f=>new[]{f.home,f.away}));float own=Elo(n.managed);
                var opponent=n.ratings.Where(r=>r.nation!=n.managed&&!busy.Contains(r.nation)).OrderBy(r=>Math.Abs(r.elo-own+(NatRoll("mf/"+d+"/"+r.nation)-.5f)*200f)).ThenBy(r=>r.nation,StringComparer.Ordinal).FirstOrDefault();
                if(opponent==null)continue;bool home=NatRoll("mfh/"+d)<.5f;AddNational("FR",null,home?n.managed:opponent.nation,home?opponent.nation:n.managed,d,0,false,false);
            }
        }

        // ---- liste de 23 et onze de depart ----
        HashSet<string> InjuredIds()
        {
            var set=new HashSet<string>(AiDepth().injuries.Select(i=>i.player));
            if(life?.players!=null)foreach(var p in life.players)if(Injury(p.id)!=null)set.Add(p.id);return set;
        }
        List<string> AutoPickNationalSquad(Database db,string nation)
        {
            var injured=InjuredIds();var pool=NationPool(db,nation).Where(p=>!injured.Contains(p.id)).ToList();var picked=new List<PlayerData>();
            picked.AddRange(pool.Where(p=>p.Goalkeeper).Take(3));
            void Take(string group,int count)=>picked.AddRange(pool.Where(p=>!p.Goalkeeper&&!picked.Contains(p)&&PlayerStats.Group(p.position)==group).Take(count));
            Take("DF",NationalAutoDefenders);Take("MF",NationalAutoMidfielders);Take("FW",NationalAutoForwards);
            picked.AddRange(pool.Where(p=>!picked.Contains(p)).Take(NationalSquadSize-picked.Count));
            return picked.Take(NationalSquadSize).Select(p=>p.id).ToList();
        }
        // Liste actuelle : les joueurs encore eligibles de la liste choisie, completee automatiquement si elle est trop courte.
        public List<string> NationalSquadIds(Database db)
        {
            var n=Nat;if(n.managed=="")return new List<string>();
            var valid=n.squad.Where(id=>{var p=db.Find(id);return p!=null&&NationOf(p.nationality)==n.managed&&p.team!="retired"&&!p.team.StartsWith("academy-");}).Distinct().Take(NationalSquadSize).ToList();
            if(valid.Count<MinNationalSquad){valid=AutoPickNationalSquad(db,n.managed);n.squad=valid.ToList();}else if(valid.Count!=n.squad.Count)n.squad=valid.ToList();
            return valid;
        }
        // Proposition de liste : rien n'est enregistré tant que le sélectionneur ne la valide pas.
        public List<string> SuggestNationalSquad(Database db)=>Nat.managed==""?new List<string>():AutoPickNationalSquad(db,Nat.managed);
        public void SetNationalSquad(Database db,IEnumerable<string> ids)
        {
            var n=Nat;if(n.managed=="")throw new InvalidOperationException("Vous ne dirigez aucune sélection.");var list=ids.Distinct().ToList();
            if(list.Count>NationalSquadSize)throw new InvalidOperationException("La liste compte "+NationalSquadSize+" joueurs au plus.");
            if(list.Count<MinNationalSquad)throw new InvalidOperationException("Retenez au moins "+MinNationalSquad+" joueurs.");
            foreach(var id in list){var p=db.Find(id);if(p==null||NationOf(p.nationality)!=n.managed||p.team=="retired"||p.team.StartsWith("academy-"))throw new InvalidOperationException("Joueur non éligible : "+(p?.name??id)+".");}
            if(!list.Any(id=>db.Find(id).Goalkeeper))throw new InvalidOperationException("Retenez au moins un gardien.");
            n.squad=list;n.lineup.Clear();
        }
        // Consignes de la sélection. L'écran Tactique édite `tactic` : en contexte « sélection », les deux jeux de consignes sont échangés (n.tacticSwapped) puis rétablis en quittant l'écran.
        public Tactic NationalTactic()=>Nat.tacticSwapped?tactic:Nat.tactic;
        public void SetTacticContext(bool national,Database db=null)
        {
            if(world==null)return;var n=Nat;if(national&&(n.managed==""||n.tactic==null))national=false;if(n.tacticSwapped==national)return;
            var other=n.tactic;n.tactic=tactic;tactic=other;n.tacticSwapped=national;
            if(db==null)return;
            // Le onze suit le contexte : le tableau Tactique affiche et modifie le onze de la sélection.
            if(national){n.clubLineup=lineup;try{lineup=NationalLineup(db);}catch(InvalidOperationException){lineup=n.clubLineup;n.clubLineup=null;n.tactic=tactic;tactic=other;n.tacticSwapped=false;}}
            else{if(lineup!=null&&lineup.Length==11&&n.managed!=""&&lineup.Distinct().Count()==11)n.lineup=lineup.ToList();if(n.clubLineup!=null)lineup=n.clubLineup;n.clubLineup=null;}
        }
        public bool InNationalContext=>Nat.tacticSwapped;
        public void SetNationalLineup(Database db,IEnumerable<string> ids)
        {
            var list=ids.ToList();var squad=NationalSquadIds(db);
            if(list.Count!=11||list.Distinct().Count()!=11||list.Any(id=>!squad.Contains(id)))throw new InvalidOperationException("Le onze doit compter onze joueurs distincts de votre liste.");
            Nat.lineup=list;
        }
        public string[] NationalLineup(Database db)
        {
            var n=Nat;var injured=InjuredIds();var available=NationalSquadIds(db).Where(id=>!injured.Contains(id)).Select(db.Find).ToList();
            if(n.lineup.Count==11&&n.lineup.All(id=>available.Any(p=>p.id==id)))return n.lineup.ToArray();
            if(available.Count<11)throw new InvalidOperationException("Moins de onze joueurs disponibles dans votre liste.");
            return SelectFrom(available,NationalTactic());
        }
        List<PlayerData> OpponentNationalSquad(Database db,string nation)
        {
            var injured=InjuredIds();return NationPool(db,nation).Where(p=>!injured.Contains(p.id)).Take(NationalSquadSize).ToList();
        }

        // ---- jouer ou simuler le match de sélection du jour ----
        public MatchSimulation PrepareNationalMatch(Database db,uint seed=731)
        {
            var n=Nat;var f=PendingNationalFixture()??throw new InvalidOperationException("Aucun match de sélection aujourd’hui.");
            string opponent=f.home==n.managed?f.away:f.home;var own=NationalLineup(db);n.lineup=own.ToList();var pool=OpponentNationalSquad(db,opponent);
            if(pool.Count<11)throw new InvalidOperationException("Effectif adverse insuffisant.");
            var sim=MatchSimulation.CreateNational(db,NationalTactic(),n.managed,own,opponent,pool,NationalSquadIds(db),seed);
            sim.State.professionalRules=true;sim.State.venueSide=f.neutral?-1:f.home==n.managed?0:1;return sim;
        }
        // Match de sélection joué dans l'arène 3D : l'état du match est porté par Career.match (comme un match de club) puis enregistré par RecordMatch.
        public MatchSimulation StartNationalArenaMatch(Database db,uint seed)
        {
            var sim=PrepareNationalMatch(db,seed);match=sim.State;life.recordedMatch=false;return sim;
        }
        public void RecordNationalMatch(Database db,MatchState state)
        {
            var f=PendingNationalFixture()??throw new InvalidOperationException("Aucun match de sélection à enregistrer.");
            if(state==null||!state.finished)throw new InvalidOperationException("Le match n’est pas terminé.");
            bool home=f.home==Nat.managed;CommitNational(f,state.score[home?0:1],state.score[home?1:0],true);
            Nat.lineup=state.actors.Where(a=>a.side==0).OrderBy(a=>a.slot).Select(a=>a.id).ToList();
            NoteNationalMatch(db,f,NationalLines(db,state,state.score[home?0:1],state.score[home?1:0]));
            foreach(var e in state.events.Where(e=>e.kind=="goal"&&e.side==0&&!string.IsNullOrEmpty(e.player))){var scorer=db.Find(e.player);if(scorer!=null){scorer.capGoals++;if(scorer.team==club)SavePlayer(scorer);}}   // buts en sélection (le côté 0 est toujours votre sélection)
            AfterManagedNational(db,f);
        }
        public void SimulateManagedNational(Database db)
        {
            var n=Nat;var f=PendingNationalFixture()??throw new InvalidOperationException("Aucun match de sélection aujourd’hui.");
            string opponent=f.home==n.managed?f.away:f.home;var own=NationalLineup(db).Select(db.Find).ToList();var other=OpponentNationalSquad(db,opponent).Take(11).ToList();
            float diff=(float)(own.Average(p=>p.rating+p.development)-other.Average(p=>p.rating+p.development))/22f+(f.neutral?0:(f.home==n.managed?.1f:-.1f));
            int ours=NatPoisson(Mathx.Clamp(1.3f+diff,.25f,3.4f),"m/"+f.id+"/o"),theirs=NatPoisson(Mathx.Clamp(1.1f-diff,.25f,3.1f),"m/"+f.id+"/t");
            bool home=f.home==n.managed;CommitNational(f,home?ours:theirs,home?theirs:ours,false);
            var squad=NationalSquadIds(db).Select(db.Find).Where(p=>p!=null).ToList();NoteNationalMatch(db,f,AiMatchStats.Estimate(squad,ours,theirs,0,"nat/"+f.id,MixedIdentity));AfterManagedNational(db,f);
        }
        public void PlayNationalMatch(Database db,bool engine,uint seed=731)
        {
            if(!engine){SimulateManagedNational(db);return;}
            var sim=PrepareNationalMatch(db,seed);sim.PlayToEnd();RecordNationalMatch(db,sim.State);
        }
        void AfterManagedNational(Database db,NationalFixture f)
        {
            string label=NationLabel(f.home)+" "+f.hg+"-"+f.ag+" "+NationLabel(f.away)+(f.penHome+f.penAway>0?" (tab "+f.penHome+"-"+f.penAway+")":"");
            Mail("Fédération","Sélection : "+label,(f.comp=="FR"?"Match amical":f.comp.StartsWith("Q")?"Qualifications":TournamentLabel(Nat.comps.FirstOrDefault(c=>c.id==f.comp)?.kind))+" · "+(f.viaEngine?"joué au moteur":"simulé")+". Confiance de la fédération : "+Nat.federationTrust.ToString("0")+" %.",null,"national");
            NationalProgress(db);CheckFederationSack(db);
        }
    }
}
