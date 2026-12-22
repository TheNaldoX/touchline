using System;

namespace Touchline.Core
{
    // Reglages deduits d'un cran de degradation (0 = reglages du profil, jamais plus chers). Logique pure, sans Unity :
    // RenderBudget applique ces valeurs a l'asset URP, aux joueurs et au post-traitement.
    public readonly struct QualityStep
    {
        public readonly int index;
        public readonly float scaleFactor;          // x plafond de resolution 3D
        public readonly int msaaMax;                // echantillons MSAA maximum (1 = aucun)
        public readonly int shadowCascades;         // 0 = ne pas toucher
        public readonly int shadowResolutionMax;    // 0 = ne pas toucher
        public readonly float shadowDistanceFactor; // x distance d'ombre du profil
        public readonly bool postProcessOff;        // plus de post-traitement (etalonnage, vignette, bloom)
        public readonly int farPlayerStride;        // 1 = tous les joueurs chaque image ; 2 = joueurs lointains (LOD le plus bas) une image sur deux
        public readonly int fps;                    // cadence visee
        public QualityStep(int index,float scale,int msaa,int cascades,int shadowRes,float shadowDist,bool postOff,int stride,int fps)
        {this.index=index;scaleFactor=scale;msaaMax=msaa;shadowCascades=cascades;shadowResolutionMax=shadowRes;shadowDistanceFactor=shadowDist;postProcessOff=postOff;farPlayerStride=stride;this.fps=fps;}
    }

    public static class QualitySteps
    {
        public const int Max=5;
        // Echelle cumulative : chaque cran garde les economies des precedents.
        //  1 joueurs lointains animes une image sur deux, ombres un peu plus courtes
        //  2 une seule cascade d'ombre, carte d'ombre 1024, ombres 30 % plus courtes
        //  3 plus de MSAA
        //  4 plus de post-traitement, resolution x0,85
        //  5 30 images/s stables (demi-cadence : le GPU et le CPU ont deux fois plus de temps), carte d'ombre 512
        public static QualityStep At(int step,int baseFps)
        {
            step=Math.Max(0,Math.Min(Max,step));
            switch(step){
                case 0:return new QualityStep(0,1f,4,0,0,1f,false,1,baseFps);
                case 1:return new QualityStep(1,1f,4,0,0,.85f,false,2,baseFps);
                case 2:return new QualityStep(2,1f,4,1,1024,.7f,false,2,baseFps);
                case 3:return new QualityStep(3,1f,1,1,1024,.7f,false,2,baseFps);
                case 4:return new QualityStep(4,.85f,1,1,1024,.7f,true,2,baseFps);
                default:return new QualityStep(5,.85f,1,1,512,.6f,true,2,30);
            }
        }
    }

    // Decide, depuis les durees d'image reelles, quand degrader (ou rendre) un cran de qualite pendant un match.
    // Fenetres de 3 s : deux fenetres lentes de suite font monter d'un cran ; dix fenetres tres rapides (30 s) font redescendre.
    // Au cran maximum (30 images/s) on ne remonte pas : la cadence plafonnee empeche de mesurer la marge.
    public sealed class QualityGovernor
    {
        public const float WindowSeconds=3f,WarmupSeconds=4f,SlowRatio=1.25f,FastRatio=.72f;
        public const int SlowWindowsToDegrade=2,FastWindowsToRecover=10;
        float sum,time,warm;int count,slow,fast;
        public int Step{get;private set;}
        public int Changes{get;private set;}
        public void Reset(int step=0){Step=Math.Max(0,Math.Min(QualitySteps.Max,step));sum=time=warm=0;count=slow=fast=0;}
        // frameMs : duree de l'image ; targetMs : duree visee a la cadence du cran courant ; dt : secondes reelles de l'image.
        // Renvoie true si le cran a change.
        public bool Observe(float frameMs,float targetMs,float dt)
        {
            if(float.IsNaN(frameMs)||float.IsInfinity(frameMs)||frameMs<=0||targetMs<=0||dt<=0)return false;
            if(warm<WarmupSeconds){warm+=dt;return false;}
            sum+=Math.Min(frameMs,100f);count++;time+=dt;
            if(time<WindowSeconds)return false;
            float average=sum/count;sum=0;count=0;time=0;
            if(average>targetMs*SlowRatio){
                fast=0;slow++;
                if((slow>=SlowWindowsToDegrade||average>targetMs*2f)&&Step<QualitySteps.Max){Step++;slow=0;Changes++;warm=WarmupSeconds-1f;return true;} // 1 s de repit apres un changement
                return false;
            }
            slow=0;
            if(average<targetMs*FastRatio&&Step>0&&Step<QualitySteps.Max){
                if(++fast>=FastWindowsToRecover){Step--;fast=0;Changes++;warm=WarmupSeconds-1f;return true;}
            }else fast=0;
            return false;
        }
    }

    // Statistiques de fluidite d'une serie d'images (ms) : moyenne, 1 % bas (fps de la moyenne du 1 % d'images les plus lentes), pires temps.
    public static class FrameStatistics
    {
        public readonly struct Result
        {
            public readonly int count;public readonly float averageMs,fps,p95Ms,p99Ms,worstMs,lowOnePercentFps;
            public Result(int count,float avg,float p95,float p99,float worst,float low){this.count=count;averageMs=avg;fps=avg>0?1000f/avg:0;p95Ms=p95;p99Ms=p99;worstMs=worst;lowOnePercentFps=low;}
        }
        public static Result Of(float[] ms,int count)
        {
            count=Math.Max(0,Math.Min(count,ms==null?0:ms.Length));
            if(count==0)return new Result(0,0,0,0,0,0);
            var sorted=new float[count];Array.Copy(ms,sorted,count);Array.Sort(sorted);
            double sum=0;for(int i=0;i<count;i++)sum+=sorted[i];
            int tail=Math.Max(1,(int)Math.Ceiling(count*.01));double worstSum=0;for(int i=count-tail;i<count;i++)worstSum+=sorted[i];
            float low=worstSum>0?(float)(1000.0/(worstSum/tail)):0;
            return new Result(count,(float)(sum/count),sorted[Math.Max(0,(int)Math.Ceiling(count*.95)-1)],sorted[Math.Max(0,(int)Math.Ceiling(count*.99)-1)],sorted[count-1],low);
        }
    }
}
