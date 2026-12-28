using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Touchline.Core
{
    // Rapport adverse chiffré : complète le rapport de l'adjoint (OppositionReport, fondé sur les attributs) par ce que disent les résultats
    // de la partie et vos confrontations jouées par le moteur. Chaque ligne porte le chiffre qui la fonde ; rien n'est tiré au hasard.
    public sealed class InsightLine
    {
        public string text,basis;
        public bool measured;            // vrai : mesuré par le moteur dans vos confrontations ; faux : résultats et buteurs enregistrés dans la partie
        public ReportAdvice advice;      // réglage applicable en une touche, ou null
    }
    public sealed class OpponentInsights
    {
        public string club;public int played,meetings,leagueMatches;
        public float goalsFor,goalsAgainst,leagueGoals;   // par match ; leagueGoals : buts par équipe et par match dans son championnat
        public List<InsightLine> strengths=new List<InsightLine>(),weaknesses=new List<InsightLine>(),plan=new List<InsightLine>();
        public bool HasSeason=>played>=OpponentAnalysis.MinMatches;
    }

    public static class OpponentAnalysis
    {
        public const int MinMatches=5;                       // sous cinq matchs de championnat, pas de lecture de la saison adverse
        public const float AboveAverage=1.15f,BelowAverage=.85f;   // écart d'au moins 15 % avec la moyenne du championnat
        public const int MinVenueMatches=3;public const float VenueStrongPpg=2f,VenueWeakPpg=1f;   // points par match à domicile ou à l'extérieur
        public const int FormMatches=5,FormStrongPoints=10,FormWeakPoints=4;                     // points sur les cinq derniers matchs
        public const float FrequentShare=.4f;                // quatre matchs sur dix : cage inviolée ou attaque muette « souvent »
        public const int ScorerGoals=5,ScorerTeamGoals=8;    // buteur à surveiller dès 5 buts ; dépendance mesurée dès 8 buts d'équipe
        public const float ScorerShare=.4f;                  // un joueur marque au moins 40 % des buts de l'équipe
        public const float MeetingXgGap=.3f;                 // écart moyen de xG par confrontation jugé net (comme DataReading.XgEven)
        public const float SetPieceShare=.35f,SetPieceMinXg=.3f;   // part et volume de xG sur phases arrêtées jugés notables
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        static string N(float v,string format="0.0")=>v.ToString(format,Inv).Replace('.',',');
        static string Matches(int n)=>n+(n>1?" matchs":" match");
        static string Unit(float v,string one,string many,float from=1.95f)=>v>=from?many:one;   // pluriel français à partir de 2 ; 1,95 s'affiche 2,0 à une décimale

        // opponentHome : vrai si l'adversaire reçoit, faux s'il se déplace, null sur terrain neutre.
        // leaguePlayed : matchs joués de son championnat cette saison (tous clubs). lines : lignes de saison de ses joueurs. meetings : vos matchs analysés contre lui.
        public static OpponentInsights Build(string opponent,bool? opponentHome,IEnumerable<Fixture> leaguePlayed,IEnumerable<PlayerStatLine> lines,IEnumerable<DataMatchRecord> meetings)
        {
            var o=new OpponentInsights{club=opponent};
            var league=(leaguePlayed??Enumerable.Empty<Fixture>()).Where(f=>f!=null&&f.played).GroupBy(f=>f.id).Select(g=>g.First()).ToList();
            var own=league.Where(f=>f.home==opponent||f.away==opponent).OrderBy(f=>f.day).ThenBy(f=>f.id,StringComparer.Ordinal).ToList();
            o.played=own.Count;o.leagueMatches=league.Count;
            int Gf(Fixture f)=>f.home==opponent?f.hg:f.ag;int Ga(Fixture f)=>f.home==opponent?f.ag:f.hg;int Pts(Fixture f)=>Gf(f)>Ga(f)?3:Gf(f)==Ga(f)?1:0;
            void Strong(string text,string basis,bool measured=false)=>o.strengths.Add(new InsightLine{text=text,basis=basis,measured=measured});
            void Weak(string text,string basis,bool measured=false)=>o.weaknesses.Add(new InsightLine{text=text,basis=basis,measured=measured});
            void Plan(string text,string basis,bool measured=false,ReportAdvice advice=null){if(advice!=null&&o.plan.Any(p=>p.advice!=null&&p.advice.instruction==advice.instruction))return;o.plan.Add(new InsightLine{text=text,basis=basis,measured=measured,advice=advice});}
            ReportAdvice Advice(MatchInstruction i,int level,string text)=>new ReportAdvice{instruction=i,level=level,text=text};

            if(o.HasSeason){
                o.goalsFor=(float)own.Sum(Gf)/own.Count;o.goalsAgainst=(float)own.Sum(Ga)/own.Count;o.leagueGoals=league.Sum(f=>f.hg+f.ag)/(2f*league.Count);
                string sample=" ("+Matches(own.Count)+" de championnat)";
                string forBasis=N(o.goalsFor)+" "+Unit(o.goalsFor,"but marqué","buts marqués")+" par match contre "+N(o.leagueGoals)+" en moyenne dans son championnat"+sample;
                string againstBasis=N(o.goalsAgainst)+" "+Unit(o.goalsAgainst,"but encaissé","buts encaissés")+" par match contre "+N(o.leagueGoals)+" en moyenne dans son championnat"+sample;
                bool attackUp=o.leagueGoals>0&&o.goalsFor>=o.leagueGoals*AboveAverage,attackDown=o.leagueGoals>0&&o.goalsFor<=o.leagueGoals*BelowAverage;
                bool defenceUp=o.leagueGoals>0&&o.goalsAgainst<=o.leagueGoals*BelowAverage,defenceDown=o.leagueGoals>0&&o.goalsAgainst>=o.leagueGoals*AboveAverage;
                if(attackUp)Strong("Attaque au-dessus de la moyenne",forBasis);else if(attackDown)Weak("Attaque en dessous de la moyenne",forBasis);
                if(defenceUp)Strong("Défense solide",againstBasis);else if(defenceDown)Weak("Défense perméable",againstBasis);
                int clean=own.Count(f=>Ga(f)==0),mute=own.Count(f=>Gf(f)==0);
                if(clean>=own.Count*FrequentShare)Strong("Garde souvent sa cage inviolée",clean+" matchs sans but encaissé sur "+own.Count);
                if(mute>=own.Count*FrequentShare)Weak("Reste souvent sans marquer",mute+" matchs sans but marqué sur "+own.Count);
                if(opponentHome.HasValue){
                    var venue=own.Where(f=>(f.home==opponent)==opponentHome.Value&&!f.neutral).ToList();
                    if(venue.Count>=MinVenueMatches){
                        float ppg=(float)venue.Sum(Pts)/venue.Count;string where=opponentHome.Value?"à domicile":"à l’extérieur";string basis=N(ppg,"0.00")+" "+Unit(ppg,"point","points",2f)+" par match "+where+" ("+Matches(venue.Count)+")";
                        if(ppg>=VenueStrongPpg)Strong("Fort "+where,basis);else if(ppg<=VenueWeakPpg)Weak("En difficulté "+where,basis);
                    }
                }
                int form=own.Skip(own.Count-FormMatches).Sum(Pts);string formBasis=form+" points sur les "+FormMatches+" derniers matchs de championnat";
                if(form>=FormStrongPoints)Strong("En forme",formBasis);else if(form<=FormWeakPoints)Weak("En méforme",formBasis);
                if(defenceDown)Plan("Ils encaissent beaucoup : accélérez le jeu vers l’avant.",againstBasis,false,Advice(MatchInstruction.Tempo,2,"Défense adverse perméable : rythme haut."));
                else if(defenceUp)Plan("Peu d’espaces à attendre : patience, faites circuler le ballon.",againstBasis,false,Advice(MatchInstruction.Tempo,0,"Défense adverse solide : rythme posé."));
                if(attackUp)Plan("Ils marquent beaucoup : gardez un bloc prudent.",forBasis,false,Advice(MatchInstruction.Line,0,"Attaque adverse prolifique : ligne basse."));
                else if(attackDown)Plan("Ils marquent peu : vous pouvez défendre plus haut.",forBasis,false,Advice(MatchInstruction.Line,2,"Attaque adverse peu dangereuse : ligne haute."));
            }
            // Buteurs : buts enregistrés dans la partie (toutes compétitions de la saison).
            var scorers=(lines??Enumerable.Empty<PlayerStatLine>()).Where(l=>l!=null&&l.goals>0).OrderByDescending(l=>l.goals).ThenBy(l=>l.id,StringComparer.Ordinal).ToList();
            if(scorers.Count>0){
                var top=scorers[0];int team=scorers.Sum(l=>l.goals);string name=string.IsNullOrEmpty(top.name)?top.id:top.name;
                if(team>=ScorerTeamGoals&&top.goals>=team*ScorerShare){
                    string basis=name+" a marqué "+top.goals+" des "+team+" buts de l’équipe cette saison";
                    Weak("Dépend d’un seul buteur",basis);Plan("Coupez les ballons vers "+name+".",basis);
                }
                else if(top.goals>=ScorerGoals)Strong("Buteur à surveiller : "+name,top.goals+" buts en "+Matches(top.apps)+" cette saison");
            }
            // Confrontations jouées par le moteur : mesures.
            var met=(meetings??Enumerable.Empty<DataMatchRecord>()).Where(r=>r!=null).ToList();o.meetings=met.Count;
            if(met.Count>0){
                string sample=" sur "+met.Count+(met.Count>1?" confrontations analysées":" confrontation analysée");
                float xf=met.Average(r=>r.xgF),xa=met.Average(r=>r.xgA);string xgBasis=N(xf,"0.00")+" xG pour vous, "+N(xa,"0.00")+" pour eux par match"+sample;
                if(xa-xf>=MeetingXgGap)Strong("Vous créent plus de danger que vous ne leur en créez",xgBasis,true);
                else if(xf-xa>=MeetingXgGap)Weak("Vous leur créez plus de danger qu’ils ne vous en créent",xgBasis,true);
                float spA=met.Sum(r=>r.spXgA),allA=met.Sum(r=>r.xgA),spF=met.Sum(r=>r.spXgF),allF=met.Sum(r=>r.xgF);
                if(spA>=SetPieceMinXg&&allA>0&&spA/allA>=SetPieceShare){
                    string basis=N(spA,"0.00")+" de leurs "+N(allA,"0.00")+" xG viennent de corners, coups francs ou touches"+sample;
                    Strong("Dangereux contre vous sur phases arrêtées",basis,true);Plan("Évitez les fautes et les corners concédés près de votre surface.",basis,true);
                }
                if(spF>=SetPieceMinXg&&allF>0&&spF/allF>=SetPieceShare){
                    string basis=N(spF,"0.00")+" de vos "+N(allF,"0.00")+" xG viennent de corners, coups francs ou touches"+sample;
                    Weak("Vulnérable sur vos phases arrêtées",basis,true);Plan("Soignez vos corners et coups francs.",basis,true);
                }
                var (us,them,counted)=MatchInsights.QuarterTotals(met);
                if(counted>0){
                    int theirBest=-1,ourBest=-1;float theirGap=MatchInsights.QuarterEvenSeconds*counted,ourGap=MatchInsights.QuarterEvenSeconds*counted;
                    for(int q=0;q<MatchInsights.Quarters;q++){
                        if(them[q]-us[q]>theirGap){theirGap=them[q]-us[q];theirBest=q;}
                        if(us[q]-them[q]>ourGap){ourGap=us[q]-them[q];ourBest=q;}
                    }
                    string Basis(int q)=>N(them[q]/counted,"0")+" s de pression pour eux, "+N(us[q]/counted,"0")+" s pour vous par match sur ce quart d’heure"+(counted==met.Count?sample:" ("+Matches(counted)+" avec relevé)");
                    if(theirBest>=0){Strong("Temps fort contre vous : "+MatchInsights.QuarterLabel(theirBest),Basis(theirBest),true);Plan("Restez compacts entre la "+MatchInsights.QuarterLabel(theirBest).Replace("-"," et la ")+" minute.",Basis(theirBest),true);}
                    if(ourBest>=0)Weak("Temps faible contre vous : "+MatchInsights.QuarterLabel(ourBest),Basis(ourBest),true);
                }
            }
            return o;
        }
    }

    public partial class Career
    {
        // Rapport chiffré du prochain adversaire (ou d'une rencontre donnée). Lecture seule.
        public OpponentInsights BuildOpponentInsights(Database db,Fixture f=null)
        {
            f??=NextFixture();if(f==null||world==null)return null;string opp=f.home==club?f.away:f.home;
            string league=world.divisions.FirstOrDefault(d=>d.clubs.Contains(opp))?.id;
            var played=league==null?new List<Fixture>():world.fixtures.Where(x=>x.played&&x.league==league&&!x.knockout).ToList();
            return OpponentAnalysis.Build(opp,f.neutral?(bool?)null:f.home==opp,played,SeasonStatLines(db).Where(l=>l.club==opp),DataState().matches.Where(r=>r.opponent==opp));
        }
    }
}
