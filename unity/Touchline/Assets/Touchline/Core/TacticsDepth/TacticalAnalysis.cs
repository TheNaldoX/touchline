using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public sealed class TacticFinding
    {
        public bool strength;public string title,text,suggestion;public int weight;
    }
    public sealed class ZoneDuel
    {
        public string zone;public float own,opponent;
        public float Gap=>own-opponent;
        public string Verdict=>Gap>=ZoneDuelMargin?"Avantage":Gap<=-ZoneDuelMargin?"Danger":"Équilibre";
        public const float ZoneDuelMargin=3f;
    }

    // Analyse de l'adjoint : forces et faiblesses de la tactique face aux attributs du onze. Plus l'adjoint est bon
    // (attribut « tactique » 1-20), plus la liste est longue et précise ; un adjoint faible rate des points et ne
    // propose pas toujours de solution.
    public static class TacticalAnalysis
    {
        const float SlowWinger=66f,FastWinger=76f,LowCreator=62f,HighCreator=75f,LowAir=60f,LowStamina=64f,HighStamina=74f,LowFinishing=60f,LowDefenderPace=62f,FastDefenderPace=74f;
        const int WeakAssistant=10,GoodAssistant=15;
        public const int MinimumFindings=2,FindingsStep=4; // 2 constats, plus 1 par tranche de 4 points de tactique

        static float Avg(IEnumerable<PlayerData> ps,params string[] keys){var l=ps.ToList();return l.Count==0?50:(float)l.Average(p=>keys.Average(k=>p.Attribute(k)));}

        public static List<TacticFinding> Analyse(IList<PlayerData> xi,Tactic t,int assistantTactics)
        {
            var all=new List<TacticFinding>();if(xi==null||xi.Count!=11||t==null)return all;
            var slots=t.withoutBall;
            IEnumerable<PlayerData> At(Func<Slot,bool> pick)=>Enumerable.Range(0,11).Where(i=>pick(slots[i])).Select(i=>xi[i]);
            var wingers=At(s=>s.role=="LW"||s.role=="RW"||s.role=="LM"||s.role=="RM").ToList();
            var backs=At(s=>s.role=="LB"||s.role=="RB"||s.role=="CB").ToList();
            var mids=At(s=>s.role=="CM"||s.role=="DM"||s.role=="AM").ToList();
            var forwards=At(s=>s.role=="ST"||s.role=="LW"||s.role=="RW"||s.role=="AM").ToList();
            var strikers=At(s=>s.role=="ST").ToList();
            float wingPace=Avg(wingers,"sprintSpeed","acceleration"),creator=mids.Count==0?50:(float)mids.Max(p=>(p.Attribute("vision")+p.Attribute("shortPassing")+p.Attribute("longPassing"))/3f);
            float defPace=Avg(backs,"sprintSpeed","acceleration"),stamina=Avg(xi,"stamina"),air=Avg(strikers.Concat(At(s=>s.role=="CB")),"headingAccuracy","jumping"),finishing=Avg(strikers,"finishing");
            void Add(bool strength,int weight,string title,string text,string suggestion)=>all.Add(new TacticFinding{strength=strength,weight=weight,title=title,text=text,suggestion=suggestion});

            if(t.counterAttack||t.directness>=.65f){
                if(wingers.Count>0&&wingPace<SlowWinger)Add(false,9,"Ailiers trop lents pour une tactique de contre","Vitesse moyenne des ailiers : "+wingPace.ToString("0")+". Les ballons en profondeur seront rattrapés.","Jouer plus court (passes moins directes) ou aligner des ailiers plus rapides.");
                else if(wingers.Count>0&&wingPace>=FastWinger)Add(true,7,"Ailiers rapides, idéaux en contre","Vitesse moyenne des ailiers : "+wingPace.ToString("0")+".","Garder la contre-attaque et la transition rapide.");
            }
            if(t.workIntoBox||t.directness<=.35f||t.tempo<=.4f){
                if(creator<LowCreator)Add(false,9,"Pas de créateur pour le jeu axial","Meilleur milieu pour la passe et la vision : "+creator.ToString("0")+".","Aligner un meneur de jeu ou passer à un jeu plus direct.");
                else if(creator>=HighCreator)Add(true,7,"Un vrai créateur au milieu","Meilleur milieu pour la passe et la vision : "+creator.ToString("0")+".","S’appuyer sur la possession patiente.");
            }
            if(t.pressing>=.65f||t.counterPress||t.pressHeight>=.7f){
                if(stamina<LowStamina)Add(false,8,"Onze trop court physiquement pour presser haut","Endurance moyenne : "+stamina.ToString("0")+". Le pressing s’effondrera en seconde période.","Baisser le pressing ou prévoir des changements dès l’heure de jeu.");
                else if(stamina>=HighStamina)Add(true,6,"Réserves physiques pour un pressing haut","Endurance moyenne : "+stamina.ToString("0")+".","Maintenir l’intensité sur 90 minutes.");
            }
            if(t.line>=.65f||t.offsideTrap){
                if(backs.Count>0&&defPace<LowDefenderPace)Add(false,9,"Défense lente derrière une ligne haute","Vitesse moyenne des défenseurs : "+defPace.ToString("0")+". Un ballon dans le dos fera mal.","Reculer la ligne ou renoncer au piège du hors-jeu.");
                else if(backs.Count>0&&defPace>=FastDefenderPace)Add(true,6,"Défense assez rapide pour jouer haut","Vitesse moyenne des défenseurs : "+defPace.ToString("0")+".","La ligne haute est tenable.");
            }
            if(t.crossing=="floated"||t.width>=.8f){
                if(air<LowAir)Add(false,7,"Peu de jeu aérien pour des centres","Jeu de tête moyen des attaquants et centraux : "+air.ToString("0")+".","Préférer les centres rasants.");
            }
            if(strikers.Count>0&&finishing<LowFinishing)Add(false,6,"Finition limitée en pointe","Finition moyenne des attaquants : "+finishing.ToString("0")+".","Construire dans la surface pour de meilleures positions de frappe.");
            var (d,_,a)=Formations.Lines(t.formation);
            if(d>=5&&t.mentality>=.7f)Add(false,5,"Cinq défenseurs avec une mentalité très offensive","Le bloc reste bas mais la mentalité pousse à monter : incohérence.","Choisir une mentalité plus prudente ou un système à quatre défenseurs.");
            if(a>=3&&t.mentality<=.3f)Add(false,5,"Trois attaquants pour une mentalité défensive","Les attaquants resteront isolés.","Passer à une mentalité équilibrée.");
            if(all.Count==0)Add(true,1,"Tactique cohérente avec l’effectif","Aucun défaut majeur repéré dans l’équipe actuelle.","");

            int quality=Math.Max(0,Math.Min(20,assistantTactics));
            int count=MinimumFindings+quality/FindingsStep;
            // Un adjoint faible peut manquer des points (déterministe) et simplifie ses conseils.
            var ordered=all.OrderByDescending(f=>f.weight).ThenBy(f=>f.title,StringComparer.Ordinal).ToList();
            if(quality<WeakAssistant)ordered=ordered.Where((f,i)=>i%2==0||f.weight>=9).ToList();
            var result=ordered.Take(count).ToList();
            if(quality<GoodAssistant)foreach(var f in result.Where((f,i)=>i%3==2))f.suggestion=""; // conseil trop vague pour être donné
            return result;
        }

        // Duels par zone : moyenne des joueurs de chaque camp dans le couloir gauche, l’axe et le couloir droit, puis attaque contre défense.
        public static List<ZoneDuel> Duels(IList<PlayerData> own,Tactic ownTactic,IList<PlayerData> opposition,Tactic oppositionTactic)
        {
            var result=new List<ZoneDuel>();if(own==null||opposition==null||own.Count!=11||opposition.Count!=11)return result;
            const float LeftMax=36f,RightMin=64f,AttackMin=60f,DefenceMax=34f;
            // x : 0 gauche - 100 droite pour chaque camp ; le couloir gauche d’un camp fait face au couloir droit de l’autre.
            float Zone(IList<PlayerData> xi,Tactic t,Func<Slot,bool> pick){var l=new List<float>();for(int i=1;i<11;i++)if(pick(t.withoutBall[i]))l.Add(xi[i].rating+xi[i].development);return l.Count==0?50:l.Average();}
            ZoneDuel Duel(string zone,Func<Slot,bool> mine,Func<Slot,bool> theirs)=>new ZoneDuel{zone=zone,own=Zone(own,ownTactic,mine),opponent=Zone(opposition,oppositionTactic,theirs)};
            result.Add(Duel("Notre couloir gauche",s=>s.x<LeftMax,s=>s.x>RightMin));
            result.Add(Duel("Axe",s=>s.x>=LeftMax&&s.x<=RightMin,s=>s.x>=LeftMax&&s.x<=RightMin));
            result.Add(Duel("Notre couloir droit",s=>s.x>RightMin,s=>s.x<LeftMax));
            result.Add(new ZoneDuel{zone="Notre attaque contre leur défense",own=Zone(own,ownTactic,s=>s.y>=AttackMin),opponent=Zone(opposition,oppositionTactic,s=>s.y<=DefenceMax)});
            result.Add(new ZoneDuel{zone="Leur attaque contre notre défense",own=Zone(own,ownTactic,s=>s.y<=DefenceMax),opponent=Zone(opposition,oppositionTactic,s=>s.y>=AttackMin)});
            return result;
        }
    }

    public partial class Career
    {
        public List<TacticFinding> AssistantTacticalAnalysis(Database db)
        {
            EnsureStaff();var xi=(lineup??Select(db,club,tactic)).Select(db.Find).ToList();if(xi.Any(p=>p==null))return new List<TacticFinding>();
            return Touchline.Core.TacticalAnalysis.Analyse(xi,tactic,Staff("assistant").tactics);
        }
        // Duels de zone face au prochain adversaire (formation attendue incluse dans le rapport existant).
        public List<ZoneDuel> OpponentDuels(Database db,OppositionReport report)
        {
            if(report==null)return new List<ZoneDuel>();
            var own=(lineup??Select(db,club,tactic)).Select(db.Find).ToList();var theirs=MatchSimulation.OpponentTactic(db,report.club,lineup??Select(db,club,tactic));
            var xi=Select(db,report.club,theirs).Select(db.Find).ToList();return Touchline.Core.TacticalAnalysis.Duels(own,tactic,xi,theirs);
        }
    }
}
