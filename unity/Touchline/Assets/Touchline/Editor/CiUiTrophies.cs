using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-trophees-N : vitrine des trophées (Histoire du club) aux formats du Fold (plié, paysage, déplié).
    // Le palmarès réel vient du fichier embarqué ; deux titres de carrière sont ajoutés (championnat et coupe) pour vérifier
    // qu'ils rejoignent la vitrine seuls. Contrôles : vitrines dans l'écran, cibles de 48 unités, textes de 12 au moins,
    // total affiché égal à la somme des trophées, fiche d'un trophée avec ses saisons.
    public static partial class CiUiScreens
    {
        const float MaxCaseGap=40;   // unités : écart maximal entre deux vitrines voisines d'une même rangée
        static void TrophyChecks(string where)
        {
            var screen=Root.worldBound;var problems=new List<string>();var modal=Root.Q(className:"modal-panel");
            if(modal==null)CheckShell(where);
            var zone=modal??Root.Q("story-trophies");if(zone==null)throw new Exception(where+" : vitrine absente");
            var cases=zone.Query<Button>(className:"trophy-case").ToList().Where(Visible).ToList();
            foreach(var b in cases){var r=b.worldBound;
                if(r.height<47.5f||r.width<47.5f)problems.Add("cible "+b.name+" "+r.width.ToString("0")+"x"+r.height.ToString("0"));
                if(r.xMin<screen.xMin-1||r.xMax>screen.xMax+1)problems.Add("vitrine coupée "+b.name);
                var art=b.Q(className:"trophy-art");if(art==null||art.worldBound.width<40||art.worldBound.height<40)problems.Add("trophée non dessiné "+b.name);}
            // Les trophées se rangent côte à côte depuis la gauche de l'étagère (pas répartis sur sa largeur).
            foreach(var shelf in zone.Query<VisualElement>(className:"trophy-shelf").ToList()){var row=shelf.Query<Button>(className:"trophy-case").ToList().OrderBy(b=>b.worldBound.yMin).ThenBy(b=>b.worldBound.xMin).ToList();
                for(int i=1;i<row.Count;i++)if(Mathf.Abs(row[i].worldBound.yMin-row[i-1].worldBound.yMin)<4&&row[i].worldBound.xMin-row[i-1].worldBound.xMax>MaxCaseGap)problems.Add("vitrines écartées dans "+shelf.name);}
            foreach(var l in zone.Query<Label>().ToList().Where(l=>Visible(l)&&!string.IsNullOrEmpty(l.text))){
                if(l.resolvedStyle.fontSize<11.9f)problems.Add("texte sous 12 : "+Short(l.text));
                if(l.worldBound.width>0&&(l.worldBound.xMin<screen.xMin-1||l.worldBound.xMax>screen.xMax+1))problems.Add("texte coupé : "+Short(l.text));}
            if(modal!=null&&(modal.worldBound.yMax>screen.yMax+1||modal.worldBound.yMin<screen.yMin-1))problems.Add("fenêtre coupée");
            audit.AppendLine(where+" · "+cases.Count+" vitrine(s) visibles"+(problems.Count==0?"":" · "+string.Join(" ; ",problems.Distinct().Take(8))));
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Distinct().Take(8)));
        }
        static List<Action> BuildTrophySteps()
        {
            var list=new List<Action>();int expected=0;
            list.Add(()=>{var c=App.Career;var db=App.Database;c.EnsureWorld(db);c.EnsureLife(db);
                var text=Resources.Load<TextAsset>(ClubHonours.ResourcePath);if(text==null)throw new Exception("Fichier du palmarès réel absent : "+ClubHonours.ResourcePath);
                var all=ClubHonours.Parse(text.text);all.TryGetValue(c.club,out var real);int before=real?.Sum(h=>h.seasons.Count(s=>ClubHonours.FirstYear(s)<ClubHonours.CareerStartYear))??0;
                string league=c.world.divisions.First(d=>d.clubs.Contains(c.club)).id;
                c.world.honours.Add(new Honour{year=c.world.year,club=c.club,competition=league});
                var cup=c.world.cups.FirstOrDefault(x=>!x.european)?.id;if(cup!=null)c.world.honours.Add(new Honour{year=c.world.year,club=c.club,competition=cup});
                expected=before+(cup!=null?2:1);
                audit.AppendLine("Palmarès : "+all.Count+" club(s) dans le fichier ; club dirigé "+db.clubs.First(x=>x.id==c.club).name+" : "+before+" titre(s) réel(s) en "+(real?.Count??0)+" compétition(s), plus "+(expected-before)+" titre(s) de carrière ajoutés pour le film.");});
            foreach(var f in new[]{("plie",1080,2520,1),("paysage",2520,1080,1),("deplie",2448,1848,0)}){var (tag,width,height,size)=f;
                void Shot(string name){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);TrophyChecks(tag+" · "+name);});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);SetField("storyTab","trophees");Call("Navigate","Histoire du club");});Shot("vitrine");
                list.Add(()=>{var summary=Root.Q<Label>("trophy-summary");if(summary==null)throw new Exception(tag+" : total de la vitrine absent");
                    if(!summary.text.StartsWith(expected+" ",StringComparison.Ordinal))throw new Exception(tag+" : total affiché « "+summary.text+" », attendu "+expected);
                    int own=Root.Query<Button>(className:"trophy-case-own").ToList().Count;if(own==0)throw new Exception(tag+" : aucun trophée marqué comme gagné en carrière");
                    audit.AppendLine(tag+" · "+summary.text+" ; "+own+" trophée(s) avec titre de carrière.");
                    var s=Root.Q<ScrollView>("story-trophees");if(s!=null)s.scrollOffset=new Vector2(0,Mathf.Max(0,s.contentContainer.layout.height-s.contentViewport.layout.height));});
                Shot("vitrine-bas");
                list.Add(()=>{var first=Root.Query<Button>(className:"trophy-case-own").ToList().First();using(var e=NavigationSubmitEvent.GetPooled()){e.target=first;first.SendEvent(e);}});Shot("fiche");
                list.Add(()=>{if(Root.Q("trophy-detail")==null)throw new Exception(tag+" : fiche du trophée non ouverte");if(Root.Q(className:"trophy-years-own")==null)throw new Exception(tag+" : saisons de carrière absentes de la fiche");Call("CloseModal");});
            }
            return list;
        }
    }
}
