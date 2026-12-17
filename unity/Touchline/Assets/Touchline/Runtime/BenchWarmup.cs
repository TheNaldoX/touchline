using System;
using Touchline.Core;

namespace Touchline
{
    // Presentation only : remplaçants qui s'échauffent le long de la ligne de touche (aller-retours, aucune influence sur le match).
    public static class BenchWarmup
    {
        public const float TouchlineZ=38.5f;    // m : hors du terrain (demi-largeur 34 m), côté des bancs
        public const float CentreX=-14f,Amplitude=9f; // m : milieu et demi-course de l'aller-retour
        public const float PeriodSeconds=11f;   // s : durée d'un aller-retour complet (vitesse maximale = 2 pi A / T = 5,1 m/s, trot rapide)
        public const float SpacingMetres=1.6f;  // m : écart en z entre deux remplaçants
        public static Point Position(float seconds,int index)
        {
            float phase=index*.9f;                                            // décale les remplaçants pour qu'ils ne courent pas en bloc
            float x=CentreX+Amplitude*(float)Math.Sin(2*Math.PI*seconds/PeriodSeconds+phase);
            return new Point(x,TouchlineZ+index*SpacingMetres);
        }
    }
}
