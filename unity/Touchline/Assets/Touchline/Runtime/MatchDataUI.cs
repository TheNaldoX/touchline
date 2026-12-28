using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Centre des données, lot « match » : vues d'un match (tirs et xG de chaque frappe, réseau de passes et positions moyennes, chaleur par joueur,
    // momentum) dans Après-match, réseau de la saison dans Équipe, rapport chiffré dans Adversaire. Calculs dans Core/DataCenter/MatchInsights.cs
    // et OpponentInsights.cs ; tout vient de l'observateur passif du moteur ou des résultats de la partie.
    public sealed partial class TouchlineApp
    {
        static readonly string[] PostViews={"Rapport","Tirs","Passes","Chaleur","Momentum"};
        const float ShotTouchRadius=30f;        // px : distance maximale entre le doigt et un tir pour le choisir
        const float NodeNameEdge=.14f;          // part de la longueur du terrain, à chaque bout, où le nom d'un joueur n'est plus centré sous son rond
        const float PitchScreenShare=.6f;       // un terrain ne dépasse pas 60 % de la hauteur de l'écran (paysage)
        string postView="Rapport",postHeatPlayer;bool postNetTheirs;

        string DataName(string id)=>Database.Find(id)?.name??id;
        string DataSurname(string id){var p=Database.Find(id);return p==null?id:MatchPlayerLabels.Surname(p.name,p.nationality);}
        VisualElement DataPitch(VisualElement parent,string name){var pitch=MapPitch(parent,name);pitch.AddToClassList("dc-pitch");return pitch;}
        static void DataRound(VisualElement e,float size){e.style.width=size;e.style.height=size;e.style.borderTopLeftRadius=size/2;e.style.borderTopRightRadius=size/2;e.style.borderBottomLeftRadius=size/2;e.style.borderBottomRightRadius=size/2;}
        static void DataPlace(VisualElement e,float u,float v){e.style.left=Length.Percent(u*100);e.style.top=Length.Percent(v*100);e.style.translate=new Translate(Length.Percent(-50),Length.Percent(-50));}

        // Vues du match choisi. Renvoie vrai si une vue autre que le rapport a été dessinée.
        bool DataMatchViews(VisualElement s,DataMatchRecord rec,List<ShotRow> shots)
        {
            var views=DataChipRow(s,"post-views");
            foreach(var view in PostViews){var v=view;DataChip(views,v,v==postView,()=>{postView=v;DataRestart();},"post-view-"+v);}
            switch(postView){
                case "Tirs":PostShots(s,rec,shots);return true;
                case "Passes":PostNetwork(s,rec);return true;
                case "Chaleur":PostHeat(s,rec);return true;
                case "Momentum":PostMomentum(s,rec,shots);return true;
                default:return false;
            }
        }

        string ShotLine(ShotRow sh)=>F2(sh.xg)+" xG · "+MatchInsights.OutcomeLabel(sh.outcome)+" · "+MatchInsights.OriginLabel(sh.origin);
        void PostShots(VisualElement s,DataMatchRecord rec,List<ShotRow> shots)
        {
            var card=DataChartCard(s,"Carte des tirs et xG de chaque frappe","post-shots");
            if(shots.Count==0){Text(card,"Le détail des tirs de ce match n’est plus conservé ("+DataCenter.ShotDetailSeasons+" saisons).","muted").name="post-empty";return;}
            var pitch=DataPitch(card,"post-shot-map");var dots=new List<VisualElement>();
            foreach(var sh in shots){
                var dot=new VisualElement{pickingMode=PickingMode.Ignore};dot.AddToClassList("map-shot");dot.AddToClassList(sh.side==0?"map-shot-ours":"map-shot-theirs");
                dot.AddToClassList("map-shot-"+(sh.outcome=='G'?"goal":sh.outcome=='S'?"save":sh.outcome=='W'?"post":"miss"));
                DataRound(dot,10+Mathf.Clamp(sh.xg,0,.8f)*30f);DataPlace(dot,sh.u,sh.v);pitch.Add(dot);dots.Add(dot);
            }
            var picked=Text(card,"Touchez un tir sur la carte pour lire son xG.","dc-reading");picked.name="post-shot-picked";
            pitch.RegisterCallback<ClickEvent>(e=>{
                var r=pitch.contentRect;int best=-1;float bestDistance=ShotTouchRadius*ShotTouchRadius;
                for(int i=0;i<shots.Count;i++){float d=(new Vector2(r.xMin+r.width*shots[i].u,r.yMin+r.height*shots[i].v)-(Vector2)e.localPosition).sqrMagnitude;if(d<=bestDistance){bestDistance=d;best=i;}}
                if(best<0)return;
                for(int i=0;i<dots.Count;i++)dots[i].EnableInClassList("map-shot-picked",i==best);
                var sh=shots[best];picked.text=sh.minute+"′ · "+DataName(sh.player)+(sh.side==0?"":" ("+ClubName(rec.opponent)+")")+" · "+ShotLine(sh)+(string.IsNullOrEmpty(sh.keyPass)?"":" · servi par "+DataName(sh.keyPass));
            });
            DataLegend(card,(LineChartElement.Us,"Vos tirs"),(new Color(1f,.69f,.13f),ClubName(rec.opponent)));
            Text(card,"Les deux équipes attaquent vers la droite. Plein : but · anneau : arrêté ou poteau · pâle : non cadré ou contré. La taille suit le xG, la probabilité de but que le moteur donne à la frappe au moment du tir.","dc-help");
            var (main,aside)=SplitColumns(s,"data-columns");
            foreach(int side in new[]{0,1}){
                var list=SectionCard(side==0?main:aside,side==0?"Vos tirs":"Tirs de "+ClubName(rec.opponent),name:"post-shots-"+side);
                var mine=shots.Where(x=>x.side==side).OrderBy(x=>x.minute).ToList();
                DataSentence(list,MatchInsights.ShotReading(MatchInsights.Summary(shots,side)));
                for(int i=0;i<mine.Count;i++)KeyValue(list,mine[i].minute+"′ · "+DataName(mine[i].player),ShotLine(mine[i]),mine[i].outcome=='G'?(side==0?ToneLime:ToneOrange):null,"post-shot-"+side+"-"+i);
            }
        }

        // Terrain avec les joueurs à leur position moyenne et les traits des passes échangées.
        void DataNetworkPitch(VisualElement parent,PassNetwork net,string name,bool theirs=false)
        {
            var pitch=DataPitch(parent,name);var lines=new PassNetworkLines();pitch.Add(lines);
            var at=net.nodes.ToDictionary(n=>n.id,n=>new Vector2(n.u,n.v));int maxEdge=Math.Max(1,net.MaxEdge),maxNode=Math.Max(1,net.MaxNode);
            lines.SetData(net.edges.Select(e=>(at[e.a],at[e.b],(float)e.count/maxEdge)));
            foreach(var n in net.nodes){
                float size=18+14f*n.passes/maxNode;
                var dot=new VisualElement{pickingMode=PickingMode.Ignore};dot.AddToClassList("dc-node");dot.EnableInClassList("dc-node-theirs",theirs);DataRound(dot,size);DataPlace(dot,n.u,n.v);pitch.Add(dot);
            }
            // Noms posés après tous les ronds pour rester lisibles ; près d'un bord, le nom part du rond vers l'intérieur du terrain.
            foreach(var n in net.nodes){
                float size=18+14f*n.passes/maxNode;
                var label=Text(pitch,DataSurname(n.id),"dc-node-name");label.pickingMode=PickingMode.Ignore;label.style.left=Length.Percent(n.u*100);label.style.top=Length.Percent(n.v*100);
                label.style.translate=new Translate(Length.Percent(n.u<NodeNameEdge?0:n.u>1-NodeNameEdge?-100:-50),new Length(size/2+1));
            }
        }
        void PostNetwork(VisualElement s,DataMatchRecord rec)
        {
            var card=DataChartCard(s,"Réseau de passes et positions moyennes","post-network");
            var spots=MatchInsights.ParseSpots(rec.spots);
            if(spots.Count==0){Text(card,"Positions moyennes non relevées pour ce match : il a été joué avant cette version, ou son détail a plus de "+DataCenter.ShotDetailSeasons+" saisons.","muted").name="post-empty";return;}
            var chips=DataChipRow(card,"post-net-chips");
            DataChip(chips,"Votre équipe",!postNetTheirs,()=>{postNetTheirs=false;DataRefresh();},"post-net-ours");DataChip(chips,ClubName(rec.opponent),postNetTheirs,()=>{postNetTheirs=true;DataRefresh();},"post-net-theirs");
            var net=MatchInsights.Network(spots,postNetTheirs?null:DataCenter.ParseLinks(rec.links),postNetTheirs?1:0);
            DataNetworkPitch(card,net,"post-network-map",postNetTheirs);
            DataSentence(card,postNetTheirs?"Positions moyennes des "+net.nodes.Count+" joueurs adverses les plus présents. Leurs passes ne sont pas conservées.":MatchInsights.NetworkReading(net,DataName));
            Text(card,"Chaque rond est à la position moyenne du joueur, ballon en jeu (un relevé par seconde), pour les "+MatchInsights.NetworkPlayers+" joueurs les plus présents. Un trait relie deux joueurs qui se sont échangé des passes réussies : plus il est épais, plus elles sont nombreuses ("+DataCenter.MaxLinks+" duos les plus fréquents du match). L’équipe attaque vers la droite.","dc-help");
            if(postNetTheirs||net.edges.Count==0)return;
            var list=SectionCard(s,"Relations les plus utilisées",name:"post-network-list");
            foreach(var e in net.edges.Take(6))KeyValue(list,DataName(e.a)+" · "+DataName(e.b),e.count+" passes");
            Text(list,"Passes réussies dans les deux sens.","dc-help");
        }

        static void DataHeatCells(VisualElement pitch,int[] cells)
        {
            int peak=cells.Max();if(peak<=0)return;
            for(int row=0;row<MatchDataCapture.Rows;row++)for(int col=0;col<MatchDataCapture.Cols;col++){
                int v=cells[row*MatchDataCapture.Cols+col];if(v*10<peak)continue;
                var cell=new VisualElement{pickingMode=PickingMode.Ignore};cell.AddToClassList("map-heat");
                cell.style.left=Length.Percent(col*100f/MatchDataCapture.Cols);cell.style.top=Length.Percent(row*100f/MatchDataCapture.Rows);cell.style.width=Length.Percent(100f/MatchDataCapture.Cols);cell.style.height=Length.Percent(100f/MatchDataCapture.Rows);
                cell.style.backgroundColor=new Color(.95f,.55f,.25f,.12f+.6f*Mathf.Pow((float)v/peak,1.4f));pitch.Add(cell);
            }
        }
        void PostHeat(VisualElement s,DataMatchRecord rec)
        {
            var card=DataChartCard(s,"Carte de chaleur par joueur","post-heat");
            var heat=MatchInsights.ParseHeat(rec.heat);
            if(heat.Count==0){Text(card,"Chaleur par joueur non conservée pour ce match : elle est gardée pour les "+DataCenter.HeatDetailMatches+" derniers matchs joués depuis cette version. La chaleur de la saison reste dans la section Joueur.","muted").name="post-empty";return;}
            int index=Math.Max(0,heat.FindIndex(x=>x.id==postHeatPlayer));var h=heat[index];postHeatPlayer=h.id;
            var nav=Row(card,"dc-stepper");nav.name="post-heat-nav";
            var prev=Button(nav,"‹",()=>{postHeatPlayer=heat[index-1].id;DataRefresh();});prev.name="post-heat-prev";prev.SetEnabled(index>0);
            Text(nav,DataName(h.id)+" · "+(index+1)+"/"+heat.Count,"dc-stepper-label").name="post-heat-name";
            var next=Button(nav,"›",()=>{postHeatPlayer=heat[index+1].id;DataRefresh();});next.name="post-heat-next";next.SetEnabled(index<heat.Count-1);
            var pitch=DataPitch(card,"post-heat-map");DataHeatCells(pitch,h.cells);
            var spot=MatchInsights.ParseSpots(rec.spots).FirstOrDefault(x=>x.side==0&&x.id==h.id);
            if(spot!=null){var dot=new VisualElement{pickingMode=PickingMode.Ignore};dot.AddToClassList("dc-node");DataRound(dot,18);DataPlace(dot,spot.U,spot.V);pitch.Add(dot);}
            float share=MatchInsights.OpponentHalfShare(h.cells);
            DataSentence(card,share<0?"Aucune position relevée.":"Environ "+Mathf.RoundToInt(share*100)+" % de ses positions dans le camp adverse"+(spot==null?".":", position moyenne à "+F1(spot.x+MatchDataCapture.PitchLength/2f)+" m de son but et "+F1(Mathf.Abs(spot.z))+" m de l’axe."));
            Text(card,"Un relevé par seconde de jeu, ballon en jeu. La couleur est relative à la case la plus occupée par le joueur (36 niveaux gardés, d’où « environ »). Le rond marque sa position moyenne. L’équipe attaque vers la droite. Joueurs classés par temps de présence.","dc-help");
            string id=h.id;Button(card,"Ouvrir la fiche",()=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données")).AddToClassList("dc-chip");
        }

        void PostMomentum(VisualElement s,DataMatchRecord rec,List<ShotRow> shots)
        {
            var card=DataChartCard(s,"Momentum : qui pousse, minute par minute","post-momentum");
            var m=MatchInsights.ParseMomentum(rec.momentum);
            if(m==null){Text(card,"Pression non relevée pour ce match : il a été joué avant cette version, ou son détail a plus de "+DataCenter.ShotDetailSeasons+" saisons.","muted").name="post-empty";return;}
            var chart=new MomentumChartElement{name="post-momentum-chart"};chart.SetData(m.balance,m.Peak,shots.Where(x=>x.outcome=='G').Select(x=>(x.minute,x.side)));card.Add(chart);DataMainChart(chart);
            DataSentence(card,MatchInsights.MomentumReading(m));
            DataLegend(card,(LineChartElement.Us,"Vous poussez"),(LineChartElement.Them,ClubName(rec.opponent)+" pousse"),(Color.white,"But"));
            Text(card,"Pression : temps pendant lequel une équipe a le ballon dans le dernier tiers adverse (dernier camp à l’avoir touché, ballon en jeu). Barre vers le haut : vous en avez plus que l’adversaire sur la minute, vers le bas : moins. Moyenne glissante sur "+MatchInsights.MomentumWindow+" minutes, échelle de plus ou moins "+F1(m.Peak)+" s par minute, trait vertical à la mi-temps. C’est une mesure de territoire, pas un xG.","dc-help");
            var quarters=SectionCard(s,"Pression par quart d’heure (vous / "+ClubName(rec.opponent)+")",name:"post-momentum-quarters");
            for(int q=0;q<MatchInsights.Quarters;q++){
                float gap=m.quarterUs[q]-m.quarterThem[q];
                KeyValue(quarters,MatchInsights.QuarterLabel(q),MatchInsights.Duration(m.quarterUs[q])+" / "+MatchInsights.Duration(m.quarterThem[q]),gap>MatchInsights.QuarterEvenSeconds?ToneLime:gap<-MatchInsights.QuarterEvenSeconds?ToneOrange:null,"post-quarter-"+q);
            }
            Text(quarters,"Vert : ascendant pour vous (plus de "+Mathf.RoundToInt(MatchInsights.QuarterEvenSeconds)+" s d’écart), orange : pour l’adversaire. Durées ramenées à des minutes de 60 secondes.","dc-help");
        }

        // Section Adversaire : ce que disent les résultats de la partie et vos confrontations, à côté du rapport de l'adjoint.
        void DataOpponentNumbers(VisualElement parent,OppositionReport r)
        {
            var o=Career.BuildOpponentInsights(Database,r.fixture);if(o==null)return;
            var card=SectionCard(parent,"Ce que disent les chiffres",name:"data-opp-numbers");
            if(o.HasSeason){KeyValue(card,"Buts marqués / encaissés par match",F1(o.goalsFor)+" / "+F1(o.goalsAgainst));KeyValue(card,"Moyenne de son championnat",F1(o.leagueGoals));}
            else Text(card,"Moins de "+OpponentAnalysis.MinMatches+" matchs de championnat joués par ce club cette saison : pas de lecture de sa saison.","muted");
            void Group(string title,List<InsightLine> lines,string mark,string name)
            {
                if(lines.Count==0)return;
                Text(card,title,"dc-compare-title").name=name;
                foreach(var l in lines){
                    Text(card,mark+l.text);Text(card,(l.measured?"Mesuré dans vos confrontations : ":"Résultats de la partie : ")+l.basis+".","dc-help");
                    if(l.advice==null)continue;var advice=l.advice;
                    if(r.advice.Any(a=>a.instruction==advice.instruction))Text(card,"Votre adjoint donne déjà un avis sur ce réglage (Suggestion tactique).","dc-help");
                    else Button(card,"Appliquer · "+advice.Label,()=>RunDecision(()=>{Career.ApplyReportAdvice(advice);Message("Consigne appliquée : "+advice.Label+".");})).AddToClassList("dc-chip");
                }
            }
            Group("Forces",o.strengths,"+ ","data-opp-numbers-strengths");Group("Failles",o.weaknesses,"- ","data-opp-numbers-weaknesses");Group("Tactique conseillée",o.plan,"","data-opp-numbers-plan");
            if(o.strengths.Count+o.weaknesses.Count+o.plan.Count==0)Text(card,"Aucun écart net avec la moyenne de son championnat ni dans vos confrontations.","muted");
            Text(card,"Résultats : matchs de championnat de la saison en cours et buteurs enregistrés dans la partie. Mesuré : vos "+o.meetings+" confrontation(s) jouée(s) par le moteur. Un écart compte à partir de 15 % avec la moyenne du championnat. Ce rapport complète celui de l’adjoint, fondé sur les attributs des joueurs.","dc-help");
        }
    }
}
