using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public sealed class MoodReason { public string key,label;public float value; }

    // Raisons du moral : temps de jeu, contrat, résultats de l'équipe, promesses. Calculées à la demande (aucun état
    // stocké) ; le moral du joueur dérive chaque jour vers 55 + somme des raisons, selon sa personnalité.
    public static class MoodModel
    {
        public const float Baseline=65,DriftPerDay=.03f,MinReason=-10,MaxReason=6;
        public const int FormMatches=5,PromiseMemoryDays=60,MinMatchesForPlaytime=5;
        // Poids d'une raison selon la personnalité (Ambitieux, Collectif, Réservé, Exigeant).
        public static float Weight(string personality,string reason)
        {
            switch(reason){
                case "playtime":return personality=="Ambitieux"?1.4f:personality=="Exigeant"?1.2f:personality=="Réservé"?.8f:.9f;
                case "contract":return personality=="Ambitieux"?1.3f:personality=="Exigeant"?1.2f:personality=="Collectif"?.8f:1f;
                case "team":return personality=="Collectif"?1.4f:personality=="Réservé"?1.1f:.9f;
                case "promises":return personality=="Exigeant"?1.3f:personality=="Réservé"?.9f:1f;
                default:return 1;
            }
        }
        // Part de matchs jouée attendue selon le rôle du contrat.
        public static float ExpectedShare(string role)
        {
            switch(PlayingTimeRoles.Normalize(role)){case "key":return .7f;case "starter":return .5f;case "impact_sub":return .3f;case "youth":return .08f;default:return .2f;}
        }
        public static float PlaytimeValue(string role,float appearanceShare)=>Mathx.Clamp((appearanceShare-ExpectedShare(role))*15f,-8,4);
        // Salaire relatif à ce que vaut le joueur (1 = au prix du marché) et années restantes.
        public static float ContractValue(float wageRatio,float yearsLeft,bool starter)
        {
            float v=Mathx.Clamp((wageRatio-1f)*8f,-6,3);
            if(yearsLeft<1f)v-=starter?2:.5f;else if(yearsLeft>=3f)v+=.5f;
            return v;
        }
        // Points par match sur les derniers résultats : 1,4 est neutre.
        public static float TeamValue(float pointsPerGame)=>Mathx.Clamp((pointsPerGame-1.4f)*3f,-4,4);
        public static string Label(float happiness)=>happiness>=80?"Ravi":happiness>=62?"Content":happiness>=45?"Neutre":happiness>=30?"Mécontent":"Au bord de la rupture";
    }

    public partial class Career
    {
        public const float ValueToWeeklyWage=190f;   // repère de la base : valeur / 190 = salaire hebdomadaire médian (GeneratedWorld : 440 000 / 2 300)
        public float MarketWageOf(PlayerData d)=>Math.Max(100,d.value/ValueToWeeklyWage);
        public List<MoodReason> MoodBreakdown(Database db,string id)
        {
            var list=new List<MoodReason>();var d=db.Find(id);var p=life?.players.FirstOrDefault(x=>x.id==id);if(d==null||p==null)return list;
            string pers=CareerPersonality(id);var contract=world?.contracts.FirstOrDefault(c=>c.player==id&&c.club==club);
            void Add(string key,string label,float v){v=Mathx.Clamp(v*MoodModel.Weight(pers,key),MoodModel.MinReason,MoodModel.MaxReason);if(Math.Abs(v)>=.05f)list.Add(new MoodReason{key=key,label=label,value=v});}
            if(life.matches>=MoodModel.MinMatchesForPlaytime){float share=p.appearances/(float)Math.Max(1,life.matches);Add("playtime","Temps de jeu",MoodModel.PlaytimeValue(contract?.role,share));}
            if(contract!=null&&d.wage>0){float ratio=Math.Max(1,contract.wage)/MarketWageOf(d);float years=Math.Max(0,contract.until-life.day)/365f;Add("contract","Contrat",MoodModel.ContractValue(ratio,years,contract.role=="key"||contract.role=="starter"));}
            Add("team","Résultats de l'équipe",MoodModel.TeamValue(RecentPointsPerGame()));
            Add("promises","Promesses",PromiseMoodValue(id));
            Add("rumours","Rumeurs de transfert",RumourMoodValue(id));
            return list;
        }
        public float Happiness(Database db,string id)=>Mathx.Clamp(MoodModel.Baseline+MoodBreakdown(db,id).Sum(r=>r.value),0,100);
        public string HappinessLabel(Database db,string id)=>MoodModel.Label(Happiness(db,id));
        public float RecentPointsPerGame()
        {
            if(world?.fixtures==null)return 1.4f;
            var last=world.fixtures.Where(f=>f.played&&(f.home==club||f.away==club)&&f.day<=life.day).OrderByDescending(f=>f.day).Take(MoodModel.FormMatches).ToList();
            if(last.Count==0)return 1.4f;
            return last.Sum(f=>{int own=f.home==club?f.hg:f.ag,other=f.home==club?f.ag:f.hg;return own>other?3:own==other?1:0;})/(float)last.Count;
        }
        // Dérive quotidienne du moral vers l'humeur cible (manager en poste).
        void MoodDay(Database db)
        {
            // Pas de dérive avant un échantillon de matchs : la pré-saison ne crée ni plainte ni euphorie artificielle.
            if(world?.managerStatus!="employed"||life.matches<MoodModel.MinMatchesForPlaytime)return;
            foreach(var p in life.players){if(db.Find(p.id)?.team!=club)continue;p.morale=Mathx.Clamp(p.morale+(Happiness(db,p.id)-p.morale)*MoodModel.DriftPerDay,10,100);}
        }
    }
}
