using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Momentum : une barre par minute, vers le haut quand le club dirigé pousse, vers le bas quand c'est l'adversaire ; buts en pastilles.
    // Dessin Painter2D, recalculé seulement quand les données ou la géométrie changent.
    public sealed class MomentumChartElement : VisualElement
    {
        const float GoalBand=14,GoalRadius=5;   // bandes haute et basse réservées aux pastilles de but, rayon d'une pastille (px)
        const int HalfTimeMinute=45;
        static readonly Color Grid=new Color(.55f,.65f,.75f,.45f);
        float[] values=new float[0];float peak=1;readonly List<(int minute,int side)> goals=new List<(int,int)>();
        public MomentumChartElement(){AddToClassList("dc-momentum");generateVisualContent+=Draw;}
        public void SetData(float[] balance,float max,IEnumerable<(int minute,int side)> scored)
        {
            values=balance??new float[0];peak=Mathf.Max(.1f,max);goals.Clear();if(scored!=null)goals.AddRange(scored);MarkDirtyRepaint();
        }
        void Draw(MeshGenerationContext ctx)
        {
            var r=contentRect;if(r.width<=0||r.height<=2*GoalBand||values.Length==0)return;var p=ctx.painter2D;
            float mid=r.center.y,half=r.height/2-GoalBand,step=r.width/values.Length;
            for(int m=0;m<values.Length;m++){
                float v=Mathf.Clamp(values[m]/peak,-1,1);if(Mathf.Abs(v)<.01f)continue;
                float x0=r.xMin+step*m+step*.1f,x1=r.xMin+step*(m+1)-step*.1f,y=mid-v*half;
                p.fillColor=v>0?LineChartElement.Us:LineChartElement.Them;
                p.BeginPath();p.MoveTo(new Vector2(x0,mid));p.LineTo(new Vector2(x1,mid));p.LineTo(new Vector2(x1,y));p.LineTo(new Vector2(x0,y));p.ClosePath();p.Fill();
            }
            p.lineWidth=1;p.strokeColor=Grid;
            p.BeginPath();p.MoveTo(new Vector2(r.xMin,mid));p.LineTo(new Vector2(r.xMax,mid));p.Stroke();
            float halfTime=r.xMin+r.width*HalfTimeMinute/values.Length;
            p.BeginPath();p.MoveTo(new Vector2(halfTime,r.yMin));p.LineTo(new Vector2(halfTime,r.yMax));p.Stroke();
            foreach(var (minute,side) in goals){
                int m=Mathf.Clamp(minute,0,values.Length-1);var at=new Vector2(r.xMin+step*(m+.5f),side==0?r.yMin+GoalBand/2:r.yMax-GoalBand/2);
                p.fillColor=Color.white;p.strokeColor=side==0?LineChartElement.Us:LineChartElement.Them;p.lineWidth=2;
                p.BeginPath();p.Arc(at,GoalRadius,Angle.Degrees(0),Angle.Degrees(360));p.ClosePath();p.Fill();p.Stroke();
            }
        }
    }

    // Traits du réseau de passes, posés sur le terrain : épaisseur et opacité selon le nombre de passes échangées.
    public sealed class PassNetworkLines : VisualElement
    {
        const float MinWidth=1.5f,MaxWidth=9f;   // px
        readonly List<(Vector2 a,Vector2 b,float weight)> lines=new List<(Vector2,Vector2,float)>();
        public PassNetworkLines(){AddToClassList("dc-net-lines");pickingMode=PickingMode.Ignore;generateVisualContent+=Draw;}
        // a et b : positions 0-1 sur le terrain ; weight : 0-1, part du lien le plus utilisé.
        public void SetData(IEnumerable<(Vector2 a,Vector2 b,float weight)> data){lines.Clear();if(data!=null)lines.AddRange(data);MarkDirtyRepaint();}
        void Draw(MeshGenerationContext ctx)
        {
            var r=contentRect;if(r.width<=0||r.height<=0)return;var p=ctx.painter2D;
            foreach(var (a,b,weight) in lines){
                float w=Mathf.Clamp01(weight);p.lineWidth=Mathf.Lerp(MinWidth,MaxWidth,w);p.strokeColor=new Color(1f,1f,1f,Mathf.Lerp(.25f,.9f,w));
                p.BeginPath();p.MoveTo(new Vector2(r.xMin+r.width*a.x,r.yMin+r.height*a.y));p.LineTo(new Vector2(r.xMin+r.width*b.x,r.yMin+r.height*b.y));p.Stroke();
            }
        }
    }
}
