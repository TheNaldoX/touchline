using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Effet d'une séance sur une journée : condition, risque de blessure, progression, familiarité tactique.
    public struct SessionEffect
    {
        public float fitness;        // points de condition par jour, ajoutés à la récupération de base
        public float injury;         // multiplicateur du risque de blessure
        public float growth;         // multiplicateur de la progression quotidienne
        public float familiarity;    // gain de familiarité de la formation (points par jour)
        public float conditioning;   // variation de la préparation physique collective
        public float setPieces;      // gain de coups arrêtés
        public string category;      // catégorie d'attributs travaillée ("" = aucune)
        public float categoryRate;   // points d'attribut par jour (avant coach, âge et potentiel)
    }

    public static class TrainingSessions
    {
        public const string Physical="physical",Technical="technical",Tactical="tactical",SetPieces="setpieces",Recovery="recovery",MatchPrep="matchprep",Rest="rest",Balanced="balanced";
        public static readonly string[] All={Technical,Physical,Tactical,SetPieces,MatchPrep,Recovery,Rest};
        public static readonly string[] Labels={"Technique","Physique","Tactique","Coups arrêtés","Préparation du match","Récupération","Repos"};
        public static string Label(string s){int i=Array.IndexOf(All,s);return i>=0?Labels[i]:"Équilibré";}
        public static readonly string[] IntensityLabels={"Légère","Normale","Forte"};
        // Intensité 0/1/2 : l'effet (bon comme mauvais) est multiplié.
        public static readonly float[] IntensityScale={.6f,1f,1.4f};
        public const float CategoryRatePerDay=.004f,MaxAnnualCategoryGain=1.5f;
        public const int DaysPerWeek=7;
        public const float MinFitnessToLearn=55,IndividualRate=.8f; // condition minimale pour progresser ; débit relatif du travail individuel

        // Compétence d'un coach (1-20) -> multiplicateur de qualité d'entraînement (0,8 à 1,25).
        public static float QualityFromSkill(int skill)=>.8f+Math.Max(0,Math.Min(20,skill))/20f*.45f;
        public static float Scale(int intensity)=>IntensityScale[Math.Max(0,Math.Min(2,intensity))];

        public static SessionEffect Get(string session,int intensity)
        {
            float m=Scale(intensity);
            switch(session){
                case Physical:return new SessionEffect{fitness=-.8f*m,injury=1+.35f*m,growth=1,familiarity=.4f,conditioning=1.2f*m,setPieces=0,category="physical",categoryRate=m};
                case Technical:return new SessionEffect{fitness=-.3f*m,injury=1+.12f*m,growth=1,familiarity=.8f,conditioning=0,category="technical",categoryRate=m};
                case Tactical:return new SessionEffect{fitness=-.2f*m,injury=1+.05f*m,growth=1,familiarity=2.5f*m,conditioning=0,category="mental",categoryRate=.8f*m};
                case SetPieces:return new SessionEffect{fitness=-.1f*m,injury=1,growth=1,familiarity=.6f,setPieces=2f*m,category="setpieces",categoryRate=.6f*m};
                case MatchPrep:return new SessionEffect{fitness=.3f,injury=.9f,growth=.8f,familiarity=1.8f*m,setPieces=.8f,category="mental",categoryRate=.2f};
                case Recovery:return new SessionEffect{fitness=1.5f,injury=.6f,growth=.6f,familiarity=.3f,conditioning=-.4f,category=""};
                case Rest:return new SessionEffect{fitness=2.4f,injury=.3f,growth=0,familiarity=0,category=""};
                default:return new SessionEffect{fitness=0,injury=1,growth=1,familiarity=1,category="technical",categoryRate=.5f};
            }
        }
        public static List<TrainingSlot> DefaultWeek()=>new List<TrainingSlot>{
            new TrainingSlot{session=Technical},new TrainingSlot{session=Tactical},new TrainingSlot{session=Physical},
            new TrainingSlot{session=SetPieces},new TrainingSlot{session=MatchPrep},new TrainingSlot{session=Recovery,intensity=0},new TrainingSlot{session=Rest,intensity=0}};

        // Catégories d'attributs : clés des attributs de joueur (voir Models.PlayerData.attributes).
        public static readonly Dictionary<string,string[]> CategoryAttributes=new Dictionary<string,string[]>{
            {"physical",new[]{"stamina","sprintSpeed","acceleration","strength","jumping","agility","balance"}},
            {"technical",new[]{"shortPassing","longPassing","dribbling","ballControl","crossing","finishing","shotPower","longShots","headingAccuracy","volleys"}},
            {"mental",new[]{"vision","composure","positioning","reactions","aggression"}},
            {"defending",new[]{"standingTackle","slidingTackle","interceptions"}},
            {"setpieces",new[]{"fkAccuracy","penalties","curve"}},
            {"goalkeeping",new[]{"gkDiving","gkHandling","gkReflexes","gkPositioning"}}};
        // Travail individuel -> catégorie d'attributs.
        public static string CategoryOfIndividual(string focus)=>focus switch{"finishing"=>"technical","passing"=>"technical","defending"=>"defending","physical"=>"physical","aerial"=>"physical",_=>""};
        // Coefficient d'âge : un jeune apprend vite, un joueur de plus de 30 ans entretient.
        public static float AgeFactor(int age)=>age<=21?1.3f:age<=26?1f:age<=30?.5f:.2f;
    }
}
