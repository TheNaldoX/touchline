using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-lotF-* : vestiaire, staff et santé aux formats du Fold. Les captures ne s'appuient que sur des noms
    // d'éléments : la même suite tourne sur les écrans d'avant (captures seules) et sur ceux d'après (captures et contrôles).
    public static partial class CiUiScreens
    {
        static bool NewLocker=>Root.Q("staff-workspace")!=null||Root.Q("training-load")!=null||Root.Q("medical-workspace")!=null;
        static void LockerChecks(string where)
        {
            var content=Root.Q(className:"content");ReportCut(where,content);
            var main=MainScroll();if(main!=null)audit.AppendLine(where+" : zone défilante "+(main.contentViewport.layout.height/Root.worldBound.height*100).ToString("0")+" % de la hauteur");
            if(!NewLocker)return;
            CheckShell(where);
            var screen=Root.worldBound;
            var crushed=content.Query<DropdownField>().ToList().FirstOrDefault(d=>{var t=d.Q<TextElement>(className:"unity-base-popup-field__text");return Visible(d)&&d.worldBound.width>1&&t!=null&&(t.contentRect.height<12||t.contentRect.width<30);});
            if(crushed!=null)throw new Exception(where+" : liste vide à l'écran "+crushed.name);
            var wide=content.Query<Label>().ToList().FirstOrDefault(l=>Visible(l)&&l.parent!=null&&l.parent.ClassListContains("tl-stat")&&l.contentRect.width>1&&l.resolvedStyle.whiteSpace==WhiteSpace.NoWrap&&l.MeasureTextSize(l.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x>l.contentRect.width+1);
            if(wide!=null)throw new Exception(where+" : chiffres superposés « "+wide.text+" »");
            var outside=content.Query<Button>().ToList().FirstOrDefault(b=>Visible(b)&&b.worldBound.width>1&&(b.worldBound.xMin<screen.xMin-1||b.worldBound.xMax>screen.xMax+1));
            if(outside!=null)throw new Exception(where+" : bouton coupé sur le côté "+(outside.name??outside.text));
        }
        static List<Action> BuildLockerSteps()
        {
            var list=new List<Action>();string hurt=null,other=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.EnsureManagement();c.EnsureStaffMarket(App.Database);c.SetTrainingSchedule(true);
                var squad=App.Database.Squad(c.club);hurt=squad[3].id;other=squad[4].id;
                c.OpenInjury(App.Database,hurt,"bruise");c.OpenInjury(App.Database,other,"bruise");c.OpenInjury(App.Database,squad[5].id,"bruise");
                var free=c.staffMarket.First(m=>m.club==null&&m.role=="assistant"&&!c.life.staff.members.Any(x=>x.id==m.id));
                c.ProposeStaffContract(App.Database,free.id,Career.MonthlySalary(free.wage)*2,2);});
            foreach(var f in new[]{("deplie-petite",2448,1848,0),("plie",1080,2520,1),("paysage",2520,1080,1)}){var (tag,width,height,size)=f;
                void Shot(string name){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);if(Root.Q(className:"modal-backdrop")==null)LockerChecks(tag+" · "+name);});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);Call("Navigate","Club");});
                list.Add(()=>{var card=(VisualElement)Root.Q("manager-training-open")??Root.Q("manager-training-load");ScrollIntoView(card);});Shot("accueil-charge");
                foreach(var tab in new[]{"Entraînement","Humeur","Groupe","Bureau","Contrats","Presse"}){var t=tab;
                    list.Add(()=>{SetField("lockerTab",t);Call("Navigate","Club");Call("Navigate","Vestiaire");});Shot("vestiaire-"+t.Replace("î","i"));
                    if(t=="Entraînement"){list.Add(()=>ScrollIntoView(Root.Q("training-day-6")));Shot("vestiaire-semaine");}}
                list.Add(()=>{if(NewLocker||Root.Q("manager-training-open")!=null||Root.Q("locker-tabs")!=null){SetField("staffTab","Postes");}Call("Navigate","Staff et délégation");});list.Add(()=>{});Shot("staff");
                list.Add(()=>{if(Root.Q("staff-workspace")==null){ScrollIntoView(Root.Query<Label>().ToList().FirstOrDefault(l=>l.text=="Marché du staff"));return;}Click("staff-post-scout");});Shot("staff-recruteur");
                list.Add(()=>{Call("CloseModal");if(Root.Q("staff-tabs")!=null)Click("staff-tab-Délégation");});Shot("staff-delegation");
                list.Add(()=>{if(Root.Q("staff-delegations")!=null&&Root.Q("staff-tab-Suivi")!=null)Click("staff-tab-Suivi");});Shot("staff-suivi");
                list.Add(()=>{SetField("page","Club");Call("Navigate","Santé");});Shot("sante");
                list.Add(()=>Click("Consulter / décider"));list.Add(()=>{});list.Add(()=>Capture(tag+"-sante-dossier"));list.Add(()=>Call("CloseModal"));
            }
            // Parcours mesurés (écrans d'après seulement) : charge en 2 touches, décision médicale en 1 touche,
            // liste des candidats qui ne remonte pas, onglet changé sans reconstruire l'écran.
            float at=0;VisualElement kept=null;
            list.Add(()=>{PlayerPrefs.SetInt("interface-size",0);Resize(2448,1848);var c=App.Career;c.SetDelegation("training",false);c.life.training="balanced";Call("Navigate","Club");});
            list.Add(()=>{if(Root.Q("manager-training-open")==null)return;Click("manager-training-open");Click("manager-training-load-2");
                if(App.Career.life.training!="heavy")throw new Exception("La charge n'est pas passée à Intensif en deux touches");audit.AppendLine("Charge changée en 2 touches depuis l'accueil.");});
            list.Add(()=>{});
            list.Add(()=>{if(!NewLocker)return;kept=Root.Q(className:"content").ElementAt(0);Click("locker-tab-Humeur");
                if(Root.Q(className:"content").ElementAt(0)!=kept)throw new Exception("Changer d'onglet reconstruit l'écran");Click("locker-tab-Entraînement");});
            list.Add(()=>{SetField("page","Club");Call("Navigate","Santé");});
            list.Add(()=>{if(Root.Q("medical-workspace")==null)return;var medical=App.Career.Injury(hurt);var button=Root.Q<Button>("medical-conservative-"+medical.id);InsideScreen("santé",button);Click(button.name);
                if(App.Career.Injury(hurt).treatment!="conservative")throw new Exception("Soins non engagés en une touche");audit.AppendLine("Décision médicale en 1 touche.");});
            list.Add(()=>{if(NewLocker||Root.Q("medical-workspace")!=null)SetField("staffTab","Postes");Call("Navigate","Staff et délégation");});list.Add(()=>{if(Root.Q("staff-tabs")!=null)Click("staff-post-scout");});list.Add(()=>{});
            list.Add(()=>{var view=Root.Q<ListView>("staff-candidates");if(view==null){if(Root.Q("staff-tabs")!=null)throw new Exception("Liste des candidats absente");return;}var s=view.Q<ScrollView>();if(MaxOffset(s)<60){audit.AppendLine("Candidats : tiennent sans défiler.");return;}s.scrollOffset=new Vector2(0,Mathf.Min(300,MaxOffset(s)*.6f));at=s.scrollOffset.y;Call("Build");});
            list.Add(()=>{});
            list.Add(()=>{var view=Root.Q<ListView>("staff-candidates");if(view==null||at<=0)return;var y=view.Q<ScrollView>().scrollOffset.y;if(Mathf.Abs(y-at)>ScrollTolerance)throw new Exception("Candidats remontés : "+y+" au lieu de "+at);audit.AppendLine("Candidats : position conservée.");});
            return list;
        }
    }
}
