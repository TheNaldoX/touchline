using System;

namespace Touchline.Analysis
{
    // Classement des matchs par écart de niveau (points de rating, échelle 0-99) et résultat du favori.
    public static class StrengthBuckets
    {
        // Bornes basses des classes : équilibré, léger favori, favori net, très grand écart.
        public static readonly float[] Lower={0f,3f,6f,10f};
        public static int Index(float gap)
        {
            float a=Math.Abs(gap);int k=0;
            for(int i=1;i<Lower.Length;i++)if(a>=Lower[i])k=i;
            return k;
        }
        // +1 victoire du favori, 0 nul, -1 défaite. diff>=0 : le domicile est le favori.
        public static int FavouriteResult(float diff,int homeGoals,int awayGoals)
        {
            int margin=diff>=0?homeGoals-awayGoals:awayGoals-homeGoals;
            return Math.Sign(margin);
        }
    }
}
