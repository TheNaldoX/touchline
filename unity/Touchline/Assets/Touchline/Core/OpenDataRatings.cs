using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Modele de notes ouvert et deterministe : aucune donnee EA, SoFIFA, Transfermarkt ou Football Manager.
    // Entrees : force du championnat (constantes ci-dessous, ordre de grandeur des coefficients UEFA),
    // richesse relative du club (revenus du modele de jeu), age, poste, niveau de carriere Wikidata
    // (selections P1350, clubs de premiere division), taille, bruit a graine (hachage de l'identifiant).
    public static class OpenDataRatings
    {
        public const int ModelVersion = 1;
        // Points ajoutes pour que la moyenne reelle du championnat (jeunes inclus) retombe sur LeagueMeans.
        const float AgeMixCompensation=2.5f;
        public const float AgeMixCompensationValue=AgeMixCompensation;
        // Notes moyennes visees par championnat (tout l'effectif, 0-100). Choisies pour rester proches de l'echelle
        // sur laquelle le moteur a ete calibre ; c'est un parametre du modele, pas une donnee copiee.
        static readonly Dictionary<string, float> LeagueMeans = new Dictionary<string, float>
        {
            {"eng.1",74},{"esp.1",72},{"ger.1",71},{"ita.1",71},{"fra.1",69},{"por.1",66},{"tur.1",65},{"ned.1",64},{"bel.1",63},
            {"aut.1",62},{"sui.1",62},{"sco.1",62},{"bra.1",68},{"mex.1",66},{"arg.1",65},{"col.1",65},{"ksa.1",64},{"usa.1",64},
            {"eng.2",65},{"ita.2",63},{"ger.2",62},{"esp.2",61},{"fra.2",60},{"sui.2",60},{"sco.2",59},{"ned.2",58},
            // Extension 2026/27 (feat/bdd-extension) : parametres du modele, ordre de grandeur des coefficients UEFA/CAF/CONMEBOL, pas des donnees copiees.
            {"gre.1",61},{"cze.1",61},{"cro.1",59},{"srb.1",57},{"ukr.1",58},{"isr.1",57},{"cyp.1",55},{"hun.1",56},{"mar.1",55},{"alg.1",50},{"tun.1",51},{"egy.1",56},
            {"qat.1",58},{"uae.1",58},{"tha.1",53},{"par.1",57},{"bol.1",50},{"ven.1",50},{"fra.3",56},{"ita.3a",56},{"ita.3b",56},{"ita.3c",56},{"esp.3a",55},{"esp.3b",55}
        };
        public static float LeagueMean(string league,int tier)
        {
            if(league!=null&&LeagueMeans.TryGetValue(league,out var m))return m;
            return tier<=1?62:tier==2?58:tier==3?56:51;
        }
        // Hachage FNV-1a + melange : [0,1) stable pour (identifiant, sel).
        public static double Unit(string id,int salt)
        {
            ulong h=14695981039346656037UL;
            foreach(char c in id??""){h^=c;h*=1099511628211UL;}
            h^=(ulong)(uint)salt*0x9E3779B97F4A7C15UL;h^=h>>30;h*=0xBF58476D1CE4E5B9UL;h^=h>>27;h*=0x94D049BB133111EBUL;h^=h>>31;
            return (h>>11)*(1.0/9007199254740992.0);
        }
        // Approximation gaussienne centree (somme de trois uniformes) dans [-1,1].
        public static double Noise(string id,int salt)=>(Unit(id,salt)+Unit(id,salt+101)+Unit(id,salt+202))*2.0/3.0-1.0;
        public static float AgeRatingOffset(int age)
        {
            if(age<=17)return -11;
            return age<=18?-9:age==19?-7:age==20?-5:age==21?-3.5f:age==22?-2:age==23?-1:age<=30?0:age==31?-1:age==32?-2:age==33?-3:-4-(age-34)*0.8f;
        }
        public static float AgeGrowth(int age)=>age<=18?14:age==19?11:age==20?8:age==21?6:age==22?4:age==23?3:age==24?2:age<=27?1:0;
        // 0..1 : niveau de carriere. Inconnu -> valeur neutre legerement basse.
        public static float CareerLevel(int caps,int topClubs,int careerClubs,bool known)
        {
            if(!known)return .35f;
            float c=Math.Min(1f,caps/80f)*.6f+Math.Min(1f,topClubs/4f)*.3f+Math.Min(1f,careerClubs/8f)*.1f;
            return Math.Max(0f,Math.Min(1f,c));
        }
        public static string Archetype(PlayerData p)
        {
            string r=FootballPositions.Canonical(p.positions!=null&&p.positions.Length>0?p.positions[0]:p.position);
            switch(r)
            {
                case "GK": case "GB": return "GK";
                case "CB": case "DEF": return "CB";
                case "LB": case "RB": case "LWB": case "RWB": return "FB";
                case "DM": return "DM";
                case "CM": case "MIL": case "LM": case "RM": return "CM";
                case "AM": case "SS": return "AM";
                case "LW": case "RW": return "W";
                default: return "ST";
            }
        }
        // Decalages (points) par groupe d'attributs : pace, phys, tech, vision, shoot, defend.
        static readonly Dictionary<string,float[]> Profiles=new Dictionary<string,float[]>
        {
            {"CB",new float[]{0,4,-5,-9,-18,6}},{"FB",new float[]{6,0,-2,-4,-15,0}},{"DM",new float[]{0,3,-1,-1,-10,3}},
            {"CM",new float[]{2,0,2,3,-6,-4}},{"AM",new float[]{5,-6,4,4,0,-14}},{"W",new float[]{10,-6,3,0,0,-18}},
            {"ST",new float[]{9,0,-1,-7,6,-22}},{"GK",new float[]{-30,-20,-35,-35,-50,-50}}
        };
        static readonly string[][] Groups=
        {
            new[]{"acceleration","sprintSpeed"},
            new[]{"strength","jumping","stamina","aggression","balance"},
            new[]{"ballControl","shortPassing","dribbling","agility","composure","reactions"},
            new[]{"vision","longPassing","crossing","curve","freeKickAccuracy"},
            new[]{"finishing","shotPower","longShots","positioning","volleys","penalties","headingAccuracy"},
            new[]{"standingTackle","slidingTackle","interceptions","defensiveAwareness"}
        };
        static readonly string[] GkKeys={"gkDiving","gkHandling","gkKicking","gkPositioning","gkReflexes"};
        // string.GetHashCode est aleatoire par processus : sel stable pour la reproductibilite.
        static int Salt(string k){int h=17;foreach(char c in k)h=h*31+c;return h&0xFFFF;}
        static float Clamp(float v)=>v<5?5:v>99?99:v;
        public static AttributeValue[] BuildAttributes(PlayerData p,string archetype)
        {
            var map=new Dictionary<string,float>();
            var prof=Profiles[archetype];
            for(int g=0;g<Groups.Length;g++)
                foreach(var k in Groups[g])
                    map[k]=p.rating+prof[g]+(float)Noise(p.id,Salt(k))*4f;
            if(archetype=="CB"){map["headingAccuracy"]+=18;map["strength"]+=2;}
            if(archetype=="FB"||archetype=="W"){map["crossing"]+=10;}
            if(archetype=="ST"){map["headingAccuracy"]+=4;}
            if(archetype=="AM"||archetype=="CM"||archetype=="DM"){map["shortPassing"]+=6;map["longPassing"]+=3;}
            // Age : le physique decline apres 29 ans et n'est pas mur avant 21 ans.
            float phys=p.age>29?-1.6f*(p.age-29):p.age<21?-1.5f*(21-p.age):0;
            foreach(var k in new[]{"acceleration","sprintSpeed","stamina"})map[k]+=phys;
            map["strength"]+=p.age<21?-(21-p.age)*2.0f:0;
            if(p.age>27)map["composure"]+=Math.Min(4f,.6f*(p.age-27));
            if(p.heightCm>0){float d=p.heightCm-180;foreach(var k in new[]{"jumping","headingAccuracy","strength"})map[k]+=d*.25f;foreach(var k in new[]{"agility","acceleration"})map[k]-=d*.15f;}
            foreach(var k in GkKeys)map[k]=archetype=="GK"?p.rating+(float)Noise(p.id,Salt(k))*4f+(k=="gkKicking"?-6:0):Math.Max(5f,p.rating-55);
            // Recentre : la moyenne des attributs de champ vaut la note moins 1 (profil plus plat que les bases anterieures, pour garder les statistiques de match).
            var keys=archetype=="GK"?GkKeys.ToList():map.Keys.Where(k=>!GkKeys.Contains(k)).ToList();
            float shift=p.rating-(archetype=="GK"?0:1f)-keys.Average(k=>map[k]);
            foreach(var k in map.Keys.ToList())map[k]=Clamp((float)Math.Round(map[k]+shift));
            float Mean(params string[] ks)=>(float)Math.Round(ks.Average(k=>map[k]));
            map["pac"]=Mean("acceleration","sprintSpeed");map["sho"]=Mean("finishing","shotPower","longShots","positioning");
            map["pas"]=Mean("shortPassing","longPassing","vision","crossing");map["dri"]=Mean("dribbling","agility","balance","ballControl");
            map["def"]=Mean("interceptions","defensiveAwareness","standingTackle","slidingTackle");map["phy"]=Mean("strength","stamina","aggression","jumping");
            return map.OrderBy(kv=>kv.Key,StringComparer.Ordinal).Select(kv=>new AttributeValue{key=kv.Key,value=kv.Value}).ToArray();
        }
        public static long Value(float rating,float potential,int age)
        {
            float eff=age<24?rating+.5f*(potential-rating):rating;
            double v=20000.0*Math.Exp(.17*(eff-40));
            if(age>30)v*=Math.Max(.15,1-.12*(age-30));
            double step=v>=1e6?1e5:1e4;return (long)(Math.Round(v/step)*step);
        }
        public static long Wage(long value)=>Math.Max(1500,(long)Math.Round(value*.0045/50)*50);
        // Note, potentiel, valeur et attributs de tous les joueurs d'un club.
        // clubPercentile : rang de richesse du club dans son championnat (0 = plus modeste, 1 = plus riche).
        public static void RateSquad(IList<PlayerData> squad,float leagueMean,float clubPercentile,Dictionary<string,OpenCareer> career)
        {
            if(squad.Count==0)return;
            var raw=new float[squad.Count];
            for(int i=0;i<squad.Count;i++)
            {
                var p=squad[i];OpenCareer c=null;bool known=career!=null&&career.TryGetValue(p.id,out c);
                raw[i]=.5f*CareerLevel(known?c.caps:0,known?c.topClubs:0,known?c.careerClubs:0,known)+.5f*(float)(Noise(p.id,7)*.5+.5);
            }
            float mean=raw.Average(),sd=(float)Math.Sqrt(raw.Select(r=>(r-mean)*(r-mean)).Average());if(sd<1e-4f)sd=1;
            float clubOffset=(clubPercentile-.5f)*10f;
            for(int i=0;i<squad.Count;i++)
            {
                var p=squad[i];float z=(raw[i]-mean)/sd;
                p.rating=Math.Max(30f,Math.Min(92f,(float)Math.Round(leagueMean+AgeMixCompensation+clubOffset+4.5f*z+AgeRatingOffset(p.age))));
                p.potential=Math.Min(94f,Math.Max(p.rating,(float)Math.Round(p.rating+AgeGrowth(p.age)*(.6f+.4f*(float)Unit(p.id,13)))));
                p.value=Value(p.rating,p.potential,p.age);
                p.valueSource="Modele ouvert Touchline v"+ModelVersion+" (non issu de Transfermarkt)";
                p.attributes=BuildAttributes(p,Archetype(p));
            }
        }
    }
    [Serializable] public class OpenCareer { public int caps,topClubs,careerClubs; }
}
