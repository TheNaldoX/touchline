using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Statistiques individuelles estimées pour les matchs des autres clubs, résolus sans le moteur complet (score tiré, aucun évènement).
    // Fonction pure : aucune dépendance au générateur de carrière, tout tirage vient d'une empreinte stable (fixture, camp, joueur).
    public static class AiMatchStats
    {
        public const int StarterCount=11,MaxSubstitutions=3,FirstSubMinute=55,SubMinuteSpread=30,MatchMinutes=90;
        public const float ScorerSpread=20f,FinishingExponent=1f;   // plus les valeurs sont grandes, plus les buts sont répartis dans l'équipe
        public const float FormSpread=1.4f;                         // amplitude (notes) de la forme du jour d'un joueur dans un match estimé
        public const float RestChance=.07f;                         // un titulaire du onze type est ménagé (0-1)
        public const float RedCardChance=.06f,AssistShare=.72f;     // exclusion par équipe et match ; part des buts avec passeur
        public const int ExtraKeyPassBase=5,ExtraKeyPassSpread=5;   // passes clés hors passes décisives, par équipe et match
        static readonly float[] YellowCurve={.15f,.45f,.75f,.90f,1f};  // probabilité cumulée de 0..4 jaunes par équipe
        // Poids d'un buteur / passeur selon le poste (FW attaquant, MF milieu, DF défenseur, GK gardien).
        public static float ScorerWeight(string group,string position)=>group=="FW"?(position=="ST"||position=="CF"?1.25f:1f):group=="MF"?.42f:group=="DF"?.13f:0f;
        public static float AssisterWeight(string group)=>group=="MF"?1f:group=="FW"?.7f:group=="DF"?.3f:.01f;

        sealed class Slot { public PlayerData p;public string group;public int from,to;public bool starter;public PlayerMatchLine line; }

        // Onze, remplaçants, buts, passes, cartons et notes d'une équipe pour un score donné. `rested` : meilleurs joueurs ménagés (coupe).
        public static List<PlayerMatchLine> Estimate(IList<PlayerData> squad,int goalsFor,int goalsAgainst,int rested,string key,Func<string,uint> hash)
        {
            var avail=squad.Where(p=>p!=null&&p.unavailableDays<=0).OrderByDescending(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            var groups=new Dictionary<string,List<PlayerData>>{{"GK",new List<PlayerData>()},{"DF",new List<PlayerData>()},{"MF",new List<PlayerData>()},{"FW",new List<PlayerData>()}};
            foreach(var p in avail)groups[PlayerStats.Group(p.position)].Add(p);
            uint shape=hash("shape/"+key)%3;int df=shape==2?3:4,mf=shape==0?3:shape==1?4:5,fw=shape==0?3:2;
            var chosen=new List<Slot>();var taken=new HashSet<string>();int skippedBest=0;
            void Pick(string g,int n)
            {
                int got=0;
                foreach(var p in groups[g]){
                    if(got>=n)break;if(taken.Contains(p.id))continue;
                    if(g!="GK"){
                        if(skippedBest<rested&&got==0){skippedBest++;continue;}
                        if(hash("rest/"+key+"/"+p.id)%1000<RestChance*1000)continue;
                    }
                    chosen.Add(new Slot{p=p,group=g,from=0,to=MatchMinutes,starter=true});taken.Add(p.id);got++;
                }
            }
            Pick("GK",1);Pick("DF",df);Pick("MF",mf);Pick("FW",fw);
            foreach(var p in avail){if(chosen.Count>=StarterCount)break;if(taken.Add(p.id))chosen.Add(new Slot{p=p,group=PlayerStats.Group(p.position),from=0,to=MatchMinutes,starter=true});}
            if(chosen.Count==0)return new List<PlayerMatchLine>();
            float average=(float)chosen.Average(s=>s.p.rating+s.p.development);
            // Remplacements : le meilleur remplaçant du même poste prend la place d'un titulaire de champ.
            var bench=avail.Where(p=>!taken.Contains(p.id)&&PlayerStats.Group(p.position)!="GK").ToList();var all=new List<Slot>(chosen);
            for(int i=0;i<MaxSubstitutions&&bench.Count>0;i++){
                var outs=chosen.Where(s=>s.group!="GK"&&s.to==MatchMinutes).ToList();if(outs.Count==0)break;
                var leaving=outs[(int)(hash("out/"+key+"/"+i)%outs.Count)];
                var incoming=bench.FirstOrDefault(p=>PlayerStats.Group(p.position)==leaving.group)??bench[0];
                int minute=FirstSubMinute+(int)(hash("min/"+key+"/"+i)%SubMinuteSpread);
                leaving.to=minute;bench.Remove(incoming);
                var sub=new Slot{p=incoming,group=PlayerStats.Group(incoming.position),from=minute,to=MatchMinutes};all.Add(sub);
            }
            if(hash("red/"+key)%1000<RedCardChance*1000){
                var field=all.Where(s=>s.group!="GK"&&s.to==MatchMinutes).ToList();
                if(field.Count>0){var s=field[(int)(hash("redwho/"+key)%field.Count)];s.to=Math.Max(s.from+1,30+(int)(hash("redmin/"+key)%55));s.line=new PlayerMatchLine{reds=1};}
            }
            foreach(var s in all){s.line??=new PlayerMatchLine();s.line.id=s.p.id;s.line.minutes=Math.Max(0,s.to-s.from);}
            all.RemoveAll(s=>s.line.minutes<PlayerStats.MinMinutesForRating);
            // Buts, passes décisives, passes clés.
            float Presence(Slot s)=>s.line.minutes/(float)MatchMinutes;
            var scored=new List<(string,string)>();var extraPassers=new List<string>();
            for(int g=0;g<goalsFor;g++){
                var scorer=Choose(all,s=>{float w=ScorerWeight(s.group,s.p.position)*Presence(s)*(float)Math.Exp((s.p.rating+s.p.development-average)/ScorerSpread);
                    if(w>0&&s.group!="DF"){float finishing=s.p.Attribute("finishing");w*=(float)Math.Pow(Math.Max(20,finishing)/60f,FinishingExponent);}return w;},hash("goal/"+key+"/"+g));
                if(scorer==null)break;scorer.line.goals++;
                Slot assister=null;
                if(hash("hasassist/"+key+"/"+g)%1000<AssistShare*1000){
                    var passer=Choose(all.Where(s=>s!=scorer).ToList(),s=>AssisterWeight(s.group)*Presence(s)*(float)Math.Exp((s.p.rating+s.p.development-average)/16f),hash("assist/"+key+"/"+g));
                    if(passer!=null){passer.line.assists++;passer.line.keyPasses++;assister=passer;}
                }
                scored.Add((scorer.line.id,assister?.line.id));
            }
            int extraKeyPasses=ExtraKeyPassBase+(int)(hash("kp/"+key)%ExtraKeyPassSpread);
            for(int k=0;k<extraKeyPasses;k++){
                var passer=Choose(all,s=>AssisterWeight(s.group)*Presence(s)*(float)Math.Exp((s.p.rating+s.p.development-average)/16f),hash("kpwho/"+key+"/"+k));
                if(passer!=null){passer.line.keyPasses++;extraPassers.Add(passer.line.id);}
            }
            // Cartons jaunes : plutôt défenseurs et milieux.
            float cumulative=(hash("yellows/"+key)%1000)/1000f;int yellows=0;while(yellows<YellowCurve.Length-1&&cumulative>YellowCurve[yellows])yellows++;
            for(int y=0;y<yellows;y++){
                var booked=Choose(all.Where(s=>s.line.yellows==0&&s.line.reds==0).ToList(),s=>(s.group=="DF"||s.group=="MF"?1.2f:s.group=="FW"?.7f:.1f)*Presence(s),hash("yellow/"+key+"/"+y));
                if(booked!=null)booked.line.yellows++;
            }
            int result=goalsFor>goalsAgainst?1:goalsFor<goalsAgainst?-1:0;
            var output=new List<PlayerMatchLine>();
            foreach(var s in all){
                var l=s.line;uint h=hash("detail/"+key+"/"+s.p.id);float share=Presence(s);
                l.conceded=goalsAgainst;l.result=result;l.cleanSheet=goalsAgainst==0&&l.minutes>=PlayerStats.FullWeightMinutes;
                l.tackles=(int)Math.Round((s.group=="DF"?1+h%4:s.group=="MF"?1+h%3:h%2)*share);
                if(s.group=="GK")l.saves=(int)Math.Round(goalsAgainst*1.3f+h%4);
                if(s.group=="GK")l.claims=(int)Math.Round((h/7%3)*share);else if(s.group=="DF")l.clearances=(int)Math.Round((1+h/7%4)*share);else if(s.group=="MF")l.clearances=(int)Math.Round((h/7%2)*share);
                l.fouls=s.group=="GK"?0:(int)Math.Round((h/11%3)*share*(s.group=="FW"?.5f:1f));l.miscontrols=s.group=="GK"?0:(int)Math.Round((h/13%4)*share);
                float form=((hash("form/"+key+"/"+s.p.id)%1000)/1000f+(hash("form2/"+key+"/"+s.p.id)%1000)/1000f-1f)*FormSpread*Math.Min(1f,share*1.5f);   // forme du jour : triangulaire, pour une dispersion proche du moteur
                float rating=PlayerStats.Rating(l,s.group)+(s.p.rating+s.p.development-average)*.02f+form;
                l.rating=Mathx.Clamp(rating,PlayerStats.MinRating,PlayerStats.MaxRating);output.Add(l);
            }
            // Après les notes : les statistiques avancées ne changent ni les notes ni les tirages précédents.
            ScoutModel.Estimate(all.Select(s=>(s.p,s.group,s.line)).ToList(),scored,extraPassers,key,hash);
            return output;
        }
        static Slot Choose(List<Slot> pool,Func<Slot,float> weight,uint draw)
        {
            float total=0;var w=new float[pool.Count];for(int i=0;i<pool.Count;i++){w[i]=Math.Max(0,weight(pool[i]));total+=w[i];}
            if(total<=0)return null;float target=draw%100000/100000f*total,acc=0;
            for(int i=0;i<pool.Count;i++){acc+=w[i];if(w[i]>0&&target<acc)return pool[i];}
            return pool.LastOrDefault(s=>true);
        }
    }

    // ---- état sauvegardé : compact (une chaîne par joueur) ----
    [Serializable] public class AiClubStaff { public string club;public int attack,defence,goalkeeping,physio,until;public long wage; }
    [Serializable] public class AiInjury { public string player,kind,type;public int until; }   // kind : "" blessure, "ban" suspension
    [Serializable] public class SeasonAward { public int season;public string league,kind,player,club;public float value; }
    // Treve internationale en cours (jour de debut de la fenetre, jour de retour, identifiants des convoques separes par des virgules).
    [Serializable] public class DutyState { public int window=-1,until=-1;public string called=""; }
    // Entraineurs des clubs IA : poste vacant apres un limogeage (jusqu'a la nomination), derniere nomination par club.
    [Serializable] public class AiVacancy { public string club;public int since;}
    [Serializable] public class AiAppointment { public string club;public int day;}
    [Serializable] public class AiSacking { public int season,day;public string club;}
    [Serializable] public class AiDepthState
    {
        public List<AiVacancy> vacancies=new List<AiVacancy>();
        public List<AiAppointment> appointments=new List<AiAppointment>();
        public List<AiSacking> sackings=new List<AiSacking>();
        public int lastManagerMonth=-1;
        public DutyState duty=new DutyState();
        public List<AiInjury> recent=new List<AiInjury>();      // blessures terminees recemment (risque de rechute)
        public List<AiClubStaff> staff=new List<AiClubStaff>();
        public List<string> noteRows=new List<string>();       // notes de match : agrégats par joueur et compétition de la saison en cours (hors championnat)
        public List<string> noteArchive=new List<string>();    // idem, saisons passées
        public List<string> matchNotes=new List<string>();     // journal des notes des joueurs du club géré (saison en cours et précédente)
        public List<AiInjury> injuries=new List<AiInjury>();
        public List<string> statRows=new List<string>();       // saison en cours : une ligne par joueur et club
        public List<string> statArchive=new List<string>();    // saisons passées : agrégats compacts
        public List<SeasonAward> awards=new List<SeasonAward>();
        public List<ScoutLine> scout=new List<ScoutLine>(),scoutPrevious=new List<ScoutLine>();   // statistiques avancées (saison en cours et précédente)
        public int scoutSeason=-1;
        public int statSeason=-1,lastWeek=-1,lastStaffReview=-1,lastClauseSeed=-1000;
        public long staffSpent,agentFeesPaid,agentFeesRenewals,clauseSales;      // cumuls pour le contrôle de l'économie
        public int clauseTriggers;
    }

    public static class AiStatCodec
    {
        static readonly System.Globalization.CultureInfo Inv=System.Globalization.CultureInfo.InvariantCulture;
        // id|club|groupe|matchs|minutes|buts|passes|passes clés|somme des notes x100|jaunes|rouges|clean sheets|arrêts|tacles|estimé
        public static string Write(PlayerStatLine l)=>string.Join("|",new[]{l.id,l.club,l.group,l.apps.ToString(Inv),l.minutes.ToString(Inv),l.goals.ToString(Inv),l.assists.ToString(Inv),l.keyPasses.ToString(Inv),
            ((int)Math.Round(l.ratingSum*100)).ToString(Inv),l.yellows.ToString(Inv),l.reds.ToString(Inv),l.cleanSheets.ToString(Inv),l.saves.ToString(Inv),l.tackles.ToString(Inv),l.estimated?"1":"0"});
        public static PlayerStatLine Read(string row,int season)
        {
            var f=row.Split('|');if(f.Length<15)return null;int I(int i)=>int.Parse(f[i],Inv);
            return new PlayerStatLine{id=f[0],club=f[1],group=f[2],season=season,apps=I(3),minutes=I(4),goals=I(5),assists=I(6),keyPasses=I(7),ratingSum=I(8)/100f,yellows=I(9),reds=I(10),cleanSheets=I(11),saves=I(12),tackles=I(13),estimated=f[14]=="1"};
        }
        // Archive : saison|id|club|groupe|matchs|minutes|buts|passes|clean sheets|note moyenne x10|estimé|jaunes|rouges (les deux derniers champs manquent dans les anciennes sauvegardes : 0)
        public static string WriteArchive(PlayerStatLine l)=>string.Join("|",new[]{l.season.ToString(Inv),l.id,l.club,l.group,l.apps.ToString(Inv),l.minutes.ToString(Inv),l.goals.ToString(Inv),l.assists.ToString(Inv),l.cleanSheets.ToString(Inv),
            ((int)Math.Round(l.Rating*10)).ToString(Inv),l.estimated?"1":"0",l.yellows.ToString(Inv),l.reds.ToString(Inv)});
        public static PlayerStatLine ReadArchive(string row)
        {
            var f=row.Split('|');if(f.Length<11)return null;int I(int i)=>int.Parse(f[i],Inv);int apps=I(4);
            return new PlayerStatLine{season=I(0),id=f[1],club=f[2],group=f[3],apps=apps,minutes=I(5),goals=I(6),assists=I(7),cleanSheets=I(8),ratingSum=I(9)/10f*apps,estimated=f[10]=="1",yellows=f.Length>=13?I(11):0,reds=f.Length>=13?I(12):0};
        }
    }
}
