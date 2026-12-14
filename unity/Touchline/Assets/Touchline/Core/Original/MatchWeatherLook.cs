using System;

namespace Touchline.Core
{
    // Rendu de la météo dans la scène 3D, choisi depuis MatchWeather (logique pure, testable sans Unity).
    // Toutes les valeurs sont des intensités 0–1 ; 0 partout = rendu habituel (temps dégagé).
    public readonly struct MatchWeatherLook
    {
        public readonly float overcast;  // ciel couvert : soleil voilé, ombres douces, ciel gris
        public readonly float rain;      // densité des traînées de pluie
        public readonly float wetness;   // pelouse mouillée : plus sombre, reflets
        public readonly float frost;     // pelouse gelée : givre pâle
        public readonly float haze;      // brume : brouillard plus proche
        public readonly float slant;     // inclinaison de la pluie (m horizontaux par m de chute), selon le vent

        public MatchWeatherLook(float overcast,float rain,float wetness,float frost,float haze,float slant)
        {this.overcast=Clamp(overcast);this.rain=Clamp(rain);this.wetness=Clamp(wetness);this.frost=Clamp(frost);this.haze=Clamp(haze);this.slant=Math.Max(-MaxSlant,Math.Min(MaxSlant,slant));}

        public bool IsNeutral=>overcast<=0&&rain<=0&&wetness<=0&&frost<=0&&haze<=0;
        public static readonly MatchWeatherLook Neutral=default;

        // Couverture nuageuse par type de temps.
        public const float CloudyOvercast=.7f,WindOvercast=.4f,RainOvercast=.85f,StormOvercast=1f,ColdOvercast=.35f;
        // Densité de pluie : pluie normale, orage.
        public const float RainDensity=.55f,StormDensity=1f;
        // Pelouse : humide, lourde (gorgée d'eau).
        public const float DampWetness=.6f,HeavyWetness=1f;
        // Brume : pluie, orage, froid vif, chaleur (air laiteux).
        public const float RainHaze=.25f,StormHaze=.5f,ColdHaze=.35f,HeatHaze=.15f;
        // Vent → inclinaison : m/s au-delà desquels la pluie penche, pente par m/s, pente maximale.
        public const float SlantCalmWind=2f,SlantPerWind=.035f,MaxSlant=.35f;

        // Choix des effets ; enabled=false (réglage « Effets météo » désactivé) ou météo absente : rendu neutre.
        public static MatchWeatherLook For(MatchWeather weather,bool enabled=true)
        {
            if(!enabled||weather==null)return Neutral;
            float overcast=0,rain=0,wetness=0,frost=0,haze=0;
            switch(weather.kind)
            {
                case "cloudy":overcast=CloudyOvercast;break;
                case "wind":overcast=WindOvercast;break;
                case "rain":overcast=RainOvercast;rain=RainDensity;haze=RainHaze;break;
                case "storm":overcast=StormOvercast;rain=StormDensity;haze=StormHaze;break;
                case "cold":overcast=ColdOvercast;haze=ColdHaze;break;
                case "heat":haze=HeatHaze;break;
            }
            switch(weather.pitch)
            {
                case "humide":wetness=DampWetness;break;
                case "lourd":wetness=HeavyWetness;break;
                case "gelé":frost=1;break;
            }
            float slant=rain>0?Math.Max(0,weather.wind-SlantCalmWind)*SlantPerWind:0;
            return new MatchWeatherLook(overcast,rain,wetness,frost,haze,slant);
        }

        static float Clamp(float v)=>float.IsNaN(v)?0:Math.Max(0,Math.Min(1,v));
    }
}
