using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Icône au trait dessinée par Painter2D sur une grille de 24 : nette à toute échelle, couleur du texte de son parent.
    // Un tracé = suite de points ; « c » = cercle (centre x, centre y, rayon).
    public sealed class KitIcon : VisualElement
    {
        const float Grid=24,Stroke=1.9f;
        static readonly Dictionary<string,(float[][] lines,float[][] circles)> Shapes=new Dictionary<string,(float[][],float[][])>
        {
            ["Club"]=(new[]{new float[]{3,11,12,4,21,11},new float[]{5.5f,9.5f,5.5f,20,18.5f,20,18.5f,9.5f},new float[]{10,20,10,14,14,14,14,20}},new float[0][]),
            ["Messages"]=(new[]{new float[]{3,6,21,6,21,18,3,18,3,6},new float[]{3,7,12,13.5f,21,7}},new float[0][]),
            ["Effectif"]=(new[]{new float[]{3,20,3.6f,16.5f,6,14.6f,12,14.6f,14.4f,16.5f,15,20},new float[]{17,14.6f,19.4f,15.6f,21,20}},new[]{new float[]{9,8,3.6f},new float[]{17,9,2.6f}}),
            ["Tactique"]=(new[]{new float[]{4,3,20,3,20,21,4,21,4,3},new float[]{4,12,20,12},new float[]{8.5f,3,8.5f,6.5f,15.5f,6.5f,15.5f,3},new float[]{8.5f,21,8.5f,17.5f,15.5f,17.5f,15.5f,21}},new[]{new float[]{12,12,2.6f}}),
            ["Match"]=(new[]{new float[]{12,8,15.8f,10.8f,14.4f,15.3f,9.6f,15.3f,8.2f,10.8f,12,8},new float[]{12,8,12,3.2f},new float[]{15.8f,10.8f,20.4f,9.4f},new float[]{14.4f,15.3f,17,19},new float[]{9.6f,15.3f,7,19},new float[]{8.2f,10.8f,3.6f,9.4f}},new[]{new float[]{12,12,9}}),
            ["Recrutement"]=(new[]{new float[]{3,8,20,8},new float[]{16,4,20,8,16,12},new float[]{21,16,4,16},new float[]{8,12,4,16,8,20}},new float[0][]),
            ["Plus"]=(new[]{new float[]{4,4,10,4,10,10,4,10,4,4},new float[]{14,4,20,4,20,10,14,10,14,4},new float[]{4,14,10,14,10,20,4,20,4,14},new float[]{14,14,20,14,20,20,14,20,14,14}},new float[0][]),
            ["search"]=(new[]{new float[]{15.5f,15.5f,21,21}},new[]{new float[]{10,10,7}}),
            ["back"]=(new[]{new float[]{15,4,7,12,15,20}},new float[0][]),
            ["forward"]=(new[]{new float[]{9,4,17,12,9,20}},new float[0][]),
        };
        readonly string icon;
        public KitIcon(string icon){this.icon=icon;pickingMode=PickingMode.Ignore;AddToClassList("kit-icon");generateVisualContent+=Draw;}
        public static bool Has(string icon)=>Shapes.ContainsKey(icon);
        void Draw(MeshGenerationContext context)
        {
            if(!Shapes.TryGetValue(icon,out var shape))return;var r=contentRect;float k=Mathf.Min(r.width,r.height)/Grid;if(!(k>0))return;
            var origin=new Vector2(r.x+(r.width-Grid*k)/2,r.y+(r.height-Grid*k)/2);
            var painter=context.painter2D;painter.strokeColor=resolvedStyle.color;painter.lineWidth=Stroke*k;painter.lineCap=LineCap.Round;painter.lineJoin=LineJoin.Round;
            foreach(var line in shape.lines){painter.BeginPath();painter.MoveTo(origin+new Vector2(line[0],line[1])*k);for(int i=2;i<line.Length;i+=2)painter.LineTo(origin+new Vector2(line[i],line[i+1])*k);painter.Stroke();}
            foreach(var c in shape.circles){painter.BeginPath();painter.Arc(origin+new Vector2(c[0],c[1])*k,c[2]*k,0f,360f);painter.Stroke();}
        }
    }
}
