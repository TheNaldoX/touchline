using System;

namespace Touchline.Core
{
    // Lecture d'une fenetre de mesures de fluidite : dit en une phrase ou part le temps d'une image lente.
    // Logique pure (testee hors Unity) ; PerfMonitor fournit les moyennes mesurees sur l'appareil.
    public static class PerfDiagnosis
    {
        public const float SmoothMargin=1.2f;   // une image jusqu'a 1,2 x la duree visee est dite fluide
        public const float Dominant=.65f;       // part de l'image a partir de laquelle un poste est dit limitant
        public const int ThermalSevere=3;       // PowerManager.THERMAL_STATUS_SEVERE (Android 10+) : le systeme bride l'appareil
        // frameMs : duree moyenne d'une image ; mainMs, renderMs, gpuMs : fil principal, fil de rendu, GPU (0 ou moins = inconnu) ;
        // sections : temps des postes du match (simulation, poses...) ; thermal : etat thermique Android (-1 inconnu) ; powerSave : economie d'energie du systeme.
        public static string Verdict(float frameMs,float mainMs,float renderMs,float gpuMs,float[] sections,string[] names,int targetFps,int thermal,bool powerSave)
        {
            float target=1000f/Math.Max(1,targetFps);
            if(frameMs<=target*SmoothMargin)return "fluide";
            string state=thermal>=ThermalSevere?" ; appareil en surchauffe (etat "+thermal+"), bride par le systeme":powerSave?" ; economie d'energie du systeme active":"";
            if(gpuMs>0&&gpuMs>=frameMs*Dominant)return "GPU limitant (rendu des pixels) : baisser la resolution 3D, les ombres ou le post-traitement"+state;
            if(mainMs>0&&mainMs>=frameMs*Dominant){
                int worst=-1;float sum=0;if(sections!=null)for(int i=0;i<sections.Length;i++){sum+=sections[i];if(worst<0||sections[i]>sections[worst])worst=i;}
                if(worst>=0&&sections[worst]>=mainMs*.4f)return "fil principal limitant, poste « "+(names!=null&&worst<names.Length?names[worst]:worst.ToString())+" »"+state;
                if(sum<mainMs*.5f)return "fil principal limitant hors des postes du match (interface, moteur Unity, ramasse-miettes)"+state;
                return "fil principal limitant, reparti entre les postes du match"+state;
            }
            if(renderMs>0&&renderMs>=frameMs*Dominant)return "fil de rendu limitant (nombre d'appels de rendu)"+state;
            if(mainMs>0||gpuMs>0)return "images longues sans processeur ni GPU occupes : cadence imposee par le systeme (bridage, economie d'energie, synchronisation de l'ecran)"+state;
            return "cause non lisible : temps CPU et GPU non fournis par l'appareil"+state;
        }
    }
}
