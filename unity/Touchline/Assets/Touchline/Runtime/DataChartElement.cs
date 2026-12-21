using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Courbes simples dessinées avec Painter2D (même technique que RadarChartElement) : grille, une ou deux séries, légende en texte à côté.
    // Pas d'allocation par image : les points sont recalculés seulement quand la géométrie ou les séries changent.
    public sealed class LineChartElement : VisualElement
    {
        const int GridLines=4;
        static readonly Color Grid=new Color(.55f,.65f,.75f,.28f);
        public static readonly Color Us=new Color(.78f,.96f,.20f),Them=new Color(.98f,.62f,.25f);
        readonly List<float[]> series=new List<float[]>();readonly List<Color> colors=new List<Color>();float maxY=1f;
        public LineChartElement(){AddToClassList("dc-line-chart");generateVisualContent+=Draw;}
        public void SetSeries(float max,params (float[] values,Color color)[] data)
        {
            series.Clear();colors.Clear();maxY=Mathf.Max(.1f,max);
            foreach(var (values,color) in data)if(values!=null&&values.Length>1){series.Add(values);colors.Add(color);}
            MarkDirtyRepaint();
        }
        void Draw(MeshGenerationContext ctx)
        {
            var r=contentRect;if(r.width<=0||r.height<=0)return;var p=ctx.painter2D;
            p.lineWidth=1;p.strokeColor=Grid;
            for(int i=0;i<=GridLines;i++){float y=r.yMin+r.height*i/GridLines;p.BeginPath();p.MoveTo(new Vector2(r.xMin,y));p.LineTo(new Vector2(r.xMax,y));p.Stroke();}
            for(int s=0;s<series.Count;s++){
                var v=series[s];p.lineWidth=3;p.strokeColor=colors[s];p.BeginPath();
                for(int i=0;i<v.Length;i++){var pt=new Vector2(r.xMin+r.width*i/(v.Length-1),r.yMax-r.height*Mathf.Clamp01(v[i]/maxY));if(i==0)p.MoveTo(pt);else p.LineTo(pt);}
                p.Stroke();
            }
        }
    }
}
