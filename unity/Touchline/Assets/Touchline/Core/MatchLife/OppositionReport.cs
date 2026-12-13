using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public sealed class ReportPlayer { public string id,name,position,note;public float rating,form; }   // form : note moyenne de la saison (0 = aucune)
    public sealed class ReportAdvice { public MatchInstruction instruction;public int level;public string text;public string Label=>InstructionLabel(instruction)+" "+LevelLabel(level);
        public static string InstructionLabel(MatchInstruction i)=>i switch{MatchInstruction.Pressing=>"Pressing",MatchInstruction.Line=>"Ligne",MatchInstruction.Width=>"Largeur",MatchInstruction.Tempo=>"Rythme",_=>"Jeu direct"};
        public static string LevelLabel(int l)=>l==0?"bas":l==1?"moyen":"haut"; }
    // Rapport d'adversaire avant un match : plus l'adjoint (tactique) et le recruteur (jugement) sont bons, plus les chiffres sont justes et complets.
    public sealed class OppositionReport
    {
        public Fixture fixture;public string club,clubName,formation,style,formSummary;public float quality;   // quality 0-1
        public float aerial,pace,setPieces,discipline;                                                     // 0-100, estimes (bruites si qualite faible)
        public float ownAerial,ownPace,ownSetPieces,ownDiscipline;
        public List<ReportPlayer> keyPlayers=new List<ReportPlayer>();
        public List<string> strengths=new List<string>(),weaknesses=new List<string>();
        public List<ReportAdvice> advice=new List<ReportAdvice>();
        public string Reliability=>quality>=.75f?"Très fiable":quality>=.5f?"Fiable":quality>=.3f?"Approximatif":"Sommaire";
    }

    public partial class Career
    {
        public const float ReportAssistantShare=.6f,ReportScoutShare=.4f;   // poids de l'adjoint et du recruteur dans la qualite du rapport
        public const float ReportMaxError=12;                                 // points d'erreur maximale (0-100) sur un indicateur pour une qualite nulle
        public const float ReportStrengthGap=5,ReportHighLevel=72,ReportLowLevel=55;   // ecart avec notre equipe, niveaux absolus : force / faiblesse
        public const int ReportMinKeyPlayers=3;

        public float ReportQuality()
        {
            EnsureStaff();return Mathx.Clamp((Staff("assistant").tactics*ReportAssistantShare+Staff("scout").judging*ReportScoutShare)/20f,.05f,1f);
        }
        static float Mean(IEnumerable<PlayerData> ps,params string[] keys)=>ps.Any()?ps.Average(p=>keys.Average(k=>p.Attribute(k))):50;
        struct TeamTraits{public float aerial,pace,setPieces,aggression;}
        TeamTraits TraitsOf(IList<PlayerData> xi)
        {
            var field=xi.Where(p=>!p.Goalkeeper).ToList();
            return new TeamTraits{aerial=Mean(field,"headingAccuracy","jumping","strength"),pace=Mean(field,"sprintSpeed","acceleration"),
                setPieces=field.Count==0?50:(field.Max(p=>p.Attribute("freeKickAccuracy"))*.4f+field.OrderByDescending(p=>p.Attribute("headingAccuracy")).Take(4).Average(p=>p.Attribute("headingAccuracy"))*.6f),
                aggression=Mean(field,"aggression")};
        }
        float Noise(string key,float quality)=>MixedBias("report/"+key)*(1-quality)*ReportMaxError;

        // Rapport pour la prochaine rencontre du club (ou pour une rencontre donnee).
        public OppositionReport BuildOppositionReport(Database db,Fixture f=null)
        {
            f??=NextFixture();if(f==null||world==null)return null;string opp=f.home==club?f.away:f.home;var oppClub=db.clubs.FirstOrDefault(c=>c.id==opp);if(oppClub==null)return null;
            float q=ReportQuality();var own=lineup??Select(db,club,tactic);var tacticOpp=MatchSimulation.OpponentTactic(db,opp,own);
            var xi=Select(db,opp,tacticOpp).Select(db.Find).ToList();var mine=own.Select(db.Find).Where(p=>p!=null).ToList();
            var t=TraitsOf(xi);var my=TraitsOf(mine);string key=opp+"/"+world.year+"/"+f.id;
            var lines=SeasonStatLines(db).Where(l=>l.club==opp).ToDictionary(l=>l.id,l=>l);
            float cardsPerMatch=lines.Count==0?2f:lines.Values.Sum(l=>l.yellows+l.reds*2)/(float)Math.Max(1,lines.Values.Max(l=>l.apps));
            float Discipline(TeamTraits x,float cards)=>Mathx.Clamp(100-x.aggression*.45f-cards*6,0,100);
            var r=new OppositionReport{fixture=f,club=opp,clubName=oppClub.name,formation=tacticOpp.formation,style=MatchAssistant.Style(tacticOpp),quality=q,
                aerial=Mathx.Clamp(t.aerial+Noise(key+"/aerial",q),0,100),pace=Mathx.Clamp(t.pace+Noise(key+"/pace",q),0,100),setPieces=Mathx.Clamp(t.setPieces+Noise(key+"/set",q),0,100),
                discipline=Mathx.Clamp(Discipline(t,cardsPerMatch)+Noise(key+"/disc",q),0,100),
                ownAerial=my.aerial,ownPace=my.pace,ownSetPieces=my.setPieces,ownDiscipline=Discipline(my,2f)};
            r.formSummary=PrematchBriefing.Form(this,f,opp);
            // Joueurs cles : les meilleurs titulaires, notes de saison si disponibles ; la liste d'inscrits d'une competition a reglement les filtre.
            var registered=KeyOfCompetition(f.league) is string rk&&RuleFor(rk,db.clubs.FirstOrDefault(c=>c.id==opp)?.country).Applies?new HashSet<string>(AiRegistration(db,opp,rk)):null;
            int keep=ReportMinKeyPlayers+(q>.5f?1:0)+(q>.75f?1:0);
            foreach(var p in xi.Where(p=>registered==null||registered.Contains(p.id)).OrderByDescending(p=>p.rating+p.development+(lines.TryGetValue(p.id,out var l)?l.goals*.4f+l.assists*.25f:0)).ThenBy(p=>p.id,StringComparer.Ordinal).Take(keep)){
                lines.TryGetValue(p.id,out var line);float form=line!=null&&line.apps>=PlayerStats.MinAppsForRanking?line.Rating:0;
                string note=line!=null&&line.apps>0?line.goals+" but(s), "+line.assists+" passe(s) en "+line.apps+" match(s)":"Peu de données cette saison";
                if(form>0)note+=form>=7f?" · en forme":form<6.2f?" · en méforme":" · régulier";
                r.keyPlayers.Add(new ReportPlayer{id=p.id,name=p.name,position=p.position,rating=Mathx.Clamp(p.rating+p.development+Noise(key+"/p/"+p.id,q)*.5f,0,99),form=form,note=note});
            }
            Judge(r,tacticOpp,q);return r;
        }
        void Judge(OppositionReport r,Tactic opp,float q)
        {
            void Rate(string name,float theirs,float ours,string strong,string weak)
            {
                if(theirs>=ours+ReportStrengthGap||theirs>=ReportHighLevel)r.strengths.Add(strong+" ("+theirs.ToString("0")+" contre "+ours.ToString("0")+")");
                else if(theirs<=ours-ReportStrengthGap||theirs<=ReportLowLevel)r.weaknesses.Add(weak+" ("+theirs.ToString("0")+" contre "+ours.ToString("0")+")");
            }
            Rate("aerial",r.aerial,r.ownAerial,"Jeu aérien solide","Fragile dans les airs");
            Rate("pace",r.pace,r.ownPace,"Attaquants rapides en profondeur","Manque de vitesse");
            Rate("set",r.setPieces,r.ownSetPieces,"Dangereux sur coups de pied arrêtés","Peu de danger sur coups de pied arrêtés");
            Rate("disc",r.discipline,r.ownDiscipline,"Équipe disciplinée","Indiscipliné : fautes et cartons fréquents");
            if(opp.line>=.62f)r.weaknesses.Add("Ligne haute : espaces dans le dos de la défense");else if(opp.line<=.35f)r.strengths.Add("Bloc bas compact : peu d’espaces");
            if(opp.pressing>=.65f)r.strengths.Add("Pressing intense sur le porteur");
            int cap=2+(q>.5f?1:0)+(q>.75f?1:0);   // un mauvais rapport voit moins de choses
            if(r.strengths.Count>cap)r.strengths.RemoveRange(cap,r.strengths.Count-cap);if(r.weaknesses.Count>cap)r.weaknesses.RemoveRange(cap,r.weaknesses.Count-cap);
            // Consignes conseillees : une touche pour les appliquer (MatchInstructionShortcuts).
            var tips=new List<ReportAdvice>();
            void Tip(MatchInstruction i,int level,string text){if(!tips.Any(t=>t.instruction==i))tips.Add(new ReportAdvice{instruction=i,level=level,text=text});}
            if(r.pace>=r.ownPace+ReportStrengthGap)Tip(MatchInstruction.Line,0,"Leurs attaquants sont plus rapides : reculez la ligne défensive.");
            else if(r.pace<=r.ownPace-ReportStrengthGap)Tip(MatchInstruction.Line,2,"Ils manquent de vitesse : montez la ligne et étouffez-les.");
            if(opp.line>=.62f)Tip(MatchInstruction.Directness,2,"Leur ligne est haute : jouez long dans leur dos.");
            if(opp.pressing>=.65f)Tip(MatchInstruction.Directness,2,"Pressing intense : évitez de construire sous pression, jouez direct.");
            if(r.aerial<=r.ownAerial-ReportStrengthGap)Tip(MatchInstruction.Width,2,"Fragiles dans les airs : écartez le jeu et centrez.");
            else if(r.aerial>=r.ownAerial+ReportStrengthGap)Tip(MatchInstruction.Directness,0,"Ils dominent dans les airs : restez au sol, jeu court.");
            if(r.discipline<=r.ownDiscipline-ReportStrengthGap)Tip(MatchInstruction.Pressing,2,"Indisciplinés : pressez haut pour provoquer fautes et cartons.");
            if(opp.line<=.35f)Tip(MatchInstruction.Tempo,0,"Bloc bas : patience, faites circuler le ballon.");
            if(tips.Count==0)Tip(MatchInstruction.Tempo,1,"Pas de faille évidente : gardez votre plan de jeu.");
            r.advice=tips.Take(cap).ToList();
        }
        // Applique une consigne conseillee en une touche.
        public void ApplyReportAdvice(ReportAdvice a){OffPitch();MatchInstructionShortcuts.Apply(this,a.instruction,a.level);}
    }
}
