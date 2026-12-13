using System;
using Touchline.Core;
using UnityEngine;

namespace Touchline
{
    // Notifications locales Android sans paquet supplementaire (le paquet Mobile Notifications n'est pas dans le projet) :
    // NotificationManager via AndroidJavaObject. Sans effet dans l'editeur et hors Android (journal seulement).
    public static class MobileNotifier
    {
        const string ChannelId="touchline-club",ChannelName="Touchline";
        public static bool Enabled(NotificationKind kind)=>PlayerPrefs.GetInt(MobileNotifications.PreferenceKey(kind),1)==1;
        public static void SetEnabled(NotificationKind kind,bool value){PlayerPrefs.SetInt(MobileNotifications.PreferenceKey(kind),value?1:0);PlayerPrefs.Save();}
        public static bool ForegroundToo{get=>PlayerPrefs.GetInt(MobileNotifications.ForegroundKey,0)==1;set{PlayerPrefs.SetInt(MobileNotifications.ForegroundKey,value?1:0);PlayerPrefs.Save();}}
        // Android 13 et plus : autorisation d'affichage a demander une fois quand une notification est activee.
        public static void RequestPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                if(!UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))UnityEngine.Android.Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
            }catch(Exception e){Debug.LogWarning("Autorisation notifications : "+e.Message);}
#endif
        }
        public static void Post(NotificationRequest request)
        {
            if(request==null||!Enabled(request.kind))return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                using(var service=activity.Call<AndroidJavaObject>("getSystemService","notification")){
                    int sdk;using(var version=new AndroidJavaClass("android.os.Build$VERSION"))sdk=version.GetStatic<int>("SDK_INT");
                    AndroidJavaObject builder;
                    if(sdk>=26){
                        using(var channel=new AndroidJavaObject("android.app.NotificationChannel",ChannelId,ChannelName,3))service.Call("createNotificationChannel",channel);   // 3 = IMPORTANCE_DEFAULT
                        builder=new AndroidJavaObject("android.app.Notification$Builder",activity,ChannelId);
                    }else builder=new AndroidJavaObject("android.app.Notification$Builder",activity);
                    using(builder){
                        int icon;using(var info=activity.Call<AndroidJavaObject>("getApplicationInfo"))icon=info.Get<int>("icon");
                        builder.Call<AndroidJavaObject>("setSmallIcon",icon);builder.Call<AndroidJavaObject>("setContentTitle",request.title??"Touchline");builder.Call<AndroidJavaObject>("setContentText",request.body??"");
                        builder.Call<AndroidJavaObject>("setAutoCancel",true);
                        using(var launch=activity.Call<AndroidJavaObject>("getPackageManager").Call<AndroidJavaObject>("getLaunchIntentForPackage",activity.Call<string>("getPackageName")))
                        using(var pending=new AndroidJavaClass("android.app.PendingIntent").CallStatic<AndroidJavaObject>("getActivity",activity,0,launch,0x04000000|0x08000000))   // FLAG_IMMUTABLE | FLAG_UPDATE_CURRENT
                            builder.Call<AndroidJavaObject>("setContentIntent",pending);
                        using(var notification=builder.Call<AndroidJavaObject>("build"))service.Call("notify",(int)request.kind+1,notification);
                    }
                }
            }catch(Exception e){Debug.LogWarning("Notification locale : "+e.Message);}
#else
            Debug.Log("[notification] "+request.title+" : "+request.body);
#endif
        }
    }
}
