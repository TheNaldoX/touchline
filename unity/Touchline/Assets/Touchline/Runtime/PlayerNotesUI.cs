using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Notes de match : onglet « Notes » de la fiche joueur (forme, moyennes par compétition et par saison, journal filtrable),
    // pastille de note réutilisée par l'effectif et l'analyse d'après-match.
    public sealed partial class TouchlineApp
    {
        const float NoteGreat=8f,NoteGood=7f,NoteMid=6f,NoteLow=5f;   // seuils des couleurs de note (sur 10)
        const int NoteJournalPage=25;                                   // matchs affichés avant « Tout afficher »
        string notesFilter;bool notesShowAll;readonly HashSet<string> notesSeasonsOpen=new HashSet<string>();

        static string NoteTier(float r)=>r>=NoteGreat?"great":r>=NoteGood?"good":r>=NoteMid?"mid":r>=NoteLow?"low":"bad";
        static Label NoteChip(VisualElement parent,float rating)
        {
            var chip=Text(parent,rating.ToString("0.0",French),"tl-note");chip.AddToClassList("tl-note-"+NoteTier(rating));chip.pickingMode=PickingMode.Ignore;return chip;
        }
        string CompLabel(string comp)=>comp==Core.Career.LeagueComp?"Championnat":comp==Core.Career.NationalComp?"Sélection":Career.CompetitionName(Database,comp);
        string OpponentLabel(string id)=>string.IsNullOrEmpty(id)?"":ClubName(id);
        static string NoteDate(int day)=>Core.Career.Epoch.AddDays(day).ToString("dd/MM/yy",French);

        // Dernière note et moyenne de la saison d'un joueur du club (null si aucun match noté).
        (float last,float average,int apps)? SquadNote(string id)
        {
            var last=Career.LastNote(id);if(last==null)return null;
            var line=Career.PlayerStatHistory(id).Where(l=>l.season==(Career.world?.year??l.season)&&l.apps>0).ToList();
            float average=line.Count==0?last.rating:line.Sum(l=>l.ratingSum)/line.Sum(l=>l.apps);return (last.rating,average,line.Sum(l=>l.apps));
        }

        // Fin de la ligne de l'effectif : « · 7,2 (moy. 6,9) » ou rien.
        string SquadNoteText(string id){var n=SquadNote(id);return n==null?"":" · "+n.Value.last.ToString("0.0",French)+" (moy. "+n.Value.average.ToString("0.0",French)+")";}

        void ProfileNotes(VisualElement body,PlayerData p)
        {
            var notes=Career.PlayerMatchNotes(p.id);var table=Career.PlayerCompetitionTable(p.id);
            if(notes.Count==0&&table.Count==0){Text(body,"Aucune note enregistrée : les notes sont calculées pour chaque match officiel (amicaux exclus).","empty-state").name="notes-empty";return;}
            int year=Career.world?.year??0;
            // 1. Forme : dernière note, moyenne, dix derniers matchs.
            var form=SectionCard(body,"Forme","",null,"notes-form");
            if(notes.Count>0){
                var summary=Row(form,"tl-note-summary");NoteChip(summary,notes[0].rating);
                var recent=notes.Take(Core.Career.NoteFormMatches).ToList();
                Text(summary,"Dernier match · moyenne sur "+recent.Count+" : "+recent.Average(n=>n.rating).ToString("0.0",French),"muted");
                var chrono=recent.AsEnumerable().Reverse().ToList();
                BarChart(form,"notes-form-chart",chrono.Select(n=>n.rating).ToList(),chrono.Select(n=>n.rating.ToString("0.0",French)).ToList(),NoteMid);
                Text(form,"Barres mesurées à partir de 6,0 : en dessous, en rouge.","footnote");
            }else Text(form,"Le journal match par match n’est tenu que pour les joueurs de votre club ; les moyennes ci-dessous valent pour tous.","muted").name="notes-journal-only-club";
            // 2. Moyennes par compétition : toutes saisons, puis chaque saison pliée/dépliée.
            var averages=SectionCard(body,"Moyennes par compétition",null,null,"notes-averages");
            if(table.Count==0)Text(averages,"Pas encore de match noté.","muted");
            else{
                NoteTableRow(averages,"Compétition",true,null);
                foreach(var r in Core.Career.CompetitionTotals(table))NoteTableRow(averages,CompLabel(r.comp),false,r);
                foreach(var season in table.Select(r=>r.season).Distinct().OrderByDescending(s=>s)){
                    var rows=table.Where(r=>r.season==season).ToList();string key="notes-"+p.id+"-"+season;
                    var fold=new Foldout{text=season+"–"+(season+1)+" · "+rows.Sum(r=>r.apps)+" M · note "+(rows.Sum(r=>r.apps)>0?(rows.Sum(r=>r.ratingSum)/rows.Sum(r=>r.apps)).ToString("0.0",French):"-"),value=notesSeasonsOpen.Contains(key)||season==year&&notesSeasonsOpen.Count==0,name="notes-season-"+season};
                    fold.AddToClassList("tl-card");fold.AddToClassList("recruit-fold");averages.Add(fold);
                    fold.RegisterValueChangedCallback(e=>{if(e.target!=fold)return;if(e.newValue)notesSeasonsOpen.Add(key);else notesSeasonsOpen.Remove(key);});
                    NoteTableRow(fold,"Compétition",true,null);foreach(var r in rows)NoteTableRow(fold,CompLabel(r.comp),false,r);
                }
            }
            // 3. Journal des matchs, filtrable par compétition.
            if(notes.Count==0)return;
            var journal=SectionCard(body,"Journal des notes",null,null,"notes-journal");
            var filters=Row(journal,"tl-note-filters");var comps=notes.Select(n=>n.comp).Distinct().OrderBy(c=>c==Core.Career.NationalComp?2:Career.IsLeagueCompetitionId(c)?0:1).ThenBy(c=>c,System.StringComparer.Ordinal).ToList();
            if(notesFilter!=null&&!comps.Contains(notesFilter))notesFilter=null;
            void Chip(string label,string value){var b=Button(filters,label,()=>{notesFilter=value;notesShowAll=false;{body.Clear();ProfileNotes(body,p);}});b.EnableInClassList("active",notesFilter==value);b.name="notes-filter-"+(value??"all");}
            Chip("Toutes",null);foreach(var c in comps)Chip(Career.IsLeagueCompetitionId(c)?"Championnat":CompLabel(c),c);
            var shown=notes.Where(n=>notesFilter==null||n.comp==notesFilter).ToList();
            if(shown.Count>0)Text(journal,shown.Count+" match"+(shown.Count>1?"s":"")+" · moyenne "+shown.Average(n=>n.rating).ToString("0.0",French),"muted").name="notes-journal-count";
            foreach(var n in shown.Take(notesShowAll?int.MaxValue:NoteJournalPage)){
                var row=Row(journal,"tl-note-row");var copy=new VisualElement();copy.AddToClassList("tl-note-copy");row.Add(copy);
                string versus=n.comp==Core.Career.NationalComp?Core.Career.NationLabel(n.opponent):OpponentLabel(n.opponent);
                Text(copy,"contre "+versus,"tl-note-title");
                var bits=new List<string>{NoteDate(n.day),Career.IsLeagueCompetitionId(n.comp)?"Championnat":CompLabel(n.comp),n.minutes+" min"};if(n.goals>0)bits.Add(n.goals+" B");if(n.assists>0)bits.Add(n.assists+" PD");
                Text(copy,string.Join(" · ",bits),"tl-note-sub");NoteChip(row,n.rating);
            }
            if(!notesShowAll&&shown.Count>NoteJournalPage)Button(journal,"Tout afficher ("+shown.Count+")",()=>{notesShowAll=true;{body.Clear();ProfileNotes(body,p);}}).name="notes-show-all";
            Text(body,"Note sur 10 calculée par Touchline pour chaque match officiel : buts, passes décisives, passes clés, tirs dangereux, tacles et interceptions, dégagements, arrêts et buts encaissés (gardiens, défenseurs), erreurs, fautes et cartons, minutes jouées et résultat, pondérés par poste. Les matchs des autres clubs sont estimés à partir du score. Le journal couvre la saison en cours et la précédente ; les moyennes par compétition restent ensuite.","footnote");
        }
        void NoteTableRow(VisualElement parent,string label,bool header,CompRow r)
        {
            var row=Row(parent,"stat-row");if(header)row.AddToClassList("stat-head");Text(row,label,"stat-name");
            string[] cells=header?new[]{"M","Min","B","PD","Note"}:new[]{r.apps.ToString(),r.minutes>0?r.minutes.ToString():"-",r.goals.ToString(),r.assists.ToString(),r.apps>0?r.Rating.ToString("0.0",French):"-"};
            for(int i=0;i<cells.Length;i++){var cell=Text(row,cells[i],"stat-cell");if(i==1)cell.AddToClassList("stat-minutes");}
        }
    }
}
