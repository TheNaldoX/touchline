using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Cartes à partager (PNG 1080 x 1350) : bilan de saison, composition, fiche joueur. Rendu hors écran par ShareImage, charte Touchline (marine + lime).
    public sealed partial class TouchlineApp
    {
        const int ShareMargin=64,SharePitchHeight=760,ShareTopAttributes=6;
        static Label ShareText(VisualElement parent,string text,int size,Color color,bool bold=false)
        {
            var l=new Label(text);l.style.fontSize=size;l.style.color=color;l.style.whiteSpace=WhiteSpace.Normal;if(bold)l.style.unityFontStyleAndWeight=FontStyle.Bold;parent.Add(l);return l;
        }
        static VisualElement ShareFrame(VisualElement root,string eyebrow,string title)
        {
            var frame=new VisualElement();frame.style.flexGrow=1;frame.style.paddingLeft=frame.style.paddingRight=ShareMargin;frame.style.paddingTop=ShareMargin;frame.style.paddingBottom=ShareMargin;root.Add(frame);
            var bar=new VisualElement();bar.style.height=8;bar.style.width=160;bar.style.backgroundColor=ShareImage.Accent;bar.style.marginBottom=28;frame.Add(bar);
            ShareText(frame,eyebrow.ToUpperInvariant(),30,ShareImage.Accent,true);ShareText(frame,title,64,ShareImage.Text,true).style.marginBottom=24;
            return frame;
        }
        static void ShareFooter(VisualElement frame)
        {
            var spacer=new VisualElement();spacer.style.flexGrow=1;frame.Add(spacer);ShareText(frame,"TOUCHLINE · jeu de gestion de football",28,ShareImage.Muted);
        }
        static VisualElement SharePanel(VisualElement parent)
        {
            var p=new VisualElement();p.style.backgroundColor=ShareImage.Panel;p.style.borderTopLeftRadius=p.style.borderTopRightRadius=p.style.borderBottomLeftRadius=p.style.borderBottomRightRadius=28;
            p.style.paddingLeft=p.style.paddingRight=36;p.style.paddingTop=p.style.paddingBottom=28;p.style.marginBottom=24;parent.Add(p);return p;
        }
        static void ShareStat(VisualElement parent,string label,string value)
        {
            var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.justifyContent=Justify.SpaceBetween;row.style.marginBottom=10;parent.Add(row);
            ShareText(row,label,36,ShareImage.Muted);ShareText(row,value,36,ShareImage.Text,true);
        }

        void ShareCard(string name,string text,Action<VisualElement> build)
        {
            CloseModal();Message("Création de l’image…");
            StartCoroutine(ShareImage.Render(build,ShareImage.CardWidth,ShareImage.CardHeight,png=>{
                CloseModal();if(png==null){Message("L’image n’a pas pu être créée.");return;}
                var path=ShareImage.Save(png,name);if(!ShareImage.OpenShareSheet(png,name,text))Message("Image enregistrée : "+path);
            }));
        }

        void ShareSeasonSummary()
        {
            var club=Career.club;string clubName=ClubName(club);var division=Career.world.divisions.FirstOrDefault(d=>d.clubs.Contains(club));
            var table=division!=null?Career.Table(division.id):null;int rank=table==null?0:table.FindIndex(t=>t.club==club)+1;var row=rank>0?table[rank-1]:null;
            var book=Career.RecordBook(club);var scorers=Career.AllTimeScorers(club,3);int titles=Career.world.honours.Count(h=>h.club==club);
            string year=Career.world.year+" / "+(Career.world.year+1);
            ShareCard("bilan-"+Career.world.year,clubName+" · bilan de saison "+year,root=>{
                var frame=ShareFrame(root,"Saison "+year,clubName);
                var league=SharePanel(frame);ShareText(league,division!=null?CompetitionLabel(division.id):"Championnat",34,ShareImage.Muted);
                ShareText(league,rank>0?rank+(rank==1?"er":"e")+" sur "+table.Count:"—",120,ShareImage.Accent,true);
                if(row!=null){ShareStat(league,"Points",row.points.ToString());ShareStat(league,"Bilan",row.won+" V · "+row.draw+" N · "+row.lost+" D");ShareStat(league,"Buts",row.gf+" – "+row.ga+" ("+(row.gf-row.ga>=0?"+":"")+(row.gf-row.ga)+")");}
                var honours=SharePanel(frame);ShareText(honours,"Palmarès",34,ShareImage.Muted);ShareText(honours,titles+(titles>1?" trophées":" trophée")+" depuis votre arrivée",44,ShareImage.Text,true);
                if(book.seasons.Count>0){var last=book.seasons.OrderByDescending(s=>s.year).First();ShareText(honours,"Dernière saison : "+last.rank+"e · "+last.points+" pts"+(last.cup!=null?" · "+last.cup:""),34,ShareImage.Muted);}
                var top=SharePanel(frame);ShareText(top,"Meilleurs buteurs",34,ShareImage.Muted);
                foreach(var s in scorers)ShareStat(top,s.name,s.goals+" buts");if(scorers.Count==0)ShareText(top,"Aucun but enregistré pour l’instant.",36,ShareImage.Text);
                ShareFooter(frame);
            });
        }
        string CompetitionLabel(string id)=>Database.leagues?.FirstOrDefault(l=>l.id==id)?.name??id;

        void ShareLineup()
        {
            var slots=Career.tactic.withoutBall;string clubName=ClubName(Career.club);string formation=Career.tactic.formation;var ids=Career.lineup;
            ShareCard("composition-"+Career.life.day,clubName+" · composition en "+formation,root=>{
                var frame=ShareFrame(root,"Composition · "+formation,clubName);
                var pitch=new VisualElement();pitch.style.height=SharePitchHeight;pitch.style.backgroundColor=C32(33,110,58,255);pitch.style.borderTopLeftRadius=pitch.style.borderTopRightRadius=pitch.style.borderBottomLeftRadius=pitch.style.borderBottomRightRadius=28;
                pitch.style.borderTopWidth=pitch.style.borderBottomWidth=pitch.style.borderLeftWidth=pitch.style.borderRightWidth=4;pitch.style.borderTopColor=pitch.style.borderBottomColor=pitch.style.borderLeftColor=pitch.style.borderRightColor=new Color(1,1,1,.55f);frame.Add(pitch);
                var half=new VisualElement();half.style.position=UnityEngine.UIElements.Position.Absolute;half.style.left=0;half.style.right=0;half.style.top=SharePitchHeight/2-2;half.style.height=4;half.style.backgroundColor=new Color(1,1,1,.4f);pitch.Add(half);
                for(int i=0;i<Math.Min(ids.Length,slots.Length);i++){
                    var p=Database.Find(ids[i]);if(p==null)continue;var cell=new VisualElement();cell.style.position=UnityEngine.UIElements.Position.Absolute;cell.style.width=190;cell.style.alignItems=Align.Center;
                    cell.style.left=new Length(slots[i].x,LengthUnit.Percent);cell.style.top=new Length(100-slots[i].y-4,LengthUnit.Percent);cell.style.translate=new Translate(new Length(-50,LengthUnit.Percent),new Length(-50,LengthUnit.Percent));pitch.Add(cell);
                    var dot=new VisualElement();dot.style.width=dot.style.height=74;dot.style.borderTopLeftRadius=dot.style.borderTopRightRadius=dot.style.borderBottomLeftRadius=dot.style.borderBottomRightRadius=37;dot.style.backgroundColor=ShareImage.Accent;dot.style.alignItems=Align.Center;dot.style.justifyContent=Justify.Center;cell.Add(dot);
                    ShareText(dot,p.number>0?p.number.ToString():FootballPositions.Short(slots[i].role),32,ShareImage.Background,true);
                    var surname=string.IsNullOrEmpty(p.surname)?p.name.Split(' ').Last():p.surname;var l=ShareText(cell,surname,28,Color.white,true);l.style.unityTextAlign=TextAnchor.MiddleCenter;l.style.marginTop=4;
                }
                ShareText(frame,"Mentalité "+Mathf.RoundToInt(Career.tactic.mentality*100)+" · pressing "+Mathf.RoundToInt(Career.tactic.pressing*100)+" · ligne "+Mathf.RoundToInt(Career.tactic.line*100),32,ShareImage.Muted).style.marginTop=24;
                ShareFooter(frame);
            });
        }

        void SharePlayerCard(PlayerData p)
        {
            bool known=p.team==Career.club||Career.revealAttributes||Career.Knowledge(p.id)>=40;
            ShareCard("joueur-"+p.id,p.name+" · "+ClubName(p.team),root=>{
                var frame=ShareFrame(root,FrenchFootballPositions.PlayerLabel(p)+" · "+p.age+" ans",p.name);
                ShareText(frame,ClubName(p.team)+" · "+Core.Career.NationLabel(p.nationality),40,ShareImage.Muted).style.marginBottom=24;
                var level=SharePanel(frame);ShareText(level,known?"Niveau":"Niveau à observer",34,ShareImage.Muted);
                ShareText(level,known?Mathf.RoundToInt(p.rating+p.development).ToString():"?",180,ShareImage.Accent,true);
                if(known)ShareStat(level,"Potentiel",Mathf.RoundToInt(p.potential).ToString());ShareStat(level,"Valeur",Money(p.value));
                if(known&&p.attributes!=null){
                    var attrs=SharePanel(frame);ShareText(attrs,"Points forts",34,ShareImage.Muted);
                    foreach(var a in p.attributes.OrderByDescending(a=>p.Attribute(a.key)).Take(ShareTopAttributes))ShareStat(attrs,a.key,Mathf.RoundToInt(p.Attribute(a.key)).ToString());
                }
                ShareFooter(frame);
            });
        }
    }
}
