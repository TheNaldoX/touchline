using UnityEngine;

namespace Touchline
{
    // Économie de batterie automatique : au lancement, si la batterie est faible et ne charge pas, la qualité graphique
    // passe en « économie » (30 i/s, post-traitement coupé) ; elle revient au réglage du joueur dès que la batterie
    // est remontée (seuil de retour plus haut : pas d'aller-retour). Désactivable : préférence « battery-saver » (0 = non).
    public static class BatterySaver
    {
        public const string PreferenceKey="battery-saver",QualityKey="render-quality",SavedQualityKey="render-quality-before-saver";
        public const float EnterBelow=.15f,LeaveAbove=.30f;   // niveau de batterie (0–1)
        public const int EconomyQuality=0;

        // Qualité à utiliser. saved : réglage d'origine mémorisé pendant l'économie (−1 = aucune économie en cours).
        // Renvoie la qualité effective ; restore reçoit true si le réglage d'origine doit être rétabli.
        public static int Decide(int quality,int saved,float level,bool charging,bool enabled,out bool saving,out bool restore)
        {
            saving=saved>=0;restore=false;
            if(!enabled){if(saving){restore=true;saving=false;return saved;}return quality;}
            if(level<0)return quality;                                   // niveau inconnu (éditeur, bureau)
            if(!saving){
                if(level<EnterBelow&&!charging&&quality>EconomyQuality){saving=true;return EconomyQuality;}
                return quality;
            }
            if(charging||level>=LeaveAbove){restore=true;saving=false;return saved;}
            return EconomyQuality;
        }
        // Appelé une fois au démarrage, avant RenderBudget.
        public static void Apply()
        {
            bool enabled=PlayerPrefs.GetInt(PreferenceKey,1)==1;int quality=PlayerPrefs.GetInt(QualityKey,1);int saved=PlayerPrefs.GetInt(SavedQualityKey,-1);
            float level=SystemInfo.batteryLevel;bool charging=SystemInfo.batteryStatus==BatteryStatus.Charging||SystemInfo.batteryStatus==BatteryStatus.Full;
            int effective=Decide(quality,saved,level,charging,enabled,out bool saving,out bool restore);
            if(restore){PlayerPrefs.SetInt(QualityKey,effective);PlayerPrefs.DeleteKey(SavedQualityKey);}
            else if(saving&&saved<0){PlayerPrefs.SetInt(SavedQualityKey,quality);PlayerPrefs.SetInt(QualityKey,effective);}
        }
    }
}
