using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Trophée dessiné (Painter2D) : formes originales par famille (bouclier, coupe à anses, plat, sphère sur colonne, globe).
    // Aucun logo ni trophée officiel n'est reproduit. Repère de dessin : 100 x 120, mis à l'échelle de l'élément.
    public sealed class TrophyElement : VisualElement
    {
        static readonly Color Gold=new Color(.93f,.76f,.36f),GoldDark=new Color(.62f,.45f,.14f),GoldLight=new Color(1f,.93f,.68f),
            Silver=new Color(.80f,.84f,.90f),SilverDark=new Color(.45f,.50f,.60f),SilverLight=new Color(.96f,.97f,1f),
Bronze=new Color(.80f,.52f,.30f),BronzeDark=new Color(.50f,.30f,.15f),BronzeLight=new Color(.96f,.74f,.52f),
            Plinth=new Color(.13f,.17f,.29f),PlinthEdge=new Color(.24f,.31f,.50f),Lime=new Color(.776f,.957f,.196f);
        readonly TrophyKind kind;readonly bool career,silver,bronze;
        // career : au moins un titre gagné sous la direction du joueur (plaque citron) ; argent pour les supercoupes, bronze pour les divisions inférieures.
        public TrophyElement(TrophyKind kind,bool career)
        {
            this.kind=kind;this.career=career;silver=kind==TrophyKind.SuperCup;bronze=kind==TrophyKind.LowerLeague;pickingMode=PickingMode.Ignore;AddToClassList("trophy-art");generateVisualContent+=Draw;
        }
        const int HaloRings=12;const float HaloAlpha=.012f,HaloRadius=60f;   // halo : anneaux très peu opaques, pour un dégradé sans bord visible (rayon en unités du repère)
        float scale;Vector2 origin;
        Vector2 P(float x,float y)=>origin+new Vector2(x,y)*scale;
        static void Poly(Painter2D p,Color fill,params Vector2[] points){p.fillColor=fill;p.BeginPath();p.MoveTo(points[0]);for(int i=1;i<points.Length;i++)p.LineTo(points[i]);p.ClosePath();p.Fill();}
        void Disc(Painter2D p,Color fill,float x,float y,float r){p.fillColor=fill;p.BeginPath();p.Arc(P(x,y),r*scale,Angle.Degrees(0),Angle.Degrees(360));p.ClosePath();p.Fill();}
        void Ring(Painter2D p,Color stroke,float x,float y,float r,float width){p.strokeColor=stroke;p.lineWidth=width*scale;p.BeginPath();p.Arc(P(x,y),r*scale,Angle.Degrees(0),Angle.Degrees(360));p.ClosePath();p.Stroke();}
        void Star(Painter2D p,Color fill,float x,float y,float r)
        {
            var points=new Vector2[10];for(int i=0;i<10;i++){float a=-Mathf.PI/2+i*Mathf.PI/5,d=i%2==0?r:r*.42f;points[i]=P(x+Mathf.Cos(a)*d,y+Mathf.Sin(a)*d);}
            Poly(p,fill,points);
        }
        void Draw(MeshGenerationContext ctx)
        {
            var r=contentRect;if(r.width<=0||r.height<=0)return;var p=ctx.painter2D;
            scale=Mathf.Min(r.width/100f,r.height/120f);origin=new Vector2(r.center.x-50*scale,r.yMax-120*scale);
            // Halo de vitrine éclairée derrière le trophée : disques translucides de plus en plus petits.
            for(int i=0;i<HaloRings;i++)Disc(p,new Color(1f,.92f,.62f,HaloAlpha),50,52,HaloRadius*(1f-i/(float)HaloRings));
            Color body=silver?Silver:bronze?Bronze:Gold,dark=silver?SilverDark:bronze?BronzeDark:GoldDark,light=silver?SilverLight:bronze?BronzeLight:GoldLight;
            // Socle commun, avec sa plaque (citron si un titre a été gagné en carrière).
            Poly(p,Plinth,P(24,104),P(76,104),P(80,118),P(20,118));Poly(p,PlinthEdge,P(24,104),P(76,104),P(77,107),P(23,107));
            Poly(p,career?Lime:dark,P(38,110),P(62,110),P(62,115),P(38,115));
            switch(kind){
                case TrophyKind.League:case TrophyKind.LowerLeague:   // bouclier
                    p.fillColor=dark;p.BeginPath();p.MoveTo(P(18,10));p.LineTo(P(82,10));p.LineTo(P(82,50));p.QuadraticCurveTo(P(82,86),P(50,102));p.QuadraticCurveTo(P(18,86),P(18,50));p.ClosePath();p.Fill();
                    p.fillColor=body;p.BeginPath();p.MoveTo(P(23,15));p.LineTo(P(77,15));p.LineTo(P(77,50));p.QuadraticCurveTo(P(77,82),P(50,96));p.QuadraticCurveTo(P(23,82),P(23,50));p.ClosePath();p.Fill();
                    p.fillColor=light;p.BeginPath();p.MoveTo(P(23,15));p.LineTo(P(50,15));p.LineTo(P(50,96));p.QuadraticCurveTo(P(23,82),P(23,50));p.ClosePath();p.Fill();
                    Poly(p,dark,P(23,30),P(77,30),P(77,35),P(23,35));Star(p,dark,50,58,15);break;
                case TrophyKind.Cup:      // coupe à deux anses
                    p.strokeColor=dark;p.lineWidth=5*scale;
                    p.BeginPath();p.MoveTo(P(28,20));p.BezierCurveTo(P(6,18),P(8,48),P(34,50));p.Stroke();
                    p.BeginPath();p.MoveTo(P(72,20));p.BezierCurveTo(P(94,18),P(92,48),P(66,50));p.Stroke();
                    p.fillColor=body;p.BeginPath();p.MoveTo(P(24,12));p.LineTo(P(76,12));p.BezierCurveTo(P(76,48),P(64,62),P(50,64));p.BezierCurveTo(P(36,62),P(24,48),P(24,12));p.ClosePath();p.Fill();
                    p.fillColor=light;p.BeginPath();p.MoveTo(P(24,12));p.LineTo(P(40,12));p.BezierCurveTo(P(40,44),P(44,58),P(50,64));p.BezierCurveTo(P(36,62),P(24,48),P(24,12));p.ClosePath();p.Fill();
                    Poly(p,dark,P(22,8),P(78,8),P(78,14),P(22,14));Poly(p,body,P(46,64),P(54,64),P(56,86),P(44,86));Disc(p,dark,50,76,6);Poly(p,body,P(44,86),P(56,86),P(68,104),P(32,104));break;
                case TrophyKind.SuperCup: // plat sur pied
                    Poly(p,dark,P(44,84),P(56,84),P(66,104),P(34,104));Disc(p,dark,50,48,40);Disc(p,body,50,48,36);Ring(p,light,50,48,27,3);Ring(p,dark,50,48,17,2);Star(p,light,50,48,11);break;
                case TrophyKind.Continental: // sphère étoilée sur colonne
                    Poly(p,body,P(42,60),P(58,60),P(62,94),P(38,94));Poly(p,light,P(42,60),P(49,60),P(47,94),P(38,94));Poly(p,dark,P(34,94),P(66,94),P(70,104),P(30,104));
                    Poly(p,dark,P(36,56),P(64,56),P(60,62),P(40,62));Disc(p,dark,50,34,27);Disc(p,body,50,34,24);
                    p.fillColor=light;p.BeginPath();p.Arc(P(50,34),24*scale,Angle.Degrees(110),Angle.Degrees(250));p.ClosePath();p.Fill();
                    Star(p,GoldLight,50,34,14);Star(p,dark,50,34,8);break;
                default:                  // globe
                    Poly(p,body,P(44,74),P(56,74),P(60,96),P(40,96));Poly(p,dark,P(32,96),P(68,96),P(72,104),P(28,104));
                    Disc(p,dark,50,42,35);Disc(p,body,50,42,32);
                    p.fillColor=light;p.BeginPath();p.Arc(P(50,42),32*scale,Angle.Degrees(110),Angle.Degrees(250));p.ClosePath();p.Fill();
                    p.strokeColor=dark;p.lineWidth=2*scale;
                    p.BeginPath();p.MoveTo(P(18,42));p.LineTo(P(82,42));p.Stroke();
                    p.BeginPath();p.MoveTo(P(50,10));p.BezierCurveTo(P(30,24),P(30,60),P(50,74));p.Stroke();
                    p.BeginPath();p.MoveTo(P(50,10));p.BezierCurveTo(P(70,24),P(70,60),P(50,74));p.Stroke();
                    p.BeginPath();p.MoveTo(P(24,26));p.QuadraticCurveTo(P(50,34),P(76,26));p.Stroke();
                    p.BeginPath();p.MoveTo(P(24,58));p.QuadraticCurveTo(P(50,50),P(76,58));p.Stroke();break;
            }
        }
    }

    // Histoire du club > Trophées : vitrine par étagères (une famille de compétitions par étagère). Le palmarès d'avant la carrière
    // vient de Wikidata (Core/ClubHonours.cs) ; chaque titre gagné ensuite s'ajoute seul, sur la même ligne quand la compétition est la même.
    public sealed partial class TouchlineApp
    {
        const int CabinetSeasonsShown=3;   // saisons citées sous un trophée ; le reste dans la fiche
        static Dictionary<string,List<RealHonour>> realHonours;
        static List<RealHonour> RealHonoursOf(string club)
        {
            realHonours??=ClubHonours.Parse(Resources.Load<TextAsset>(ClubHonours.ResourcePath)?.text);
            return realHonours.TryGetValue(club??"",out var list)?list:null;
        }
        List<CabinetTrophy> TrophyCabinet(string club,List<TrophyLine> room)=>ClubHonours.Cabinet(RealHonoursOf(club),room,id=>Career.CompetitionName(Database,id),ClubHonours.CareerStartYear,
            id=>(Database.leagues?.FirstOrDefault(l=>l.id==id)?.tier??1)>1?TrophyKind.LowerLeague:ClubHonours.KindOfCompetitionId(id));
        VisualElement TrophyShowcase(VisualElement parent,List<CabinetTrophy> cabinet)
        {
            var card=SectionCard(parent,"Vitrine des trophées",name:"story-trophies");card.AddToClassList("trophy-cabinet");
            int total=cabinet.Sum(t=>t.Count),own=cabinet.Sum(t=>t.career.Count),real=total-own;
            if(total==0){Text(card,"Aucun trophée connu pour ce club. Ceux que vous gagnerez s’exposeront ici.","muted").name="trophy-empty";return card;}
            Text(card,total+(total>1?" trophées":" trophée")+(own>0?" · dont "+own+" sous votre direction":""),"trophy-summary").name="trophy-summary";
            foreach(var shelf in cabinet.GroupBy(t=>t.kind).OrderBy(g=>ClubHonours.KindRank(g.Key))){
                Text(card,ClubHonours.KindLabel(shelf.Key).ToUpper(French)+" · "+shelf.Sum(t=>t.Count),"trophy-shelf-title");
                var row=Row(card,"trophy-shelf");row.name="trophy-shelf-"+shelf.Key;
                foreach(var t in shelf){var trophy=t;
                    var box=Button(row,"",()=>TrophyDetail(trophy));box.AddToClassList("trophy-case");box.EnableInClassList("trophy-case-own",trophy.career.Count>0);box.name="trophy-"+ClubHonours.Key(trophy.name);
                    box.Add(new TrophyElement(trophy.kind,trophy.career.Count>0));
                    Text(box,"× "+trophy.Count,"trophy-count").pickingMode=PickingMode.Ignore;Text(box,trophy.name,"trophy-name").pickingMode=PickingMode.Ignore;
                    Text(box,ClubHonours.SeasonsText(trophy,CabinetSeasonsShown),"trophy-seasons").pickingMode=PickingMode.Ignore;
                    if(trophy.career.Count>0)Text(box,"Avec vous × "+trophy.career.Count,"trophy-own").pickingMode=PickingMode.Ignore;}
            }
            if(real>0)Text(card,"Palmarès d’avant votre arrivée : Wikidata (CC0), saisons renseignées seulement. Trophées dessinés pour le jeu.","trophy-source").name="trophy-source";
            return card;
        }
        void TrophyDetail(CabinetTrophy t)
        {
            var panel=Modal(t.name);panel.name="trophy-detail";var body=Scroll(panel);body.name="trophy-detail-list";
            var head=Row(body,"trophy-detail-head");var art=new TrophyElement(t.kind,t.career.Count>0);art.AddToClassList("trophy-art-large");head.Add(art);
            var copy=new VisualElement();copy.AddToClassList("tl-item-copy");head.Add(copy);
            Text(copy,"× "+t.Count,"trophy-count");Text(copy,ClubHonours.KindLabel(t.kind),"muted");
            if(t.career.Count>0)Text(copy,"Dont "+t.career.Count+" sous votre direction","trophy-own");
            if(t.career.Count>0){Text(body,"Sous votre direction","section-title");Text(body,string.Join(" · ",t.career.Select(ClubHonours.SeasonLabel)),"trophy-years-own");}
            if(t.real.Count>0){Text(body,"Avant votre arrivée","section-title");Text(body,string.Join(" · ",t.real),"trophy-years");Text(body,"Source : Wikidata (CC0).","muted");}
        }
    }
}
