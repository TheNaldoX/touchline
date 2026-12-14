using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Étiquettes de noms sous les pastilles d'une composition (générique TV) : aucune ne chevauche sa voisine.
    // 1) largeur maximale selon l'écart réel avec les étiquettes qui partagent la même bande verticale ;
    // 2) police réduite, puis nom tronqué proprement (« DOUKOU. »), puis initiale (« D. ») ;
    // 3) si l'écart reste trop court, étiquettes alternées au-dessus / au-dessous de la pastille.
    // Unités : pixels d'interface (UI Toolkit). Largeur de texte estimée (capitales grasses).
    public static class LineupLabels
    {
        public const float BaseFont=13f,MinFont=9f;        // taille de police (px)
        public const float CharWidth=.66f;                  // largeur moyenne d'une capitale grasse, en fraction de la police
        public const float LineHeight=1.45f;                // hauteur d'étiquette, en fraction de la police (marges comprises)
        public const float Padding=10f;                     // marges intérieures gauche + droite (px)
        public const float Gap=4f;                          // espace minimal entre deux étiquettes (px)
        public const float TokenGap=2f;                     // espace entre la pastille et l'étiquette (px)
        public const int MinTruncatedLetters=3;             // en dessous : initiale seule

        public struct Label { public string text;public float font,width,centerX,top;public bool above; public float Bottom=>top+font*LineHeight; }

        public static float TextWidth(string text,float font)=>(text??"").Length*font*CharWidth+Padding;

        // Plus long texte qui tient dans maxWidth : nom entier à une police décroissante, puis tronqué, puis initiale.
        public static (string text,float font) Fit(string surname,float maxWidth,float baseFont=BaseFont)
        {
            surname=(surname??"").Trim();if(surname.Length==0)return ("",baseFont);
            for(float f=baseFont;f>=MinFont-.001f;f-=1)if(TextWidth(surname,f)<=maxWidth)return (surname,f);
            for(int n=surname.Length-1;n>=MinTruncatedLetters;n--){var t=surname.Substring(0,n).TrimEnd()+".";if(TextWidth(t,MinFont)<=maxWidth)return (t,MinFont);}
            return (surname.Substring(0,1)+".",MinFont);
        }

        // centers : centres des pastilles (px depuis le coin haut-gauche du terrain) ; token : diamètre des pastilles.
        public static Label[] Layout(IList<(float x,float y)> centers,IList<string> surnames,float pitchWidth,float token,float baseFont=BaseFont)
        {
            int n=centers.Count;var labels=new Label[n];if(n==0)return labels;
            float rowBand=token+baseFont*LineHeight; // deux pastilles plus proches que cela verticalement : leurs étiquettes peuvent se toucher
            // Côté : alternance au-dessus/au-dessous dans une rangée quand le nom entier à police minimale ne tient pas.
            var above=new bool[n];
            foreach(var row in Rows(centers,rowBand)){
                var sorted=row.OrderBy(i=>centers[i].x).ToList();bool tight=false;
                for(int k=1;k<sorted.Count;k++){int a=sorted[k-1],b=sorted[k];float need=(TextWidth(surnames[a],MinFont)+TextWidth(surnames[b],MinFont))/2+Gap;if(centers[b].x-centers[a].x<need)tight=true;}
                if(tight)for(int k=0;k<sorted.Count;k++)above[sorted[k]]=k%2==1;
            }
            float height=baseFont*LineHeight;
            float Top(int i)=>above[i]?centers[i].y-token/2-TokenGap-height:centers[i].y+token/2+TokenGap;
            for(int i=0;i<n;i++){
                float max=2*Math.Min(centers[i].x,pitchWidth-centers[i].x); // reste dans le terrain
                for(int j=0;j<n;j++){
                    if(j==i||Math.Abs(Top(i)-Top(j))>=height)continue; // bandes verticales disjointes
                    max=Math.Min(max,Math.Abs(centers[j].x-centers[i].x)-Gap); // chacun au plus la moitié de l'écart de part et d'autre
                }
                var (text,font)=Fit(surnames[i],Math.Max(0,max),baseFont);
                labels[i]=new Label{text=text,font=font,width=TextWidth(text,font),centerX=centers[i].x,top=Top(i),above=above[i]};
            }
            return labels;
        }
        static IEnumerable<List<int>> Rows(IList<(float x,float y)> centers,float band)
        {
            var order=Enumerable.Range(0,centers.Count).OrderBy(i=>centers[i].y).ToList();var row=new List<int>();
            foreach(var i in order){if(row.Count>0&&centers[i].y-centers[row[0]].y>band/2){yield return row;row=new List<int>();}row.Add(i);}
            if(row.Count>0)yield return row;
        }
        public static bool Overlap(Label a,Label b)=>
            a.centerX-a.width/2<b.centerX+b.width/2-.01f&&b.centerX-b.width/2<a.centerX+a.width/2-.01f&&a.top<b.Bottom-.01f&&b.top<a.Bottom-.01f;
    }
}
