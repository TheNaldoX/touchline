using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-fil-N : fil d'actualité (page Réseaux et carte de l'accueil) aux formats du Fold (plié, paysage, déplié).
    // Publications préparées par les règles du jeu : derby perdu avec le meilleur joueur sur le banc, série de victoires,
    // départ d'un cadre, prolongation, posture avant un match de rivalité.
    // Contrôles : filtres de 48 unités au moins, un filtre ne garde que ses auteurs et ramène le fil au début, textes dans l'écran.
    public static partial class CiUiScreens
    {
        static void NewsChecks(string where)
        {
            var screen=Root.worldBound;var problems=new List<string>();CheckShell(where);
            var filters=Root.Query<Button>().ToList().Where(b=>(b.name??"").StartsWith("social-filter-",StringComparison.Ordinal)&&Visible(b)).ToList();
            if(filters.Count!=SocialReactions.Filters.Length)problems.Add(filters.Count+" filtre(s) visibles sur "+SocialReactions.Filters.Length);
            foreach(var b in filters){var r=b.worldBound;if(r.height<47.5f||r.width<47.5f)problems.Add("cible "+b.name+" "+r.width.ToString("0")+"x"+r.height.ToString("0"));}
            var posts=Root.Query<VisualElement>(className:"social-post").ToList().Where(Visible).ToList();
            foreach(var l in posts.SelectMany(p=>p.Query<Label>().ToList()).Where(l=>Visible(l)&&!string.IsNullOrEmpty(l.text))){
                if(l.resolvedStyle.fontSize<11.9f)problems.Add("texte sous 12 : "+Short(l.text));
                if(l.worldBound.width>0&&(l.worldBound.xMin<screen.xMin-1||l.worldBound.xMax>screen.xMax+1))problems.Add("texte coupé : "+Short(l.text));}
            audit.AppendLine(where+" · "+posts.Count+" publication(s) affichée(s)"+(problems.Count==0?"":" · "+string.Join(" ; ",problems.Distinct().Take(8))));
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Distinct().Take(8)));
        }
        static List<Action> BuildNewsSteps()
        {
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;var db=App.Database;c.EnsureWorld(db);c.EnsureLife(db);int day=c.life.day;string club=App.Database.clubs.First(x=>x.id==c.club).name;
                var squad=db.Squad(c.club).OrderByDescending(p=>p.rating).ToList();string rival=db.clubs.First(x=>x.league==db.clubs.First(y=>y.id==c.club).league&&x.id!=c.club).name;
                c.SocialAdd(SocialFeed.AfterMatch(new SocialMatchContext{club=club,opponent=rival,gf=3,ga=0,home=true,scorer=squad[1].name,mood=c.TribuneMood},day-9));
                c.SocialAdd(SocialReactions.AfterMatch(new SocialMatchFacts{club=club,opponent=rival,gf=3,ga=0,winStreak=4,rank=1,teams=18,played=9,hatTrick=squad[1].name,mood=c.TribuneMood},day-9));
                c.SocialAdd(SocialReactions.OnRenewal(club,squad[2].name,day-6,c.TribuneMood));
                c.SocialAdd(SocialReactions.OnDeparture(club,squad[3].name,true,day-4,c.TribuneMood));
                c.SocialAdd(SocialReactions.OnDepartureTo(club,squad[4].name,rival,false,12000000,false,day-3,c.TribuneMood));
                c.SocialAdd(SocialReactions.OnLeagueMove(club,db.Squad(db.clubs.First(x=>x.name==rival).id)[0].name,"Lille",rival,8000000,null,true,day-3,c.TribuneMood));
                c.SocialAdd(SocialReactions.OnPromise(club,squad[5].name,false,day-2,c.TribuneMood));c.SocialAdd(SocialReactions.OnWordChange(club,false,day-2,c.TribuneMood));
                c.SocialAdd(SocialReactions.OnRivalryStance(club,rival,"fire",day-2,c.TribuneMood));
                c.SocialAdd(SocialFeed.AfterMatch(new SocialMatchContext{club=club,opponent=rival,gf=1,ga=3,home=false,scorer=squad[1].name,strengthGap=8,mood=c.TribuneMood},day-1));
                c.SocialAdd(SocialReactions.AfterMatch(new SocialMatchFacts{club=club,opponent=rival,gf=1,ga=3,rivalry=true,benchedStar=squad[0].name,loseStreak=1,rank=4,teams=18,played=10,mentality=.2f,mood=c.TribuneMood},day-1));
                audit.AppendLine("Fil : "+c.social.posts.Count+" publication(s), dont "+c.social.posts.Count(p=>p.kind==SocialReactions.Rival)+" de la tribune adverse.");});
            foreach(var f in new[]{("plie",1080,2520,1),("paysage",2520,1080,1),("deplie",2448,1848,0)}){var (tag,width,height,size)=f;
                void Shot(string name){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);NewsChecks(tag+" · "+name);});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);SetField("socialFilter","tous");Call("Navigate","Réseaux");});Shot("fil");
                list.Add(()=>{var s=Root.Q<ScrollView>("social-workspace");s.scrollOffset=new Vector2(0,300);});list.Add(()=>{});
                list.Add(()=>Click("social-filter-"+SocialReactions.Rival));Shot("rivaux");
                list.Add(()=>{var s=Root.Q<ScrollView>("social-workspace");if(s.scrollOffset.y>2)throw new Exception(tag+" : le fil filtré ne repart pas du début ("+s.scrollOffset.y+")");
                    var kinds=Root.Q("social-posts").Query<VisualElement>(className:"social-post").ToList().Select(p=>p.Q<Label>(className:"tl-badge")?.text).Distinct().ToList();
                    if(kinds.Count!=1||kinds[0]!="Tribune adverse")throw new Exception(tag+" : filtre Rivaux, auteurs affichés : "+string.Join(", ",kinds));audit.AppendLine(tag+" · filtre Rivaux : tribune adverse seule, fil au début.");});
                list.Add(()=>Click("social-filter-presse"));Shot("presse");
                list.Add(()=>{SetField("socialFilter","tous");Call("Navigate","Club");});list.Add(()=>{});
                list.Add(()=>{var card=Root.Q("manager-news");if(card==null)throw new Exception(tag+" : carte du fil absente de l'accueil");ScrollIntoView(card);});list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-accueil");var card=Root.Q("manager-news");int n=card.Query<VisualElement>(className:"social-post").ToList().Count;if(n==0||n>3)throw new Exception(tag+" : "+n+" publication(s) sur l'accueil");audit.AppendLine(tag+" · accueil : "+n+" publication(s).");});
            }
            return list;
        }
    }
}
