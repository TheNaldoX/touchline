using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Centre de formation, 2e couche : réputation, aperçu de la promotion annuelle (« génération dorée »), clubs affiliés,
    // quota de formés au club, plans de développement, tuteurs, rapports de prêt mensuels, courbes de progression, log clés.
    // S'ajoute à ReserveTeams (U19/réserve), AcademyDevelopment (séances, mentors) et YouthTrials (détection) sans les dupliquer.
    // Absent des anciennes sauvegardes : ClubDepthState.academy est alors une instance vide. Aucun tirage du générateur de carrière
    // (DepthUnit : tirage déterministe par clé) hormis dans CreateIntake, dont le nombre de tirages ne change pas.
    [Serializable] public class YouthClassPreview { public int year;public bool golden; }
    [Serializable] public class DevLoanReport { public string player,club,verdict;public int day,apps,minutes;public float rating; }
    [Serializable] public class YouthMoment { public string player,kind,text;public int day; }
    [Serializable] public class YouthProgressPoint { public string player;public int day;public float level,potential; }
    [Serializable] public class YouthAcademyState
    {
        public float rep;public int repYear=-1;   // repYear<0 : réputation pas encore initialisée
        public bool Started=>repYear>=0;public bool JewelAwarded=>log.Any(m=>m.kind==YouthMoments.Jewel);
        public List<YouthClassPreview> cls=new List<YouthClassPreview>();
        public List<string> plans=new List<string>();   // « joueur|poste|attribut » : seulement les jeunes qui ont un plan (rien de plus dans YouthPath)
        public List<string> affil=new List<string>();
        public List<DevLoanReport> loans=new List<DevLoanReport>();
        public List<YouthMoment> log=new List<YouthMoment>();
        public List<YouthProgressPoint> hist=new List<YouthProgressPoint>();
        public int snap=-1;
        public void Normalize()
        {
            cls??=new List<YouthClassPreview>();plans??=new List<string>();affil??=new List<string>();loans??=new List<DevLoanReport>();log??=new List<YouthMoment>();hist??=new List<YouthProgressPoint>();
        }
    }
    public static class YouthMoments
    {
        public const string Debut="debut",FirstGoal="goal",ProContract="contract",CallUp="callup",Jewel="jewel";
        public static string Label(string kind)=>kind==Debut?"Premier match pro":kind==FirstGoal?"Premier but":kind==ProContract?"Contrat professionnel":kind==CallUp?"Sélection jeunes":kind==Jewel?"Joyau de l’académie":kind;
    }
    public partial class Career
    {
        public const float AcademyRepBase=20,AcademyRepPerLevel=5,AcademyRepPerGraduate=2.5f,AcademyRepJewel=5,AcademyRepMax=100,AcademyRepDrift=.35f; // réputation 0-100 : socle, par niveau d'installation, par formé en équipe première, joyau, plafond, part de l'écart comblée chaque année
        public const int GraduateMinRating=60,JewelMinRating=78,JewelMaxAge=21;      // un « formé » en équipe première vaut ≥60 ; joyau : formé au club, ≥78, ≤21 ans
        public const float RepPotentialPerPoint=.12f;                                // points de potentiel d'intake par point de réputation au-dessus de 50
        public const int RepIntakeCountThreshold=70,RepIntakeCountBonus=2,AffiliateIntakeBonus=2,AffiliateMax=3,HomegrownTarget=4;  // seuil de réputation d'un renfort, jeunes en plus, clubs affiliés au plus, quota de formés visé
        public const long AffiliateAnnualFee=60000;                                  // € par club affilié et par an
        public const float GoldenPotential=82,GoldenAverageTop3=77;                  // génération dorée : deux potentiels ≥82 ou moyenne des trois meilleurs ≥77
        public const int ProgressSnapshotDays=28,ProgressHistoryKept=24,LoanReportsKept=60,MomentsKept=80,ClassesKept=10;
        public const float CallUpChance=.06f;                                        // chance mensuelle de convocation d'un U19 du top de l'académie
        public const float TutorBonusBase=.04f,TutorBonusMax=.16f,PlanAttributeShare=1.5f,YouthCoachStaffBonus=.012f; // bonus de tuteur, plafond, part de gain d'un attribut visé, bonus par point de compétence d'un entraîneur des jeunes

        public YouthAcademyState Academy(){var d=Depth();d.academy??=new YouthAcademyState();d.academy.Normalize();return d.academy;}

        // ---- réputation et formés au club ----
        public bool IsClubTrained(PlayerData p)
        {
            if(p==null||club==null)return false;
            return p.id.StartsWith("gen-"+club+"-",StringComparison.Ordinal)||p.id.StartsWith("gen-trial-"+club+"-",StringComparison.Ordinal)||p.id.StartsWith("gen-trial-"+club,StringComparison.Ordinal);
        }
        public List<PlayerData> ClubTrainedPros(Database db)=>db.Squad(club).Where(IsClubTrained).ToList();
        public float AcademyReputationTarget(Database db)
        {
            int graduates=ClubTrainedPros(db).Count(p=>p.rating+p.development>=GraduateMinRating);
            return Mathx.Clamp(AcademyRepBase+Level("academy")*AcademyRepPerLevel+graduates*AcademyRepPerGraduate+(Academy().JewelAwarded?AcademyRepJewel:0),0,AcademyRepMax);
        }
        public float AcademyReputation(Database db)
        {
            var a=Academy();if(!a.Started){a.rep=AcademyReputationTarget(db);a.repYear=world.year;}return a.rep;
        }
        public static string ReputationLabel(float r)=>r>=85?"Référence mondiale":r>=70?"Très réputé":r>=55?"Reconnu":r>=40?"En progression":"Discret";
        public int AcademyIntakeCountBonus(){var a=Academy();return AffiliateCount()*AffiliateIntakeBonus+(a.Started&&a.rep>=RepIntakeCountThreshold?RepIntakeCountBonus:0);}
        public float AcademyIntakePotentialBonus(){var a=Academy();return a.Started?(a.rep-50)*RepPotentialPerPoint:0;}
        public int AffiliateCount()=>Academy().affil.Count;
        public int HomegrownInSquad(Database db)=>ClubTrainedPros(db).Count;

        // ---- clubs affiliés ----
        public string AffiliateIssue(Database db,string clubId)
        {
            var a=Academy();var c=db.clubs?.FirstOrDefault(x=>x.id==clubId);
            if(c==null||clubId==club)return "Club inconnu.";
            if(a.affil.Contains(clubId))return "Ce club est déjà affilié.";
            if(a.affil.Count>=AffiliateMax)return "Trois clubs affiliés au plus.";
            if(life.cash<AffiliateAnnualFee)return "La trésorerie ne couvre pas la cotisation annuelle.";
            return null;
        }
        public void AddAffiliate(Database db,string clubId)
        {
            OffPitch();string issue=AffiliateIssue(db,clubId);if(issue!=null)throw new InvalidOperationException(issue);
            Charge(AffiliateAnnualFee,"Club affilié · cotisation");Academy().affil.Add(clubId);
            Mail("Directeur du centre","Nouveau club affilié",db.clubs.First(x=>x.id==clubId).name+" nous transmet ses meilleurs jeunes. Prochaine promotion : "+AffiliateIntakeBonus+" jeunes en plus par club affilié. Cotisation annuelle : "+AffiliateAnnualFee.ToString("N0")+" €.",null,"academy");
        }
        public void RemoveAffiliate(string clubId){OffPitch();Academy().affil.Remove(clubId);}

        // ---- aperçu de la promotion ----
        public int NextIntakeDay()=>DayOf(new DateTime(world.year+1,7,1));
        public class IntakeForecast { public int day,count;public float potentialLow,potentialHigh; }
        public IntakeForecast IntakeForecastNow(Database db)
        {
            var coach=Staff("youth");int count=world.youth.Any(y=>db.Find(y.player)?.team=="academy-"+club)?5+Level("academy"):14+Level("academy");
            float rep=AcademyReputationTarget(db),bonus=(rep-50)*RepPotentialPerPoint;float baseline=Strength(db,club);
            float rating=Mathx.Clamp(baseline-35+7.5f,25,65);float spread=coach.wage>0?3+(20-coach.judging)*.5f:8;
            float mid=rating+12+11+Level("academy")+bonus;
            return new IntakeForecast{day=NextIntakeDay(),count=count+AffiliateCount()*AffiliateIntakeBonus+(rep>=RepIntakeCountThreshold?RepIntakeCountBonus:0),potentialLow=Mathx.Clamp(mid-spread-6,20,95),potentialHigh=Mathx.Clamp(mid+spread+6,20,95)};
        }
        // Appelé à la fin de CreateIntake : retient la promotion et rédige l'aperçu du directeur.
        void RecordYouthClass(Database db,int count)
        {
            var a=Academy();string prefix="gen-"+club+"-"+world.year+"-";
            var news=world.youth.Select(y=>db.Find(y.player)).Where(p=>p!=null&&p.id.StartsWith(prefix,StringComparison.Ordinal)).ToList();
            var coach=Staff("youth");
            if(news.Count==0){Mail("Directeur du centre","Nouvelle promotion",count+" jeunes ont rejoint le centre.",null,"academy");return;}
            var top=news.OrderByDescending(p=>p.potential).Take(3).ToList();
            bool golden=news.Count(p=>p.potential>=GoldenPotential)>=2||top.Count==3&&top.Average(p=>p.potential)>=GoldenAverageTop3;
            var seen=news.OrderByDescending(p=>AcademyEstimate(db,p.id,true)).First();
            var preview=new YouthClassPreview{year=world.year,golden=golden};
            a.cls.Add(preview);while(a.cls.Count>ClassesKept)a.cls.RemoveAt(0);
            Mail("Directeur du centre","Promotion "+world.year+" : "+news.Count+" jeunes"+(golden&&coach.wage>0&&coach.judging>=10?" · génération dorée":""),ClassNote(preview)+"",seen.id,"academy");
        }

        // Espoirs d'une promotion, du plus prometteur (selon l'estimation du directeur) au moins prometteur.
        public List<PlayerData> ClassProspects(Database db,YouthClassPreview c)=>world.youth.Select(y=>db.Find(y.player)).Where(p=>p!=null&&p.id.StartsWith("gen-"+club+"-"+c.year+"-",StringComparison.Ordinal)).OrderByDescending(p=>AcademyEstimate(db,p.id,true)).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
        // Avis du directeur : prudent si son jugement est limité (ne révèle pas une génération dorée qu'il ne peut pas voir).
        public string ClassNote(YouthClassPreview c)
        {
            var coach=Staff("youth");bool reliable=coach.wage>0&&coach.judging>=10;
            return c.golden?(reliable?"Le directeur du centre parle d’une génération dorée : plusieurs profils au potentiel rare.":"Plusieurs profils semblent prometteurs, mais l’évaluation du staff reste incertaine."):
                reliable?"Promotion solide, sans phénomène annoncé.":"Promotion à évaluer : le staff manque de recul.";
        }

        // ---- plan de développement et tuteur ----
        public static readonly string[] PlanAttributes={"","finishing","shortPassing","dribbling","sprintSpeed","stamina","strength","vision","interceptions","headingAccuracy"};
        public static string PlanAttributeLabel(string key)=>key switch{"finishing"=>"Finition","shortPassing"=>"Passes","dribbling"=>"Dribble","sprintSpeed"=>"Vitesse","stamina"=>"Endurance","strength"=>"Force","vision"=>"Vision","interceptions"=>"Interceptions","headingAccuracy"=>"Jeu de tête",_=>"Aucun"};
        public void SetYouthDevelopmentPlan(Database db,string id,string targetPosition,string attribute)
        {
            OffPitch();var y=RequireAcademyPath(db,id);if(db.Find(id).team!="academy-"+club)throw new InvalidOperationException("Le plan dépend désormais du groupe professionnel ou du club emprunteur.");
            if(!string.IsNullOrEmpty(attribute)&&!PlanAttributes.Contains(attribute))throw new ArgumentException("Attribut inconnu.");
            var plans=Academy().plans;plans.RemoveAll(x=>x.StartsWith(id+"|",StringComparison.Ordinal));if(!string.IsNullOrEmpty(targetPosition)||!string.IsNullOrEmpty(attribute))plans.Add(id+"|"+(targetPosition??"")+"|"+(attribute??""));
        }
        // Bonus de progression d'un tuteur : meilleur s'il est expérimenté, bien noté et de bon moral ; nul s'il est indisponible.
        public float TutorBonus(Database db,string youth)
        {
            var y=world.youth.FirstOrDefault(x=>x.player==youth);var m=y?.mentor==null?null:db.Find(y.mentor);if(m==null||m.unavailableDays>0||m.morale<45)return 0;
            return Mathx.Clamp(TutorBonusBase+Math.Max(0,m.age-26)*.006f+Math.Max(0,m.rating+m.development-70)*.003f+(m.morale-60)*.0006f,TutorBonusBase,TutorBonusMax);
        }
        public float YouthCoachFactor()
        {
            var c=Staff(StaffRoles.YouthCoach);return c.wage>0?1+Math.Max(0,c.coaching-8)*YouthCoachStaffBonus:1;
        }
        // Gain d'un attribut visé lors d'un palier de progression (gain de base × part supplémentaire).
        string[] PlanOf(YouthPath y){var row=y==null?null:Academy().plans.FirstOrDefault(x=>x.StartsWith(y.player+"|",StringComparison.Ordinal));return row==null?new[]{y?.player,"",""}:row.Split('|');}
        public string PlanPosition(YouthPath y)=>PlanOf(y)[1];
        public string PlanAttribute(YouthPath y)=>PlanOf(y)[2];
        void ApplyPlanAttribute(PlayerData p,YouthPath y,float step)
        {
            string key=PlanAttribute(y);if(key==""||p.attributes==null)return;
            var a=p.attributes.FirstOrDefault(x=>x.key==key);if(a!=null)a.value=Math.Min(99,a.value+step*(PlanAttributeShare-1));
        }

        // ---- quotidien ----
        void YouthAcademyDay(Database db)
        {
            if(world==null||life==null||world.managerStatus!="employed")return;var a=Academy();AcademyReputation(db);
            if(a.repYear!=world.year){
                a.repYear=world.year;float before=a.rep;a.rep=Mathx.Clamp(before+(AcademyReputationTarget(db)-before)*AcademyRepDrift,0,AcademyRepMax);
                ChargeAffiliates(a);
                if(Math.Abs(a.rep-before)>=1)Mail("Directeur du centre","Réputation du centre : "+ReputationLabel(a.rep),"Réputation "+before.ToString("0")+" → "+a.rep.ToString("0")+" / 100 selon les installations et les jeunes formés qui s’imposent chez les professionnels.",null,"academy");
            }
            YouthMomentsDay(db,a);
            if(a.snap<0)a.snap=life.day;   // premier point un mois après le début du suivi
            else if(life.day-a.snap>=ProgressSnapshotDays){a.snap=life.day;SnapshotProgress(db,a);CallUpDay(db,a);}
        }
        void ChargeAffiliates(YouthAcademyState a)
        {
            long fee=AffiliateAnnualFee*a.affil.Count;if(fee<=0)return;
            if(life.cash>=fee)Charge(fee,"Clubs affiliés · cotisations");else{a.affil.Clear();Mail("Directeur du centre","Affiliations rompues","La trésorerie ne couvre plus les cotisations : les accords avec les clubs partenaires sont suspendus.",null,"academy");}
        }
        void SnapshotProgress(Database db,YouthAcademyState a)
        {
            foreach(var y in AcademyPaths(db)){
                var p=db.Find(y.player);if(p==null)continue;float lvl=AcademyEstimate(db,p.id),pot=AcademyEstimate(db,p.id,true);if(lvl<=0)lvl=p.rating+p.development;if(pot<=0)pot=lvl;
                a.hist.Add(new YouthProgressPoint{player=p.id,day=life.day,level=lvl,potential=pot});
                int extra=a.hist.Count(h=>h.player==p.id)-ProgressHistoryKept;
                for(int i=0;i<a.hist.Count&&extra>0;i++)if(a.hist[i].player==p.id){a.hist.RemoveAt(i);i--;extra--;}
            }
        }
        public List<YouthProgressPoint> YouthProgressOf(string id)=>Academy().hist.Where(h=>h.player==id).OrderBy(h=>h.day).ToList();
        void AddMoment(Database db,YouthAcademyState a,string player,string kind,string text)
        {
            if(a.log.Any(m=>m.player==player&&m.kind==kind))return;
            a.log.Add(new YouthMoment{player=player,kind=kind,day=life.day,text=text});while(a.log.Count>MomentsKept)a.log.RemoveAt(0);
            Mail("Directeur du centre",YouthMoments.Label(kind)+" · "+db.Find(player)?.name,text,player,"academy");
        }
        void YouthMomentsDay(Database db,YouthAcademyState a)
        {
            foreach(var y in world.youth){
                var p=db.Find(y.player);if(p==null||!(p.team==club||p.team=="academy-"+club||y.group=="loan"))continue;
                if(y.group=="senior"&&p.team==club){
                    if(y.seniorMinutes>0)AddMoment(db,a,p.id,YouthMoments.Debut,p.name+" (" +p.age+" ans), formé au centre, a disputé son premier match professionnel.");
                    if(playerStats!=null&&playerStats.Any(l=>l.id==p.id&&l.goals>0))AddMoment(db,a,p.id,YouthMoments.FirstGoal,p.name+" a marqué son premier but en professionnel.");
                    if(IsClubTrained(p)&&p.age<=JewelMaxAge&&p.rating+p.development>=JewelMinRating&&!a.JewelAwarded){AddMoment(db,a,p.id,YouthMoments.Jewel,p.name+" ("+p.age+" ans) est le joyau de l’académie : formé au club, déjà "+(p.rating+p.development).ToString("0")+" de niveau.");AchievementSet(Achievements.AcademyJewel,1);}
                }
            }
        }
        // Moment : contrat professionnel (appelé par PromoteYouth).
        void YouthContractMoment(Database db,string id)
        {
            var a=Academy();var p=db.Find(id);if(p!=null)AddMoment(db,a,id,YouthMoments.ProContract,p.name+" signe son premier contrat professionnel avec "+db.clubs.FirstOrDefault(c=>c.id==club)?.name+".");
        }
        // Convocation en sélection de jeunes : tirage déterministe parmi les meilleurs U19 (simulation, sans match joué).
        void CallUpDay(Database db,YouthAcademyState a)
        {
            var pool=AcademyPaths(db).Select(y=>db.Find(y.player)).Where(p=>p!=null&&p.team=="academy-"+club&&p.age>=16&&p.age<=19).OrderByDescending(p=>p.rating+p.development).Take(Math.Max(1,AcademyPaths(db).Count()/6)).ToList();
            foreach(var p in pool)if(!a.log.Any(m=>m.player==p.id&&m.kind==YouthMoments.CallUp)&&DepthUnit("callup:"+p.id+":"+life.day)<CallUpChance)
                AddMoment(db,a,p.id,YouthMoments.CallUp,p.name+" est convoqué avec la sélection "+p.nationality+" des moins de "+Math.Min(21,Math.Max(17,p.age+1))+" ans (information simulée).");
        }

        // ---- prêts de développement suivis ----
        void RecordLoanReport(Database db,YouthPath path,Employment contract,PlayerData p)
        {
            var a=Academy();int apps=Math.Max(0,path.loanAppearances-contract.appearancesAtSigning);int minutes=path.trackedLoanMinutes;
            var last=a.loans.LastOrDefault(r=>r.player==p.id);int dApps=apps-(last?.apps??0),dMin=minutes-(last?.minutes??0);
            float rating=dMin<=0?0:Mathx.Clamp(6f+(p.rating+p.development-Strength(db,contract.club))*.02f+Math.Min(dMin,900)/900f*.5f+(DepthUnit("loanrep:"+p.id+":"+life.day)-.5f)*.8f,4.5f,8.5f);
            string verdict=dMin<=0?"Aucun temps de jeu ce mois-ci : envisager un rappel.":dMin<270?"Temps de jeu limité ("+dMin+" min). À surveiller.":rating>=6.8f?"Prêt réussi : titulaire et performant.":"Régulier mais discret. Poursuivre.";
            a.loans.Add(new DevLoanReport{player=p.id,club=contract.club,day=life.day,apps=apps,minutes=minutes,rating=rating,verdict=verdict});
            while(a.loans.Count>LoanReportsKept)a.loans.RemoveAt(0);
        }
        public List<DevLoanReport> LoanReportsOf(string id)=>Academy().loans.Where(r=>r.player==id).OrderBy(r=>r.day).ToList();

        // ---- suggestions de montée / descente (U19 ↔ réserve ↔ première) ----
        public class DepthSuggestion { public string player,from,to,reason; }
        public const int PromoteMinutesMargin=3,DemoteMaxMinutes=90;
        public const float PromoteMargin=4;   // points au-dessus de la médiane de l'équipe supérieure
        public List<DepthSuggestion> DepthSuggestions(Database db)
        {
            var list=new List<DepthSuggestion>();if(club==null||world==null)return list;
            var u19=DepthSquad(db,DepthTeams.U19);var res=DepthSquad(db,DepthTeams.Reserve);
            float resMedian=res.Count==0?0:res.Select(p=>p.rating+p.development).OrderBy(x=>x).ElementAt(res.Count/2);
            foreach(var p in u19.Where(p=>p.age>=17).OrderByDescending(p=>p.rating+p.development).Take(3))
                if(res.Count>0&&p.rating+p.development>=resMedian+PromoteMargin&&DepthMoveIssue(db,p.id,DepthTeams.Reserve)==null)list.Add(new DepthSuggestion{player=p.id,from=DepthTeams.U19,to=DepthTeams.Reserve,reason="Niveau supérieur à la médiane de la réserve ("+resMedian.ToString("0")+")."});
            foreach(var p in res.Where(p=>p.age<=18&&p.rating+p.development<resMedian-PromoteMargin).Take(2))
                if(DepthMoveIssue(db,p.id,DepthTeams.U19)==null)list.Add(new DepthSuggestion{player=p.id,from=DepthTeams.Reserve,to=DepthTeams.U19,reason="Trop tendre pour la réserve : retrouver du temps de jeu en U19."});
            foreach(var p in DepthSquad(db,DepthTeams.First).Where(p=>p.age<=21&&DepthMinutes(p.id)==0&&(world.youth.FirstOrDefault(y=>y.player==p.id)?.seniorMinutes??0)<DemoteMaxMinutes).Take(2))
                if(DepthMoveIssue(db,p.id,DepthTeams.Reserve)==null)list.Add(new DepthSuggestion{player=p.id,from=DepthTeams.First,to=DepthTeams.Reserve,reason="Peu de minutes en équipe première : jouer en réserve pour progresser."});
            return list;
        }
        public void ApplyDepthSuggestion(Database db,DepthSuggestion s)=>MoveToDepthTeam(db,s.player,s.to);

        // ---- lectures pour l'interface ----
        public float FirstTeamStrength(Database db)=>Strength(db,club);
        public List<PlayerData> TopProspects(Database db,int n)=>AcademyPaths(db).Select(y=>db.Find(y.player)).Where(p=>p!=null&&p.team=="academy-"+club).OrderByDescending(p=>AcademyEstimate(db,p.id,true)).ThenBy(p=>p.id,StringComparer.Ordinal).Take(n).ToList();
        public List<PlayerData> LoanedYouth(Database db)=>AcademyPaths(db).Where(y=>y.group=="loan").Select(y=>db.Find(y.player)).Where(p=>p!=null).ToList();
        public List<PlayerData> TutoredYouth(Database db,string mentor)=>world.youth.Where(y=>y.mentor==mentor).Select(y=>db.Find(y.player)).Where(p=>p!=null&&p.team=="academy-"+club).ToList();
        public List<PlayerData> PotentialTutors(Database db)=>db.Squad(club).Where(m=>m.age>=26).OrderByDescending(m=>m.rating+m.development).ToList();
    }
}
