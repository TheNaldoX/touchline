using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Commentaire, cartes du match (tirs, zones d'activité, homme du match) et conditions météo.
    public sealed partial class TouchlineApp
    {
        string mapTeam="Nous",mapPlayer;
        int liveCommentCount=-1;string liveCommentText;

        MatchState commentContextMatch;CommentaryContext commentContext;
        // Contexte du commentaire, lu une fois par match : buts de la saison avant le coup d'envoi (statistiques de la carrière) et enjeu de l'affiche.
        CommentaryContext CommentContext(MatchState m)
        {
            if(ReferenceEquals(commentContextMatch,m)&&commentContext!=null)return commentContext;
            commentContextMatch=m;commentContext=new CommentaryContext();
            if(Career.world==null||m.homeSquad.Count>0)return commentContext;   // sélection : pas de statistiques de club
            var goals=new Dictionary<string,int>();foreach(var l in Career.SeasonStatLines(Database)){goals.TryGetValue(l.id,out int g);goals[l.id]=g+l.goals;}
            var known=new HashSet<string>(m.actors.Select(a=>a.id));
            commentContext.seasonGoals=id=>goals.TryGetValue(id,out int g)?g:known.Contains(id)?0:-1;   // titulaire sans ligne de statistiques : aucun but cette saison ; autre joueur : inconnu
            var f=Career.world.fixtures.FirstOrDefault(x=>x.id==Career.world.activeFixture);var reasons=f==null?null:BigMatch.Reasons(Career,Database,f);
            if(reasons!=null&&reasons.Count>0)commentContext.stake=reasons[0].StartsWith("Finale",StringComparison.Ordinal)?"la finale":reasons[0]=="Derby."?"le derby":reasons[0].StartsWith("Choc",StringComparison.Ordinal)?"le choc":"ce match à part";
            return commentContext;
        }
        string CommentName(string id){var p=Database.Find(id);return p==null?id:MatchPlayerLabels.Surname(p.name,p.nationality);}

        // Dernière phrase de commentaire pour le bandeau du direct (recalculée seulement quand un événement s'ajoute).
        string LiveCommentary(MatchState m)
        {
            if(m.events.Count==liveCommentCount&&liveCommentText!=null)return liveCommentText;
            liveCommentCount=m.events.Count;
            var feed=MatchCommentary.Feed(m,CommentName,ClubName(m.home),ClubName(m.away),true,CommentContext(m));
            liveCommentText=feed.Count>0?feed[feed.Count-1].text:"Les équipes se mettent en place.";
            return liveCommentText;
        }

        // Carte des conditions de jeu (météo, pelouse, conséquences).
        void WeatherCard(VisualElement parent,MatchWeather w)
        {
            if(w==null)return;var card=Card(parent,"map-weather");card.name="match-weather";
            Text(card,"CONDITIONS DE JEU","eyebrow");Text(card,w.Summary,"section-title");
            if(w.Effect.Length>0)Text(card,w.Effect,"muted");else Text(card,"Aucun effet notable sur le jeu.","muted");
        }

        void CommentaryTab(VisualElement parent,MatchState m)
        {
            WeatherCard(parent,m.weather);
            bool details=false;var list=new VisualElement{name="match-commentary"};
            var chips=Row(parent,"map-chips");var filter=Button(chips,"Détails : fautes, duels, interceptions",null);filter.AddToClassList("map-chip");parent.Add(list);
            void Populate()
            {
                list.Clear();var feed=MatchCommentary.Feed(m,CommentName,ClubName(m.home),ClubName(m.away),details,CommentContext(m));
                foreach(var line in Enumerable.Reverse(feed).Take(80))
                {
                    var card=Card(list,"map-line");card.EnableInClassList("map-line-big",line.weight>=2);card.EnableInClassList("map-line-ours",line.side==0);card.EnableInClassList("map-line-theirs",line.side==1);
                    Text(card,line.minute+"′","map-minute");Text(card,line.text,"map-text");
                }
                if(feed.Count==0)Text(list,"Le match n'a pas encore livré de moment à commenter.","empty-state");
            }
            filter.clicked+=()=>{details=!details;filter.EnableInClassList("active",details);Populate();};Populate();
        }

        // Terrain à l'échelle (105 x 68) ; les enfants se placent en pourcentage.
        VisualElement MapPitch(VisualElement parent,string name)
        {
            var pitch=new VisualElement{name=name};pitch.AddToClassList("map-pitch");parent.Add(pitch);
            pitch.RegisterCallback<GeometryChangedEvent>(e=>{float h=e.newRect.width*68f/105f;if(Mathf.Abs(pitch.resolvedStyle.height-h)>1f)pitch.style.height=h;});
            foreach(var spec in new[]{new[]{50f,0f,.3f,100f},new[]{0f,21f,16f,58f},new[]{84f,21f,16f,58f}}){var line=new VisualElement{pickingMode=PickingMode.Ignore};line.AddToClassList("map-line-mark");line.style.left=Length.Percent(spec[0]);line.style.top=Length.Percent(spec[1]);line.style.width=Length.Percent(spec[2]);line.style.height=Length.Percent(spec[3]);pitch.Add(line);}
            return pitch;
        }

        void ShotMap(VisualElement parent,MatchState m)
        {
            Text(parent,"Carte des tirs","section-title");
            var pitch=MapPitch(parent,"match-shot-map");var shots=MatchMaps.Shots(m);
            foreach(var s in shots)
            {
                var dot=new VisualElement{pickingMode=PickingMode.Ignore};dot.AddToClassList("map-shot");dot.AddToClassList(s.side==0?"map-shot-ours":"map-shot-theirs");dot.AddToClassList("map-shot-"+(s.outcome=="but"?"goal":s.outcome=="arrêt"?"save":s.outcome=="poteau"?"post":"miss"));
                float size=10+Mathf.Clamp(s.xg,0,.8f)*30f;dot.style.width=size;dot.style.height=size;dot.style.borderTopLeftRadius=size/2;dot.style.borderTopRightRadius=size/2;dot.style.borderBottomLeftRadius=size/2;dot.style.borderBottomRightRadius=size/2;
                dot.style.left=Length.Percent(s.u*100);dot.style.top=Length.Percent(s.v*100);dot.style.translate=new Translate(Length.Percent(-50),Length.Percent(-50));pitch.Add(dot);
            }
            int ours=shots.Count(s=>s.side==0),theirs=shots.Count(s=>s.side==1);
            Text(parent,"Toutes les attaques vont vers la droite. Plein : but · anneau : arrêté ou sur le poteau · pâle : non cadré ou contré. La taille suit la qualité de l'occasion (xG). "+ClubName(m.home)+" : "+ours+" tirs · "+ClubName(m.away)+" : "+theirs+" tirs.","footnote");
        }

        void HeatMap(VisualElement parent,MatchState m)
        {
            Text(parent,"Zones d'activité","section-title");
            var chips=Row(parent,"map-chips");var map=new VisualElement();parent.Add(map);
            void Draw()
            {
                foreach(var c in chips.Query<Button>().ToList())c.EnableInClassList("active",c.text==mapTeam||c.text==mapPlayer);
                map.Clear();int side=mapTeam=="Nous"?0:1;var pitch=MapPitch(map,"match-heat-map");
                string player=side==0?mapPlayer:null;var grid=MatchMaps.Heat(m,side,12,8,player==null?null:Database.players.FirstOrDefault(p=>MatchPlayerLabels.Surname(p.name,p.nationality)==player&&m.used.Contains(p.id))?.id);int peak=Math.Max(1,MatchMaps.Peak(grid));
                for(int x=0;x<12;x++)for(int y=0;y<8;y++)
                {
                    if(grid[x,y]*8<peak)continue;var cell=new VisualElement{pickingMode=PickingMode.Ignore};cell.AddToClassList("map-heat");
                    cell.style.left=Length.Percent(x*100f/12);cell.style.top=Length.Percent(y*100f/8);cell.style.width=Length.Percent(100f/12);cell.style.height=Length.Percent(100f/8);
                    float a=.12f+.6f*Mathf.Pow((float)grid[x,y]/peak,1.6f);cell.style.backgroundColor=new Color(.95f,.55f,.25f,a);pitch.Add(cell);
                }
                Text(map,"Actions marquantes enregistrées (tirs, duels, interceptions, fautes), attaque vers la droite. Les passes ne sont pas suivies une à une.","footnote");
            }
            foreach(var t in new[]{"Nous","Eux"}){var label=t;Button(chips,label,()=>{mapTeam=label;mapPlayer=null;Draw();}).AddToClassList("map-chip");}
            var ours=m.events.Where(e=>e.side==0&&!string.IsNullOrEmpty(e.player)&&e.kind!="substitution").GroupBy(e=>e.player).Where(g=>g.Count()>=2).OrderByDescending(g=>g.Count()).Take(8).Select(g=>CommentName(g.Key)).Distinct().ToList();
            foreach(var n in ours){var label=n;Button(chips,label,()=>{mapTeam="Nous";mapPlayer=label;Draw();}).AddToClassList("map-chip");}
            Draw();
        }

        void ManOfTheMatchCard(VisualElement parent,MatchState m)
        {
            var lines=PlayerStats.FromMatch(m.used,m.events,0,m.HalfDuration*2f,m.score[0],m.score[1],id=>PlayerStats.Group(Database.Find(id)?.position)).Where(l=>l.minutes>0).OrderByDescending(l=>l.rating).ThenBy(l=>l.id,StringComparer.Ordinal).ToList();
            if(lines.Count==0)return;var best=lines[0];var card=Card(parent,"map-motm");card.name="match-motm";
            Text(card,m.finished?"HOMME DU MATCH":"MEILLEUR JOUEUR POUR L'INSTANT","eyebrow");
            var row=Row(card,"map-motm-row");Text(row,best.rating.ToString("0.0",French),"map-rating");var col=new VisualElement();col.style.flexGrow=1;row.Add(col);
            Text(col,Database.Find(best.id)?.name??best.id,"section-title");
            var bits=new List<string>();if(best.goals>0)bits.Add(best.goals+" but"+(best.goals>1?"s":""));if(best.assists>0)bits.Add(best.assists+" passe"+(best.assists>1?"s":"")+" décisive"+(best.assists>1?"s":""));if(best.saves>0)bits.Add(best.saves+" arrêt"+(best.saves>1?"s":""));if(best.tackles>0)bits.Add(best.tackles+" tacle"+(best.tackles>1?"s":""));
            Text(col,bits.Count==0?"Match solide et constant":string.Join(" · ",bits),"muted");
            var others=lines.Skip(1).Take(4).Select(l=>(Database.Find(l.id)==null?l.id:MatchPlayerLabels.Surname(Database.Find(l.id).name,Database.Find(l.id).nationality))+" "+l.rating.ToString("0.0",French));
            if(lines.Count>1)Text(card,"Ensuite : "+string.Join(" · ",others),"footnote");
            var all=new Foldout{text="Notes de l’équipe ("+lines.Count+" joueurs)",value=false,name="match-notes-team"};all.AddToClassList("tl-card");all.AddToClassList("recruit-fold");parent.Add(all);
            foreach(var l in lines){var who=Database.Find(l.id);var noteRow=Row(all,"tl-note-row");var copy=new VisualElement();copy.AddToClassList("tl-note-copy");noteRow.Add(copy);
                Text(copy,who?.name??l.id,"tl-note-title");var noteBits=new List<string>{l.minutes+" min"};if(l.goals>0)noteBits.Add(l.goals+" B");if(l.assists>0)noteBits.Add(l.assists+" PD");if(l.saves>0)noteBits.Add(l.saves+" arrêts");if(l.tackles>0)noteBits.Add(l.tackles+" tacles");if(l.yellows>0)noteBits.Add("jaune");if(l.reds>0)noteBits.Add("rouge");if(l.errors>0)noteBits.Add("erreur fatale");
                Text(copy,string.Join(" · ",noteBits),"tl-note-sub");NoteChip(noteRow,l.rating);}
        }

        void MapsTab(VisualElement parent,MatchState m)
        {
            ManOfTheMatchCard(parent,m);ShotMap(parent,m);HeatMap(parent,m);
        }
    }
}
