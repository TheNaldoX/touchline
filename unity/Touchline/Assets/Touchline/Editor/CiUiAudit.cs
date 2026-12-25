using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // Audit d'ergonomie à la taille réelle (film/ui-audit-N[-deplie|-plie|-pliepaysage|-telportrait|-telpaysage]).
    // Parcourt tous les écrans, onglets et fenêtres du jeu aux résolutions réelles du Galaxy Z Fold et d'un téléphone,
    // mesure ce qui est affiché (voir docs/UI_REGLES.md) et écrit : ui-audit-report.md, ui-audit-findings.tsv,
    // ui-audit-baseline-candidate.txt et une vignette JPG par écran. Le contrôle de non-régression compare les
    // constats graves et majeurs à docs/ui-audit-baseline.txt (liste d'exceptions qui ne peut que diminuer).
    public static partial class CiUiScreens
    {
        // Résolutions réelles : le Fold déplié mesure 2448×1848 (captures d'origine de Victor, l'aperçu 2212×1670 est réduit) avec l'interface « petite » ; plié relevé sur l'appareil ; téléphone standard 20:9.
        // Aucune dimension n'est déduite de l'émulateur. L'écran de couverture exact du Fold 8 reste à confirmer.
        static readonly (string tag,int width,int height,string label,int size)[] AuditFormats={
            ("deplie",2448,1848,"Fold déplié 2448×1848, interface normale",1),("depliepetit",2448,1848,"Fold déplié 2448×1848, interface petite (réglage de Victor)",0),
            ("plie",904,2316,"Fold plié portrait 904×2316",1),("pliepaysage",2316,904,"Fold plié paysage 2316×904",1),
            ("telportrait",1080,2400,"Téléphone portrait 1080×2400",1),("telpaysage",2400,1080,"Téléphone paysage 2400×1080",1)};
        // Seuils (voir docs/UI_REGLES.md).
        const float AuditChromeAlert=.35f,AuditChromeSevere=.5f,AuditMainAlert=.5f,AuditMainSevere=.35f,AuditScrollAlert=.25f,AuditScrollSevere=.15f;
        const string AuditBaselineFile="docs/ui-audit-baseline.txt";

        sealed class AuditFinding{public string format,screen,rule,severity,detail;}
        static readonly List<AuditFinding> auditFindings=new List<AuditFinding>();
        static readonly List<string> auditRows=new List<string>(),auditErrors=new List<string>();
        static readonly HashSet<string> auditScreens=new HashSet<string>(),auditFormatsRun=new HashSet<string>();
        static int auditShotIndex;

        static bool IsAudit=>Path.GetFileName(Output).StartsWith("ui-audit",StringComparison.Ordinal);

        // Rendu à demi-résolution (rendu logiciel environ quatre fois plus rapide) : la mise en page en unités d'interface est
        // identique, car InterfaceViewport met l'échelle à proportion de la largeur ; la conversion en dp en tient compte.
        const float AuditRenderScale=.5f;
        static void AuditResize(int width,int height)=>Resize(Mathf.RoundToInt(width*AuditRenderScale),Mathf.RoundToInt(height*AuditRenderScale));

        static void Safe(string label,Action action){try{action();}catch(Exception e){var inner=e is TargetInvocationException t&&t.InnerException!=null?t.InnerException:e;auditErrors.Add(label+" : "+inner.GetType().Name+" "+inner.Message);}}
        static void Submit(VisualElement button){using(var e=NavigationSubmitEvent.GetPooled()){e.target=button;button.SendEvent(e);}}

        static List<(string tag,int width,int height,string label,int size)> SelectedFormats()
        {
            var parts=Path.GetFileName(Output).Split('-');var chosen=AuditFormats.Where(f=>parts.Contains(f.tag)).ToList();
            return (chosen.Count>0?chosen:AuditFormats.ToList());
        }

        static List<Action> BuildAuditSteps()
        {
            var list=new List<Action>();var formats=SelectedFormats();string playerId=null,otherClub=null,transferPlayer=null;int messageId=0;
            list.Add(()=>{Safe("préparation",()=>{var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);var squad=App.Database.Squad(c.club);playerId=squad[0].id;
                otherClub=App.Database.clubs.First(x=>x.playable&&x.id!=c.club).id;
                transferPlayer=App.Database.players.FirstOrDefault(p=>p.team!=c.club&&p.team!="free"&&p.team!="retired"&&p.age>=22&&App.Database.clubs.Any(t=>t.id==p.team))?.id;
                c.Mail("Staff médical","Blessure légère","Une gêne à la cuisse : repos conseillé.",squad[1].id,"medical");
                c.Mail("Agent","Offre de transfert","Un club propose un échange.",squad[2].id,"transfer");
                c.Mail("Direction financière","Budget du mois","Le budget salarial est tendu.",null,"finance");
                messageId=c.life.messages.Count>0?c.life.messages.Last().id:0;});});
            // Phase 1 : pages, onglets, fenêtres, menu de lancement, pour chaque format.
            foreach(var f in formats){var format=f;
                list.Add(()=>Safe("redimensionner "+format.tag,()=>{auditFormatsRun.Add(format.tag);PlayerPrefs.SetInt("interface-size",format.size);AuditResize(format.width,format.height);Call("Navigate","Club");}));
                list.Add(()=>{});
                foreach(var page in MenuCatalog.AllPages){var id=page;if(id=="Tactique")continue; // exclu : traité par un autre chantier
                    AuditScene(list,format.tag,id=="Club"?"Accueil":id=="Match"?"Match (avant-match)":MenuCatalog.Label(id),()=>Call("Navigate",id),"page");}
                AuditScene(list,format.tag,"Boîte de réception > message",()=>{Call("Navigate","Messages");if(messageId>0)Call("OpenMessage",messageId);},"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Centre de gestion",()=>{Call("Navigate","Club");Call("ClubDirectory");},"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Fiche club (autre club)",()=>Call("ClubProfile",otherClub),"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Fiche entraînement",()=>Call("TrainingSheet"),"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Négociation de transfert",()=>{if(transferPlayer!=null)Call("TransferDialog",transferPlayer);},"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Stage d'été",()=>Call("CalendarCampDialog"),"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Crédits photos",()=>Call("PhotoCreditsScreen"),"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                // Menu de lancement : accueil, nouvelle carrière, défis, sauvegardes, réglages.
                list.Add(()=>Safe("menu de lancement",()=>Call("ReturnToLaunchMenu")));
                foreach(var tab in new[]{"Accueil","Nouvelle carrière","Défis","Sauvegardes","Réglages"}){var t=tab;
                    AuditScene(list,format.tag,"Lancement > "+t,()=>{SetField("launchTab",t);Call("BuildLaunchMenu");},"page",false);}
                list.Add(()=>Safe("reprendre",()=>{SetField("launchTab","Accueil");Call("ResumeLaunchSession");}));
            }
            // Phase 2 : démarrage d'un match de carrière (une fois), puis Phase 3 : écrans du match pour chaque format.
            var first=formats[0];
            list.Add(()=>Safe("démarrage du match",()=>{PlayerPrefs.SetInt("interface-size",first.size);AuditResize(first.width,first.height);App.Career.life.day=App.Career.life.nextFixture;Call("Navigate","Match");}));
            list.Add(()=>Safe("entrer sur le terrain",()=>Click("Entrer sur le terrain")));
            list.Add(()=>Safe("coup d'envoi",()=>{if(Root.Q<Button>("prematch-kickoff")!=null)Click("prematch-kickoff");}));
            list.Add(()=>{});list.Add(()=>{});list.Add(()=>{});
            foreach(var f in formats){var format=f;
                list.Add(()=>Safe("redimensionner "+format.tag,()=>{PlayerPrefs.SetInt("interface-size",format.size);AuditResize(format.width,format.height);Call("Navigate","Match");}));
                list.Add(()=>Safe("pause",()=>{var arena=Arena;if(arena!=null)arena.Paused=true;}));
                AuditScene(list,format.tag,"Match en direct (pause)",()=>{},"page",false);
                AuditScene(list,format.tag,"Match > Consignes rapides",()=>Call("MatchInstructionPanel"),"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Match > Banc",()=>Call("MatchBench"),"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Match > Régie",()=>Call("MatchOptions"),"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
                AuditScene(list,format.tag,"Match > Fluidité",()=>Call("MatchPerformance"),"modal",false);
                list.Add(()=>Safe("fermer",()=>Call("CloseModal")));
            }
            // Fin de match : analyse d'après-match (essai ; absent du rapport si la simulation ne peut pas être terminée).
            list.Add(()=>Safe("fin de match",()=>{var arena=Arena;if(arena!=null){arena.Simulation.PlayToEnd();}}));
            foreach(var f in formats){var format=f;
                list.Add(()=>Safe("redimensionner "+format.tag,()=>{PlayerPrefs.SetInt("interface-size",format.size);AuditResize(format.width,format.height);Call("Navigate","Match");}));
                AuditScene(list,format.tag,"Match terminé (analyse)",()=>{},"page",true);
            }
            return list;
        }

        // Deux étapes par scène : ouvrir, puis mesurer et capturer une fois la mise en page stabilisée ; les onglets sont
        // énumérés à l'exécution (premier bandeau « tl-tabs » visible) et chaque onglet reçoit sa propre mesure.
        static void AuditScene(List<Action> list,string format,string screen,Action open,string kind,bool tabs=true)
        {
            list.Add(()=>Safe("ouvrir "+screen,open));
            list.Add(()=>Safe("mesurer "+screen,()=>{AuditShot(format,screen,kind);if(tabs)AuditTabs(format,screen,kind);AuditDropdown(format,screen);}));
        }
        static List<ScrollView> TabStrips(VisualElement scope)=>scope.Query<ScrollView>(className:"tl-tabs").ToList().Where(Visible).ToList();
        static void AuditTabs(string format,string screen,string kind)
        {
            var scope=AuditScope();var strips=TabStrips(scope);if(strips.Count==0)return;
            var buttons=strips[0].Query<Button>().ToList();var inserts=new List<Action>();
            for(int i=0;i<buttons.Count;i++){int index=i;string label=buttons[i].text;if(string.IsNullOrWhiteSpace(label))continue;bool active=buttons[i].ClassListContains("active");if(active)continue;
                inserts.Add(()=>Safe("onglet "+label,()=>{var s=TabStrips(AuditScope());if(s.Count==0)return;var b=s[0].Query<Button>().ToList();if(index<b.Count)Submit(b[index]);}));
                inserts.Add(()=>Safe("mesurer "+screen+" > "+label,()=>AuditShot(format,screen+" > "+label,kind)));}
            // Retour au premier onglet pour ne pas fausser les scènes suivantes.
            inserts.Add(()=>Safe("onglet initial",()=>{var s=TabStrips(AuditScope());if(s.Count==0)return;var b=s[0].Query<Button>().ToList();var original=Array.FindIndex(buttons.ToArray(),x=>x.ClassListContains("active"));if(original>=0&&original<b.Count)Submit(b[original]);}));
            steps.InsertRange(stage+1,inserts);
        }
        // Ouvre la liste de choix du premier menu déroulant visible (avec le composant sombre du jeu) et la mesure.
        static void AuditDropdown(string format,string screen)
        {
            if(AuditScope().Q(className:"pick-backdrop")!=null)return;var f=AuditScope().Query<DropdownField>().ToList().FirstOrDefault(Visible);if(f==null)return;
            steps.InsertRange(stage+1,new Action[]{
                ()=>Safe("liste "+screen,()=>{var field=AuditScope().Query<DropdownField>().ToList().FirstOrDefault(Visible);if(field!=null)Call("OpenPickerSheet",field);}),
                ()=>Safe("mesurer liste "+screen,()=>AuditShot(format,screen+" > liste déroulante","modal")),
                ()=>Safe("fermer liste",()=>Call("ClosePickerSheet"))});
        }
        static VisualElement AuditScope(){var pick=Root.Q(className:"pick-backdrop");if(pick!=null&&Visible(pick))return pick;var modal=Root.Q(className:"modal-backdrop");return modal!=null&&Visible(modal)?modal:Root;}

        // ---- géométrie -------------------------------------------------------------------------------------------
        static Rect Inter(Rect a,Rect b){float x0=Mathf.Max(a.xMin,b.xMin),y0=Mathf.Max(a.yMin,b.yMin),x1=Mathf.Min(a.xMax,b.xMax),y1=Mathf.Min(a.yMax,b.yMax);return x1>x0&&y1>y0?Rect.MinMaxRect(x0,y0,x1,y1):Rect.zero;}
        static float Area(Rect r)=>Mathf.Max(0,r.width)*Mathf.Max(0,r.height);
        // Partie réellement visible : écran et fenêtres de défilement traversées.
        static Rect Clipped(VisualElement e)
        {
            var r=Inter(e.worldBound,Root.worldBound);
            for(var a=e.parent;a!=null&&r.width>0&&r.height>0;a=a.parent)if(a is ScrollView sv&&sv.contentViewport!=null&&sv.contentViewport!=e)r=Inter(r,sv.contentViewport.worldBound);
            return r;
        }
        static bool InHorizontalScroll(VisualElement e){for(var a=e.parent;a!=null;a=a.parent)if(a is ScrollView sv&&sv.mode==ScrollViewMode.Horizontal)return true;return false;}
        // Boîte réellement occupée par le texte (largeur et hauteur mesurées, alignement respecté) : évite les faux
        // chevauchements entre deux étiquettes dont seules les boîtes de mise en page se recouvrent.
        static Rect TextExtent(TextElement t,out bool truncated)
        {
            truncated=false;var wb=t.worldBound;var rs=t.resolvedStyle;
            float cx=wb.xMin+rs.paddingLeft+rs.borderLeftWidth,cy=wb.yMin+rs.paddingTop+rs.borderTopWidth;
            float cw=Mathf.Max(0,wb.width-rs.paddingLeft-rs.paddingRight-rs.borderLeftWidth-rs.borderRightWidth),ch=Mathf.Max(0,wb.height-rs.paddingTop-rs.paddingBottom-rs.borderTopWidth-rs.borderBottomWidth);
            Vector2 size;bool wraps=rs.whiteSpace==WhiteSpace.Normal;
            try{
                var natural=t.MeasureTextSize(t.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                if(wraps){size=cw>1?t.MeasureTextSize(t.text,cw,VisualElement.MeasureMode.Exactly,0,VisualElement.MeasureMode.Undefined):natural;// Un texte qui tient sur une ligne (à l'arrondi près) n'est pas tronqué : sinon « Aucun » ou « Match » sont comptés à tort.
                    truncated=size.y>ch+2f&&ch>1&&(natural.x>cw+1.5f||natural.y>ch+2f);size.x=Mathf.Min(natural.x,cw);}
                else{size=natural;truncated=natural.x>cw+1.5f&&cw>1;}
            }catch(Exception){size=new Vector2(cw,ch);}
            float w=Mathf.Min(size.x,cw),h=Mathf.Min(size.y,ch);var align=rs.unityTextAlign.ToString();
            float x=align.EndsWith("Left")?cx:align.EndsWith("Right")?cx+cw-w:cx+(cw-w)/2f,y=align.StartsWith("Upper")?cy:align.StartsWith("Lower")?cy+ch-h:cy+(ch-h)/2f;
            return new Rect(x,y,w,h);
        }
        static string ElementLabel(VisualElement e){var t=e as TextElement;string text=t!=null?t.text:"";text=(text??"").Replace("\n"," / ");if(text.Length>40)text=text.Substring(0,39)+"…";return string.IsNullOrEmpty(text)?"#"+e.name+"."+string.Join(".",e.GetClasses().Take(2)):"« "+text+" »";}

        // ---- chaînes en anglais ----------------------------------------------------------------------------------
        static HashSet<string> englishCountries;
        static readonly string[] EnglishWords={"Loading","Error","Cancel","Save","Back","Next","Close","Open","Search","Filter","Unknown","No data","Overview","Settings","Player","Players","Squad","Season","Transfer","Contract","Wage","Salary","Manager","Coach","Fixtures","Results","Standings","Rating","Age","Position","Value","Apply","Confirm","Reset","Loan","Free agent","Scout","Report","Details","Profile","Statistics","Attributes","Career","Injured","Suspended","Available","Training","Match day","Home","Away"};
        static readonly Regex EnglishFunction=new Regex(@"\b(the|and|of|with|for|from|your|you|is|are|not|has|have|will|can|this|that|to)\b",RegexOptions.Compiled);
        static readonly string[] FrenchSafeAnglicisms={"Match","Staff","Pressing","Scout","Football","Club","Data","Transfert","Coach","Open","Home","Training","Manager","Report","Scouts","Profile"};
        static void LoadEnglishCountries()
        {
            if(englishCountries!=null)return;englishCountries=new HashSet<string>(StringComparer.Ordinal);
            try{foreach(var type in typeof(Career).Assembly.GetTypes())foreach(var name in new[]{"NationFrench","NationFrenchMore"}){
                var f=type.GetField(name,BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);if(f==null)continue;
                if(f.GetValue(null) is Dictionary<string,string> d)foreach(var kv in d)if(kv.Key!=kv.Value&&kv.Key.Length>3)englishCountries.Add(kv.Key);}}
            catch(Exception){}
            foreach(var extra in new[]{"Morocco","Germany","Spain","England","Italy","Netherlands","Belgium","Switzerland","Austria","Sweden","Norway","Denmark","Scotland","Wales","Poland","Croatia","Serbia","Greece","Turkey","Romania","Hungary","Brazil","Argentina","Colombia","Chile","Peru","Mexico","Senegal","Algeria","Tunisia","Egypt","Cameroon","Ivory Coast","South Africa","Japan","South Korea","Saudi Arabia","Australia","China","New Zealand","United States","Ireland","Czech Republic","Slovakia","Slovenia","Finland","Iceland","Ukraine"})englishCountries.Add(extra);
        }
        static string EnglishIssue(string text)
        {
            if(string.IsNullOrWhiteSpace(text)||text.Length<3)return null;LoadEnglishCountries();
            foreach(var c in englishCountries)if(text.Contains(c)&&Regex.IsMatch(text,@"(?<![\p{L}])"+Regex.Escape(c)+@"(?![\p{L}])"))return c;
            var function=EnglishFunction.Match(text);if(function.Success&&text.Count(ch=>ch==' ')>=1&&!Regex.IsMatch(text,@"\b(le|la|les|de|du|des|un|une|et|à|en|pour|sur)\b"))return function.Value;
            foreach(var w in EnglishWords)if(text==w&&!FrenchSafeAnglicisms.Contains(w))return w;
            return null;
        }

        // ---- mesure d'un écran -----------------------------------------------------------------------------------
        static void AuditFlag(string format,string screen,string rule,string severity,string detail)=>auditFindings.Add(new AuditFinding{format=format,screen=screen,rule=rule,severity=severity,detail=detail});
        static string Slug(string s){var d=s.Normalize(NormalizationForm.FormD);var sb=new StringBuilder();foreach(var ch in d){var cat=CharUnicodeInfo.GetUnicodeCategory(ch);if(cat==UnicodeCategory.NonSpacingMark)continue;sb.Append(char.IsLetterOrDigit(ch)?char.ToLowerInvariant(ch):'-');}return Regex.Replace(sb.ToString(),"-+","-").Trim('-');}
        static void AuditShot(string format,string screen,string kind)
        {
            var c=CultureInfo.InvariantCulture;var root=Root;var scope=AuditScope();var screenRect=root.worldBound;float H=screenRect.height,W=screenRect.width;
            float dp=Document.panelSettings.scale/(DevicePixelsPerDp*AuditRenderScale);auditScreens.Add(format+"|"+screen);
            var texts=scope.Query<TextElement>().ToList().Where(t=>Visible(t)&&!string.IsNullOrWhiteSpace(t.text)).Select(t=>(t,r:Clipped(t))).Where(x=>x.r.width>2&&x.r.height>2).ToList();
            var extents=new List<(TextElement t,Rect box)>();int truncatedCount=0;var truncatedExamples=new List<string>();
            foreach(var x in texts){var box=TextExtent(x.t,out bool trunc);box=Inter(box,x.r);if(box.width>1&&box.height>1)extents.Add((x.t,box));
                if(trunc&&!InHorizontalScroll(x.t)){truncatedCount++;if(truncatedExamples.Count<6)truncatedExamples.Add(ElementLabel(x.t));}}
            int before=auditFindings.Count;
            // (i) et (ii) : part de la zone de contenu principale et de l'en-tête/chrome fixe.
            var scrolls=scope.Query<ScrollView>().ToList().Where(s=>Visible(s)&&s.mode!=ScrollViewMode.Horizontal&&!s.ClassListContains("tl-tabs")&&!s.ClassListContains("tl-nav-scroll")).Select(s=>(s,r:Inter(s.contentViewport!=null?s.contentViewport.worldBound:s.worldBound,screenRect))).Where(x=>x.r.height>2).ToList();
            float mainShare=-1,chrome=-1;string mainName="";bool overflow=false;
            if(scrolls.Count>0){var main=scrolls.OrderByDescending(x=>x.r.height*x.r.width).First();mainShare=main.r.height/H;chrome=1f-mainShare;mainName=main.s.name??string.Join(".",main.s.GetClasses().Take(2));
                overflow=main.s.contentContainer.layout.height>main.s.contentViewport.layout.height+2f;
                if(overflow){
                    if(chrome>AuditChromeAlert)AuditFlag(format,screen,"chrome",chrome>AuditChromeSevere?"grave":"majeur","en-tête et barres fixes = "+(chrome*100).ToString("0",c)+" % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)");
                    if(mainShare<AuditMainAlert)AuditFlag(format,screen,"contenu",mainShare<AuditMainSevere?"grave":"majeur","zone de contenu principale = "+(mainShare*100).ToString("0",c)+" % de la hauteur ("+(main.r.height*dp).ToString("0",c)+" dp ; alerte < 50 %, règle ≥ 55 %)");}
                foreach(var x in scrolls){bool scrolls2=x.s.contentContainer.layout.height>x.s.contentViewport.layout.height+2f;float share=x.r.height/H;
                    if(scrolls2&&share<AuditScrollAlert&&!(x.s==main.s))AuditFlag(format,screen,"defilant",share<AuditScrollSevere?"grave":"majeur","zone défilante « "+(x.s.name??string.Join(".",x.s.GetClasses().Take(2)))+" » de "+(x.r.height*dp).ToString("0",c)+" dp = "+(share*100).ToString("0",c)+" % de la hauteur (minimum 25 %)");}}
            // (iii) chevauchements de textes.
            var overlaps=new List<string>();
            for(int i=0;i<extents.Count;i++)for(int j=i+1;j<extents.Count;j++){var a=extents[i];var b=extents[j];if(a.t.Contains(b.t)||b.t.Contains(a.t))continue;
                var inter=Inter(a.box,b.box);if(inter.width<3||inter.height<3)continue;if(Area(inter)<.25f*Mathf.Min(Area(a.box),Area(b.box)))continue;
                overlaps.Add(ElementLabel(a.t)+" × "+ElementLabel(b.t));}
            if(overlaps.Count>0)AuditFlag(format,screen,"chevauchement",overlaps.Count>=5?"grave":"majeur",overlaps.Count+" paire(s) de textes qui se recouvrent, ex. "+string.Join(" ; ",overlaps.Take(3)));
            // (iv) textes tronqués.
            if(truncatedCount>0)AuditFlag(format,screen,"tronque",truncatedCount>=4?"majeur":"mineur",truncatedCount+" texte(s) tronqué(s) ou coupé(s), ex. "+string.Join(", ",truncatedExamples.Take(4)));
            // (v) cibles tactiles réelles.
            var targets=scope.Query<VisualElement>().ToList().Where(e=>(e is Button||e is Toggle||e is DropdownField)&&Visible(e)&&e.enabledInHierarchy).Select(e=>(e,r:Clipped(e))).Where(x=>x.r.width>2&&x.r.height>2&&Area(x.r)>=.5f*Area(x.e.worldBound)).ToList();
            var small=targets.Where(x=>x.e.worldBound.height*dp<MinTouchDp-.5f||x.e.worldBound.width*dp<MinTouchDp-.5f).ToList();
            if(small.Count>0)AuditFlag(format,screen,"tactile",small.Count>=6?"majeur":"mineur",small.Count+" cible(s) < "+MinTouchDp+" dp (réels), ex. "+string.Join(", ",small.Take(4).Select(x=>ElementLabel(x.e)+" "+(x.e.worldBound.width*dp).ToString("0",c)+"×"+(x.e.worldBound.height*dp).ToString("0",c))));
            // (vi) chaînes en anglais.
            var english=new List<string>();foreach(var x in texts){var issue=EnglishIssue(x.t.text);if(issue!=null&&english.Count<20)english.Add("« "+Short(x.t.text)+" » ("+issue+")");}
            if(english.Count>0)AuditFlag(format,screen,"anglais","majeur",english.Count+" chaîne(s) en anglais, ex. "+string.Join(" ; ",english.Take(4)));
            // (vii) éléments coupés par le bord d'un conteneur ou de l'écran.
            var cut=new List<string>();
            foreach(var x in extents){var t=x.t;if(InHorizontalScroll(t))continue;var r=x.box;var wb=t.worldBound;
                if(wb.xMax>W+2||wb.xMin<-2){if(Inter(wb,screenRect).width>0)cut.Add(ElementLabel(t)+" au bord de l'écran");continue;}
                VisualElement host=null;for(var a=t.parent;a!=null&&a!=root;a=a.parent){if(a is ScrollView)break;var bg=a.resolvedStyle.backgroundColor;if(bg.a>.2f&&a.worldBound.width>8){host=a;break;}}
                if(host!=null&&(r.xMax>host.worldBound.xMax+2||r.xMin<host.worldBound.xMin-2)&&!(t.Contains(host)))cut.Add(ElementLabel(t)+" déborde de son cadre");}
            foreach(var x in scope.Query<Image>().ToList().Where(Visible)){var wb=x.worldBound;if(wb.width>8&&(wb.xMax>W+2||wb.xMin<-2)&&Inter(wb,screenRect).width>0&&!InHorizontalScroll(x))cut.Add("image « "+(x.name??"")+" » coupée par l'écran");}
            if(cut.Count>0)AuditFlag(format,screen,"coupe",cut.Any(s=>s.Contains("écran"))?"grave":"majeur",cut.Count+" élément(s) coupé(s), ex. "+string.Join(" ; ",cut.Take(3)));
            // (viii) boutons flottants qui masquent du contenu.
            var masks=new List<string>();
            foreach(var b in scope.Query<Button>().ToList().Where(b=>Visible(b)&&b.resolvedStyle.position==Position.Absolute&&b.worldBound.width>8)){var br=Inter(b.worldBound,screenRect);
                foreach(var x in extents){if(b.Contains(x.t)||x.t.Contains(b))continue;var inter=Inter(br,x.box);if(inter.width>3&&inter.height>3&&Area(inter)>.2f*Area(x.box))masks.Add(ElementLabel(b)+" masque "+ElementLabel(x.t));}}
            if(masks.Count>0)AuditFlag(format,screen,"masque","grave",masks.Count+" bouton(s) flottant(s) masquent du contenu, ex. "+string.Join(" ; ",masks.Take(3)));
            // Adresses web, identifiants techniques et notes de source affichés dans le jeu (à déplacer vers Réglages > Sources).
            var technical=new List<string>();foreach(var x in texts){var tx=x.t.text;if(Regex.IsMatch(tx,@"https?://|www\.|%[0-9A-F]{2}|\.(json|csv|cs)\b|\(consulté|consulte \d{4}|wikidata|wikipedia\.org",RegexOptions.IgnoreCase)&&technical.Count<10)technical.Add("« "+Short(tx)+" »");}
            if(technical.Count>0)AuditFlag(format,screen,"technique","majeur",technical.Count+" texte(s) technique(s) (URL, source brute) visible(s), ex. "+string.Join(" ; ",technical.Take(2)));
            // Champs numériques bruts (à migrer vers le composant de saisie commun).
            int rawNumbers=scope.Query<VisualElement>().ToList().Count(e=>(e is IntegerField||e is LongField||e is FloatField||e is DoubleField)&&Visible(e));
            if(rawNumbers>0)AuditFlag(format,screen,"champnum","mineur",rawNumbers+" champ(s) numérique(s) brut(s) (saisie au clavier de chiffres sans format ni curseur)");
            // Menus natifs non remplacés (popup blanc du système) et défilements horizontaux involontaires.
            int natives=Root.panel.visualTree.Query(className:"unity-base-dropdown").ToList().Count(Visible);
            if(natives>0)AuditFlag(format,screen,"popup","grave","menu déroulant natif (blanc, libellés coupés) affiché : "+natives);
            var hscroll=scope.Query<ScrollView>().ToList().Where(sv=>Visible(sv)&&sv.mode!=ScrollViewMode.Horizontal&&!sv.ClassListContains("tl-tabs")&&sv.contentContainer.layout.width>sv.contentViewport.layout.width+3f).ToList();
            if(hscroll.Count>0)AuditFlag(format,screen,"defilementh",hscroll.Any(sv=>sv.ClassListContains("pick-list"))?"grave":"majeur","défilement horizontal involontaire dans : "+string.Join(", ",hscroll.Take(3).Select(sv=>sv.name??string.Join(".",sv.GetClasses().Take(2)))));
            // Onglets / puces coupés à droite sans indication : bandeau horizontal dont le dernier bouton dépasse la fenêtre.
            var tabCut=scope.Query<ScrollView>(className:"tl-tabs").ToList().Where(sv=>Visible(sv)&&sv.contentContainer.layout.width>sv.contentViewport.layout.width+3f).ToList();
            if(tabCut.Count>0)AuditFlag(format,screen,"onglets","mineur","bandeau d'onglets plus large que l'écran ("+tabCut.Count+") : dernier onglet coupé tant qu'on ne défile pas");
            // Titres en double (même texte affiché deux fois comme titre).
            var titles=texts.Where(x=>x.t.ClassListContains("kit-title-text")||x.t.ClassListContains("heading")||x.t.ClassListContains("section-title")).Select(x=>(x.t.text??"").Trim().ToLowerInvariant()).Where(s=>s.Length>2).GroupBy(s=>s).Where(g=>g.Count()>1).Select(g=>g.Key).ToList();
            if(titles.Count>0)AuditFlag(format,screen,"doublon","majeur","titre affiché en double : « "+titles[0]+" »");
            int g1=auditFindings.Skip(before).Count(f=>f.severity=="grave"),m1=auditFindings.Skip(before).Count(f=>f.severity=="majeur"),n1=auditFindings.Skip(before).Count(f=>f.severity=="mineur");
            string file=format+"--"+(++auditShotIndex).ToString("000")+"-"+Slug(screen)+".jpg";
            auditRows.Add("| "+format+" | "+screen+" | "+(chrome<0?"-":(chrome*100).ToString("0",c)+" %")+" | "+(mainShare<0?"-":(mainShare*100).ToString("0",c)+" %"+(overflow?"":" (tient)"))+" | "+g1+" / "+m1+" / "+n1+" | ![]("+file+") |");
            try{AuditJpg(Path.Combine(Output,file));}catch(Exception e){auditErrors.Add("capture "+screen+" : "+e.Message);}
        }
        // Vignette JPG à demi-résolution (lisible, légère : un film complet compte environ 150 images).
        static void AuditJpg(string path)
        {
            var half=RenderTexture.GetTemporary(target.width,target.height,0);Graphics.Blit(target,half);
            var previous=RenderTexture.active;RenderTexture.active=half;var image=new Texture2D(half.width,half.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,half.width,half.height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToJPG(72));
            UnityEngine.Object.Destroy(image);RenderTexture.active=previous;RenderTexture.ReleaseTemporary(half);
        }

        // ---- rapport et contrôle de non-régression ---------------------------------------------------------------
        static readonly string[] GateSeverities={"grave","majeur"};
        static string RepoFile(string relative)
        {
            var dir=new DirectoryInfo(Directory.GetCurrentDirectory());
            for(int i=0;i<6&&dir!=null;i++,dir=dir.Parent){var path=Path.Combine(dir.FullName,relative);if(File.Exists(path))return path;}
            return null;
        }
        // Retourne le message d'échec (null si le contrôle passe ou si aucune baseline n'est présente).
        static string AuditFinish()
        {
            var c=CultureInfo.InvariantCulture;var sb=new StringBuilder();
            var groups=auditFindings.Where(f=>GateSeverities.Contains(f.severity)).GroupBy(f=>f.format+"|"+f.screen+"|"+f.rule).ToDictionary(g=>g.Key,g=>g.Count());
            var baseline=new Dictionary<string,int>();var path=RepoFile(AuditBaselineFile);
            if(path!=null)foreach(var line in File.ReadAllLines(path)){var l=line.Trim();if(l.Length==0||l.StartsWith("#"))continue;var cut=l.LastIndexOf('|');if(cut<0)continue;if(int.TryParse(l.Substring(cut+1),out int n))baseline[l.Substring(0,cut)]=n;}
            var regressions=new List<string>();var stale=new List<string>();
            if(path!=null){
                foreach(var kv in groups){if(!baseline.TryGetValue(kv.Key,out int allowed))regressions.Add(kv.Key+" : "+kv.Value+" constat(s) hors baseline");else if(kv.Value>allowed)regressions.Add(kv.Key+" : "+kv.Value+" > "+allowed+" autorisé(s)");}
                foreach(var kv in baseline){var parts=kv.Key.Split('|');if(parts.Length<3||!auditFormatsRun.Contains(parts[0])||!auditScreens.Contains(parts[0]+"|"+parts[1]))continue;if(!groups.TryGetValue(kv.Key,out int now)||now<kv.Value)stale.Add(kv.Key+" : "+(now)+" < "+kv.Value+" (retirer ou baisser l'exception)");}}
            int grave=auditFindings.Count(f=>f.severity=="grave"),majeur=auditFindings.Count(f=>f.severity=="majeur"),mineur=auditFindings.Count(f=>f.severity=="mineur");
            sb.AppendLine("# Audit d'ergonomie Touchline, tailles réelles");sb.AppendLine();
            sb.AppendLine("Formats : "+string.Join(", ",SelectedFormats().Select(f=>f.label))+" · 1 unité d'interface = échelle ÷ "+DevicePixelsPerDp.ToString("0.000",c)+" dp · cible tactile minimale "+MinTouchDp+" dp.");
            sb.AppendLine("Écrans mesurés : "+auditScreens.Count+" · constats : **"+grave+" graves, "+majeur+" majeurs, "+mineur+" mineurs** · erreurs de parcours : "+auditErrors.Count+".");
            sb.AppendLine("Baseline : "+(path==null?"absente (aucun contrôle bloquant)":baseline.Count+" exception(s) dans "+AuditBaselineFile)+" · hors baseline : "+regressions.Count+" · exceptions obsolètes : "+stale.Count+".");sb.AppendLine();
            if(regressions.Count>0){sb.AppendLine("## Régressions (échec du contrôle)");foreach(var r in regressions)sb.AppendLine("- "+r);sb.AppendLine();}
            if(stale.Count>0){sb.AppendLine("## Exceptions obsolètes (à retirer de la baseline)");foreach(var r in stale)sb.AppendLine("- "+r);sb.AppendLine();}
            sb.AppendLine("## Constats par gravité");
            foreach(var sev in new[]{"grave","majeur","mineur"}){var list=auditFindings.Where(f=>f.severity==sev).OrderBy(f=>f.rule).ThenBy(f=>f.screen).ThenBy(f=>f.format).ToList();sb.AppendLine();sb.AppendLine("### "+sev+" ("+list.Count+")");
                foreach(var f in list)sb.AppendLine("- ["+f.format+"] "+f.screen+" · "+f.rule+" : "+f.detail);}
            sb.AppendLine();sb.AppendLine("## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)");
            sb.AppendLine();sb.AppendLine("| Format | Écran | Chrome | Contenu | G / M / m | Vignette |");sb.AppendLine("|---|---|---|---|---|---|");foreach(var row in auditRows)sb.AppendLine(row);
            if(auditErrors.Count>0){sb.AppendLine();sb.AppendLine("## Erreurs de parcours (écran non mesuré)");foreach(var e in auditErrors)sb.AppendLine("- "+e);}
            File.WriteAllText(Path.Combine(Output,"ui-audit-report.md"),sb.ToString());
            File.WriteAllText(Path.Combine(Output,"ui-audit-findings.tsv"),string.Join("\n",auditFindings.Select(f=>f.format+"\t"+f.screen+"\t"+f.rule+"\t"+f.severity+"\t"+f.detail.Replace('\t',' '))));
            File.WriteAllText(Path.Combine(Output,"ui-audit-baseline-candidate.txt"),"# Candidat de baseline : format|écran|règle|nombre de constats graves ou majeurs. Copier dans "+AuditBaselineFile+".\n"+string.Join("\n",groups.OrderBy(k=>k.Key,StringComparer.Ordinal).Select(kv=>kv.Key+"|"+kv.Value))+"\n");
            if(regressions.Count>0||stale.Count>0)return "audit d'ergonomie : "+regressions.Count+" régression(s), "+stale.Count+" exception(s) obsolète(s) (voir ui-audit-report.md)";
            return null;
        }
    }
}
