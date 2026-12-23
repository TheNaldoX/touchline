using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-lotH-* : Données et Statistiques aux formats du Fold. Les captures ne s'appuient que sur des noms
    // d'éléments : la même suite tourne sur les écrans d'avant (captures seules) et sur ceux d'après (captures et contrôles).
    public static partial class CiUiScreens
    {
        const float MinChartShare=.45f;
        static bool NewData=>Root.Q("data-page")!=null||Root.Q("stats-zone")!=null;
        static void DataChecks(string where)
        {
            if(!NewData)return;
            CheckShell(where);
            var screen=Root.worldBound;var content=Root.Q(className:"content");ReportCut(where,content);var problems=new List<string>();
            foreach(var chart in content.Query<VisualElement>(className:"dc-chart").ToList()){
                float share=chart.worldBound.height/screen.height;audit.AppendLine(where+" : graphique "+(share*100).ToString("0")+" % de la hauteur");
                if(share<MinChartShare-.005f)problems.Add("graphique "+chart.name+" trop petit");
                if(chart.worldBound.yMax>screen.yMax+1)problems.Add("graphique "+chart.name+" sous la ligne de flottaison ("+chart.worldBound.yMax.ToString("0")+")");
            }
            foreach(var b in content.Query<Button>().ToList().Where(Visible)){var r=b.worldBound;if(r.width<1)continue;
                if(r.height<47.5f||r.width<47.5f)problems.Add("cible "+(b.name??b.text)+" "+r.width.ToString("0")+"x"+r.height.ToString("0"));
                if(r.xMin<screen.xMin-1||r.xMax>screen.xMax+1)problems.Add("bouton coupé "+(string.IsNullOrEmpty(b.name)?b.text:b.name));}
            var page=Root.Q("data-page");
            if(page!=null){
                var small=page.Query<Label>().ToList().FirstOrDefault(l=>Visible(l)&&!string.IsNullOrEmpty(l.text)&&!l.parent.ClassListContains("tl-stat")&&l.resolvedStyle.fontSize<11.9f);
                if(small!=null)problems.Add("texte sous 12 : "+small.text);
                var line=Root.Q("data-subject");
                if(line!=null&&Visible(line))foreach(var b in line.Query<Button>().ToList())if(b.worldBound.xMax>line.worldBound.xMax+1)problems.Add("ligne du sujet coupée : "+b.name);
            }
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Take(8)));
        }
        // Notes de match des joueurs du club et lignes de saison d'autres clubs : la courbe des notes et le classement data ont de quoi s'afficher.
        static void SeedDataLot()
        {
            var c=App.Career;string league=c.world.divisions.First(d=>d.clubs.Contains(c.club)).id;
            foreach(var line in c.playerStats.Where(l=>l.club==c.club&&l.season==c.world.year))
                for(int i=0;i<8;i++)c.world.aiDepth.matchNotes.Add(MatchNoteCodec.WriteLog(new MatchNote{id=line.id,season=c.world.year,day=c.life.day-8+i,comp=league,opponent="",minutes=90,rating=5.6f+(i*3%7)*.3f}));
            int n=0;
            foreach(var p in App.Database.players.Where(p=>p.team!=c.club&&App.Database.clubs.Any(t=>t.id==p.team&&t.playable)).Take(30)){n++;
                c.playerStats.Add(new PlayerStatLine{id=p.id,name=p.name,club=p.team,group=PlayerStats.Group(p.position),season=c.world.year,apps=12,minutes=1000,goals=n%5,keyPasses=n%9,tackles=n%11,ratingSum=12*(6f+(n%10)*.15f),estimated=true});}
        }
        static List<Action> BuildDataLotSteps()
        {
            var list=new List<Action>{SeedDataCenter,SeedDataLot};
            foreach(var f in new[]{("deplie",2448,1848,1),("deplie-petite",2448,1848,0),("plie",1080,2520,1),("paysage",2520,1080,1)}){var (tag,width,height,size)=f;
                void Shot(string name){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);if(Root.Q(className:"modal-backdrop")==null)DataChecks(tag+" · "+name);});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);SetField("dataSection","Équipe");SetField("dataLast",0);Call("Navigate","Club");});
                list.Add(()=>Call("Navigate","Données"));Shot("equipe");
                foreach(var section in new[]{"Joueur","Adversaire","Après-match","Tendances","Recrutement","Santé","Export"}){var k=section;
                    list.Add(()=>Click("data-section-"+k));Shot(k.ToLowerInvariant().Replace("é","e").Replace("è","e"));
                    if(k=="Joueur"){list.Add(()=>{if(NewData)Click("data-player-pick");});Shot("joueur-choix");list.Add(()=>Call("CloseModal"));}
                    if(k=="Recrutement"){list.Add(()=>{var row=Root.Query<Button>(className:"tl-item").ToList().FirstOrDefault(b=>(b.name??"").StartsWith("data-scout-",StringComparison.Ordinal));if(row!=null)Click(row.name);});Shot("recrutement-joueur");list.Add(()=>Call("CloseModal"));}
                }
                list.Add(()=>Call("Navigate","Statistiques"));Shot("statistiques");
            }
            // Parcours mesurés (écrans d'après seulement) : changer de section ne reconstruit pas l'écran,
            // et choisir un joueur observé ne fait pas remonter le classement.
            VisualElement kept=null;float at=0;
            list.Add(()=>{PlayerPrefs.SetInt("interface-size",1);Resize(2448,1848);SetField("dataSection","Équipe");Call("Navigate","Club");});
            list.Add(()=>Call("Navigate","Données"));
            list.Add(()=>{kept=Root.Q("data-page");if(kept==null)return;Click("data-last-5");Click("data-section-Recrutement");
                if(Root.Q("data-page")!=kept)throw new Exception("Changer de section reconstruit l'écran");});
            list.Add(()=>{});
            list.Add(()=>{var s=Root.Q<ScrollView>("data-scout-scroll");if(s==null)return;if(MaxOffset(s)<60){audit.AppendLine("Classement : tient sans défiler.");return;}s.scrollOffset=new Vector2(0,Mathf.Min(300,MaxOffset(s)*.6f));at=s.scrollOffset.y;});
            list.Add(()=>{if(at<=0)return;var rows=Root.Query<Button>(className:"tl-item").ToList().Where(b=>(b.name??"").StartsWith("data-scout-",StringComparison.Ordinal)).ToList();Click(rows[rows.Count/2].name);});
            list.Add(()=>{});
            list.Add(()=>{if(at<=0)return;var y=Root.Q<ScrollView>("data-scout-scroll").scrollOffset.y;if(Mathf.Abs(y-at)>ScrollTolerance)throw new Exception("Classement remonté : "+y+" au lieu de "+at);
                audit.AppendLine("Classement : position conservée après le choix d'un joueur.");Click("data-section-Santé");});
            list.Add(()=>Click("data-section-Recrutement"));list.Add(()=>{});list.Add(()=>{});
            list.Add(()=>{if(at<=0)return;var y=Root.Q<ScrollView>("data-scout-scroll").scrollOffset.y;if(Mathf.Abs(y-at)>ScrollTolerance)throw new Exception("Classement : position perdue au retour ("+y+" au lieu de "+at+")");
                audit.AppendLine("Classement : position retrouvée au retour sur la section.");});
            return list;
        }
    }
}
