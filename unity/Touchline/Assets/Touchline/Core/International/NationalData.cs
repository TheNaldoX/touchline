using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Selections nationales : etat sauvegarde (CareerWorld.national, absent des anciennes sauvegardes : instance vide) et tables de reference.
    [Serializable] public class NationRating { public string nation;public float elo;public int played; }
    [Serializable] public class NationalFixture { public string id,comp,home,away,group,tie,winner;public int day,round,hg,ag,penHome,penAway,leg;public bool played,knockout,neutral,viaEngine; }   // leg : 0 match sec, 1 et 2 aller et retour
    [Serializable] public class NationalGroup { public string name;public List<string> nations=new List<string>(); }
    [Serializable] public class NationalCompetition
    {
        public string id,kind,confed,champion,runnerUp;public int year,stage,slots,playoffs;public List<string> hosts=new List<string>();public bool qualifying,finished,absent;
        public List<NationalGroup> groups=new List<NationalGroup>();public List<string> field=new List<string>(),qualified=new List<string>();
    }
    [Serializable] public class NationalJob { public string nation,status="open",kind="offer",reason;public int offered,until,requirement; }
    [Serializable] public class NationalAbsence { public string nation,ids,comp;public int start,until,matches;public bool resting;public float fatigue; }
    [Serializable] public class NationalHonour { public int year;public string comp,champion,runnerUp;public int managedStage=-1; }
    [Serializable] public class NationalNews { public int day;public string text; }
    [Serializable] public class NationalHostPlan { public string comp;public List<string> hosts=new List<string>(); }
    [Serializable] public class NationalState
    {
        public List<NationalHostPlan> hostPlans=new List<NationalHostPlan>();
        public Tactic tactic=new Tactic();public bool tacticSwapped;public string[] clubLineup;   // consignes de la sélection (ou du club pendant que l'écran Tactique édite la sélection : voir SetTacticContext)
        public bool initialized;public int seasonBuilt=-1,lastFriendlyDay=-1,lastReviewMonth=-1,serial,lastJobMonth=-1;
        public List<NationRating> ratings=new List<NationRating>();public List<NationalFixture> fixtures=new List<NationalFixture>();
        public List<NationalCompetition> comps=new List<NationalCompetition>();public List<NationalJob> jobs=new List<NationalJob>();
        public List<NationalAbsence> absences=new List<NationalAbsence>();public List<NationalHonour> honours=new List<NationalHonour>();public List<NationalNews> news=new List<NationalNews>();
        public string managed="";public bool alone;public int appointedDay,sackedDay=-100,mustQualify,expectedStage=1;public float federationTrust=60;
        public List<string> squad=new List<string>(),lineup=new List<string>();
    }

    public partial class Career
    {
        // Confederation de chaque nation (noms du catalogue). Nation absente de la table : pas de qualifications ni de phase finale, mais classement et matchs amicaux.
        static readonly Dictionary<string,string> NationConfederations=BuildConfederations();
        static Dictionary<string,string> BuildConfederations()
        {
            var d=new Dictionary<string,string>(StringComparer.Ordinal);
            void Add(string confed,string names){foreach(var n in names.Split('|'))d[n]=confed;}
            Add("UEFA","England|Scotland|Wales|Northern Ireland|Republic of Ireland|France|Germany|Spain|Italy|Portugal|Netherlands|Belgium|Switzerland|Austria|Sweden|Norway|Denmark|Finland|Iceland|Poland|Czechia|Slovakia|Hungary|Romania|Bulgaria|Serbia|Croatia|Slovenia|Bosnia and Herzegovina|Montenegro|North Macedonia|Albania|Kosovo|Greece|Türkiye|Cyprus|Israel|Georgia|Armenia|Azerbaijan|Ukraine|Russia|Belarus|Moldova|Lithuania|Latvia|Estonia|Luxembourg|Malta|Gibraltar|Faroe Islands|Andorra|Liechtenstein|Kazakhstan");
            Add("CONMEBOL","Brazil|Argentina|Uruguay|Colombia|Ecuador|Chile|Peru|Paraguay|Venezuela|Bolivia");
            Add("CONCACAF","USA|Mexico|Canada|Costa Rica|Panama|Jamaica|Honduras|Haiti|Curaçao|Suriname|Guatemala|El Salvador|Trinidad and Tobago|Cuba|Dominican Republic|Grenada|Guadeloupe|Martinique|French Guiana|Guyana|Montserrat|St Lucia|Antigua and Barbuda|St Kitts and Nevis|Puerto Rico|Bermuda|Nicaragua|Sint Maarten|Bonaire|Barbados");
            Add("CAF","Morocco|Senegal|Nigeria|Ghana|Algeria|Tunisia|Egypt|Cameroon|Mali|Côte d'Ivoire|Congo DR|Congo|Cape Verde Islands|Angola|Burkina Faso|Guinea|Guinea-Bissau|Gambia|South Africa|Zimbabwe|Kenya|Gabon|Togo|Zambia|Benin|Sierra Leone|Mauritania|Madagascar|Equatorial Guinea|Central African Republic|Namibia|Mozambique|Tanzania|Rwanda|Malawi|Comoros|Botswana|Liberia|Burundi|Eritrea|Libya|Lesotho|Chad|Niger|Eswatini|Sudan|Mauritius|Somalia|São Tomé e Príncipe|Uganda");
            Add("AFC","Japan|Korea Republic|Saudi Arabia|Australia|China PR|India|Iraq|Iran|Syria|Thailand|Indonesia|United Arab Emirates|Hong Kong|Uzbekistan|Philippines|Jordan|Palestine|Lebanon|Chinese Taipei|Malaysia|Afghanistan|Bangladesh|Qatar|Pakistan|Oman|Sri Lanka|Korea DPR|Yemen");
            Add("OFC","New Zealand|New Caledonia|Vanuatu");
            return d;
        }
        // Orthographes multiples du catalogue ramenees a une seule nation.
        static readonly Dictionary<string,string> NationAliases=new Dictionary<string,string>(StringComparer.Ordinal){
            {"Ivory Coast","Côte d'Ivoire"},{"Turkey","Türkiye"},{"United States","USA"},{"South Korea","Korea Republic"},{"Holland","Netherlands"},{"Czech Republic","Czechia"},
            {"Comoros Islands","Comoros"},{"St. Lucia","St Lucia"},{"St. Kitts and Nevis","St Kitts and Nevis"}};
        public static string NationOf(string raw)=>string.IsNullOrWhiteSpace(raw)||raw=="Non documentée"?"":NationAliases.TryGetValue(raw,out var a)?a:raw;
        public static string NationConfederation(string nation)=>NationConfederations.TryGetValue(nation??"",out var c)?c:"";
        static readonly Dictionary<string,string> NationFrench=new Dictionary<string,string>(StringComparer.Ordinal){
            {"France","France"},{"Germany","Allemagne"},{"Spain","Espagne"},{"England","Angleterre"},{"Italy","Italie"},{"Portugal","Portugal"},{"Netherlands","Pays-Bas"},{"Belgium","Belgique"},{"Switzerland","Suisse"},
            {"Austria","Autriche"},{"Sweden","Suède"},{"Norway","Norvège"},{"Denmark","Danemark"},{"Scotland","Écosse"},{"Wales","Pays de Galles"},{"Northern Ireland","Irlande du Nord"},{"Republic of Ireland","Irlande"},
            {"Poland","Pologne"},{"Czechia","Tchéquie"},{"Croatia","Croatie"},{"Serbia","Serbie"},{"Greece","Grèce"},{"Türkiye","Turquie"},{"Ukraine","Ukraine"},{"Romania","Roumanie"},{"Hungary","Hongrie"},
            {"Slovenia","Slovénie"},{"Slovakia","Slovaquie"},{"Finland","Finlande"},{"Iceland","Islande"},{"Brazil","Brésil"},{"Argentina","Argentine"},{"Uruguay","Uruguay"},{"Colombia","Colombie"},
            {"Ecuador","Équateur"},{"Chile","Chili"},{"Peru","Pérou"},{"Paraguay","Paraguay"},{"Mexico","Mexique"},{"USA","États-Unis"},{"Canada","Canada"},{"Morocco","Maroc"},{"Senegal","Sénégal"},
            {"Nigeria","Nigeria"},{"Ghana","Ghana"},{"Algeria","Algérie"},{"Tunisia","Tunisie"},{"Egypt","Égypte"},{"Cameroon","Cameroun"},{"Côte d'Ivoire","Côte d’Ivoire"},{"South Africa","Afrique du Sud"},
            {"Japan","Japon"},{"Korea Republic","Corée du Sud"},{"Saudi Arabia","Arabie saoudite"},{"Australia","Australie"},{"China PR","Chine"},{"Iran","Iran"},{"Qatar","Qatar"},{"New Zealand","Nouvelle-Zélande"}};
        static readonly Dictionary<string,string> NationFrenchMore=new Dictionary<string,string>(StringComparer.Ordinal){
            {"Albania","Albanie"},{"Andorra","Andorre"},{"Angola","Angola"},{"Armenia","Arménie"},{"Azerbaijan","Azerbaïdjan"},{"Belarus","Biélorussie"},{"Benin","Bénin"},{"Bosnia and Herzegovina","Bosnie-Herzégovine"},{"Bulgaria","Bulgarie"},{"Burkina Faso","Burkina Faso"},{"Burundi","Burundi"},{"Cape Verde Islands","Cap-Vert"},{"Cape Verde","Cap-Vert"},{"Central African Republic","Centrafrique"},{"Chad","Tchad"},{"Comoros","Comores"},{"Congo","Congo"},{"Congo DR","RD Congo"},{"DR Congo","RD Congo"},{"Costa Rica","Costa Rica"},{"Cuba","Cuba"},{"Curaçao","Curaçao"},{"Cyprus","Chypre"},{"Dominican Republic","République dominicaine"},{"El Salvador","Salvador"},{"Equatorial Guinea","Guinée équatoriale"},{"Estonia","Estonie"},{"Gabon","Gabon"},{"Gambia","Gambie"},{"Georgia","Géorgie"},{"Guadeloupe","Guadeloupe"},{"Guinea","Guinée"},{"Guinea-Bissau","Guinée-Bissau"},{"Guyana","Guyana"},{"Haiti","Haïti"},{"Honduras","Honduras"},{"Hong Kong","Hong Kong"},{"India","Inde"},{"Indonesia","Indonésie"},{"Iraq","Irak"},{"Israel","Israël"},{"Jamaica","Jamaïque"},{"Jordan","Jordanie"},{"Kazakhstan","Kazakhstan"},{"Kenya","Kenya"},{"Kosovo","Kosovo"},{"Kuwait","Koweït"},{"Latvia","Lettonie"},{"Lebanon","Liban"},{"Liberia","Liberia"},{"Libya","Libye"},{"Liechtenstein","Liechtenstein"},{"Lithuania","Lituanie"},{"Luxembourg","Luxembourg"},{"Madagascar","Madagascar"},{"Malawi","Malawi"},{"Mali","Mali"},{"Malta","Malte"},{"Martinique","Martinique"},{"Mauritania","Mauritanie"},{"Moldova","Moldavie"},{"Montenegro","Monténégro"},{"Mozambique","Mozambique"},{"Namibia","Namibie"},{"New Caledonia","Nouvelle-Calédonie"},{"Niger","Niger"},{"North Macedonia","Macédoine du Nord"},{"Oman","Oman"},{"Palestine","Palestine"},{"Panama","Panama"},{"Philippines","Philippines"},{"Réunion","La Réunion"},{"Russia","Russie"},{"Rwanda","Rwanda"},{"Sierra Leone","Sierra Leone"},{"Singapore","Singapour"},{"Suriname","Suriname"},{"Syria","Syrie"},{"Tanzania","Tanzanie"},{"Thailand","Thaïlande"},{"Togo","Togo"},{"Trinidad and Tobago","Trinité-et-Tobago"},{"Uganda","Ouganda"},{"United Arab Emirates","Émirats arabes unis"},{"Uzbekistan","Ouzbékistan"},{"Venezuela","Venezuela"},{"Vietnam","Viêt Nam"},{"Zambia","Zambie"},{"Zimbabwe","Zimbabwe"},{"Bolivia","Bolivie"},{"Ethiopia","Éthiopie"},{"Sudan","Soudan"},{"South Sudan","Soudan du Sud"},{"Somalia","Somalie"},{"Eritrea","Érythrée"},{"Lesotho","Lesotho"},{"Botswana","Botswana"},{"Mauritius","Maurice"},{"Seychelles","Seychelles"},{"Bahrain","Bahreïn"},{"Yemen","Yémen"},{"Afghanistan","Afghanistan"},{"Pakistan","Pakistan"},{"Bangladesh","Bangladesh"},{"Malaysia","Malaisie"},{"North Korea","Corée du Nord"},{"Korea DR","Corée du Nord"},{"Chinese Taipei","Taïwan"},{"Taiwan","Taïwan"},{"Turkey","Turquie"},{"Slovak Republic","Slovaquie"},{"Faroe Islands","Îles Féroé"},{"Gibraltar","Gibraltar"},{"San Marino","Saint-Marin"},{"Monaco","Monaco"},{"Nicaragua","Nicaragua"},{"Guatemala","Guatemala"},{"Bermuda","Bermudes"},{"Puerto Rico","Porto Rico"},{"French Guiana","Guyane"},{"Tahiti","Tahiti"}};
        // Pays hôtes annoncés ; hors de cette table : tirage déterministe parmi les meilleures nations de la confédération.
        static readonly Dictionary<string,string[]> KnownHostTable=new Dictionary<string,string[]>(StringComparer.Ordinal){
            {"AFCON2027",new[]{"Kenya","Tanzania","Uganda"}},{"EURO2028",new[]{"England","Scotland","Wales","Republic of Ireland"}},{"WC2030",new[]{"Spain","Portugal","Morocco"}},
            {"EURO2032",new[]{"Italy","Türkiye"}},{"WC2034",new[]{"Saudi Arabia"}}};
        static readonly Dictionary<string,string> NationColors=new Dictionary<string,string>(StringComparer.Ordinal){
            {"France","#1d3f8f"},{"Germany","#e8e8e8"},{"Spain","#c8102e"},{"England","#f2f2f2"},{"Italy","#1f5fbf"},{"Portugal","#9b1230"},{"Netherlands","#f47b20"},{"Belgium","#c8102e"},{"Switzerland","#d52b1e"},
            {"Austria","#c8102e"},{"Sweden","#f4c20d"},{"Norway","#c8102e"},{"Denmark","#c8102e"},{"Scotland","#12306b"},{"Wales","#c8102e"},{"Republic of Ireland","#169b62"},{"Poland","#f2f2f2"},{"Croatia","#d8272e"},
            {"Serbia","#b0242b"},{"Türkiye","#e30a17"},{"Ukraine","#f4d21d"},{"Romania","#fcd116"},{"Hungary","#c8102e"},{"Greece","#1f6fb5"},{"Brazil","#f6d016"},{"Argentina","#74acdf"},{"Uruguay","#5fa3d9"},
            {"Colombia","#f6d016"},{"Ecuador","#f6d016"},{"Chile","#c8102e"},{"Peru","#f2f2f2"},{"Paraguay","#c8102e"},{"Mexico","#1f7a3d"},{"USA","#f2f2f2"},{"Canada","#d52b1e"},{"Morocco","#c1272d"},{"Senegal","#1f8a43"},
            {"Nigeria","#1f8a43"},{"Ghana","#f2f2f2"},{"Algeria","#f2f2f2"},{"Tunisia","#e70013"},{"Egypt","#c8102e"},{"Cameroon","#1f8a43"},{"Côte d'Ivoire","#f77f00"},{"South Africa","#f6c800"},{"Japan","#1c3f94"},
            {"Korea Republic","#c8102e"},{"Saudi Arabia","#0b7a3b"},{"Australia","#f6c800"},{"Iran","#f2f2f2"},{"Qatar","#8a1538"},{"New Zealand","#f2f2f2"}};
        // Couleur principale du maillot domicile d'une sélection (null : pas une nation connue). Repli stable par nom.
        public static string NationColor(string nation)
        {
            if(string.IsNullOrEmpty(nation)||NationConfederation(nation)=="")return null;
            if(NationColors.TryGetValue(nation,out var c))return c;
            uint h=StableIdentity("nation-color/"+nation);return "#"+(60+h%140).ToString("x2")+(60+(h>>8)%140).ToString("x2")+(60+(h>>16)%140).ToString("x2");
        }
        public static string NationLabel(string nation)=>NationFrench.TryGetValue(nation??"",out var f)||NationFrenchMore.TryGetValue(nation??"",out f)?f:nation??"";
        public static string StageLabel(int stage)=>stage<=0?"Non qualifié":stage==1?"Phase de groupes":stage==2?"Huitièmes":stage==3?"Quarts de finale":stage==4?"Demi-finales":stage==5?"Finale":"Vainqueur";
        public static string TournamentLabel(string kind)=>kind=="WC"?"Coupe du monde":kind=="EURO"?"Euro":kind=="COPA"?"Copa América":kind=="AFCON"?"CAN":kind;
    }
}
