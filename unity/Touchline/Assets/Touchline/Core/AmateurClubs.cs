using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Petits poucets des coupes nationales : clubs amateurs generes a partir d'un identifiant stable (pays + numero), donc
    // identiques d'une session a l'autre sans rien ajouter a la sauvegarde. Ils vivent dans la base seulement pendant la saison
    // (reserve = true : jamais dans un championnat, ni dans les calculs des clubs reels).
    public static class AmateurClubs
    {
        public const string Prefix="am-";
        public const int PoolPerCountry=64;          // clubs distincts possibles par pays
        public const int MaxPerSeason=64;            // au-dela, la coupe garde son tableau actuel
        public const int SquadSize=16;               // 2 gardiens + 14 joueurs de champ
        public const float BaseRating=46f,RatingSpread=9f;   // niveau 0-100 d'un joueur amateur (une L2 tourne autour de 60)
        public const int MinimumTier=5;              // division fictive : sous toute division reelle
        // Pays dotes d'amateurs : le tableau passe a une puissance de deux dont les clubs pros (divisions 1 et 2) entrent au tour suivant.
        public static readonly string[] Countries={"fra","ger","esp","ita"};

        static readonly Dictionary<string,string[]> Towns=new Dictionary<string,string[]>{
            {"fra",("Saint-Pryvé,Bergerac,Plabennec,Cluses,Pontarlier,Rodez,Thaon,Yzeure,Granville,Louhans,Feurs,Sablé,Guichen,Auch,Lillers,Ambert,Issoudun,Cholet,Vitré,Anglet,Briec,Haguenau,Mauléon,Tulle,Oyonnax,Voiron,Évian,Épinal,Guérande,Bastia-Borgo,Hennebont,Rumilly,Lunel,Aubagne,Bagnols,Sarreguemines,Montluçon,Fougères,Paimpol,Villefranche,Chauray,Aurillac,Cherbourg,Luçon,Rouffach,Dieppe,Mirande,Lannion,Carcassonne,Saint-Lô,Verdun,Gaillac,Millau,Ancenis,Bressuire,Gap,Sedan,Is-sur-Tille,Trélissac,Pau-Billère,Arles,Draguignan,Montceau,Dole").Split(',')},
            {"ger",("Rödinghausen,Lippstadt,Ahlen,Engers,Eddersheim,Weiche,Havelse,Pirmasens,Hoyerswerda,Lotte,Villingen,Meppen,Großaspach,Elversberg,Walldorf,Eichstätt,Teutonia,Aumund,Dassendorf,Bocholt,Gütersloh,Nöttingen,Hallescher,Stendal,Paderborn,Wetzlar,Hanau,Idar,Rielasingen,Buchholz,Verl,Memmingen,Aalen,Straelen,Velbert,Cottbus,Wilhelmshaven,Oberneuland,Bonn,Kaan,Zwickau,Reutlingen,Gießen,Plauen,Wehen,Alzenau,Emden,Norderstedt,Heidenheim,Siegen,Lüneburg,Rastatt,Pforzheim,Ulm,Hamm,Lübeck,Flensburg,Kassel,Fulda,Trier,Erfurt,Weimar,Gera,Jena").Split(',')},
            {"esp",("Calahorra,Mirandés,Tarazona,Arnedo,Lugo,Haro,Ejea,Alcoyano,Ontinyent,Cultural,Ceuta,Tudelano,Sestao,Barakaldo,Cacereño,Mérida,Talavera,Vélez,Antequera,Linares,Yeclano,Mar Menor,Utebo,Teruel,Gernika,Real Unión,Sanse,Rayo Majadahonda,Cornellà,Hospitalet,Terrassa,Olot,Llagostera,Peralada,Formentera,Poblense,Constància,Atlético Baleares,Santanyí,Tenerife B,Maspalomas,Marino,Lorca,Almansa,Villarrobledo,Quintanar,Illescas,Navalcarnero,Marbella,Motril,Estepona,Ceutí,Cieza,Ribadeo,Compostela,Coruxo,Somozas,Pontevedra,Arosa,Silva,Ourense,Boiro,Choco").Split(',')},
            {"ita",("Gubbio,Fermana,Sambenedettese,Pineto,Legnago,Mantova,Lumezzane,Clodiense,Pontedera,Seravezza,Scandicci,Sangiovannese,Livorno,Follonica,Foligno,Arezzo,Ancona,Matelica,Recanatese,Campobasso,Teramo,Chieti,Giulianova,Nocerina,Cavese,Gelbison,Francavilla,Taranto,Altamura,Cerignola,Monopoli,Casarano,Lamezia,Locri,Crotone,Siracusa,Licata,Trapani,Sancataldese,Biancavilla,Ragusa,Carrarese,Ostia,Anzio,Latina,Cynthia,Fondi,Terracina,Cassino,Frosinone,Sorrento,Giugliano,Afragolese,Portici,Scafatese,Ischia,Savoia,Pomigliano,Vigor,Trento,Bolzano,Union Clodiense").Split(',')}};
        static readonly Dictionary<string,string[]> Styles=new Dictionary<string,string[]>{
            {"fra",new[]{"AS","US","FC","SC","AC","Olympique","ES","Étoile Sportive"}},{"ger",new[]{"SV","TSV","FC","VfB","SC","FSV","VfL","SG"}},
            {"esp",new[]{"CD","UD","CF","SD","AD","Real","Club Deportivo","UE"}},{"ita",new[]{"ASD","US","AC","FC","Polisportiva","SSD","Unione Sportiva","Virtus"}}};
        static readonly Dictionary<string,string> CountryNames=new Dictionary<string,string>{{"fra","France"},{"ger","Germany"},{"esp","Spain"},{"ita","Italy"}};
        static readonly Dictionary<string,string[]> Given=new Dictionary<string,string[]>{
            {"fra",new[]{"Mathis","Lucas","Hugo","Théo","Enzo","Nolan","Louis","Axel","Maxime","Kylian","Jules","Rayan","Tom","Yanis","Baptiste","Valentin"}},
            {"ger",new[]{"Jonas","Lukas","Felix","Leon","Maximilian","Tim","Niklas","Paul","Jan","Moritz","Fabian","Tobias","Florian","Marvin","Kevin","Dennis"}},
            {"esp",new[]{"Álvaro","Pablo","Sergio","Adrián","Hugo","Iván","Raúl","Dani","Marcos","Jorge","Rubén","Javi","Nacho","Borja","Aitor","Unai"}},
            {"ita",new[]{"Luca","Matteo","Marco","Andrea","Davide","Simone","Federico","Riccardo","Alessio","Gabriele","Nicola","Stefano","Daniele","Filippo","Mattia","Edoardo"}}};
        static readonly Dictionary<string,string[]> Family=new Dictionary<string,string[]>{
            {"fra",new[]{"Martin","Bernard","Dubois","Moreau","Laurent","Simon","Michel","Lefebvre","Garcia","Roux","Fournier","Girard","Bonnet","Mercier","Faure","Blanc"}},
            {"ger",new[]{"Müller","Schmidt","Schneider","Fischer","Weber","Meyer","Wagner","Becker","Hoffmann","Koch","Richter","Klein","Wolf","Neumann","Schwarz","Krüger"}},
            {"esp",new[]{"García","Martínez","López","Sánchez","Pérez","Gómez","Ruiz","Hernández","Díaz","Moreno","Muñoz","Álvarez","Romero","Navarro","Torres","Domínguez"}},
            {"ita",new[]{"Rossi","Russo","Ferrari","Esposito","Bianchi","Romano","Colombo","Ricci","Marino","Greco","Bruno","Gallo","Conti","De Luca","Costa","Fontana"}}};
        static readonly string[] Colours={"#C8102E","#0055A4","#1B7A3E","#F2BF26","#6A1B9A","#FF7A00","#1C1C1C","#00A3A3","#8B1D2C","#2E4A9A","#D4006E","#4C9F38"};
        // Postes d'un effectif de 16 : 2 gardiens, 5 defenseurs, 5 milieux, 4 attaquants.
        static readonly string[] Roles={"GK","GK","CB","CB","CB","LB","RB","CM","CM","CDM","CAM","RM","ST","ST","LW","RW"};

        public static bool IsAmateurId(string id)=>id!=null&&id.StartsWith(Prefix,StringComparison.Ordinal);
        public static string Id(string country,int k)=>Prefix+country+"-"+k.ToString("00");
        public static string CountryOf(string id){if(!IsAmateurId(id))return null;var p=id.Split('-');return p.Length>=3?p[1]:null;}
        public static bool IsValid(string id)=>IsAmateurId(id)&&Array.IndexOf(Countries,CountryOf(id))>=0&&NumberOf(id)<PoolPerCountry;
        static int NumberOf(string id){var p=id.Split('-');return p.Length>=3&&int.TryParse(p[2],out var k)?k:0;}
        static uint Hash(string s)=>ClubKitCatalogue.Hash(s);

        public static string Name(string country,int k)
        {
            var towns=Towns[country];var styles=Styles[country];
            return styles[(int)(Hash("style/"+country+k)%(uint)styles.Length)]+" "+towns[k%towns.Length];
        }
        public static ClubData Club(string id)
        {
            string country=CountryOf(id);int k=NumberOf(id);if(country==null||!Towns.ContainsKey(country))throw new ArgumentException("Club amateur inconnu : "+id);
            return new ClubData{id=id,name=Name(country,k),league="amateur-"+country,country=CountryNames[country],color=Colours[(int)(Hash("colour/"+id)%(uint)Colours.Length)],
                playable=false,reserve=true,stadium="Stade municipal de "+Towns[country][k%Towns[country].Length],stadiumCapacity=800+(int)(Hash("cap/"+id)%2200),
                annualRevenue=300000+(long)(Hash("rev/"+id)%700000),financeSource="Club amateur généré",sourceSeason="Généré"};
        }
        public static List<PlayerData> Squad(string id)
        {
            string country=CountryOf(id);var list=new List<PlayerData>(SquadSize);
            for(int i=0;i<SquadSize;i++)
            {
                uint h=Hash("player/"+id+"/"+i);string role=Roles[i];
                float rating=Math.Max(30,Math.Min(62,BaseRating+((h%1000)/1000f*2-1)*RatingSpread));
                string group=role=="GK"?"GB":role=="CB"||role=="LB"||role=="RB"?"DEF":role=="ST"||role=="LW"||role=="RW"?"ATT":"MIL";
                var given=Given[country][(int)((h>>8)%16)];var family=Family[country][(int)((h>>16)%16)];
                int age=19+(int)((h>>4)%16);
                list.Add(new PlayerData{id="amp-"+id.Substring(Prefix.Length)+"-"+i.ToString("00"),name=given+" "+family,givenNames=given,surname=family,team=id,position=group,positions=new[]{role},
                    nationality=CountryNames[country],preferredFoot=(h&1)==0?"Droit":"Gauche",age=age,number=i+1,heightCm=170+(int)((h>>12)%20),weightKg=68+(int)((h>>20)%15),
                    rating=(float)Math.Round(rating),potential=(float)Math.Round(rating+(h>>24)%6),fitness=100,morale=75,
                    value=20000+(long)(rating*600),wage=300+(long)(rating*8),birthDate=(2026-age)+"-"+(1+(int)((h>>2)%12)).ToString("00")+"-15",
                    source="Joueur amateur généré",assessment="Joueur fictif d'un club amateur de coupe"});
            }
            return list;
        }
        // Ajoute a la base les clubs amateurs absents (idempotent) ; renvoie le nombre de clubs ajoutes.
        public static int Materialize(Database db,IEnumerable<string> ids)
        {
            var have=new HashSet<string>(db.clubs.Select(c=>c.id));var known=new HashSet<string>(db.players.Select(p=>p.id));var clubs=new List<ClubData>();var players=new List<PlayerData>();
            foreach(var id in ids.Where(IsValid).Distinct())if(!have.Contains(id)){clubs.Add(Club(id));players.AddRange(Squad(id).Where(p=>!known.Contains(p.id)));}
            if(clubs.Count==0)return 0;
            db.clubs=db.clubs.Concat(clubs).ToArray();db.players=db.players.Concat(players).ToArray();return clubs.Count;
        }
        // Nombre d'amateurs voulus et puissance de deux du tableau pour `pros` clubs de division 1-2 et `existing` clubs deja presents sous la division 2.
        public static int TargetAmateurs(int pros,int existing,out int bracket)
        {
            bracket=1;while(bracket<pros||2*bracket-2*pros<existing)bracket*=2;return 2*bracket-2*pros;
        }
        // Choix stable des amateurs d'une saison : tri par empreinte (pays, annee, numero).
        public static List<string> Pick(string country,int year,int count)=>
            Enumerable.Range(0,PoolPerCountry).Select(k=>Id(country,k)).OrderBy(id=>Hash("pick/"+year+"/"+id)).ThenBy(id=>id,StringComparer.Ordinal).Take(count).ToList();
    }
}
