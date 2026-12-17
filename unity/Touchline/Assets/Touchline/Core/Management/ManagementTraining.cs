using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Entraînement planifié : séances de la semaine, effets quotidiens, progression par catégorie d'attributs, historique.
    public partial class Career
    {
        public ManagementState management;
        public const int SnapshotDays=30,MaxProgressPoints=36,TrendWindowDays=180;
        public ManagementState EnsureManagement()
        {
            management??=new ManagementState();var m=management;
            m.week??=new List<TrainingSlot>();m.progress??=new List<PlayerProgress>();
            if(m.week.Count!=TrainingSessions.DaysPerWeek)m.week=TrainingSessions.DefaultWeek();
            if(m.seed==0&&life!=null)m.seed=unchecked(life.seed*2246822519u+3266489917u)|1u;
            return m;
        }
        public bool TrainingScheduleOn=>management?.scheduleOn==true;
        public void SetTrainingSchedule(bool on){OffPitch();EnsureManagement().scheduleOn=on;}
        // Jour de semaine d'un jour de simulation : 0 = lundi ... 6 = dimanche.
        public static int WeekdayOf(int day)=>((int)Epoch.AddDays(day).DayOfWeek+6)%7;
        public TrainingSlot TrainingSlotOfWeekday(int weekday)=>EnsureManagement().week[((weekday%7)+7)%7];
        public void SetTrainingSlot(int weekday,string session,int intensity)
        {
            OffPitch();if(Array.IndexOf(TrainingSessions.All,session)<0)throw new ArgumentException("Séance inconnue.");
            if(intensity<0||intensity>2)throw new ArgumentException("Intensité de 0 à 2.");
            var slot=TrainingSlotOfWeekday(weekday);slot.session=session;slot.intensity=intensity;
        }
        public TrainingSlot TodaySlot()=>TrainingSlotOfWeekday(WeekdayOf(life.day));
        // Effet de la journée sur la condition et le risque : séance planifiée, sinon thème collectif historique (inchangé).
        public SessionEffect ScheduledEffect(){var s=TodaySlot();return TrainingSessions.Get(s.session,s.intensity);}
        // Séance servant à la progression d'attributs, même sans planning (thème collectif -> séance).
        SessionEffect ProgressionEffect()
        {
            if(TrainingScheduleOn)return ScheduledEffect();
            switch(TrainingFocus){case "tactical":return TrainingSessions.Get(TrainingSessions.Tactical,1);case "physical":return TrainingSessions.Get(TrainingSessions.Physical,1);
                case "setpieces":return TrainingSessions.Get(TrainingSessions.SetPieces,1);case "recovery":return TrainingSessions.Get(TrainingSessions.Recovery,1);
                default:return TrainingSessions.Get(TrainingSessions.Technical,0);}
        }
        float GrowthSessionFactor()=>TrainingScheduleOn?ScheduledEffect().growth:1;
        public PlayerProgress ProgressOf(string player)
        {
            var m=EnsureManagement();var e=m.progress.FirstOrDefault(x=>x.player==player);
            if(e==null){e=new PlayerProgress{player=player};m.progress.Add(e);}
            e.points??=new List<ProgressPoint>();return e;
        }
        void Accrue(PlayerProgress e,string category,float amount)
        {
            switch(category){case "physical":e.physical+=amount;break;case "technical":e.technical+=amount;break;case "mental":e.mental+=amount;break;case "defending":e.defending+=amount;break;case "setpieces":e.setpieces+=amount;break;case "goalkeeping":e.goalkeeping+=amount;break;}
        }
        // Appelé chaque jour de travail (AdvanceDay) : progression par catégorie selon séance, coach, âge, potentiel, forme.
        void DepthDay(Database db)
        {
            if(life==null||world==null||world.managerStatus!="employed")return;
            EnsureManagement();var eff=ProgressionEffect();bool resting=life.training=="rest";
            foreach(var person in life.players){
                var data=db.Find(person.id);if(data==null||data.team!=club)continue;
                if(resting||Injury(person.id)!=null||person.restUntil>life.day||person.fitness<TrainingSessions.MinFitnessToLearn)continue;
                float room=data.rating<data.potential?1:.3f,factor=TrainingSessions.AgeFactor(data.age)*room*TrainingFacilityGrowth()*(.7f+person.morale/300f)*eff.growth;
                var e=ProgressOf(person.id);
                string main=eff.category=="technical"&&data.Goalkeeper?"goalkeeping":eff.category;
                if(!string.IsNullOrEmpty(main))Accrue(e,main,TrainingSessions.CategoryRatePerDay*eff.categoryRate*CoachQuality(main)*factor);
                string individual=TrainingSessions.CategoryOfIndividual(IndividualTrainingOf(person.id));
                if(individual!="")Accrue(e,individual,TrainingSessions.CategoryRatePerDay*TrainingSessions.IndividualRate*CoachQuality(individual)*factor);
            }
            if(life.day-management.lastSnapshotDay>=SnapshotDays){management.lastSnapshotDay=life.day;foreach(var person in life.players){var data=db.Find(person.id);if(data!=null&&data.team==club)RecordProgress(data);}}
        }
        public static float CategoryAverage(PlayerData p,string category)
        {
            if(p?.attributes==null||!TrainingSessions.CategoryAttributes.TryGetValue(category,out var keys))return p?.rating??0;
            float sum=0;int n=0;foreach(var k in keys){foreach(var a in p.attributes)if(a.key==k){sum+=a.value;n++;break;}}
            return n==0?p.rating:sum/n;
        }
        void RecordProgress(PlayerData data)
        {
            var e=ProgressOf(data.id);
            if(e.points.Count>0&&e.points[e.points.Count-1].day==life.day)return;
            e.points.Add(new ProgressPoint{day=life.day,rating=data.rating,physical=CategoryAverage(data,"physical"),technical=CategoryAverage(data,"technical"),mental=CategoryAverage(data,"mental"),defending=CategoryAverage(data,"defending"),goalkeeping=CategoryAverage(data,"goalkeeping")});
            while(e.points.Count>MaxProgressPoints)e.points.RemoveAt(0);
        }
        // Évolution d'une catégorie (ou "rating") sur la fenêtre : valeur actuelle moins le plus ancien point dans la fenêtre.
        public float ProgressDelta(Database db,string player,string category,int window=TrendWindowDays)
        {
            var data=db.Find(player);var e=management?.progress?.FirstOrDefault(x=>x.player==player);if(data==null||e==null||e.points.Count==0)return 0;
            var old=e.points.FirstOrDefault(p=>life.day-p.day<=window)??e.points[e.points.Count-1];
            float now=category=="rating"?data.rating:CategoryAverage(data,category);
            float before=category switch{"rating"=>old.rating,"physical"=>old.physical,"technical"=>old.technical,"mental"=>old.mental,"defending"=>old.defending,"goalkeeping"=>old.goalkeeping,_=>now};
            return now-before;
        }
        public static string TrendSymbol(float delta)=>delta>=.5f?"+":delta<=-.5f?"-":"=";
        // Fin de saison : points d'attributs gagnés pendant l'année, bornés ; réinitialise les compteurs.
        public void ApplyAnnualProgress(Database db)
        {
            if(management?.progress==null)return;
            foreach(var e in management.progress){
                var data=db.Find(e.player);if(data==null||data.team!=club||data.attributes==null){e.physical=e.technical=e.mental=e.defending=e.setpieces=e.goalkeeping=0;continue;}
                float room=data.rating<data.potential?1:.3f;
                void Apply(string category,ref float points){float gain=Math.Min(TrainingSessions.MaxAnnualCategoryGain,points)*room;points=0;if(gain<=.01f)return;
                    foreach(var a in data.attributes)if(Array.IndexOf(TrainingSessions.CategoryAttributes[category],a.key)>=0)a.value=Math.Min(99,a.value+gain);}
                Apply("physical",ref e.physical);Apply("technical",ref e.technical);Apply("mental",ref e.mental);Apply("defending",ref e.defending);Apply("setpieces",ref e.setpieces);Apply("goalkeeping",ref e.goalkeeping);
                RecordProgress(data);
            }
        }
        // Charge hebdomadaire estimée (somme des effets) pour l'écran du planning.
        public float WeekFitnessBalance(){var m=EnsureManagement();return m.week.Sum(s=>TrainingSessions.Get(s.session,s.intensity).fitness);}
        public float WeekInjuryFactor(){var m=EnsureManagement();return m.week.Average(s=>TrainingSessions.Get(s.session,s.intensity).injury);}
    }
}
