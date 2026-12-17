using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Succes a debloquer : liste fixe, progression chiffree, notification (courrier du club) au deblocage. L'etat est dans la carriere
    // (absent des anciennes sauvegardes : instance vide, tout repart de zero sans casser la lecture).
    [Serializable] public class AchievementProgress { public string id;public int value,unlockedDay=-1; public bool Unlocked=>unlockedDay>=0; }
    [Serializable] public class AchievementState
    {
        public List<AchievementProgress> items=new List<AchievementProgress>();
        public int streak,lastYear=-1;public string lastLeague;
    }
    public sealed class AchievementDef { public string id,name,description;public int target; }
    public static class Achievements
    {
        public const string FirstWin="first-win",Streak5="streak-5",Streak10="streak-10",CleanSheets="clean-10",Thrashing="thrashing",Matches100="matches-100",
            Signings="signings-10",Press="press-10",Title="league-title",Promotion="promotion",Europe="europe-champion",ChallengeWon="challenge-won",Goals200="goals-200",AcademyJewel="academy-jewel";
        public const int ThrashingMargin=5;   // ecart de buts d'une victoire « carton plein »
        public static readonly AchievementDef[] All={
            new AchievementDef{id=FirstWin,name="Premier succès",description="Gagner un match officiel.",target=1},
            new AchievementDef{id=Streak5,name="Série de cinq",description="Cinq victoires de suite.",target=5},
            new AchievementDef{id=Streak10,name="Invincible",description="Dix victoires de suite.",target=10},
            new AchievementDef{id=CleanSheets,name="Forteresse",description="Dix matchs sans encaisser de but.",target=10},
            new AchievementDef{id=Thrashing,name="Carton plein",description="Gagner avec "+ThrashingMargin+" buts d’écart.",target=1},
            new AchievementDef{id=Goals200,name="Deux cents buts",description="Marquer 200 buts avec le club.",target=200},
            new AchievementDef{id=Matches100,name="Cent matchs",description="Diriger cent matchs officiels.",target=100},
            new AchievementDef{id=Signings,name="Mercato actif",description="Signer dix joueurs.",target=10},
            new AchievementDef{id=Press,name="Bon client",description="Donner dix conférences de presse.",target=10},
            new AchievementDef{id=Promotion,name="Montée",description="Monter dans la division supérieure.",target=1},
            new AchievementDef{id=Title,name="Champion",description="Remporter le championnat.",target=1},
            new AchievementDef{id=Europe,name="Sur le toit de l’Europe",description="Remporter la Ligue des champions.",target=1},
            new AchievementDef{id=AcademyJewel,name="Joyau de l’académie",description="Voir un joueur formé au club s’imposer à moins de 22 ans avec "+Career.JewelMinRating+" de niveau.",target=1},
            new AchievementDef{id=ChallengeWon,name="Défi relevé",description="Réussir un défi.",target=1}};
        public static AchievementDef Find(string id)=>All.FirstOrDefault(a=>a.id==id);
    }

    public partial class Career
    {
        public AchievementState achievements;   // null ou vide pour une ancienne sauvegarde
        AchievementState Ach()=>achievements??=new AchievementState();
        public AchievementProgress AchievementOf(string id)
        {
            var a=Ach();var item=a.items.FirstOrDefault(x=>x.id==id);if(item==null){item=new AchievementProgress{id=id};a.items.Add(item);}return item;
        }
        public int AchievementsUnlocked=>Ach().items.Count(i=>i.Unlocked);
        void AchievementSet(string id,int value)
        {
            var def=Achievements.Find(id);if(def==null||life==null)return;var item=AchievementOf(id);if(item.Unlocked)return;
            item.value=Math.Min(def.target,Math.Max(item.value,value));
            if(item.value>=def.target){item.unlockedDay=life.day;Mail("Succès","Succès débloqué : "+def.name,def.description+" ("+AchievementsUnlocked+" / "+Achievements.All.Length+")",null,"achievement");}
        }
        void AchievementCount(string key)
        {
            string id=key=="signings"?Achievements.Signings:key=="press"?Achievements.Press:null;if(id==null)return;AchievementSet(id,AchievementOf(id).value+1);
        }
        public void AchievementsAfterMatchForTests(Fixture f)=>AchievementsAfterMatch(f);
        public void AchievementsDayForTests(Database db)=>AchievementsDay(db);
        // Apres un match officiel du club gere.
        void AchievementsAfterMatch(Fixture f)
        {
            if(f==null||f.league=="friendly"||world==null)return;bool home=f.home==club;int gf=home?f.hg:f.ag,ga=home?f.ag:f.hg;var a=Ach();
            AchievementSet(Achievements.Matches100,AchievementOf(Achievements.Matches100).value+1);
            AchievementSet(Achievements.Goals200,AchievementOf(Achievements.Goals200).value+gf);
            if(ga==0)AchievementSet(Achievements.CleanSheets,AchievementOf(Achievements.CleanSheets).value+1);
            if(gf>ga){
                a.streak++;AchievementSet(Achievements.FirstWin,1);
                // La serie en cours est la progression ; elle ne baisse jamais une fois atteinte (AchievementSet garde le maximum).
                AchievementSet(Achievements.Streak5,a.streak);AchievementSet(Achievements.Streak10,a.streak);
                if(gf-ga>=Achievements.ThrashingMargin)AchievementSet(Achievements.Thrashing,1);
            }else a.streak=0;
        }
        // Chaque jour : titres, montee, defi (verifies sur l'etat du monde, sans compteur a tenir).
        void AchievementsDay(Database db)
        {
            if(world==null||life==null||world.managerStatus!="employed")return;var a=Ach();
            var div=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club));
            if(a.lastYear<0){a.lastYear=world.year;a.lastLeague=div?.id;}
            else if(world.year>a.lastYear){
                if(div!=null&&a.lastLeague!=null&&div.id!=a.lastLeague&&(db.leagues?.FirstOrDefault(l=>l.id==div.id)?.tier??1)<(db.leagues?.FirstOrDefault(l=>l.id==a.lastLeague)?.tier??1))AchievementSet(Achievements.Promotion,1);
                a.lastYear=world.year;a.lastLeague=div?.id;
            }
            foreach(var h in world.honours.Where(h=>h.club==club)){
                if(h.competition=="ucl")AchievementSet(Achievements.Europe,1);
                else if(world.divisions.Any(d=>d.id==h.competition))AchievementSet(Achievements.Title,1);
            }
            if(challenge!=null&&challenge.status=="won")AchievementSet(Achievements.ChallengeWon,1);
        }
    }
}
