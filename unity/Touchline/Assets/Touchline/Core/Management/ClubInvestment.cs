using System;
using System.Linq;

namespace Touchline.Core
{
    // Effets réels du staff (analyste vidéo) et des infrastructures (centre d'entraînement, stade) : préparation du prochain adversaire,
    // progression accélérée, places du stade. Étend StaffDepth/ManagementTraining sans dupliquer leurs règles.
    public partial class Career
    {
        public const float TrainingGrowthPerLevel=.06f;      // progression quotidienne : +6 % par niveau du centre d'entraînement au-dessus de 1
        public const float StadiumSeatsPerLevel=.04f;        // places : +4 % de la capacité de base par niveau (même coefficient que la billetterie)
        public const float OpponentPrepMaxBonus=.5f;         // gain de familiarité d'une séance de préparation du match : +50 % au plus (analyste niveau 20)
        public const int OpponentPrepWindowDays=3;           // la préparation de l'adversaire ne compte que dans les 3 jours avant le match
        public const int AnalystDepthSkillMid=10,AnalystDepthSkillHigh=16;   // compétence d'analyste (1-20) donnant un 3e puis un 4e joueur dangereux au rapport

        public float TrainingFacilityGrowth()=>life==null?1:1+(Math.Max(1,Level("training"))-1)*TrainingGrowthPerLevel;
        public static int SeatsAtLevel(int baseCapacity,int level)=>(int)(baseCapacity*(1+level*StadiumSeatsPerLevel));
        public int StadiumSeats()=>world==null?0:SeatsAtLevel(world.capacity,Level("stadium"));
        public int StadiumSeatsNextLevel()=>world==null?0:SeatsAtLevel(world.capacity,Math.Min(5,Level("stadium")+1));
        // Rapport d'adversaire : nombre de joueurs dangereux identifiés (2 sans analyste).
        public int OpponentReportDepth(){int skill=StaffSkill(StaffRoles.Analyst);return skill>=AnalystDepthSkillHigh?4:skill>=AnalystDepthSkillMid?3:2;}
        // Multiplicateur du gain de familiarité d'une séance « préparation du match », seulement si un match approche et qu'un analyste travaille.
        public float OpponentPrepFactor()
        {
            if(life==null||TodaySlot().session!=TrainingSessions.MatchPrep)return 1;
            int days=(NextFixture()?.day??life.nextFixture)-life.day;if(days<0||days>OpponentPrepWindowDays)return 1;
            return 1+Math.Min(20,StaffSkill(StaffRoles.Analyst))/20f*OpponentPrepMaxBonus;
        }
    }
}
