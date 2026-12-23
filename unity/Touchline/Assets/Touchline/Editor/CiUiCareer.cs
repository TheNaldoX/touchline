using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-lotJ-* : carrière, histoire, succès, réglages, changement de club et menu principal (plié, déplié
    // « petite », paysage). Les captures ne s'appuient que sur des noms : la même suite tourne sur les écrans d'avant
    // (captures seules) et sur ceux d'après (captures et contrôles, repérés par la feuille UI/Career).
    public static partial class CiUiScreens
    {
        static bool NewCareer=>Resources.Load<StyleSheet>("UI/Career")!=null;
        static void CareerChecks(string where)
        {
            if(!NewCareer)return;
            var screen=Root.worldBound;var problems=new List<string>();
            var scope=Root.Q("data-editor")??Root.Q("launch-menu")??Root.Q(className:"content");
            if(scope.name!="data-editor"&&scope.name!="launch-menu"){
                CheckShell(where);
                if(Root.ClassListContains("kit-short"))foreach(var b in Root.Q(className:"kit-nav").Query<Button>().ToList().Concat(Root.Q(className:"kit-header").Query<Button>().ToList()).Where(Visible))
                    if(b.worldBound.height<LayoutPlan.ShortTouch-.5f)problems.Add("coquille "+b.name+" "+b.worldBound.height.ToString("0"));
            }
            foreach(var e in scope.Query<VisualElement>().ToList().Where(e=>(e is Button||e is Toggle||e is DropdownField)&&Visible(e))){
                var r=e.worldBound;if(r.width<1||r.height<1)continue;string id=string.IsNullOrEmpty(e.name)?(e as Button)?.text??e.GetType().Name:e.name;
                if(r.height<47f||e is Button&&r.width<47f)problems.Add("cible "+id+" "+r.width.ToString("0")+"x"+r.height.ToString("0"));
                if(r.xMin<screen.xMin-1||r.xMax>screen.xMax+1)problems.Add("coupé "+id);
            }
            // Une liste qui passe à la ligne écrase les noms en colonnes d'une lettre.
            var crushed=scope.Query<Label>(className:"cr-club-name").ToList().Count(l=>Visible(l)&&l.worldBound.width<screen.width*.3f);if(crushed>0)problems.Add(crushed+" nom(s) de club écrasé(s)");
            foreach(var name in new[]{"launch-resume","manager-save-now","settings-main-menu","editor-close"}){
                var b=Root.Q<Button>(name);if(b!=null&&Visible(b)&&(b.worldBound.yMin<screen.yMin-1||b.worldBound.yMax>screen.yMax+1))problems.Add(name+" hors de l'écran");}
            audit.AppendLine(where+(problems.Count==0?" : cibles et bords conformes":" : "+string.Join(" ; ",problems.Take(10))));
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Take(10)));
        }
        static void OpenSettingsFolds(){foreach(var f in Root.Query<Foldout>().ToList())f.value=true;}
        static List<Action> BuildCareerLotSteps()
        {
            var list=new List<Action>();
            list.Add(()=>App.Career.EnsureWorld(App.Database));
            foreach(var f in UxFormats.Where(x=>x.tag=="plie"||x.tag=="deplie-petite"||x.tag=="paysage")){var format=f;string tag=format.tag;
                void Shot(string name){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);CareerChecks(tag+" · "+name);});}
                void Launch(string tab){list.Add(()=>{SetField("launchTab",tab);Call("BuildLaunchMenu");});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",format.size);ResizeHalf(format.width,format.height);Call("Navigate","Club");});list.Add(()=>{});
                list.Add(()=>Call("ReturnToLaunchMenu"));Shot("lancement");
                Launch("Sauvegardes");Shot("lancement-sauvegardes");
                Launch("Réglages");Shot("lancement-reglages");
                Launch("Accueil");list.Add(()=>{});
                list.Add(()=>{Click("launch-resume");if(Root.Q("launch-menu")!=null)throw new Exception(tag+" : Reprendre demande plus d'une touche");});
                list.Add(()=>Call("Navigate","Carrière"));Shot("carriere");
                list.Add(()=>TryClick("career-tab-vie"));Shot("carriere-vie");
                list.Add(()=>TryClick("career-tab-archives"));Shot("carriere-archives");
                list.Add(()=>Call("Navigate","Histoire du club"));Shot("histoire");
                VisualElement kept=null;
                list.Add(()=>{kept=Root.Q("story-workspace");Click("story-tab-records");if(NewCareer&&Root.Q("story-workspace")!=kept)throw new Exception(tag+" : changer d'onglet reconstruit l'écran");});Shot("histoire-records");
                list.Add(()=>Click("story-tab-entraineur"));Shot("histoire-entraineur");
                list.Add(()=>Click("story-tab-trophees"));
                list.Add(()=>Call("Navigate","Succès"));Shot("succes");
                list.Add(()=>Call("Navigate","Réseaux"));Shot("reseaux");
                list.Add(()=>Call("Navigate","Coulisses"));Shot("zone-grise");
                list.Add(()=>Call("Navigate","Réglages"));Shot("reglages");
                list.Add(OpenSettingsFolds);Shot("reglages-ouverts");
                float at=0;
                list.Add(()=>{var s=Root.Q<ScrollView>("settings-body");if(s==null)return;s.scrollOffset=new Vector2(0,Mathf.Round(MaxOffset(s)*.6f));at=s.scrollOffset.y;});Shot("reglages-milieu");
                list.Add(()=>{Call("Build");});list.Add(()=>{});list.Add(()=>{});
                list.Add(()=>{if(at<=0)return;var y=Root.Q<ScrollView>("settings-body").scrollOffset.y;if(Mathf.Abs(y-at)>ScrollTolerance)throw new Exception(tag+" : réglages remontés ("+y+" au lieu de "+at+")");audit.AppendLine(tag+" : position des réglages conservée après reconstruction.");});
                list.Add(()=>Call("ShowDataEditor"));Shot("editeur");
                list.Add(()=>Click("editor-close"));
                list.Add(()=>Call("Navigate","Changer de club"));Shot("changer-de-club");
                list.Add(()=>{var title=Root.Q<Label>("new-club-title");if(NewCareer&&(title==null||!title.text.Contains("efface")))throw new Exception(tag+" : le titre ne dit pas que la carrière sera effacée");});
            }
            return list;
        }
    }
}
