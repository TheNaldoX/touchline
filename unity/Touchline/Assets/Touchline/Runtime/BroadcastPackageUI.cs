using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Habillage TV par compétition (Core/Original/BroadcastIdentity) : générique d'avant-match, chiffres clés,
    // compositions à la façon TV, bandeau de score et bandeaux d'événements du direct, écran « Pack de logos ».
    // Design original : aucun logo ni police officiels ; images seulement depuis le pack du joueur, sinon insigne généré.
    public sealed partial class TouchlineApp
    {
        const int TvStaggerMs=140;     // décalage entre deux bandeaux qui entrent à l'écran (ms)
        const int TvEnterDelayMs=30;   // attente avant de lancer la transition d'entrée (ms, une image)
        const int TvFormGames=5;       // résultats affichés dans la forme
        static readonly Color TvYellowCard=new Color(.95f,.79f,.2f),TvRedCard=new Color(.9f,.24f,.25f),TvSubstitution=new Color(.35f,.85f,.55f),TvInjury=new Color(.98f,.55f,.15f);
        BroadcastIdentity tvIdentity;MatchState tvIdentityMatch;

        BroadcastIdentity MatchIdentity(MatchState m)
        {
            if(m!=null&&ReferenceEquals(m,tvIdentityMatch)&&tvIdentity!=null)return tvIdentity;
            BroadcastIdentity id;
            if(m!=null&&(m.homeSquad.Count>0||m.awaySquad.Count>0))id=BroadcastIdentities.ForNational(ClubName(m.home),ClubName(m.away));
            else{
                var f=Career.world?.fixtures.FirstOrDefault(x=>x.id==Career.world.activeFixture);
                id=TvIdentityOf(f?.league,m?.home,m?.away);
            }
            tvIdentityMatch=m;tvIdentity=id;return id;
        }
        // Identité de la compétition réelle : calendrier, sinon ligue commune des deux clubs (jamais imposée).
        BroadcastIdentity TvIdentityOf(string fixtureLeague,string home,string away)
            =>BroadcastIdentities.ForMatch(fixtureLeague,ClubLeague(home),ClubLeague(away),l=>Career.CompetitionName(Database,l));
        string ClubLeague(string id)=>id==null?null:Database.clubs.FirstOrDefault(c=>c.id==id)?.league;
        void ResetTvIdentity(){tvIdentity=null;tvIdentityMatch=null;}
        static string TvBandClass(BroadcastIdentity id)=>"tv-band-"+id.band.ToString().ToLowerInvariant();
        static Color TvColor(string hex,Color fallback)=>ColorUtility.TryParseHtmlString(hex,out var c)?c:fallback;
        static void TvPaint(VisualElement e,string hex)=>e.style.backgroundColor=TvColor(hex,new Color(.06f,.12f,.18f));
        static void TvInk(VisualElement e,string hex)=>e.style.color=TvColor(hex,Color.white);
        static void TvAccent(VisualElement e,string hex){var c=TvColor(hex,Color.white);e.style.borderLeftColor=e.style.borderBottomColor=e.style.borderTopColor=e.style.borderRightColor=c;}
        // Texte lisible sur une couleur de club (luminance relative).
        static Color TvContrast(Color c)=>.2126f*c.r+.7152f*c.g+.0722f*c.b>.55f?new Color(.05f,.08f,.1f):Color.white;

        // Insigne : image du pack si présente, sinon initiales sur la couleur donnée.
        VisualElement TvBadge(VisualElement parent,string kind,string id,string name,string color,string alias=null,string cls="tv-badge",string initials=null)
        {
            var badge=new VisualElement{pickingMode=PickingMode.Ignore};badge.AddToClassList("tv-badge");if(cls!="tv-badge")badge.AddToClassList(cls);parent.Add(badge);
            var texture=LogoPackStore.Load(kind,id,alias);
            if(texture!=null){var image=new Image{image=texture,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};image.AddToClassList("tv-badge-image");badge.Add(image);badge.AddToClassList("tv-badge-pack");return badge;}
            if(kind==LogoPack.Clubs)badge.AddToClassList("tv-badge-shield"); // club sans logo livré : écusson générique aux couleurs du club
            var fill=TvColor(LogoPack.BadgeColor(color,name),new Color(.2f,.28f,.36f));badge.style.backgroundColor=fill;
            var label=new Label(initials??LogoPack.Initials(name)){pickingMode=PickingMode.Ignore};label.AddToClassList("tv-badge-initials");label.style.color=TvContrast(fill);badge.Add(label);
            return badge;
        }
        // Blason d'un club : pack de logos du joueur, sinon blason original généré livré (Resources/Logos, make_crests.py) ;
        // null -> l'appelant affiche l'insigne généré (initiales). Le dépôt ne contient aucun logo réel.
        Texture2D ClubLogo(string club)
        {
            var data=Database?.clubs?.FirstOrDefault(c=>c.id==club);
            var pack=LogoPackStore.Load(LogoPack.Clubs,club,LogoPack.ClubAlias(data?.logo));
            return pack!=null?pack:Resources.Load<Texture2D>("Logos/club-"+club);
        }
        VisualElement TvClubBadge(VisualElement parent,string club,string cls="tv-badge")
        {
            var data=Database.clubs.FirstOrDefault(c=>c.id==club);
            return TvBadge(parent,LogoPack.Clubs,club,ClubName(club),data?.color,LogoPack.ClubAlias(data?.logo),cls);
        }
        // Entrée échelonnée des bandeaux (transition USS) ; rien en mouvement réduit.
        void TvEnter(IEnumerable<VisualElement> items)
        {
            if(!MotionEnabled)return;int i=0;
            foreach(var item in items){var e=item;e.AddToClassList("tv-anim");e.AddToClassList("tv-enter");e.schedule.Execute(()=>e.RemoveFromClassList("tv-enter")).StartingIn(TvEnterDelayMs+TvStaggerMs*i++);}
        }

        static string TvRoundLabel(Fixture f)
        {
            if(f==null)return "MATCH INTERNATIONAL";
            if(f.league=="friendly")return "MATCH AMICAL";
            if(f.knockout)return f.leg==1?"MATCH ALLER":f.leg==2?"MATCH RETOUR":f.replay?"MATCH REJOUÉ":"ÉLIMINATION DIRECTE";
            return "JOURNÉE "+(f.round+1);
        }
        List<string> TvFixtureFacts(Fixture f)
        {
            var facts=new List<string>{FixtureDay(f)};
            facts.Add(introBriefing?.venue??"Stade non renseigné");
            var home=Database.clubs.FirstOrDefault(c=>c.id==f.home);int crowd=f.neutral?0:BroadcastFacts.ExpectedAttendance(home?.stadiumCapacity??0);
            if(crowd>0)facts.Add("Affluence attendue ≈ "+crowd.ToString("N0",French));
            var w=Career.ForecastFor(f,Database);if(w!=null)facts.Add(w.KindLabel+" · "+Mathf.RoundToInt(w.temperature)+" °C");
            return facts; // arbitre : non modélisé par le moteur, donc non affiché
        }

        // Générique de la compétition et du diffuseur, affiche et informations du match.
        VisualElement TvOpening(VisualElement parent,BroadcastIdentity id,string round,string home,string away,IEnumerable<string> facts,bool animate)
        {
            var box=new VisualElement{name="tv-opening"};box.AddToClassList("tv-opening");box.AddToClassList(TvBandClass(id));parent.Add(box);TvPaint(box,id.primary);TvAccent(box,id.accent);
            var top=Row(box,"tv-opening-top");
            TvBadge(top,LogoPack.Leagues,id.competitionId,id.competitionName,id.secondary,null,"tv-badge-league",id.shortCode);
            var titles=new VisualElement();titles.AddToClassList("tv-opening-titles");top.Add(titles);
            TvInk(Text(titles,round,"tv-eyebrow"),id.accent);TvInk(Text(titles,id.competitionName.ToUpper(French),"tv-competition"),id.ink);
            var channel=Row(top,"tv-broadcaster");channel.name="tv-broadcaster";
            if(id.HasBroadcaster)TvBadge(channel,LogoPack.Broadcasters,id.broadcaster,id.broadcaster,id.secondary,null,"tv-badge-small");
            TvInk(Text(channel,id.HasBroadcaster?"EN DIRECT SUR\n"+id.broadcaster:"TOUCHLINE TV","tv-broadcaster-name"),id.ink);
            var bill=Row(box,"tv-bill");bill.name="tv-bill";TvPaint(bill,id.secondary);
            TvBillClub(bill,home,id,false);var vs=Text(bill,"VS","tv-versus");vs.style.backgroundColor=TvColor(id.accent,Color.white);vs.style.color=TvColor(id.primary,Color.black);TvBillClub(bill,away,id,true);
            var line=Row(box,"tv-facts");line.name="tv-facts";
            foreach(var fact in facts.Where(s=>!string.IsNullOrWhiteSpace(s))){var chip=Text(line,fact,"tv-fact");TvInk(chip,id.ink);TvAccent(chip,id.accent);}
            if(animate)TvEnter(new[]{top,bill,line});
            return box;
        }
        void TvBillClub(VisualElement bill,string club,BroadcastIdentity id,bool away)
        {
            var side=Row(bill,"tv-bill-club");side.EnableInClassList("tv-bill-away",away);
            TvClubBadge(side,club,"tv-badge-club");TvInk(Text(side,ClubName(club).ToUpper(French),"tv-bill-name"),id.ink);
        }

        // Chiffres clés : forme, classement, confrontations directes, joueur à suivre.
        void TvKeyFigures(VisualElement parent,Fixture f)
        {
            var id=MatchIdentity(Career.match);var box=new VisualElement{name="tv-key-figures"};box.AddToClassList("tv-key-figures");box.AddToClassList(TvBandClass(id));parent.Add(box);TvPaint(box,id.primary);TvAccent(box,id.accent);
            TvInk(Text(box,"LES CHIFFRES CLÉS","tv-eyebrow"),id.accent);
            var table=introBriefing.HasResults?introBriefing.table:null;
            var rows=Row(box,"tv-key-rows");var items=new List<VisualElement>();
            foreach(var club in new[]{f.home,f.away}){
                var card=new VisualElement();card.AddToClassList("tv-key-club");rows.Add(card);items.Add(card);TvPaint(card,id.secondary);
                var head=Row(card,"tv-key-head");TvClubBadge(head,club,"tv-badge-small");TvInk(Text(head,ClubName(club),"tv-key-name"),id.ink);
                int rank=table==null?-1:table.FindIndex(r=>r.club==club);
                TvInk(Text(card,rank>=0?"Classement : "+(rank+1)+(rank==0?"er":"e")+" · "+table[rank].points+" pts":"Classement : —","tv-key-line"),id.ink);
                var form=Row(card,"tv-form");
                var results=PrematchBriefing.Form(Career,f,club).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Where(s=>s=="V"||s=="N"||s=="D").TakeLast(TvFormGames).ToArray();
                if(results.Length==0)TvInk(Text(form,"Forme : aucun match","tv-key-line"),id.ink);
                foreach(var r in results){var chip=Text(form,r,"tv-form-chip");chip.AddToClassList(r=="V"?"tv-form-win":r=="N"?"tv-form-draw":"tv-form-loss");}
                var starters=Career.match.actors.Where(a=>a.side==PrematchBriefing.Side(Career.match,club)).Select(a=>Database.Find(a.id)).Where(p=>p!=null).ToList();
                var star=BroadcastFacts.PlayerToWatch(starters,Career.playerStats,Career.world?.year??0,out var why);
                if(star!=null){var watch=Row(card,"tv-watch");var tag=Text(watch,"À SUIVRE","tv-watch-tag");TvInk(tag,id.primary);tag.style.backgroundColor=TvColor(id.accent,Color.white);TvInk(Text(watch,star.name,"tv-watch-name"),id.ink);TvInk(Text(card,why,"tv-key-note"),id.ink);}
            }
            var h2h=BroadcastFacts.HeadToHead(Career.world.history.Concat(Career.world.fixtures),f.home,f.away,f.id);int meetings=h2h.aWins+h2h.draws+h2h.bWins;
            TvInk(Text(box,meetings==0?"Confrontations directes : première dans cette carrière":"Confrontations directes ("+meetings+") : "+ClubName(f.home)+" "+h2h.aWins+" · nuls "+h2h.draws+" · "+ClubName(f.away)+" "+h2h.bWins,"tv-h2h"),id.ink);
            TvEnter(items);
        }

        // Remplaçants et entraîneurs sous la composition (le onze reste visible sans défiler, plié comme déplié).
        void TvBenchAndCoach(VisualElement parent,string club)
        {
            var id=MatchIdentity(Career.match);var m=Career.match;int side=PrematchBriefing.Side(m,club);
            var squad=(side==0?m.homeSquad:m.awaySquad).Count>0?(side==0?m.homeSquad:m.awaySquad).Select(Database.Find).Where(p=>p!=null):Database.Squad(club);
            var bench=BroadcastFacts.Bench(squad,m.actors.Where(a=>a.side==side).Select(a=>a.id));
            var box=new VisualElement{name="prematch-bench"};box.AddToClassList("tv-bench");box.AddToClassList(TvBandClass(id));parent.Add(box);TvPaint(box,id.secondary);TvAccent(box,id.accent);
            TvInk(Text(box,"REMPLAÇANTS","tv-eyebrow"),id.accent);
            var names=Row(box,"tv-bench-list");
            foreach(var p in bench){var chip=Text(names,(p.number>0?p.number+" ":"")+BroadcastFacts.Surname(p),"tv-bench-chip");TvInk(chip,id.ink);}
            if(bench.Count==0)TvInk(Text(names,"Aucun remplaçant disponible","tv-bench-chip"),id.ink);
            string coach=club==Career.club&&!string.IsNullOrWhiteSpace(Career.manager)?Career.manager:"non communiqué";
            TvInk(Text(box,"ENTRAÎNEUR · "+coach.ToUpper(French),"tv-coach"),id.ink);
        }
        // Maillot TV : couleur du club, numéro contrasté.
        void TvShirt(Label shirt,string club)
        {
            var color=TvColor(LogoPack.BadgeColor(Database.clubs.FirstOrDefault(c=>c.id==club)?.color,ClubName(club)),new Color(.52f,.9f,.78f));
            shirt.style.backgroundColor=color;shirt.style.color=TvContrast(color);shirt.AddToClassList("tv-shirt");
        }

        // Bandeau de score du direct au style du diffuseur + filigrane de la chaîne.
        void DressScoreboard(VisualElement viewport)
        {
            var id=MatchIdentity(Career.match);var score=content.Q("match-scoreboard");if(score==null)return;
            score.AddToClassList("tv-scorebug");score.AddToClassList(TvBandClass(id));TvPaint(score,id.primary);TvAccent(score,id.accent);
            var clockLabel=score.Q<Label>("match-score");if(clockLabel!=null){TvPaint(clockLabel,id.secondary);TvInk(clockLabel,id.ink);}
            foreach(var l in score.Query<Label>().ToList())if(l.name!="match-score")TvInk(l,id.ink);
            if(viewport==null)return;
            var bug=new VisualElement{name="tv-channel-bug",pickingMode=PickingMode.Ignore};bug.AddToClassList("tv-channel-bug");TvPaint(bug,id.primary);TvAccent(bug,id.accent);viewport.Add(bug);
            // Logo de la compétition s'il existe (pack ou Resources), sinon le code court de la compétition.
            var logoTexture=LogoPackStore.Load(LogoPack.Leagues,id.competitionId);
            if(logoTexture!=null)TvBadge(bug,LogoPack.Leagues,id.competitionId,id.competitionName,id.secondary,null,"tv-badge-bug",id.shortCode);
            else{var code=new Label(id.shortCode){pickingMode=PickingMode.Ignore};code.AddToClassList("tv-bug-code");code.style.backgroundColor=TvColor(id.accent,Color.white);code.style.color=TvColor(id.primary,Color.black);bug.Add(code);}
            var name=new Label(id.HasBroadcaster?id.broadcaster:"Touchline TV"){pickingMode=PickingMode.Ignore};name.AddToClassList("tv-bug-name");TvInk(name,id.ink);bug.Add(name);
        }
        // Bandeaux d'événements (but, carton, remplacement…) aux couleurs du diffuseur.
        void DressMatchSignal(string kind)
        {
            if(matchSignal==null||Career.match==null)return;var id=MatchIdentity(Career.match);
            foreach(var band in Enum.GetNames(typeof(BroadcastBandStyle)))matchSignal.RemoveFromClassList("tv-band-"+band.ToLowerInvariant());
            matchSignal.AddToClassList("tv-signal");matchSignal.AddToClassList(TvBandClass(id));
            TvPaint(matchSignal,kind=="goal"?id.secondary:id.primary);
            var stripe=kind=="yellow"?TvYellowCard:kind=="red"?TvRedCard:kind=="substitution"?TvSubstitution:kind=="injury"?TvInjury:TvColor(id.accent,Color.white);
            matchSignal.style.borderLeftColor=matchSignal.style.borderBottomColor=matchSignal.style.borderTopColor=matchSignal.style.borderRightColor=stripe;
            matchSignalTitle.style.color=kind=="goal"?TvColor(id.accent,Color.white):TvColor(id.ink,Color.white);
            if(MotionEnabled){matchSignal.AddToClassList("tv-anim");matchSignal.AddToClassList("tv-signal-enter");matchSignal.schedule.Execute(()=>matchSignal.RemoveFromClassList("tv-signal-enter")).StartingIn(TvEnterDelayMs);}
        }

        // Paramètres > Pack de logos : dossier, format attendu et nombre d'images détectées.
        void LogoPackScreen()
        {
            bool ready=LogoPackStore.EnsureFolders();var panel=Modal("Pack de logos");panel.name="logo-pack";
            Text(panel,"Le jeu ne contient aucun logo officiel. Vous pouvez déposer vos propres images (PNG ou JPG, carrées de préférence) : elles remplacent les insignes générés dans l’habillage TV.","muted");
            var path=Text(panel,LogoPackStore.FolderPath,"logo-pack-path");path.name="logo-pack-path";path.selection.isSelectable=true;
            if(!ready)Text(panel,"Le dossier n’a pas pu être créé sur cet appareil.","status-warning");
            var counts=new VisualElement{name="logo-pack-counts"};panel.Add(counts);
            void Fill(){counts.Clear();int total=0;foreach(var kind in LogoPack.Kinds){int n=LogoPackStore.Count(kind);total+=n;Text(counts,LogoPack.Folder+"/"+kind+" : "+n+" image"+(n>1?"s":""),"body-text");}Text(counts,total==0?"Aucune image détectée : insignes générés (initiales et couleurs).":total+" image"+(total>1?"s":"")+" détectée"+(total>1?"s":"")+".","section-title");}
            Fill();
            Text(panel,"Noms des fichiers : ligues/<identifiant de compétition>.png (ex. fra.1, eng.1, ucl), diffuseurs/<nom du diffuseur>.png (ex. canal-plus, bein-sports), clubs/<identifiant du club>.png ou le nom de ClubData.logo (ex. team-172). Détails : docs/LOGO_PACK.md.","muted");
            Button(panel,"Relire le dossier",()=>{LogoPackStore.Reload();ResetTvIdentity();Fill();}).name="logo-pack-reload";
        }
    }
}
