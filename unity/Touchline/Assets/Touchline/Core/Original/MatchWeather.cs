using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Météo et état de la pelouse d'un match, déduits du pays du stade et de la date (graine fixe : même résultat à chaque lecture).
    // Les effets sont volontairement modestes : roulement du ballon, précision des passes, fatigue.
    [Serializable] public sealed class MatchWeather
    {
        public string kind="clear";   // clear, cloudy, rain, storm, wind, heat, cold
        public float temperature=15,wind=3;   // degrés Celsius, m/s
        public string pitch="sec";            // sec, humide, lourd, gelé

        // Multiplicateur de la décélération du ballon au sol : une pelouse humide accélère un peu le ballon, une pelouse lourde le freine.
        public float RollFactor=>pitch=="humide"?.92f:pitch=="lourd"?1.22f:pitch=="gelé"?1.1f:1f;
        // Multiplicateur de l'imprécision des passes.
        public float PassErrorFactor=>kind=="storm"?1.12f:kind=="rain"?1.06f:kind=="wind"?1f+Math.Min(.12f,Math.Max(0,wind-6f)*.02f):kind=="cold"&&temperature<=0?1.03f:1f;
        // Multiplicateur de la dépense physique.
        public float FatigueFactor=>kind=="heat"?1f+Math.Min(.14f,Math.Max(0,temperature-27f)*.025f):kind=="storm"||pitch=="lourd"?1.05f:1f;

        public string KindLabel=>kind switch{"cloudy"=>"Ciel couvert","rain"=>"Pluie","storm"=>"Orage et grosse pluie","wind"=>"Vent fort","heat"=>"Forte chaleur","cold"=>"Froid vif",_=>"Temps dégagé"};
        public string PitchLabel=>pitch switch{"humide"=>"pelouse humide, ballon rapide","lourd"=>"pelouse lourde, ballon ralenti","gelé"=>"pelouse dure et gelée",_=>"pelouse sèche"};
        public string Summary=>KindLabel+", "+Math.Round(temperature)+" °C, vent "+Math.Round(wind*3.6f)+" km/h, "+PitchLabel;
        // Conséquence expliquée au joueur, vide si le temps est neutre.
        public string Effect
        {
            get
            {
                var parts=new List<string>();
                if(RollFactor>1.05f)parts.Add("le ballon roule moins vite");else if(RollFactor<.97f)parts.Add("le ballon glisse plus vite");
                if(PassErrorFactor>1.04f)parts.Add("les passes sont moins précises");
                if(FatigueFactor>1.03f)parts.Add("la fatigue arrive plus tôt");
                return parts.Count==0?"":"Conséquences : "+string.Join(", ",parts)+".";
            }
        }

        // pays : (été °C, hiver °C, pluie 0-1, vent 0-1, hémisphère sud, été sec)
        static readonly Dictionary<string,(float summer,float winter,float rain,float wind,bool south,bool drySummer)> Climates=new Dictionary<string,(float,float,float,float,bool,bool)>
        {
            {"France",(24,6,.45f,.30f,false,false)},{"Angleterre",(20,5,.62f,.45f,false,false)},{"Écosse",(17,3,.70f,.60f,false,false)},{"Allemagne",(23,1,.45f,.30f,false,false)},
            {"Espagne",(31,10,.20f,.25f,false,true)},{"Italie",(30,8,.28f,.20f,false,true)},{"Portugal",(28,12,.28f,.30f,false,true)},{"Pays-Bas",(21,4,.58f,.55f,false,false)},
            {"Belgique",(22,4,.55f,.40f,false,false)},{"Turquie",(30,6,.25f,.25f,false,true)},{"Pologne",(23,-2,.40f,.30f,false,false)},{"Suède",(20,-3,.40f,.35f,false,false)},
            {"Norvège",(18,-3,.55f,.40f,false,false)},{"Danemark",(20,2,.50f,.55f,false,false)},{"Russie",(23,-9,.35f,.30f,false,false)},{"Grèce",(33,11,.18f,.25f,false,true)},
            {"Suisse",(23,1,.50f,.25f,false,false)},{"Autriche",(24,0,.45f,.25f,false,false)},{"Brésil",(28,24,.45f,.20f,true,false)},{"Argentine",(29,10,.35f,.30f,true,false)},
            {"Mexique",(30,17,.30f,.20f,false,false)},{"Arabie saoudite",(42,20,.03f,.30f,false,true)},{"Qatar",(41,19,.02f,.30f,false,true)},{"Japon",(30,5,.45f,.25f,false,false)},
            {"États-Unis",(30,4,.35f,.30f,false,false)},{"Australie",(28,13,.40f,.30f,true,false)},{"Maroc",(30,14,.15f,.25f,false,true)},{"Égypte",(36,19,.02f,.25f,false,true)}
        };
        static readonly (float summer,float winter,float rain,float wind,bool south,bool drySummer) Temperate=(24,5,.42f,.30f,false,false);

        static float Unit(uint seed,int salt){unchecked{uint h=2166136261u^seed;h=(h^(uint)salt)*16777619u;h^=h>>13;h*=1274126177u;h^=h>>16;return (h&0xFFFFFF)/(float)0x1000000;}}
        public static uint SeedOf(string key,int day){unchecked{uint h=2166136261u;foreach(char c in key??"")h=(h^c)*16777619u;return (h^(uint)day)*16777619u;}}

        public static MatchWeather For(string country,DateTime date,uint seed)
        {
            var c=country!=null&&Climates.TryGetValue(country,out var found)?found:Temperate;
            // Saison : 1 en plein été local, 0 en plein hiver (cosinus sur l'année, décalé pour l'hémisphère sud).
            double dayOfYear=date.DayOfYear+(c.south?182.5:0);float season=(float)(.5-.5*Math.Cos((dayOfYear-20)/365.25*2*Math.PI));
            float temperature=c.winter+(c.summer-c.winter)*season+(Unit(seed,1)-.5f)*8f;
            float rainChance=c.rain*(c.drySummer?.35f+.65f*(1-season):.8f+.4f*(1-season))*.6f;
            float windChance=c.wind*.35f;
            var w=new MatchWeather{temperature=(float)Math.Round(temperature),wind=(float)Math.Round(1.5f+Unit(seed,2)*4f+c.wind*2f,1)};
            float roll=Unit(seed,3),pick=Unit(seed,4);
            if(roll<rainChance){bool heavy=pick<.28f;w.kind=heavy?"storm":"rain";w.pitch=heavy?"lourd":"humide";w.wind+=heavy?3f:1f;if(temperature<=0&&!heavy)w.pitch="gelé";}
            else if(roll<rainChance+windChance){w.kind="wind";w.wind=(float)Math.Round(7f+pick*5f,1);}
            else if(temperature>=29){w.kind="heat";}
            else if(temperature<=2){w.kind="cold";w.pitch=temperature<=-2?"gelé":"sec";}
            else w.kind=pick<.45f?"clear":"cloudy";
            return w;
        }
    }
}

namespace Touchline.Core
{
    public partial class Career
    {
        // Météo prévue pour un match du calendrier : pays du club qui reçoit, date du jour de match. Null sans calendrier (match amical neutre).
        // Même prévision avant le coup d'envoi, depuis la base (présentation d'avant-match).
        public MatchWeather ForecastFor(Fixture fixture,Database db)
        {
            if(fixture==null||life==null||db?.clubs==null)return null;
            var club=db.clubs.FirstOrDefault(c=>c.id==fixture.home);
            return MatchWeather.For(club?.country,Epoch.AddDays(life.day),MatchWeather.SeedOf(fixture.id,life.day));
        }
        public MatchWeather ForecastFor(Fixture fixture,MatchState state)
        {
            if(fixture==null||life==null||state==null)return null;
            string country=state.venueSide==1?state.awayCountry:state.homeCountry;
            return MatchWeather.For(country,Epoch.AddDays(life.day),MatchWeather.SeedOf(fixture.id,life.day));
        }
    }
}
