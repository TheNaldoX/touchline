using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // Captures d'écran de l'interface aux deux résolutions du Galaxy Z Fold, rendues
    // par Unity dans GitHub Actions (branche film/ui…, voir match-film.yml).
    // Lance le jeu en mode Play avec une carrière de test, parcourt les écrans
    // fréquents (bureau, effectif, tactique, menus, match, banc, régie) et écrit
    // dans build/film/<nom>/ : <écran>.png et audit.txt (cibles tactiles et tailles
    // de texte converties en dp, éléments qui débordent de l'écran).
    [InitializeOnLoad] public static partial class CiUiScreens
    {
        const string Flag="CiUiScreens",OutputKey="CiUiScreensOutput";
        // Densité Android du Fold (≈ 420 dpi) : pixels physiques par dp, pour les deux écrans.
        const float DevicePixelsPerDp=2.625f;
        // Cible tactile minimale recommandée par Android (dp) et texte minimal lisible (sp).
        const float MinTouchDp=48,MinTextSp=12;
        // Attente entre deux étapes : images rendues et durée réelle (secondes), le temps que
        // la mise en page et les petites transitions d'entrée se terminent.
        const int StepFrames=12;const float StepSeconds=.6f,BootTimeoutSeconds=180,RunTimeoutSeconds=3300;
        static readonly (string tag,int width,int height)[] Screens={("plie",1080,2520),("deplie",2184,1968)};
        static int stage=-1,frames,failures;static float stepAt,startedAt=-1;static RenderTexture target;static List<Action> steps;
        static readonly StringBuilder audit=new StringBuilder(),log=new StringBuilder();
        static CiUiScreens(){EditorApplication.update+=Tick;}

        public static void Run()
        {
            string name=Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith("-touchlineFilm="))?.Substring("-touchlineFilm=".Length)??"ui";
            if(!System.Text.RegularExpressions.Regex.IsMatch(name,"^[a-zA-Z0-9.-]+$"))throw new Exception("Nom invalide");
            var output=Path.GetFullPath(Path.Combine("build","film",name));if(Directory.Exists(output))Directory.Delete(output,true);Directory.CreateDirectory(output);
            ProjectBuilder.Configure();
            PlayerPrefs.SetInt("interface-size",1);PlayerPrefs.SetInt("reduce-motion",1); // captures sans transition à mi-course
            SessionState.SetString(OutputKey,output);SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
        }

        static string Output=>SessionState.GetString(OutputKey,"build/film/ui");
        // Focused PR validation still renders at native Fold resolution. Three frames
        // allow layout/repaint to settle without twelve expensive software-rendered frames.
        static bool FocusedTactics=>Path.GetFileName(Output).StartsWith("ui-tactical-focus-",StringComparison.Ordinal);
        static bool FocusedRecruitment=>Path.GetFileName(Output).StartsWith("ui-recruitment-focus-",StringComparison.Ordinal);
        static bool FocusedLoan=>Path.GetFileName(Output).StartsWith("ui-loan-focus-",StringComparison.Ordinal);
        static bool FocusedNegotiation=>Path.GetFileName(Output).StartsWith("ui-negotiation-focus-",StringComparison.Ordinal);
        static bool FocusedBoard=>Path.GetFileName(Output).StartsWith("ui-board-focus-",StringComparison.Ordinal);
        static bool FocusedDepth=>Path.GetFileName(Output).StartsWith("ui-recruitment-depth",StringComparison.Ordinal);
        static bool FocusedCareer=>Path.GetFileName(Output).StartsWith("ui-career-review-",StringComparison.Ordinal);
        static bool FocusedCell=>Path.GetFileName(Output).StartsWith("ui-recruitment-cell-",StringComparison.Ordinal);
        static bool FocusedImmersionFilm=>Path.GetFileName(Output).StartsWith("ui-imm",StringComparison.Ordinal);
        static bool FocusedCups=>Path.GetFileName(Output).StartsWith("ui-coupes",StringComparison.Ordinal);
        static bool FocusedCine=>Path.GetFileName(Output).StartsWith("ui-cine",StringComparison.Ordinal);
        static bool FocusedMatchBugs=>Path.GetFileName(Output).StartsWith("ui-matchbugs",StringComparison.Ordinal);
        static bool FocusedTv=>Path.GetFileName(Output).StartsWith("ui-tv",StringComparison.Ordinal);
        static bool FocusedFold=>Path.GetFileName(Output).StartsWith("ui-fiche",StringComparison.Ordinal)||Path.GetFileName(Output).StartsWith("ui-compo",StringComparison.Ordinal);
        static bool FocusedImmersion=>Path.GetFileName(Output).StartsWith("ui-immersion-focus-",StringComparison.Ordinal);
        const int FocusedStepFrames=3;
        static TouchlineApp App=>TouchlineApp.Instance;
        static UIDocument Document=>App.GetComponent<UIDocument>();
        static VisualElement Root=>Document.rootVisualElement;
        static object Call(string method,params object[] args)
        {
            var m=typeof(TouchlineApp).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,args.Select(a=>a.GetType()).ToArray(),null);
            if(m==null)throw new Exception("Méthode absente : "+method);return m.Invoke(App,args);
        }
        static void SetField(string field,object value){var f=typeof(TouchlineApp).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic);if(f==null)throw new Exception("Champ absent : "+field);f.SetValue(App,value);}
        static void TryClick(string name){if(Root.Query<Button>().ToList().Any(b=>b.name==name))Click(name);else audit.AppendLine("(absent) "+name);}
        static void Click(string nameOrText)
        {
            var button=Root.Query<Button>().ToList().FirstOrDefault(b=>b.name==nameOrText)??Root.Query<Button>().ToList().FirstOrDefault(b=>b.text==nameOrText);
            if(button==null)throw new Exception("Bouton absent : "+nameOrText);using(var e=NavigationSubmitEvent.GetPooled()){e.target=button;button.SendEvent(e);}
        }
        static void Resize(int width,int height)
        {
            var old=target;target=new RenderTexture(width,height,24);target.Create();Document.panelSettings.targetTexture=target;
            if(old!=null){old.Release();UnityEngine.Object.Destroy(old);}
        }
        static MatchArena Arena=>UnityEngine.Object.FindFirstObjectByType<MatchArena>();

        static List<Action> BuildSteps()
        {
            if(IsAudit)return BuildAuditSteps();
            if(FocusedImmersionFilm)return BuildImmersionFilmSteps();
            if(Path.GetFileName(Output).StartsWith("ui-transferlist",StringComparison.Ordinal))return BuildTransferListSteps();
            if(FocusedTv)return BuildTvIntroSteps();
            if(FocusedCine)return BuildCinematicSteps();
            if(FocusedMatchBugs)return BuildMatchBugsSteps();
            if(Path.GetFileName(Output).StartsWith("ui-existing-youth-",StringComparison.Ordinal))return BuildExistingYouthSteps();
            if(Path.GetFileName(Output).StartsWith("ui-transfer-form-",StringComparison.Ordinal))return BuildTransferFormSteps();
            if(Path.GetFileName(Output).StartsWith("ui-free-kick-wait-",StringComparison.Ordinal))return BuildFreeKickWaitSteps();
            if(Path.GetFileName(Output).StartsWith("ui-button-motion-",StringComparison.Ordinal))return BuildButtonMotionSteps();
            if(Path.GetFileName(Output).StartsWith("ui-sale-negotiation-",StringComparison.Ordinal))return BuildSaleNegotiationSteps();
            if(Path.GetFileName(Output).StartsWith("ui-discussion-preview-",StringComparison.Ordinal))return BuildDiscussionPreviewSteps();
            if(Path.GetFileName(Output).StartsWith("ui-agent-role-",StringComparison.Ordinal)||Path.GetFileName(Output).StartsWith("ui-transfer-cost-",StringComparison.Ordinal))return BuildAgentRoleSteps();
            if(Path.GetFileName(Output).StartsWith("ui-finance-preview-",StringComparison.Ordinal))return BuildFinancePreviewSteps();
            if(Path.GetFileName(Output).StartsWith("ui-loan-save-",StringComparison.Ordinal))return BuildLoanSaveSteps();
            if(Path.GetFileName(Output).StartsWith("ui-departure-followup-",StringComparison.Ordinal))return BuildDepartureFollowupSteps();
            if(Path.GetFileName(Output).StartsWith("ui-chance-review-",StringComparison.Ordinal))return BuildChanceReviewSteps();
            if(Path.GetFileName(Output).StartsWith("ui-scroll-memory-",StringComparison.Ordinal))return BuildScrollMemorySteps();
            if(Path.GetFileName(Output).StartsWith("ui-refonte-lotI",StringComparison.Ordinal))return BuildNationalLotSteps();
            if(Path.GetFileName(Output).StartsWith("ui-refonte-lotG",StringComparison.Ordinal))return BuildFormationSteps();
            if(Path.GetFileName(Output).StartsWith("ui-scroll-refonte",StringComparison.Ordinal))return BuildScrollKeeperSteps();
            if(Path.GetFileName(Output).StartsWith("ui-refonte-lotF",StringComparison.Ordinal))return BuildLockerSteps();
            if(Path.GetFileName(Output).StartsWith("ui-refonte-lotH",StringComparison.Ordinal))return BuildDataLotSteps();
            if(Path.GetFileName(Output).StartsWith("ui-refonte-lotJ",StringComparison.Ordinal))return BuildCareerLotSteps();
            if(Path.GetFileName(Output).StartsWith("ui-refonte-effectif",StringComparison.Ordinal))return BuildEffectifSteps();
            if(Path.GetFileName(Output).StartsWith("ui-refonte",StringComparison.Ordinal))return BuildRefonteSteps();
            if(Path.GetFileName(Output).StartsWith("ui-mercato",StringComparison.Ordinal))return BuildMercatoSteps();
            if(Path.GetFileName(Output).StartsWith("ui-messages",StringComparison.Ordinal))return BuildMessagesSteps();
            if(Path.GetFileName(Output).StartsWith("ui-journee",StringComparison.Ordinal))return BuildMatchDaySteps();
            if(Path.GetFileName(Output).StartsWith("ui-lotE",StringComparison.Ordinal))return BuildFinanceDirectionSteps();
            if(Path.GetFileName(Output).StartsWith("ui-recruitment-cache-",StringComparison.Ordinal))return BuildRecruitmentCacheSteps();
            if(Path.GetFileName(Output).StartsWith("ui-scout-snapshot-",StringComparison.Ordinal))return BuildScoutSnapshotSteps();
            if(Path.GetFileName(Output).StartsWith("ui-dashboard-results-",StringComparison.Ordinal))return BuildDashboardResultsSteps();
            if(Path.GetFileName(Output).StartsWith("ui-ergo-pages",StringComparison.Ordinal))return BuildErgoPagesSteps();
            if(Path.GetFileName(Output).StartsWith("ui-photos",StringComparison.Ordinal))return BuildPhotoSteps();
            if(Path.GetFileName(Output).StartsWith("ui-management-depth",StringComparison.Ordinal))return BuildManagementDepthSteps();
            if(Path.GetFileName(Output).StartsWith("ui-match-life",StringComparison.Ordinal))return BuildMatchLifeSteps();
            if(Path.GetFileName(Output).StartsWith("ui-national",StringComparison.Ordinal))return BuildNationalSteps();
            if(Path.GetFileName(Output).StartsWith("ui-press-interview-",StringComparison.Ordinal))return BuildPressInterviewSteps();
            if(Path.GetFileName(Output).StartsWith("ui-tactics-redesign",StringComparison.Ordinal))return BuildTacticsRedesignSteps();
            if(Path.GetFileName(Output).StartsWith("ui-match-story",StringComparison.Ordinal))return BuildMatchStorySteps();
            if(Path.GetFileName(Output).StartsWith("ui-donnees",StringComparison.Ordinal))return BuildDataCenterSteps();
            if(Path.GetFileName(Output).StartsWith("ui-saisie",StringComparison.Ordinal))return BuildNumberEntrySteps();
            if(Path.GetFileName(Output).StartsWith("ui-fiche",StringComparison.Ordinal))return BuildFicheSteps();
            if(Path.GetFileName(Output).StartsWith("ui-compo",StringComparison.Ordinal))return BuildCompositionSteps();
            if(Path.GetFileName(Output).StartsWith("ui-ux",StringComparison.Ordinal))return BuildUxSteps();
            if(FocusedImmersion)return BuildFocusedImmersionSteps();
            if(FocusedCareer)return BuildCareerReviewSteps();
            if(FocusedCell)return BuildFocusedCellSteps();
            if(FocusedCups)return BuildCupsSteps();
            if(FocusedBoard)return BuildFocusedBoardSteps();
            if(FocusedTactics)return BuildFocusedTacticSteps();
            if(FocusedRecruitment)return BuildFocusedRecruitmentSteps();
            if(FocusedLoan)return BuildFocusedLoanSteps();
            if(FocusedNegotiation)return BuildFocusedNegotiationSteps();
            if(FocusedDepth)return BuildFocusedDepthSteps();
            var list=new List<Action>();
            list.Add(()=>{App.Career.EnsureWorld(App.Database);});
            foreach(var s in Screens){
                var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Club");});
                list.Add(()=>{Capture(screen.tag+"-bureau");Call("Navigate","Effectif");});
                list.Add(()=>{Capture(screen.tag+"-effectif");SetField("tacticalTab","Composition");Call("Navigate","Tactique");});
                list.Add(()=>{Capture(screen.tag+"-tactique");Click("Avec ballon");});
                list.Add(()=>{Capture(screen.tag+"-tactique-avec-ballon");Click("Rôles");});
                list.Add(()=>{Capture(screen.tag+"-tactique-roles");Click("Coups arrêtés");});
                list.Add(()=>{Capture(screen.tag+"-tactique-cpa");Click("Plans");});
                list.Add(()=>{Capture(screen.tag+"-tactique-plans");Call("TrainingSheet");});
                list.Add(()=>{Capture(screen.tag+"-entrainement");Call("CloseModal");SetField("tacticalTab","Composition");Call("Navigate","Calendrier");});
                list.Add(()=>{Capture(screen.tag+"-calendrier");Call("Navigate","Messages");});
                list.Add(()=>{Capture(screen.tag+"-messages");Call("ClubDirectory");});
                list.Add(()=>{Capture(screen.tag+"-plus");Call("CloseModal");Call("ReturnToLaunchMenu");});
                list.Add(()=>{Capture(screen.tag+"-accueil");Call("ResumeLaunchSession");});
            }
            // Jour de match : lobby, présentation, puis la rencontre elle-même.
            var first=Screens[0];
            list.Add(()=>{Resize(first.width,first.height);Call("Navigate","Club");});
            // « Jusqu’au match » s’il existe (une touche), sinon saut direct au jour du match.
            list.Add(()=>{if(Root.Q<Button>("manager-advance-to-match")!=null){audit.AppendLine("Jusqu’au match : "+(App.Career.life.nextFixture-App.Career.life.day)+" jour(s) en une touche");Click("manager-advance-to-match");}else{App.Career.life.day=App.Career.life.nextFixture;Call("Navigate","Club");}});
            list.Add(()=>{Capture(first.tag+"-jour-de-match");if(App.Career.life.day<App.Career.life.nextFixture){audit.AppendLine("Arrêt avant le match (décision à prendre) au jour "+App.Career.life.day);App.Career.life.day=App.Career.life.nextFixture;}Call("Navigate","Match");});
            list.Add(()=>{Capture(first.tag+"-avant-match");Click("Entrer sur le terrain");});
            list.Add(()=>{Capture(first.tag+"-presentation");if(Root.Q<Button>("prematch-kickoff")!=null)Click("prematch-kickoff");App.Career.SaveTacticPlan(1,"Tout pour l'attaque");});
            foreach(var s in Screens){
                var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Match");});
                list.Add(()=>{var arena=Arena;if(arena!=null)arena.Paused=true;});
                list.Add(()=>{Capture(screen.tag+"-match-pause");var arena=Arena;if(arena!=null)arena.Paused=false;});
                list.Add(()=>{Click("match-instructions-open");});
                list.Add(()=>{Capture(screen.tag+"-consignes-rapides");bool paused=Arena.Paused;float speed=Arena.Speed;Click("quick-tactic-Pressing-2");if(App.Career.tactic.pressing!=.8f||App.Career.match.homeTactic.pressing!=.8f||Arena.Paused!=paused||Arena.Speed!=speed||Root.Q("match-instructions")!=null)throw new Exception("Consigne en deux touches : application/retour/pause incorrects");audit.AppendLine("Pressing intense en deux touches : tactique liée, retour au direct, pause et vitesse préservées.");});
                for(int i=0;i<4;i++)list.Add(()=>{}); // quelques secondes de jeu
                list.Add(()=>{Capture(screen.tag+"-match-direct");if(Root.Q<Button>("match-mentality-2")!=null){Click("match-mentality-2");audit.AppendLine("Mentalité offensive en une touche : "+App.Career.tactic.mentality.ToString(CultureInfo.InvariantCulture)+" · pause "+(Arena!=null&&Arena.Paused));}Call("MatchBench");});
                list.Add(()=>{Capture(screen.tag+"-banc");Call("CloseModal");Call("MatchOptions");});
                list.Add(()=>{Capture(screen.tag+"-regie");Call("CloseModal");SetField("tacticalTab","Composition");Call("Navigate","Tactique");});
                list.Add(()=>{Capture(screen.tag+"-match-tactique");Click("Avec ballon");});
                list.Add(()=>{Capture(screen.tag+"-match-consignes");SetField("tacticalTab","Composition");Call("Navigate","Match");});
            }
            return list;
        }

        // Saisie de nombres : Fold déplié réel (2448x1848), plié et paysage téléphone. Saisie directe, − / + et valeur invalide vérifiés.
        static List<Action> BuildNumberEntrySteps()
        {
            var list=new List<Action>();string player=null,own=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);player=App.Database.players.First(p=>p.team!=c.club&&p.team!="free"&&p.team!="retired"&&p.age>=24&&!c.HasActiveLoan(p.id)&&App.Database.clubs.Any(t=>t.id==p.team)).id;own=App.Database.Squad(c.club)[0].id;});
            foreach(var s in new[]{("deplie",2448,1848),("plie",1080,2520),("paysage",2520,1080)}){var screen=s;
                list.Add(()=>{Resize(screen.Item2,screen.Item3);SetField("financeTab","Partenaires");Call("Navigate","Finances");});
                list.Add(()=>ScrollIntoView(Root.Query<NumberField>().ToList().FirstOrDefault(f=>(f.name??"").StartsWith("sponsor-amount-",StringComparison.Ordinal))));
                list.Add(()=>{Capture(screen.Item1+"-partenaires-montant");var f=Root.Query<NumberField>().ToList().FirstOrDefault(x=>(x.name??"").StartsWith("sponsor-amount-",StringComparison.Ordinal));
                    if(f==null){audit.AppendLine("(aucune offre de sponsor à l'écran)");return;}CheckNumberEntry(f);ScrollIntoView(Root.Query<NumberField>().ToList().FirstOrDefault(x=>(x.name??"").StartsWith("sponsor-bonus-survival-",StringComparison.Ordinal)));});
                list.Add(()=>{Capture(screen.Item1+"-partenaires-primes");Call("TransferDialog",player);});
                list.Add(()=>{Capture(screen.Item1+"-transfert-haut");ScrollIntoView(Root.Q("negotiation-monthly-wage"));});
                list.Add(()=>{Capture(screen.Item1+"-transfert-salaire");ScrollIntoView(Root.Q("negotiation-years"));});
                list.Add(()=>{Capture(screen.Item1+"-transfert-duree");typeof(NumberField).GetMethod("BeginEdit",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(Root.Q<NumberField>("negotiation-monthly-wage"),null);ScrollIntoView(Root.Q("negotiation-monthly-wage"));});
                list.Add(()=>{Capture(screen.Item1+"-transfert-saisie");Call("CloseModal");Call("ContractDepthDialog",own);});
                list.Add(()=>{Capture(screen.Item1+"-contrat-haut");ScrollIntoView(Root.Q("contract-release"));});
                list.Add(()=>{Capture(screen.Item1+"-contrat-clauses");Call("CloseModal");SetField("financeTab","Billetterie");Call("Navigate","Finances");});
                list.Add(()=>ScrollIntoView(Root.Q("finance-ticket-price")));
                list.Add(()=>{Capture(screen.Item1+"-billetterie");SetField("recruitmentTab","Marché");Call("Navigate","Recrutement");Call("RecruitmentFilterSheet");});
                list.Add(()=>{Capture(screen.Item1+"-recrutement-filtres");Call("CloseModal");SetField("tacticalTab","Composition");Call("Navigate","Tactique");});
                list.Add(()=>Capture(screen.Item1+"-tactique-mentalite"));
            }
            audit.AppendLine("Saisie de nombres : raccourci « 1,2m », valeur invalide refusée et pas − / + vérifiés aux trois formats.");return list;
        }
        static void ScrollIntoView(VisualElement e){if(e==null){audit.AppendLine("(élément absent)");return;}e.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(e);}
        static void CheckNumberEntry(NumberField f)
        {
            const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
            void Type(string text){typeof(NumberField).GetMethod("BeginEdit",hidden).Invoke(f,null);f.Q<TextField>(className:"tl-num-input").value=text;typeof(NumberField).GetMethod("CommitEdit",hidden).Invoke(f,null);}
            long start=f.value;
            Type("abc");if(f.value!=start||string.IsNullOrEmpty(f.Message.text))throw new Exception("Saisie invalide non refusée");
            Type("1,2m");if(f.value!=1200000&&f.Spec.InRange(1200000))throw new Exception("Raccourci 1,2m mal lu : "+f.value);
            long typed=f.value;typeof(NumberField).GetMethod("StepOnce",hidden).Invoke(f,new object[]{true,1});
            if(typed<f.Spec.max&&f.value<=typed)throw new Exception("Le bouton + n'augmente pas");
            f.value=start;
        }

        static List<Action> BuildFinancePreviewSteps()
        {
            var list=new List<Action>();list.Add(()=>App.Career.EnsureWorld(App.Database));
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);SetField("financeTab","Budget");Call("Navigate","Finances");});
                list.Add(()=>{Capture(screen.tag+"-budget");Click("finance-tab-Billetterie");});
                list.Add(()=>{App.Career.world.ticket=20;App.Career.world.supporterTrust=70;App.Career.world.lastTicketDay=App.Career.life.day-7;Call("Build");});
                list.Add(()=>{Root.Q<NumberField>("finance-ticket-price").value=30;if(App.Career.world.ticket!=20)throw new Exception("Preview changed ticket price before confirmation");if(!Root.Q<Button>("finance-ticket-apply").enabledInHierarchy)throw new Exception("Valid ticket change disabled");});
                list.Add(()=>{Capture(screen.tag+"-billetterie-apercu");Click("finance-ticket-apply");});
                list.Add(()=>{if(App.Career.world.ticket!=30||App.Career.world.supporterTrust!=65)throw new Exception("Ticket change not applied as previewed");Root.Q<NumberField>("finance-ticket-price").value=35;if(Root.Q<Button>("finance-ticket-apply").enabledInHierarchy)throw new Exception("Weekly ticket limit ignored");Capture(screen.tag+"-billetterie-delai");Click("finance-tab-Partenaires");});
                list.Add(()=>{Capture(screen.tag+"-partenaires");Click("finance-tab-Comptabilité");});
                list.Add(()=>{Capture(screen.tag+"-comptabilite");App.Career.life.revenue=1000000;Call("Navigate","Club");});
                list.Add(()=>{Click("manager-decision-payroll");if(Root.Q("finance-budget-explanation")==null)throw new Exception("Payroll alert did not open the Budget tab");});
            }
            audit.AppendLine("Finances : quatre onglets, aperçu sans mutation, confirmation et délai hebdomadaire vérifiés aux deux formats.");return list;
        }
        static List<Action> BuildLoanSaveSteps()
        {
            var list=new List<Action>();string id=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);id=App.Database.players.First(x=>x.team!=c.club&&x.team!="free"&&x.team!="retired"&&x.age>=18).id;c.Contract(App.Database,id).parent="";});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Recrutement");Call("TransferDialog",id);var loan=Root.Q<Toggle>("negotiation-loan");if(loan==null||!loan.enabledInHierarchy)throw new Exception("Empty lending club disables loan negotiation");loan.value=true;Root.Q("transfer-negotiation-form").Q<ScrollView>().ScrollTo(loan);});
                list.Add(()=>Root.Q("transfer-negotiation-form").Q<ScrollView>().ScrollTo(Root.Q<Toggle>("negotiation-loan")));
                list.Add(()=>{Capture(screen.tag+"-pret-apres-sauvegarde");Call("CloseModal");});
            }
            audit.AppendLine("Champ prêteur vide comme après désérialisation : option prêt activable aux deux formats ; vraie restauration vérifiée par CoreTests.");return list;
        }

        static List<Action> BuildDepartureFollowupSteps()
        {
            var list=new List<Action>();string id=null;int message=0;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);var p=App.Database.Squad(c.club).First(x=>x.position!="GB"&&x.unavailableDays<=0&&c.Available(x.id));id=p.id;c.life.day+=28;var contract=c.Contract(App.Database,id);contract.role="starter";contract.playingTime=new PlayingTimeUsage{club=c.club};for(int i=0;i<6;i++)contract.playingTime.Add(false,0);c.Person(id).morale=30;c.Person(id).trust=30;c.departureRequests.Add(new DepartureRequest{club=c.club,player=id,status="refused",answered=c.life.day-28,since=c.life.day-28});c.ReviewDepartureRequests(App.Database);var mail=c.life.messages.Last(x=>x.subject=="Ma situation n’a pas changé");message=mail.id;if(!c.MessageNeedsDecision(mail))throw new Exception("Followup is not actionable");});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Messages");Call("OpenMessage",message);});
                list.Add(()=>{Capture(screen.tag+"-relance");Call("Conversation",id);});
                list.Add(()=>{if(Root.Q<Button>("departure-refuse")==null||Root.Q<Button>("departure-allow")==null)throw new Exception("Followup lost departure choices");Capture(screen.tag+"-discussion");Call("CloseModal");});
            }
            audit.AppendLine("Relance contextuelle synthétique : notification actionnable et accès aux décisions de départ, deux formats ; aucune vente ni sauvegarde personnelle.");return list;
        }

        static List<Action> BuildExistingYouthSteps()
        {
            var steps=new List<Action>();string player=null;int count=0;
            steps.Add(()=>{
                string club=Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith("-touchlineYouthClub="))?.Split('=')[1]??"176";
                var db=TouchlineCatalogue.Load();var career=new Career{club=club,youthGenerationFromYear=2027};career.lineup=Career.Select(db,career.club,career.tactic);var initial=new HashSet<string>(db.players.Select(p=>p.id));
                career.EnsureWorld(db); // The normal start also imports referenced real free agents.
                var paths=career.AcademyPaths(db).ToArray();count=paths.Length;
                if(count==0||paths.Any(p=>!initial.Contains(p.player)||(p.group!="senior"&&!(p.group=="academy"&&db.Find(p.player).team=="academy-"+career.club))))throw new Exception("Real youth missing or fabricated");
                int expected=club=="176"?12:club=="165"?10:db.players.Count(p=>p.team=="academy-"+club);
                if(paths.Count(p=>db.Find(p.player).team=="academy-"+club)!=expected)throw new Exception("Verified academy supplement missing");
                player=paths.First(p=>p.group=="academy").player;
                typeof(TouchlineApp).GetProperty("Database").SetValue(App,db);typeof(TouchlineApp).GetProperty("Career").SetValue(App,career);
                audit.AppendLine("Real catalogue youth: "+string.Join(", ",paths.Select(p=>db.Find(p.player).name))+"; no generated youth.");
            });
            foreach(var screen in Screens){
                steps.Add(()=>{Resize(screen.width,screen.height);SetField("academyTab","Joueurs");Call("Navigate","Formation");});
                steps.Add(()=>{if(Root.Q<ListView>("academy-players")?.itemsSource.Count!=count)throw new Exception("Youth rows missing");Capture(screen.tag+"-real-youth");Call("AcademyPlayerPlan",player);});
                steps.Add(()=>{if(Root.Q("academy-plan")==null)throw new Exception("Professional pathway inaccessible");Capture(screen.tag+"-real-youth-plan");Call("CloseModal");});
            }
            return steps;
        }
        static List<Action> BuildTransferFormSteps()
        {
            var list=new List<Action>();string player=null;long cash=0;int offers=0;
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);player=App.Database.players.First(p=>p.team!=c.club&&p.team!="free"&&p.age>=24&&!c.HasActiveLoan(p.id)&&App.Database.clubs.Any(t=>t.id==p.team)).id;cash=c.life.cash;offers=c.world.offers.Count;Resize(screen.width,screen.height);Call("TransferDialog",player);});
                list.Add(()=>{var button=Root.Q<Button>("negotiation-send");if(button.GetFirstAncestorOfType<ScrollView>()!=null||!Root.worldBound.Contains(button.worldBound.center))throw new Exception("Submit must remain outside scrolling content and visible");if(Root.Q<Foldout>("negotiation-extra-clauses").value||Root.Q("negotiation-loan-terms").resolvedStyle.display!=DisplayStyle.None)throw new Exception("Unused terms clutter initial form");Capture(screen.tag+"-transfert-principal");Root.Q<NumberField>("negotiation-monthly-wage").value=10000;Root.Q<NumberField>("negotiation-bonus").value=321;Root.Q<Toggle>("negotiation-loan").value=true;});
                list.Add(()=>{if(Root.Q("negotiation-loan-terms").resolvedStyle.display==DisplayStyle.None)throw new Exception("Loan conditions hidden in loan mode");Root.Q("negotiation-loan-terms").GetFirstAncestorOfType<ScrollView>().ScrollTo(Root.Q("negotiation-loan-terms"));});
                list.Add(()=>{Capture(screen.tag+"-pret-conditions");Root.Q<Toggle>("negotiation-loan").value=false;if(Root.Q<NumberField>("negotiation-monthly-wage").value!=10000||Root.Q<NumberField>("negotiation-bonus").value!=321||!Root.Q<Foldout>("negotiation-extra-clauses").value)throw new Exception("Permanent draft not restored with active clauses visible");if(App.Career.life.cash!=cash||App.Career.world.offers.Count!=offers)throw new Exception("Browsing submitted an offer");Call("CloseModal");});
            }
            audit.AppendLine("Bouton hors défilement, conditions pertinentes seulement, brouillon salaire10000 et prime321 conservé achat/prêt/achat, aucune offre envoyée.");return list;
        }
        static List<Action> BuildFreeKickWaitSteps()
        {
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);var opponent=App.Database.clubs.First(x=>x.playable&&x.id!=c.club).id;var sim=MatchSimulation.Create(App.Database,c,opponent,731,2700);c.match=sim.State;c.ApplyMatchContext(sim);Call("CreateArena",sim);});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Match");Arena.Paused=true;Arena.Broadcast.SetMode(MatchViewingMode.Highlights);var m=Arena.Simulation.State;m.clock+=30;m.phase="free-kick";m.restart=.2f;m.restartSide=0;m.restartTaker=null;m.restartWall.Clear();m.ball=new BallState{position=new Point(30,0),side=0};Arena.Broadcast.Refresh();});
                list.Add(()=>{if(!Arena.QuietPresentation)throw new Exception("Preparation should be in statistical view");Capture(screen.tag+"-preparation-coup-franc");});
            }
            audit.AppendLine("État synthétique : coup franc, tireur pas encore désigné, compteur0,2s ; préparation expliquée dans la vue statistique. Simulation en pause pour capture.");return list;
        }
        static List<Action> BuildButtonMotionSteps()
        {
            var list=new List<Action>();int clicks=0;Button button=null;VisualElement panel=null;Vector2 point=default;Rect pressed=default,released=default;
            list.Add(()=>{PlayerPrefs.SetInt("reduce-motion",0);Resize(1080,2520);Call("Navigate","Club");panel=(VisualElement)Call("Modal","Appui pendant l’ouverture");button=new Button(()=>clicks++){text="Action unique",name="entry-test-button"};panel.Add(button);});
            list.Add(()=>{Call("AnimateEntry",panel,true);panel.schedule.Execute(()=>{
                pressed=button.worldBound;point=new Vector2(pressed.center.x,pressed.yMax-1);
                using(var e=PointerDownEvent.GetPooled(new Event{type=EventType.MouseDown,mousePosition=point,button=0})){e.target=button;button.SendEvent(e);}
                panel.schedule.Execute(()=>{released=button.worldBound;using(var e=PointerUpEvent.GetPooled(new Event{type=EventType.MouseUp,mousePosition=point,button=0})){e.target=button;button.SendEvent(e);}}).StartingIn(250);
            }).StartingIn(16);});
            list.Add(()=>{audit.AppendLine("Pointer="+point+" downBounds="+pressed+" upBounds="+released+" clicks="+clicks);Capture("appui-ouverture-animee");if(!released.Contains(point)||clicks!=1)throw new Exception("Stationary press lost during entry: clicks="+clicks+", hit="+released.Contains(point));Call("CloseModal");PlayerPrefs.SetInt("reduce-motion",1);});
            audit.AppendLine("Animations activées explicitement. Appui synthétique bord bas, relâchement au même point après250ms ; pas une validation Android.");return list;
        }
        static List<Action> BuildSaleNegotiationSteps()
        {
            var list=new List<Action>();TransferOffer offer=null;long cash=0;
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);offer=null;var saleTimer=System.Diagnostics.Stopwatch.StartNew();
                    foreach(var candidate in App.Database.Squad(c.club).OrderBy(p=>p.value)){
                        foreach(var old in c.world.offers.Where(o=>o.player==candidate.id&&(o.status=="sale"||o.status=="sale-pending")))old.status="expired";
                        try{c.ListForSale(App.Database,candidate.id);offer=c.world.offers.Last();break;}catch(InvalidOperationException){ }
                    }
                    saleTimer.Stop();audit.AppendLine("Search for a sale with sporting/financial interest on desktop: "+saleTimer.ElapsedMilliseconds+" ms");
                    if(offer==null)throw new Exception("No feasible sale in the fixture squad");cash=c.life.cash;Resize(screen.width,screen.height);Call("SaleNegotiationDialog",offer);});
                list.Add(()=>{if(Root.Q<Label>("sale-buyer-project")?.text.Contains(offer.saleReason)!=true)throw new Exception("Buyer project missing from sale dialog");Capture(screen.tag+"-negociation-vente");Click("sale-counter");if(offer.status!="sale-pending"||App.Career.life.cash!=cash)throw new Exception("Sale counter spent money or was not queued");if(Root.Q("sale-negotiation")!=null)throw new Exception("Sale modal remained after submission");});
            }
            audit.AppendLine("Deux formats, contre-proposition en attente sans transfert ni encaissement ; fermeture du dialogue après transmission. Fold non testé.");return list;
        }
        static List<Action> BuildDiscussionPreviewSteps()
        {
            var list=new List<Action>();string player=null;int messages=0;
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{var c=App.Career;player=c.lineup[9];c.Person(player).lastTalk=c.life.day-8;c.Person(player).promiseUntil=-1;messages=c.life.messages.Count;Resize(screen.width,screen.height);Call("PlayerDiscussionWorkspace",player);});
                list.Add(()=>{var picker=Root.Q<DropdownField>("conversation-topic-picker");picker.value=PlayerDiscussionPresentation.From(App.Career,App.Database,player).topics.First(t=>t.key=="promise").title;});
                list.Add(()=>{var preview=Root.Q<Label>("conversation-message-preview");if(preview==null||!preview.text.Contains(Career.DiscussionOpening("promise")))throw new Exception("Exact promise missing from preview");if(App.Career.life.messages.Count!=messages)throw new Exception("Preview sent a message");Capture(screen.tag+"-message-promesse");Click("conversation-send");});
                list.Add(()=>{if(App.Career.life.messages.Last(m=>m.player==player&&m.sender=="Vous").text!=Career.DiscussionOpening("promise"))throw new Exception("Sent message differs from preview");Call("CloseModal");});
            }
            audit.AppendLine("Aperçu exact de la promesse sans envoi anticipé, envoi et message conservé identiques, deux formats. Navigation synthétique, Fold physique non testé.");return list;
        }
        static List<Action> BuildPressInterviewSteps()
        {
            var list=new List<Action>();
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.world.press.Clear();c.life.medical.Clear();foreach(var player in App.Database.Squad(c.club).Take(3))c.life.medical.Add(new MedicalCase{player=player.id,remaining=10});c.life.day=c.NextFixture().day;Resize(screen.width,screen.height);Call("Navigate","Presse");Click("press-enter-before");});
                list.Add(()=>{if(Root.Q("press-room")==null)throw new Exception("Press room missing");Capture(screen.tag+"-question-1");Click("press-answer-calm");});
                list.Add(()=>{if(App.Career.world.press.Count!=0)throw new Exception("Premature press effect");Capture(screen.tag+"-question-2");Click("press-answer-protect");});
                list.Add(()=>{if(!Root.Q("press-room").ClassListContains("press-room-discussion"))throw new Exception("Press decor not condensed");var lastAnswer=Root.Q<Button>("press-answer-protect");if(lastAnswer.worldBound.yMax>lastAnswer.GetFirstAncestorOfType<ScrollView>().contentViewport.worldBound.yMax)throw new Exception("Final answer needs scrolling");Capture(screen.tag+"-question-3");string expected=Core.Career.PressReply(App.Career.Conference("before"),2,"ambition");Click("press-answer-ambition");if(App.Career.world.press.Count!=1||App.Career.world.press[0].replies.Length!=3||App.Career.world.press[0].replies[2]!=expected)throw new Exception("Missing complete transcript");if(Root.Q("press-interview")!=null)throw new Exception("Interview not closed");});
            }
            audit.AppendLine("Trois questions et phrases concrètes, aucun effet avant fin, trois réponses archivées, deux formats. Salle stylisée UI, pas environnement3D.");return list;
        }
        // Pages de l'ergonomie : bureau avec fiche de match et raccourcis, effectif, Direction (7 onglets), Statistiques, fiche joueur (onglets).
        // Messagerie à plat, puces de filtre, effectif touchable et noms cliquables (correctifs UX).
        // Résolutions réelles du Galaxy Z Fold (capture de l'appareil : 2208x1670 déplié) : déplié, plié portrait, plié paysage.
        static readonly (string tag,int width,int height)[] DeviceScreens={("victor",2448,1848),("reel",2208,1670),("plie-reel",904,2316),("paysage",2316,904)};
        // « victor » : fichier de capture réel de l’appareil (2448×1848) avec la taille d’interface « petite », qui garde le menu latéral.
        static void DeviceResize(string tag,int width,int height){PlayerPrefs.SetInt("interface-size",tag=="victor"?0:1);Resize(width,height);}
        const float MinProfileBodyShare=.5f,MinProfileBodyShareWide=.55f; // part minimale de la hauteur d'écran pour la zone de contenu des onglets
        static float ShareOfScreen(string elementName){var e=Root.Q(elementName);if(e==null)throw new Exception("Zone absente : "+elementName);return e.worldBound.height/Root.worldBound.height;}
        static void RequireShare(string label,string elementName,float minimum)
        {
            float share=ShareOfScreen(elementName);audit.AppendLine("   AUDIT "+label+" : "+elementName+" = "+(share*100).ToString("0.0",CultureInfo.InvariantCulture)+" % de la hauteur (minimum "+(minimum*100).ToString("0",CultureInfo.InvariantCulture)+" %)");
            if(share<minimum)throw new Exception(label+" : zone "+elementName+" trop basse ("+(share*100).ToString("0.0",CultureInfo.InvariantCulture)+" % < "+(minimum*100).ToString("0",CultureInfo.InvariantCulture)+" %)");
        }
        static List<Action> BuildFicheSteps()
        {
            var list=new List<Action>();string playerId=null,clubId=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);playerId=App.Database.players.FirstOrDefault(p=>p.name=="Amine Harit")?.id??App.Database.Squad(c.club)[0].id;clubId=App.Database.clubs.First(x=>x.playable&&x.id!=c.club).id;});
            // film/ui-fiche-<écran>… ne tourne que cet écran : chaque capture de fiche est lente sur la CI, les quatre ne tiennent pas dans un run.
            var only=DeviceScreens.Where(x=>Path.GetFileName(Output).StartsWith("ui-fiche-"+x.tag,StringComparison.Ordinal)).ToArray();
            foreach(var s in only.Length>0?only:DeviceScreens){var screen=s;bool wide=screen.tag=="reel"||screen.tag=="victor";float minimum=wide?MinProfileBodyShareWide:MinProfileBodyShare;
                list.Add(()=>{DeviceResize(screen.tag,screen.width,screen.height);Call("Navigate","Club");});
                foreach(var tab in new[]{"Vue d’ensemble","Attributs","Statistiques"}){var t=tab;
                    list.Add(()=>{SetField("profileStartTab",t);App.PlayerProfile(playerId);});
                    list.Add(()=>{Capture(screen.tag+"-fiche-"+t.Replace(" ","-").Replace("’",""));RequireShare("Fiche joueur "+screen.tag+" "+t,"profile-body",minimum);});
                    list.Add(()=>Call("CloseModal"));}
                list.Add(()=>Call("ClubProfile",clubId));
                list.Add(()=>{Capture(screen.tag+"-fiche-club");});
                list.Add(()=>Call("CloseModal"));
            }
            audit.AppendLine("Parcours ciblé : fiche joueur (3 onglets) et fiche club aux résolutions réelles du Fold, avec contrôle de la hauteur de la zone de contenu.");return list;
        }
        const float MinPitchShareWide=.6f,MinPitchShareNarrow=.28f,MinPitchShareLandscape=.45f; // part minimale de la hauteur d'écran occupée par le terrain de la composition
        static void RequireNoLabelOverlap(string label)
        {
            var names=new List<(int slot,Rect rect)>();var dots=new List<(int slot,Rect rect)>();
            for(int i=0;i<11;i++){var chip=Root.Q("tactical-slot-"+i);if(chip==null)throw new Exception(label+" : poste "+i+" absent");var n=chip.Q(className:"tac-name");var d=chip.Q(className:"tac-dot");names.Add((i,n.worldBound));dots.Add((i,d.worldBound));}
            var problems=new List<string>();
            for(int a=0;a<11;a++){for(int b=a+1;b<11;b++)if(names[a].rect.Overlaps(names[b].rect))problems.Add("nom "+a+" / nom "+b);
                for(int b=0;b<11;b++)if(a!=b&&names[a].rect.Overlaps(dots[b].rect))problems.Add("nom "+a+" / rond "+b);}
            audit.AppendLine("   AUDIT "+label+" : chevauchements d'étiquettes = "+problems.Count+(problems.Count>0?" ("+string.Join(", ",problems.Take(6))+")":""));
            if(problems.Count>0)throw new Exception(label+" : étiquettes qui se chevauchent : "+string.Join(", ",problems.Take(6)));
        }
        // Mesures de la composition (rapport seulement, pour comparer avant / après) : noms abrégés, terrain dans l'écran, remplaçants visibles.
        static void ReportComposition(string label)
        {
            var cut=Root.Query<Label>(className:"tac-name").ToList().Where(l=>l.MeasureTextSize(l.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x>l.contentRect.width+1).Select(l=>l.text).ToList();
            var pitch=Root.Q("tactical-pitch").worldBound;int rows=0;
            foreach(var row in Root.Query(className:"bench-player").ToList()){var scroll=row.GetFirstAncestorOfType<ScrollView>();if(scroll==null)continue;var view=scroll.contentViewport.worldBound;if(row.worldBound.yMin>=view.yMin-1&&row.worldBound.yMax<=Mathf.Min(view.yMax,Root.worldBound.yMax)+1)rows++;}
            audit.AppendLine("   MESURE "+label+" : noms abrégés = "+cut.Count+(cut.Count>0?" ("+string.Join(", ",cut)+")":"")+" · terrain "+pitch.width.ToString("0")+" x "+pitch.height.ToString("0")+" · remplaçants entiers visibles = "+rows);
            if(pitch.yMin<Root.worldBound.yMin-1||pitch.yMax>Root.worldBound.yMax+1||pitch.xMin<-1||pitch.xMax>Root.worldBound.xMax+1)throw new Exception(label+" : terrain coupé "+pitch);
        }
        static List<Action> BuildCompositionSteps()
        {
            var list=new List<Action>();string swapIn=null,swapOut=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);});
            foreach(var s in DeviceScreens){var screen=s;float minimum=screen.tag=="reel"||screen.tag=="victor"?MinPitchShareWide:screen.tag=="plie-reel"?MinPitchShareNarrow:MinPitchShareLandscape;
                foreach(var formation in new[]{"4-3-3","4-4-2"}){var f=formation;
                    list.Add(()=>DeviceResize(screen.tag,screen.width,screen.height));
                    list.Add(()=>{App.Career.tactic.SetFormation(f);SetField("tacticalTab","Composition");SetField("selectedSlot",9);Call("Navigate","Tactique");});
                    list.Add(()=>{Capture(screen.tag+"-compo-"+f);RequireShare("Composition "+screen.tag+" "+f,"tactical-pitch",minimum);RequireNoLabelOverlap("Composition "+screen.tag+" "+f);ReportComposition(screen.tag+" "+f);});
                }
                // Flux de remplacement : le premier remplaçant proposé remplace le joueur sélectionné.
                list.Add(()=>{var first=Root.Query<Button>().ToList().FirstOrDefault(b=>b.name!=null&&b.name.StartsWith("assign-")&&b.enabledSelf);if(first==null)throw new Exception("Aucun bouton Remplacer");swapIn=first.name.Substring("assign-".Length);swapOut=App.Career.lineup[9];
                    var view=first.GetFirstAncestorOfType<ScrollView>().contentViewport.worldBound;if(first.worldBound.yMax>view.yMax+1||first.worldBound.yMin<view.yMin-1)throw new Exception("Premier bouton Remplacer non visible sans défiler ("+screen.tag+")");Click(first.name);});
                list.Add(()=>{Capture(screen.tag+"-compo-remplacement");if(App.Career.lineup[9]!=swapIn)throw new Exception("Le remplacement n'a pas eu lieu ("+screen.tag+")");audit.AppendLine("   Remplacement "+swapOut+" -> "+swapIn+" en un toucher sur « Remplacer » : OK");Click("tactics-undo");});
                // Un titulaire blessé : repère sur le terrain et raccourci vers son poste.
                list.Add(()=>{var c=App.Career;var hurt=c.lineup[2];if(c.Injury(hurt)==null)c.OpenInjury(App.Database,hurt,"bruise");Call("Navigate","Club");Call("Navigate","Tactique");});
                list.Add(()=>{Capture(screen.tag+"-compo-blesse");TryClick("tactics-absent");});
                list.Add(()=>{Capture(screen.tag+"-compo-blesse-poste");});
                // Autres onglets : captures, le corps change sans reconstruire la coquille.
                foreach(var t in new[]{"Rôles","Avec ballon","Sans ballon","Phases","Plans"}){var tab=t;
                    if((screen.tag=="reel"||screen.tag=="paysage")&&tab!="Avec ballon")continue;
                    list.Add(()=>{var shell=Root.Q(className:"content");Click("tactics-tab-"+tab);audit.AppendLine("   Onglet "+tab+" "+screen.tag+" : coquille "+(shell==Root.Q(className:"content")?"conservée":"reconstruite"));});
                    list.Add(()=>{Capture(screen.tag+"-onglet-"+tab.Replace(" ","-").Replace("ô","o"));
                        if(tab=="Avec ballon"){var mentality=Root.Q("tactics-mentality");if(mentality==null||mentality.worldBound.height>Root.worldBound.height*.5f)throw new Exception("Mentalité absente ou démesurée ("+screen.tag+")");}});}
                if(screen.tag=="plie-reel"){
                    list.Add(()=>{SetField("tacticalTab","Composition");SetField("profileStartTab","Carrière");App.PlayerProfile(App.Career.lineup[9]);});
                    list.Add(()=>Capture(screen.tag+"-fiche-carriere"));
                    list.Add(()=>Call("CloseModal"));}
            }
            audit.AppendLine("Parcours ciblé : composition 4-3-3 et 4-4-2 aux résolutions réelles du Fold (terrain, étiquettes, remplacement en deux touches).");return list;
        }
        static List<Action> BuildUxSteps()
        {
            var list=new List<Action>();string playerId=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);var squad=App.Database.Squad(c.club);playerId=squad[0].id;
                c.Mail("Staff médical","Blessure légère","Une gêne à la cuisse : repos conseillé.",squad[1].id,"medical");
                c.Mail("Agent","Offre de transfert","Un club propose un échange.",squad[2].id,"transfer");
                c.Mail("Direction financière","Budget du mois","Le budget salarial est tendu.",null,"finance");
                c.Mail("Présidence","Objectif de saison","Le conseil attend une place européenne.",null,"direction");
                c.Mail("Presse","Rumeur du jour","Un journal évoque un départ.",squad[3].id,null);
                c.Mail("Adjoint","Entretien demandé","Le joueur souhaite parler de son temps de jeu.",squad[4].id,"talk");
                c.Mail("Recrutement","Rapport reçu","Un nouveau profil à examiner.",null,"scout");});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Messages");});
                list.Add(()=>Capture(screen.tag+"-ux-messagerie"));
                list.Add(()=>{TryClick("inbox-chip-Transferts");});
                list.Add(()=>Capture(screen.tag+"-ux-messagerie-transferts"));
                list.Add(()=>{TryClick("inbox-chip-À traiter");TryClick("inbox-mark-all-read");});
                list.Add(()=>{Capture(screen.tag+"-ux-messagerie-tout-lu");audit.AppendLine("Non lus après « Tout marquer comme lu » : "+App.Career.life.messages.Count(m=>!m.read));Call("Navigate","Effectif");});
                list.Add(()=>Capture(screen.tag+"-ux-effectif"));
                list.Add(()=>{Call("Navigate","Statistiques");});
                list.Add(()=>Capture(screen.tag+"-ux-statistiques"));
                list.Add(()=>{Call("Navigate","Club");});
            }
            audit.AppendLine("Scénario UX : messagerie (puces, sections, actions directes), effectif, statistiques.");return list;
        }
        // Photos : fiche joueur et fiche club avec photo, puis sans photo (repli), plié et déplié ; écran des crédits.
        static List<Action> BuildPhotoSteps()
        {
            var list=new List<Action>();string withPlayer=null,withoutPlayer=null,withClub=null,withoutClub=null;
            list.Add(()=>{
                var index=PhotoArchive.Index;audit.AppendLine("Index photos : "+index.CountOf(PhotoEntry.PlayerKind)+" joueurs, "+index.CountOf(PhotoEntry.StadiumKind)+" stades, "+index.CountOf(PhotoEntry.CityKind)+" villes, rejetées "+index.Rejected);
                App.Career.EnsureWorld(App.Database);
                withPlayer=App.Database.players.FirstOrDefault(p=>index.Player(p.id)!=null&&p.team!="retired")?.id;
                withoutPlayer=App.Database.players.FirstOrDefault(p=>index.Player(p.id)==null&&p.team!="retired")?.id;
                withClub=App.Database.clubs.FirstOrDefault(c=>c.playable&&index.Stadium(c.id)!=null&&index.City(c.id)!=null)?.id;
                withoutClub=App.Database.clubs.FirstOrDefault(c=>c.playable&&index.Stadium(c.id)==null&&index.City(c.id)==null)?.id;
                audit.AppendLine("Joueur avec photo "+withPlayer+", sans "+withoutPlayer+" ; club avec photos "+withClub+", sans "+withoutClub);
            });
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);if(withPlayer!=null)App.PlayerProfile(withPlayer);});
                list.Add(()=>{}); list.Add(()=>{});
                list.Add(()=>{Capture(screen.tag+"-photos-joueur-avec");Call("CloseModal");if(withoutPlayer!=null)App.PlayerProfile(withoutPlayer);});
                list.Add(()=>{Capture(screen.tag+"-photos-joueur-sans");Call("CloseModal");if(withClub!=null)Call("ClubProfile",withClub);});
                list.Add(()=>{}); list.Add(()=>{});
                list.Add(()=>{Capture(screen.tag+"-photos-club-avec");Call("CloseModal");if(withoutClub!=null)Call("ClubProfile",withoutClub);});
                list.Add(()=>{Capture(screen.tag+"-photos-club-sans");Call("CloseModal");Call("PhotoCreditsScreen");});
                list.Add(()=>{Capture(screen.tag+"-photos-credits");Call("CloseModal");});
            }
            return list;
        }
        static List<Action> BuildErgoPagesSteps()
        {
            var list=new List<Action>();string playerId=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);var squad=App.Database.Squad(c.club);playerId=squad[0].id;c.ToggleFavourite(squad[0].id);for(int i=2;i<5;i++)c.playerStats.Add(new PlayerStatLine{id=squad[i].id,name=squad[i].name,club=c.club,group="FW",season=c.world.year,apps=4+i,goals=6-i,assists=i-1,ratingSum=(4+i)*7f});c.ToggleFavourite(squad[1].id);
                var opp=c.world.fixtures.First(x=>x.home==c.club||x.away==c.club);string opponent=opp.home==c.club?opp.away:opp.home;
                c.matchSummaries.Add(new MatchSummary{day=c.life.day,league=opp.league,opponent=opponent,home=true,goalsFor=2,goalsAgainst=1,shotsFor=14,shotsAgainst=6,onTargetFor=6,onTargetAgainst=2,possessionFor=58,xgFor=1.8f,xgAgainst=.7f,motm=squad[0].id,motmName=squad[0].name,motmRating=8.1f,minutesPlayed=90,scorers=new List<string>{squad[2].name+" 23'",squad[3].name+" 67'"},opponentScorers=new List<string>{"Joueur adverse 50'"}});});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Club");});
                list.Add(()=>{Capture(screen.tag+"-ergo-bureau");Root.Q<ScrollView>("manager-dashboard").ScrollTo(Root.Q("match-summary"));});
                list.Add(()=>{Capture(screen.tag+"-ergo-resume");Call("Navigate","Effectif");});
                list.Add(()=>Capture(screen.tag+"-ergo-effectif"));
                list.Add(()=>Call("Navigate","Direction"));
                foreach(var tab in new[]{"Conseil","Stade","Supporteurs","Club"}){var t=tab;list.Add(()=>{Click("direction-tab-"+t);});list.Add(()=>Capture(screen.tag+"-ergo-direction-"+t.Replace(' ','-')));}
                list.Add(()=>Call("Navigate","Statistiques"));list.Add(()=>Capture(screen.tag+"-ergo-statistiques"));
                list.Add(()=>Call("Navigate","Club"));
                list.Add(()=>App.PlayerProfile(playerId));
                foreach(var tab in new[]{"overview","season","contract","sources"}){var t=tab;list.Add(()=>Click(t=="sources"?"profile-sources-link":"profile-tab-"+t));list.Add(()=>Capture(screen.tag+"-ergo-profil-"+t.Replace(' ','-').Replace('’','-')));}
            }
            return list;
        }
        // Vestiaire (entraînement, humeur, presse, contrats), staff spécialisé et onglet Progression, plié et déplié.
        static List<Action> BuildManagementDepthSteps()
        {
            var list=new List<Action>();string playerId=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.EnsureManagement();c.SetTrainingSchedule(true);var squad=App.Database.Squad(c.club);playerId=squad[0].id;c.life.matches=12;c.Person(playerId).appearances=2;
                c.MakePromise(App.Database,squad[1].id,PromiseKinds.Starts,2);});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Vestiaire");});
                foreach(var tab in new[]{"Entraînement","Humeur","Presse","Contrats"}){var t=tab;list.Add(()=>Click("locker-tab-"+t));list.Add(()=>Capture(screen.tag+"-vestiaire-"+t));}
                list.Add(()=>{Call("Navigate","Staff et délégation");});list.Add(()=>Capture(screen.tag+"-staff"));
                list.Add(()=>{Call("Navigate","Club");App.PlayerProfile(playerId);});
                list.Add(()=>Root.Q<ScrollView>("profile-body").ScrollTo(Root.Q("profile-progress")));list.Add(()=>Capture(screen.tag+"-profil-progression"));
            }
            audit.AppendLine("Vestiaire : quatre onglets, staff spécialisé, progression du profil, deux formats.");return list;
        }
        // Vie du match (adversaire, inscriptions, clôture, médias), plié et déplié. Capture lancée par une branche film/ui-match-life.
        static List<Action> BuildNationalSteps()
        {
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.NationalDayForTests(App.Database);c.AppointNationalManager(App.Database,"France");var f=c.NextNationalFixture();c.life.day=f.day;c.life.nextFixture=int.MaxValue;c.NationalDayForTests(App.Database);SetField("nationalTab","Calendrier");});
            foreach(var s in Screens){var screen=s;if(Path.GetFileName(Output).Contains("arena"))break;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Sélection");});
                list.Add(()=>Capture(screen.tag+"-national-avant-match"));
                list.Add(()=>{SetField("tacticNational",true);Call("Navigate","Tactique");});
                list.Add(()=>{var c=App.Career;if(!c.InNationalContext)throw new Exception("Contexte national inactif");var squad=c.NationalSquadIds(App.Database);if(!c.lineup.All(squad.Contains))throw new Exception("Le onze de la Tactique n'est pas celui de la sélection");Capture(screen.tag+"-national-tactique");});
                list.Add(()=>{SetField("tacticNational",false);Call("Navigate","Sélection");});
            }
            list.Add(()=>{Resize(Screens[0].width,Screens[0].height);Call("PlayNationalArena");});
            for(int i=0;i<3;i++)list.Add(()=>{});
            list.Add(()=>{if(Arena==null)throw new Exception("Arène absente pour le match de sélection");if(App.Career.match==null||App.Career.match.homeSquad.Count==0)throw new Exception("Match de sélection absent");Arena.Paused=false;});
            for(int i=0;i<3;i++)list.Add(()=>{});
            list.Add(()=>Capture("national-match-3d"));
            list.Add(()=>{Call("MatchOptions");});
            list.Add(()=>Capture("national-regie"));
            list.Add(()=>{Call("CloseModal");});
            audit.AppendLine("Match de sélection : pré-match, Tactique en contexte national, arène 3D et Régie.");return list;
        }
        static List<Action> BuildMatchLifeSteps()
        {
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.EnsureSquadLists(App.Database);c.Media();});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Vie du match");});
                foreach(var tab in new[]{"Adversaire","Inscriptions","Clôture","Médias"}){var t=tab;list.Add(()=>Click("matchlife-tab-"+t));list.Add(()=>Capture(screen.tag+"-vie-du-match-"+t.Replace('ô','o').Replace('é','e')));}
            }
            audit.AppendLine("Vie du match : quatre onglets, deux formats.");return list;
        }
        static List<Action> BuildDashboardResultsSteps()
        {
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);var f=c.world.fixtures.First(x=>x.home==c.club||x.away==c.club);f.played=true;f.hg=2;f.ag=1;f.day=c.life.day;c.world.history.Add(f);});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Club");});
                list.Add(()=>Root.Q<ScrollView>("manager-dashboard").ScrollTo(Root.Q("manager-sporting-summary")));
                list.Add(()=>{if(Root.Q("manager-recent-results").Query<VisualElement>(className:"manager-result").ToList().Count!=1)throw new Exception("Dashboard must deduplicate fixture history");if(Root.Q("manager-standing-"+App.Career.club)==null)throw new Exception("Own club missing from standings");Capture(screen.tag+"-resultats-classement");Click("Classement complet");});
                list.Add(()=>{if(Root.Q<Foldout>(className:"calendar-standings")==null)throw new Exception("Standings destination missing");});
            }
            audit.AppendLine("Résultat synthétique2-1 dupliqué en archives : une seule ligne, club présent au classement, accès tableau complet, deux formats.");return list;
        }
        static List<Action> BuildChanceReviewSteps()
        {
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);var opponent=App.Database.clubs.First(x=>x.playable&&x.id!=c.club).id;var sim=MatchSimulation.Create(App.Database,c,opponent,731,2700);c.match=sim.State;c.ApplyMatchContext(sim);sim.State.clock=35*sim.State.SecondsPerMinute;sim.State.shots[0]=10;sim.State.metrics[0].shotsOnTarget=2;sim.State.metrics[0].xg=.5f;c.EnsureStaffMarket(App.Database);c.Staff("assistant").tactics=18;Call("CreateArena",sim);});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);App.Career.tactic.workIntoBox=false;Call("Navigate","Match");Arena.Paused=true;SetField("matchAnalysisTab","Adjoint");Call("MatchAnalysis");});
                list.Add(()=>{if(Root.Q("match-chance-review")==null)throw new Exception("Chance review missing from assistant analysis");var action=Root.Q<Button>("apply-match-advice-patientShots");if(action==null)throw new Exception("Shot quality advice missing");action.GetFirstAncestorOfType<ScrollView>().ScrollTo(action);});
                list.Add(()=>Capture(screen.tag+"-occasions"));
                list.Add(()=>{Click("apply-match-advice-patientShots");if(!App.Career.match.homeTactic.workIntoBox)throw new Exception("Advice not applied to live tactic");Call("CloseModal");});
            }
            list.Add(()=>{App.Career.Staff("assistant").wage=0;Call("MatchAnalysis");if(Root.Q("match-chance-review")==null)throw new Exception("Chance data lost without assistant");Call("CloseModal");});
            audit.AppendLine("Bilan des occasions : fixture synthétique10 tirs/0,50xG, conseil appliqué au match, données conservées sans adjoint, deux formats, sauvegarde personnelle intacte.");return list;
        }

        static List<Action> BuildScrollMemorySteps()
        {
            var list=new List<Action>();float saved=0;
            list.Add(()=>App.Career.EnsureWorld(App.Database));
            ScrollView MarketScroll()=>Root.Q<ListView>("recruit-list").Q<ScrollView>();
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);SetField("recruitmentTab","Marché");Call("Navigate","Recrutement");});
                list.Add(()=>{foreach(var id in new[]{"recruit-advanced-button","recruit-order"})if(Root.Q(id).worldBound.width<48)throw new Exception("Recruitment filter is collapsed: "+id);MarketScroll().scrollOffset=new Vector2(0,240);});
                list.Add(()=>{saved=MarketScroll().scrollOffset.y;if(saved<100)throw new Exception("Market fixture must be scrollable");Capture(screen.tag+"-marche-position");Call("SwitchRecruitTab","Rapports");});
                list.Add(()=>{Capture(screen.tag+"-rapports");Call("SwitchRecruitTab","Marché");});
                list.Add(()=>{Capture(screen.tag+"-marche-retour");if(Math.Abs(MarketScroll().scrollOffset.y-saved)>1)throw new Exception("Market scroll position lost after visiting reports");foreach(var row in Root.Query(className:"recruit-player-row").ToList()){var copy=row.Q(className:"recruit-copy");if(copy.worldBound.yMin<row.worldBound.yMin||copy.worldBound.yMax>row.worldBound.yMax)throw new Exception("Recruitment identity exceeds its row");}});
            }
            audit.AppendLine("Marché défilé puis Rapports puis Marché : position conservée dans les deux formats.");return list;
        }

        static List<Action> BuildRecruitmentCacheSteps()
        {
            var list=new List<Action>();string id=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.revealAttributes=false;var p=App.Database.players.First(x=>x.team!=c.club&&x.team!="retired"&&x.attributes?.Length>0);id=p.id;p.positions=new[]{"RW"};p.position="ATT";c.world.reports.Clear();c.world.reports.Add(new ScoutReport{player=id,club=c.club,confidence=90,judging=15,estimate=70,potential=75,attributesObserved=true,started=c.life.day-20,due=c.life.day});SetField("scoutReportFilter","Tous");SetField("recruitmentTab","Rapports");});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);App.Career.tactic.SetFormation("4-3-3");Call("Navigate","Recrutement");});
                list.Add(()=>{var advice=Root.Q("scout-report-"+id).Q<Label>(className:"scout-report-advice").text;if(advice.Contains("hors postes du système"))throw new Exception("Winger must initially fit the formation");Capture(screen.tag+"-poste-initial");App.Career.tactic.withoutBall[10].role="ST";App.Career.tactic.withBall[10].role="ST";Call("Navigate","Recrutement");});
                list.Add(()=>{Capture(screen.tag+"-poste-modifie");var advice=Root.Q("scout-report-"+id).Q<Label>(className:"scout-report-advice").text;if(!advice.Contains("hors postes du système"))throw new Exception("Recruitment still uses the former winger position after a same-day custom tactic change");});
            }
            audit.AppendLine("Poste AD remplacé par BT sans changer le nom4-3-3 ni le jour ; grade du rapport vérifié avant/après, deux résolutions, profil de test en mémoire.");return list;
        }

        static List<Action> BuildScoutSnapshotSteps()
        {
            var list=new List<Action>();string id=null;
            list.Add(()=>{App.Career.EnsureWorld(App.Database);App.Career.revealAttributes=false;id=App.Database.players.First(p=>p.team!=App.Career.club&&p.team!="retired"&&p.attributes?.Length>0).id;});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{var c=App.Career;Resize(screen.width,screen.height);c.world.reports.Clear();c.world.reports.Add(new ScoutReport{player=id,club=c.club,confidence=90,judging=15,estimate=70,potential=75,lastObserved=c.life.day,started=c.life.day-20,due=c.life.day,scout="Rapport de sauvegarde ancienne"});SetField("scoutReportFilter","Tous");SetField("recruitmentTab","Rapports");Call("Navigate","Recrutement");});
                list.Add(()=>{if(Root.Q("scout-missing-snapshot-"+id)==null||Root.Q<Button>("scout-refresh-"+id)?.enabledInHierarchy!=true)throw new Exception("Ancien rapport : avertissement ou actualisation absent");Capture(screen.tag+"-ancien-rapport");Root.Q<DropdownField>("scout-report-filter").value="À actualiser";if(Root.Q("scout-report-"+id)==null)throw new Exception("Filtre des anciens rapports incorrect");});
                list.Add(()=>{Capture(screen.tag+"-ancien-detail");Click("scout-refresh-"+id);var r=App.Career.ReportFor(id);if(!r.attributesObserved||r.observedAttributes?.Length==0)throw new Exception("Nouvelle observation non archivée");r.confidence=90;r.lastObserved=App.Career.life.day;SetField("scoutReportFilter","Tous");Call("Navigate","Recrutement");});
                list.Add(()=>{if(Root.Q("scout-missing-snapshot-"+id)!=null||Root.Q("scout-range-ability-"+id)==null)throw new Exception("Nouveau rapport incohérent");Capture(screen.tag+"-rapport-archive");var notice=Root.Q("scout-report-"+id);notice.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(notice);});
                list.Add(()=>{var range=Root.Q("scout-range-ability-"+id)?.Q<Label>();if(range==null||!range.text.Contains("★")||System.Text.RegularExpressions.Regex.IsMatch(range.text,"[0-9]"))throw new Exception("Le niveau doit rester en étoiles relatives, sans note globale numérique");Capture(screen.tag+"-rapport-detail");});
                list.Add(()=>{SetField("recruitmentTab","Marché");SetField("recruitSearch",App.Database.Find(id).name);Call("Navigate","Recrutement");});
                list.Add(()=>Capture(screen.tag+"-marche"));
                list.Add(()=>{SetField("recruitmentTab","Synthèse");Call("Navigate","Recrutement");});
                list.Add(()=>Capture(screen.tag+"-synthese"));
            }
            audit.AppendLine("Sauvegarde ancienne et observation renouvelée : deux résolutions, carrière en mémoire ; progression simulée pour la revue UI, vérifiée séparément par CoreTests.");return list;
        }

        // Immersion : préparation, briefing adverse, causeries, cris depuis la touche,
        // vestiaire de mi-temps, lecture de l'adjoint et consigne individuelle.
        static List<Action> BuildFocusedImmersionSteps()
        {
            audit.AppendLine("Parcours ciblé immersion : deux résolutions natives par écran.");
            bool talksOnly=Path.GetFileName(Output).StartsWith("ui-immersion-focus-talks-",StringComparison.Ordinal);
            var list=new List<Action>();var first=Screens[0];
            void Both(string tag,Action prepare){foreach(var s in Screens){var screen=s;list.Add(()=>Resize(screen.width,screen.height));list.Add(()=>prepare?.Invoke());list.Add(()=>Capture(screen.tag+"-"+tag));}}
            list.Add(()=>{App.Career.EnsureWorld(App.Database);Resize(first.width,first.height);Call("Navigate","Club");});
            if(!talksOnly)Both("preparation",()=>{Call("OpenTraining");var focus=Root.Q("manager-training-focus");if(focus==null)throw new Exception("Thème d'entraînement absent");Root.Q<ScrollView>()?.ScrollTo(focus);});
            list.Add(()=>{Resize(first.width,first.height);App.Career.life.day=App.Career.life.nextFixture;Call("Navigate","Match");});
            list.Add(()=>Click("Entrer sur le terrain"));
            list.Add(()=>{if(App.Career.match?.mindset==null||App.Career.match.mindset.Length!=2)throw new Exception("État mental absent du match de carrière");SetField("introAutomatic",false);Call("IntroGo",1);});
            if(!talksOnly)Both("briefing",()=>{var card=Root.Q("immersion-opponent");if(card==null)throw new Exception("Rapport adverse absent");Root.Q<ScrollView>("prematch-scroll").ScrollTo(card);});
            list.Add(()=>Call("IntroGo",4));
            Both("causerie-avant",()=>{var card=Root.Q("team-talk");if(card==null)throw new Exception("Causerie absente");Root.Q<ScrollView>("prematch-scroll").ScrollTo(card);});
            list.Add(()=>{var b=Root.Q<Button>("team-talk-calm");var view=Root.Q<ScrollView>("prematch-scroll");if(b==null||b.resolvedStyle.whiteSpace!=WhiteSpace.Normal||!b.worldBound.Overlaps(view.contentViewport.worldBound))throw new Exception("Choix de causerie hors champ ou libellé non repliable");});
            list.Add(()=>{float before=App.Career.match.mindset[0].composure.Average();Click("team-talk-calm");float after=App.Career.match.mindset[0].composure.Average();if(after<=before)throw new Exception("Causerie sans effet");audit.AppendLine("Causerie « Rassurer » : sang-froid moyen "+before.ToString("0.00",CultureInfo.InvariantCulture)+" → "+after.ToString("0.00",CultureInfo.InvariantCulture));});
            Both("causerie-reaction",()=>{var card=Root.Q("team-talk");if(card!=null)Root.Q<ScrollView>("prematch-scroll").ScrollTo(card);});
            list.Add(()=>{Resize(first.width,first.height);if(Root.Q<Button>("prematch-kickoff")!=null)Click("prematch-kickoff");});
            if(!talksOnly){
            list.Add(()=>{Arena.Paused=true;Arena.Simulation.Advance(20*App.Career.match.SecondsPerMinute);Click("match-instructions-open");});
            Both("cris-touche",()=>{var card=Root.Q("touchline-shouts");if(card==null)throw new Exception("Cris depuis la touche absents");Root.Q("match-instructions").Q<ScrollView>().ScrollTo(card);});
            list.Add(()=>{Click("shout-press");if(App.Career.match.events.Last().kind!="shout")throw new Exception("Cri non enregistré");audit.AppendLine("Cri « Pressez ! » enregistré, retour au match.");});
            }
            list.Add(()=>{var sim=Arena.Simulation;sim.Advance(sim.State.HalfDuration);if(!sim.State.halfTime)throw new Exception("Mi-temps non atteinte");Call("MatchAnalysis");});
            Both("vestiaire-mi-temps",null);
            list.Add(()=>Click("team-talk-encourage"));
            Both("vestiaire-reaction",null);
            if(talksOnly)return list;
            list.Add(()=>Click("Adjoint"));
            Both("adjoint-lecture",null);
            list.Add(()=>{Call("CloseModal");SetField("tacticalTab","Composition");SetField("selectedSlot",1);Call("Navigate","Tactique");});
            Both("consigne-individuelle",()=>{var field=Root.Q("tactics-player-instruction");if(field==null)throw new Exception("Consigne individuelle absente");});
            return list;
        }

        // Coupes, éditeur, partage : tirage de coupe nationale (matchs réels de la carrière de validation), tirage européen à deux chapeaux (affiches
        // synthétiques, pour voir la mise en page), éditeur de données et cartes PNG de partage. Mouvement réduit : tirage affiché terminé.
        static List<Action> BuildCupsSteps()
        {
            var list=new List<Action>();DrawShow national=null,europe=null;
            list.Add(()=>{
                App.Career.EnsureWorld(App.Database);var c=App.Career;
                var cup=c.world.cups.FirstOrDefault(x=>!x.european&&x.stage>=0&&c.HasDrawShow(x.id,x.stage));
                if(cup!=null)national=c.BuildDrawShow(App.Database,cup.id,cup.stage);
                var clubs=App.Database.clubs.Where(x=>x.playable&&!x.reserve).Take(16).Select(x=>x.id).ToList();
                europe=new DrawShow{cup="ucl",title="Ligue des champions",round="Barrages",stage=0,pots=true,potA="Têtes de série (9e à 16e)",potB="Non têtes de série (17e à 24e)"};
                for(int i=0;i<8;i++)europe.ties.Add(new DrawTie{home=clubs[i],away=clubs[15-i],homeCountry=i%2==0?"fra":"eng",awayCountry=i%2==0?"eng":"fra",mine=i==0});
                audit.AppendLine("Tirage européen : affiches synthétiques (clubs de la base, pays alternés), mise en page seulement. Tirage national : "+(national==null?"aucun tour en cours":national.title+" · "+national.round+" · "+national.ties.Count+" affiches, "+national.exempt.Count+" exemptés")+".");
            });
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Calendrier");});
                list.Add(()=>{Capture(screen.tag+"-calendrier-tirages");if(national!=null)Call("ShowCupDraw",national);});
                list.Add(()=>{Capture(screen.tag+"-tirage-coupe");Click("cup-draw-close");Call("ShowCupDraw",europe);});
                list.Add(()=>{Capture(screen.tag+"-tirage-europe");Click("cup-draw-close");Call("ShowDataEditor");});
                list.Add(()=>{Capture(screen.tag+"-editeur-joueurs");Click("editor-tab-Clubs");});
                list.Add(()=>{Capture(screen.tag+"-editeur-clubs");Click("editor-tab-Créer un club");});
                list.Add(()=>{Capture(screen.tag+"-editeur-creer");Click("editor-close");});
            }
            list.Add(()=>Call("ShareSeasonSummary"));
            for(int i=0;i<8;i++)list.Add(()=>{});
            list.Add(()=>{var dir=Path.Combine(Application.persistentDataPath,"partages");if(!Directory.Exists(dir))throw new Exception("Aucune image de partage créée");foreach(var f in Directory.GetFiles(dir,"*.png"))File.Copy(f,Path.Combine(Output,"partage-"+Path.GetFileName(f)),true);Call("CloseModal");});
            list.Add(()=>Call("ShareLineup"));
            for(int i=0;i<8;i++)list.Add(()=>{});
            list.Add(()=>{var dir=Path.Combine(Application.persistentDataPath,"partages");foreach(var f in Directory.GetFiles(dir,"*.png"))File.Copy(f,Path.Combine(Output,"partage-"+Path.GetFileName(f)),true);});
            return list;
        }

        static List<Action> BuildFocusedBoardSteps()
        {
            var list=new List<Action>();
            list.Add(()=>App.Career.EnsureWorld(App.Database));
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Carrière");});
                list.Add(()=>{
                    if(Root.Q("board-season-objective")==null)throw new Exception("Objectif de direction absent");
                    Capture(screen.tag+"-objectif-direction");
                });
            }
            list.Add(()=>{
                var c=App.Career;var objective=c.EnsureBoardObjective(App.Database);c.life.day+=30;int playedDay=c.life.day-6;
                foreach(var f in c.world.fixtures.Where(f=>f.league==objective.division&&(f.home==c.club||f.away==c.club)).Take(6)){
                    f.day=playedDay++;f.played=true;f.hg=f.home==c.club?0:2;f.ag=f.away==c.club?0:2;
                }
                c.ReviewBoardObjective(App.Database);
                audit.AppendLine("Bilan direction : six défaites de championnat synthétiques, carrière de validation uniquement.");
            });
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Carrière");});
                list.Add(()=>Capture(screen.tag+"-bilan-direction"));
            }
            return list;
        }

        static List<Action> BuildCareerReviewSteps()
        {
            bool remaining=Path.GetFileName(Output).Contains("-remaining-");
            var list=remaining?new List<Action>():BuildFocusedDepthSteps();if(!remaining)list.AddRange(BuildFocusedBoardSteps());string player=null;
            list.Add(()=>{
                var c=App.Career;c.EnsureWorld(App.Database);var f=c.world.fixtures.First(x=>x.home==c.club||x.away==c.club);
                f.day=c.life.day;f.played=true;f.hg=f.home==c.club?0:2;f.ag=f.away==c.club?0:2;
                player=App.Database.Squad(c.club).First(p=>!p.Goalkeeper&&c.Contract(App.Database,p.id).parent==null).id;
                c.departureRequests.Add(new DepartureRequest{club=c.club,player=player,status="requested",since=c.life.day-28,opened=c.life.day});
                audit.AppendLine("Conférence après défaite et demande de départ synthétiques ; aucune sauvegarde personnelle.");
            });
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Presse");});
                list.Add(()=>{Capture(screen.tag+"-presse-resultat");if(Root.Q("press-after-protect")==null)throw new Exception("Conférence contextuelle absente");});
                list.Add(()=>Call("Conversation",player));
                list.Add(()=>{if(Root.Q("departure-allow")==null||Root.Q("departure-refuse")==null)throw new Exception("Choix de départ absents");Capture(screen.tag+"-demande-depart");Call("CloseModal");});
                list.Add(()=>{Call("Navigate","Carrière");});
                list.Add(()=>{var news=Root.Q("club-news");if(news==null)throw new Exception("Actualités absentes");news.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(news);});
                list.Add(()=>Capture(screen.tag+"-actualites-club"));
            }
            return list;
        }

        static List<Action> BuildAgentRoleSteps()
        {
            var list=new List<Action>();string player=null;long cash=0;int offers=0,messages=0;
            list.Add(()=>{
                App.Career.EnsureWorld(App.Database);
                player=App.Database.players.First(p=>p.team!=App.Career.club&&p.team!="free"&&p.team!="retired"&&p.wage>0&&p.wage<100000&&!p.Goalkeeper&&!App.Career.HasActiveLoan(p.id)).id;
                var contract=App.Career.Contract(App.Database,player);contract.parent=null;contract.until=App.Career.life.day+730;
                cash=App.Career.life.cash;offers=App.Career.world.offers.Count;messages=App.Career.life.messages.Count;
            });
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Recrutement");Call("TransferDialog",player);});
                list.Add(()=>{
                    Root.Q<NumberField>("negotiation-monthly-wage").value=12340;Root.Q<NumberField>("negotiation-fee").value=432100;
                    Root.Q<DropdownField>("negotiation-role").value=PlayingTimeRoles.Label("starter");
                    if(!Root.Q<Label>("negotiation-interest").text.Contains(PlayingTimeRoles.Label("starter")))throw new Exception("Avis agent non actualisé pour le titulaire");
                });
                if(Path.GetFileName(Output).StartsWith("ui-transfer-cost-",StringComparison.Ordinal)){
                    list.Add(()=>{Root.Q<NumberField>("negotiation-upfront").value=25;Root.Q<NumberField>("negotiation-instalments").value=3;
                        long expected=432100/4+Career.WeeklySalary(12340)*2;
                        if(!Root.Q<Label>("negotiation-cost-now").text.Contains(expected.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))))throw new Exception("Coût immédiat incorrect");
                        Root.Q("negotiation-cost-preview").GetFirstAncestorOfType<ScrollView>().ScrollTo(Root.Q("negotiation-cost-preview"));});
                    list.Add(()=>Capture(screen.tag+"-cout-echelonne"));
                }
                list.Add(()=>{Capture(screen.tag+"-agent-titulaire");Root.Q<DropdownField>("negotiation-role").value=PlayingTimeRoles.Label("rotation");});
                list.Add(()=>{
                    var text=Root.Q<Label>("negotiation-interest").text;
                    if(!text.Contains(PlayingTimeRoles.Label("rotation"))||Root.Q<NumberField>("negotiation-monthly-wage").value!=12340||Root.Q<NumberField>("negotiation-fee").value!=432100)throw new Exception("Avis agent périmé ou proposition écrasée");
                    Capture(screen.tag+"-agent-rotation");Root.Q<Toggle>("negotiation-loan").value=true;
                });
                if(Path.GetFileName(Output).StartsWith("ui-transfer-cost-",StringComparison.Ordinal))list.Add(()=>{
                    Root.Q<NumberField>("negotiation-loan-share").value=50;
                    Root.Q("negotiation-cost-preview").GetFirstAncestorOfType<ScrollView>().ScrollTo(Root.Q("negotiation-cost-preview"));
                });
                list.Add(()=>{
                    if(!Root.Q<Label>("negotiation-interest").text.StartsWith("Prêt :")||Root.Q<NumberField>("negotiation-monthly-wage").value!=Career.MonthlySalary(App.Database.Find(player).wage))throw new Exception("Avis prêt incorrect");
                    if(Path.GetFileName(Output).StartsWith("ui-transfer-cost-",StringComparison.Ordinal)){
                        long monthly=Career.MonthlySalary(App.Database.Find(player).wage*50/100);
                        if(!Root.Q<Label>("negotiation-cost-salary").text.Contains(monthly.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))))throw new Exception("Part salariale non actualisée");
                    }
                    Capture(screen.tag+"-agent-pret");Root.Q<Toggle>("negotiation-loan").value=false;
                    if(Root.Q<NumberField>("negotiation-monthly-wage").value!=12340||!Root.Q<Label>("negotiation-interest").text.Contains(PlayingTimeRoles.Label("rotation")))throw new Exception("Brouillon permanent perdu");
                    if(App.Career.life.cash!=cash||App.Career.world.offers.Count!=offers||App.Career.life.messages.Count!=messages)throw new Exception("Consulter l’agent ne doit engager aucune décision");
                    audit.AppendLine(screen.tag+" : avis agent selon promesse, prêt au salaire parent, retour au brouillon conservé, aucune mutation financière/offre/message.");Call("CloseModal");
                });
            }
            return list;
        }
        static List<Action> BuildFocusedNegotiationSteps()
        {
            bool reference=Path.GetFileName(Output).EndsWith("-before",StringComparison.Ordinal);
            var list=new List<Action>();string player=null;long cash=0;int offers=0,ledger=0;VisualElement form=null;
            void AssertUnchanged()
            {
                if(App.Career.life.cash!=cash||App.Career.world.offers.Count!=offers||App.Career.life.ledger.Count!=ledger)throw new Exception("Une offre invalide a modifié les finances ou les dossiers");
            }
            void AssertError()
            {
                var error=Root.Q<Label>("negotiation-error");
                if(Root.Q("transfer-negotiation-form")!=form||error==null||string.IsNullOrEmpty(error.text)||error.resolvedStyle.display==DisplayStyle.None)throw new Exception("Le formulaire ou son erreur persistante a disparu");
                AssertUnchanged();
            }
            list.Add(()=>{
                var safe=typeof(TouchlineApp).GetProperty("VisualValidation",BindingFlags.Instance|BindingFlags.NonPublic);
                if(safe==null||!(bool)safe.GetValue(App))throw new Exception("La validation doit isoler les sauvegardes personnelles");
                App.Career.EnsureWorld(App.Database);
                player=App.Database.players.First(p=>p.team!=App.Career.club&&p.team!="free"&&p.team!="retired"&&!p.team.StartsWith("academy-")&&p.age>=24).id;
                // Isolated UI fixture: abundant budget and a valid parent contract avoid
                // unrelated market restrictions when exercising corrected resubmission.
                App.Career.life.cash=1000000000;App.Career.life.revenue=1000000000;
                App.Career.life.day=(int)(new DateTime(2026,6,20)-Touchline.Core.Career.Epoch).TotalDays;
                var contract=App.Career.Contract(App.Database,player);contract.parent=null;contract.until=App.Career.life.day+730;
                App.Database.Find(player).wage=500;
            });
            foreach(var s in Screens)
            {
                var screen=s;
                list.Add(()=>{
                    Resize(screen.width,screen.height);App.Career.world.offers.RemoveAll(o=>o.player==player);
                    Call("Navigate","Recrutement");Call("TransferDialog",player);
                });
                list.Add(()=>{
                    form=Root.Q("transfer-negotiation-form");if(form==null)throw new Exception("Formulaire de négociation absent");
                    Root.Q<Toggle>("negotiation-loan").value=true;
                    Root.Q<NumberField>("negotiation-loan-share").value=37;Root.Q<NumberField>("negotiation-loan-days").value=60;
                    Root.Q<NumberField>("negotiation-loan-option").value=120000;Root.Q<NumberField>("negotiation-fee").value=9000;Root.Q<NumberField>("negotiation-bonus").value=111;
                    Root.Q<Toggle>("negotiation-loan").value=false;
                    Root.Q<NumberField>("negotiation-monthly-wage").value=0;Root.Q<NumberField>("negotiation-fee").value=50000;
                    Root.Q<NumberField>("negotiation-bonus").value=222;Root.Q<NumberField>("negotiation-years").value=4;
                    Root.Q<DropdownField>("negotiation-role").value=Touchline.Core.PlayingTimeRoles.Label("starter");
                    form.Q<ScrollView>().ScrollTo(Root.Q<Button>("negotiation-send"));
                    cash=App.Career.life.cash;offers=App.Career.world.offers.Count;ledger=App.Career.life.ledger.Count;
                });
                list.Add(()=>{Capture(screen.tag+"-negociation-conditions");Click("negotiation-send");});
                if(reference)
                {
                    list.Add(()=>{AssertUnchanged();if(Root.Q("transfer-negotiation-form")!=null)throw new Exception("Le défaut de référence attendu n'est pas reproduit");Capture(screen.tag+"-negociation-erreur");audit.AppendLine("Référence : salaire nul rejeté, formulaire détruit, finances intactes.");});
                    continue;
                }
                list.Add(()=>{
                    AssertError();
                    if(Root.Q<NumberField>("negotiation-monthly-wage").value!=0||Root.Q<NumberField>("negotiation-bonus").value!=222||Root.Q<NumberField>("negotiation-years").value!=4||Root.Q<DropdownField>("negotiation-role").value!=Touchline.Core.PlayingTimeRoles.Label("starter"))throw new Exception("Conditions permanentes perdues");
                    Capture(screen.tag+"-negociation-erreur");
                    Root.Q<Toggle>("negotiation-loan").value=true;
                    if(Root.Q<NumberField>("negotiation-loan-share").value!=37||Root.Q<NumberField>("negotiation-loan-days").value!=60||Root.Q<NumberField>("negotiation-loan-option").value!=120000||Root.Q<NumberField>("negotiation-bonus").value!=111||Root.Q<NumberField>("negotiation-fee").value!=9000)throw new Exception("Brouillon de prêt perdu");
                    Root.Q<NumberField>("negotiation-fee").value=-1;form.Q<ScrollView>().ScrollTo(Root.Q<Button>("negotiation-send"));
                });
                list.Add(()=>{Click("negotiation-send");});
                list.Add(()=>{
                    AssertError();Capture(screen.tag+"-negociation-pret-erreur");
                    if(Root.Q<NumberField>("negotiation-loan-share").value!=37||Root.Q<NumberField>("negotiation-loan-option").value!=120000)throw new Exception("Conditions de prêt perdues après erreur");
                    Root.Q<NumberField>("negotiation-fee").value=9000;Root.Q<Toggle>("negotiation-loan").value=false;
                    if(Root.Q<NumberField>("negotiation-fee").value!=50000||Root.Q<NumberField>("negotiation-bonus").value!=222||Root.Q<NumberField>("negotiation-monthly-wage").value!=0)throw new Exception("Retour au brouillon permanent incorrect");
                    Root.Q<NumberField>("negotiation-monthly-wage").value=10000;Click("negotiation-send");
                });
                list.Add(()=>{
                    var offer=App.Career.world.offers.LastOrDefault(o=>o.player==player&&o.status=="pending");
                    if(offer==null||offer.loan||offer.role!="starter"||offer.bonus!=222||offer.fee!=50000||offer.years!=4||offer.wage!=Touchline.Core.Career.WeeklySalary(10000)||Root.Q("transfer-negotiation-form")!=null)throw new Exception("Renvoi corrigé : offre ou sortie du formulaire incorrecte");
                    if(App.Career.life.cash!=cash||App.Career.world.offers.Count!=offers+1)throw new Exception("La proposition doit créer exactement un dossier sans débit de signature");
                    audit.AppendLine(screen.tag+" : salaire nul et indemnité négative refusés, formulaire et deux brouillons préservés, promesse et prime conservées, finances intactes ; offre corrigée créée une seule fois.");
                    SetField("recruitmentTab","Négociations et prêts");Call("Navigate","Recrutement");
                });
                list.Add(()=>{Capture(screen.tag+"-negociation-envoyee");});
            }
            return list;
        }

        // Écran Tactique seul, deux formats : Composition, Rôles, Coups arrêtés, Avec/Sans ballon, Transitions.
        static List<Action> BuildMatchStorySteps()
        {
            audit.AppendLine("Parcours ciblé : commentaire, cartes et météo du match, deux résolutions natives.");
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);var opponent=App.Database.clubs.First(x=>x.playable&&x.id!=c.club).id;var sim=MatchSimulation.Create(App.Database,c,opponent,731,2700);c.match=sim.State;c.ApplyMatchContext(sim);
                for(uint seed=1;seed<400&&(sim.State.weather==null||sim.State.weather.kind!="rain");seed++)sim.State.weather=MatchWeather.For("Angleterre",new DateTime(2026,11,14),seed);
                sim.Advance(sim.State.HalfDuration);if(!sim.State.halfTime)throw new Exception("Mi-temps non atteinte");sim.ResumeHalf();sim.Advance(sim.State.HalfDuration*.8);
                Call("CreateArena",sim);});
            foreach(var s in Screens){var screen=s;
                list.Add(()=>Resize(screen.width,screen.height));list.Add(()=>{Call("Navigate","Match");Arena.Paused=true;});list.Add(()=>{SetField("matchAnalysisTab","Commentaire");Call("MatchAnalysis");});
                list.Add(()=>{if(Root.Q("match-commentary")==null)throw new Exception("Commentaire absent");Capture(screen.tag+"-commentaire");Call("CloseModal");});
                list.Add(()=>{SetField("matchAnalysisTab","Cartes");Call("MatchAnalysis");});
                list.Add(()=>{if(Root.Q("match-shot-map")==null||Root.Q("match-heat-map")==null)throw new Exception("Cartes absentes");Capture(screen.tag+"-cartes");Call("CloseModal");});
                list.Add(()=>{SetField("matchAnalysisTab","Cartes");Call("MatchAnalysis");var tab=Root.Q("match-motm");tab?.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(Root.Q("match-heat-map"));});
                list.Add(()=>{Capture(screen.tag+"-zones");Call("CloseModal");});
            }
            return list;
        }
        // Centre des données : six matchs réels du moteur enregistrés comme en jeu, puis l'écran Données plié et déplié (haut, tirs, chaleur et réseau).
        static void SeedDataCenter()
        {
            var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);var state=c.DataState();
                var opponents=App.Database.clubs.Where(x=>x.playable&&x.id!=c.club).Take(3).Select(x=>x.id).ToList();
                for(int i=0;i<6;i++){var opponent=opponents[i%opponents.Count];var sim=MatchSimulation.Create(App.Database,c,opponent,(uint)(731+i),360);sim.PlayToEnd();
                    state.matches.Add(DataCenter.Build(sim.State,c.world.year,c.life.day+i,i%3==2?"cup":c.world.divisions.First(d=>d.clubs.Contains(c.club)).id,opponent,i%2==0));DataCenter.AddPlayers(state,sim.State.data,c.world.year);
                    foreach(var l in PlayerStats.FromMatch(sim.State.used,sim.State.events,0,sim.State.HalfDuration*2f,sim.State.score[0],sim.State.score[1],id=>PlayerStats.Group(App.Database.Find(id)?.position))){var pl=App.Database.Find(l.id);if(pl!=null&&pl.team==c.club)PlayerStats.Add(c.playerStats,l,pl.name,c.club,PlayerStats.Group(pl.position),c.world.year);}}
                audit.AppendLine("Matchs enregistrés : "+state.matches.Count+", cumuls joueurs : "+state.players.Count);
        }
        static List<Action> BuildDataCenterSteps()
        {
            audit.AppendLine("Parcours ciblé : Centre des données, section Équipe, deux résolutions natives.");
            var list=new List<Action>();
            list.Add(SeedDataCenter);
            foreach(var s in Screens){var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);SetField("dataSection","Équipe");Call("Navigate","Données");});
                list.Add(()=>{if(Root.Q("data-team-stats")==null)throw new Exception("Section Équipe absente");Capture(screen.tag+"-donnees-haut");Root.Q<ScrollView>("data-scroll").ScrollTo(Root.Q("data-shots"));});
                list.Add(()=>{Capture(screen.tag+"-donnees-tirs");Root.Q<ScrollView>("data-scroll").ScrollTo(Root.Q("data-heat"));});
                list.Add(()=>{Capture(screen.tag+"-donnees-chaleur");Root.Q<ScrollView>("data-scroll").ScrollTo(Root.Q("data-network"));});
                list.Add(()=>{Capture(screen.tag+"-donnees-reseau");Click("data-last-5");});
                list.Add(()=>{Capture(screen.tag+"-donnees-5-derniers");Click("data-section-Joueur");});
                list.Add(()=>{if(Root.Q("data-player-rates")==null)throw new Exception("Section Joueur absente");Capture(screen.tag+"-donnees-joueur");Root.Q<ScrollView>("data-scroll").ScrollTo(Root.Q("data-player-value"));});
                list.Add(()=>{Capture(screen.tag+"-donnees-joueur-valeur");Root.Q<ScrollView>("data-scroll").ScrollTo(Root.Q("data-player-heat"));});
                list.Add(()=>{Capture(screen.tag+"-donnees-joueur-chaleur");Click("data-section-Santé");});
                list.Add(()=>{if(Root.Q("data-health-list")==null)throw new Exception("Section Santé absente");Capture(screen.tag+"-donnees-sante");Click("data-section-Adversaire");});
                list.Add(()=>{if(Root.Q("data-opp-head")==null)throw new Exception("Section Adversaire absente");Capture(screen.tag+"-donnees-adversaire");Click("data-section-Après-match");});
                list.Add(()=>{if(Root.Q("data-post-head")==null)throw new Exception("Section Après-match absente");Capture(screen.tag+"-donnees-apres-match");Root.Q<ScrollView>("data-scroll").ScrollTo(Root.Q("data-post-compare"));});
                list.Add(()=>{Capture(screen.tag+"-donnees-apres-match-bas");Click("data-section-Recrutement");});
                list.Add(()=>{if(Root.Q("data-scout-list")==null)throw new Exception("Section Recrutement absente");Capture(screen.tag+"-donnees-recrutement");Click("data-section-Tendances");});
                list.Add(()=>{if(Root.Q("data-projection")==null)throw new Exception("Section Tendances absente");Capture(screen.tag+"-donnees-tendances");Click("data-section-Export");});
                list.Add(()=>{if(Root.Q("data-export")==null)throw new Exception("Section Export absente");Capture(screen.tag+"-donnees-export");Call("Navigate","Club");});
            }
            return list;
        }
        static List<Action> BuildTacticsRedesignSteps()
        {
            audit.AppendLine("Parcours ciblé : écran Tactique, deux résolutions natives.");
            var list=new List<Action>();list.Add(()=>{App.Career.EnsureWorld(App.Database);});
            foreach(var s in Screens){
                var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);SetField("tacticalTab","Composition");Call("Navigate","Tactique");});
                list.Add(()=>{Capture(screen.tag+"-composition");Click("Rôles");});
                list.Add(()=>{Capture(screen.tag+"-roles");Click("Coups arrêtés");});
                list.Add(()=>{Capture(screen.tag+"-cpa");Click("Avec ballon");});
                list.Add(()=>{Capture(screen.tag+"-avec-ballon");Click("Sans ballon");});
                list.Add(()=>{Capture(screen.tag+"-sans-ballon");Click("tactics-tab-Phases");});
                list.Add(()=>{Capture(screen.tag+"-phases");Click("Plans");});
                list.Add(()=>{Capture(screen.tag+"-plans");Click("Adjoint");});
                list.Add(()=>{Capture(screen.tag+"-adjoint");Click("Sans ballon");});
                list.Add(()=>{Click("tactics-formation");});
                list.Add(()=>{Capture(screen.tag+"-systemes");Root.Q("tactics-formation-sheet")?.RemoveFromHierarchy();SetField("tacticalTab","Composition");});
            }
            return list;
        }

        static List<Action> BuildFocusedTacticSteps()
        {
            bool reference=Path.GetFileName(Output).EndsWith("-before",StringComparison.Ordinal);
            audit.AppendLine("Parcours ciblé : interface du match, deux résolutions natives. Les autres écrans ne sont pas revalidés par ce parcours.");
            var list=new List<Action>();var first=Screens[0];
            list.Add(()=>{App.Career.EnsureWorld(App.Database);Resize(first.width,first.height);App.Career.life.day=App.Career.life.nextFixture;Call("Navigate","Match");});
            list.Add(()=>Click("Entrer sur le terrain"));
            list.Add(()=>{if(Root.Q<Button>("prematch-kickoff")!=null)Click("prematch-kickoff");});
            foreach(var s in Screens){
                var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Match");});
                list.Add(()=>{if(Arena==null)throw new Exception("Match absent");Arena.Paused=true;});
                list.Add(()=>{Capture(screen.tag+"-match-pause");if(!reference)Click("match-instructions-open");});
                if(!reference){
                    list.Add(()=>{Capture(screen.tag+"-consignes-rapides");AssertQuickPressing(2,true);});
                    list.Add(()=>{Arena.Paused=false;Arena.Speed=2;Click("match-instructions-open");});
                    list.Add(()=>AssertQuickPressing(1,false));
                    list.Add(()=>{Arena.Paused=true;Click("match-instructions-open");});
                    list.Add(()=>Root.Q("match-instructions").Q<ScrollView>().ScrollTo(Root.Q<Button>("quick-tactic-Directness-2")));
                    list.Add(()=>{
                        Capture(screen.tag+"-consignes-fin");float speed=Arena.Speed;Click("quick-tactic-Directness-2");
                        if(App.Career.tactic.directness!=.8f||App.Career.match.homeTactic.directness!=.8f||!Arena.Paused||Arena.Speed!=speed||Root.Q("match-instructions")!=null)
                            throw new Exception("Dernière consigne après défilement : application/pause/vitesse incorrects");
                        audit.AppendLine("Passes directes après défilement : tactique liée, pause/vitesse conservées, retour au match.");
                        Arena.Paused=false;
                    });
                    list.Add(()=>{Capture(screen.tag+"-match-retour");Arena.Paused=true;});
                }
            }
            return list;
        }

        static List<Action> BuildFocusedRecruitmentSteps()
        {
            bool reference=Path.GetFileName(Output).EndsWith("-before",StringComparison.Ordinal);
            audit.AppendLine("Parcours ciblé recrutement : navigation, postes, missions, joueurs libres et rapports ; deux résolutions natives. Aucune sauvegarde personnelle.");
            var list=new List<Action>();string role=null,searchRole=null,reportedPlayer=null;long cash=0;int missions=0;
            list.Add(()=>{
                var safe=typeof(TouchlineApp).GetProperty("VisualValidation",BindingFlags.Instance|BindingFlags.NonPublic);
                if(safe==null||!(bool)safe.GetValue(App))throw new Exception("La validation doit isoler les sauvegardes personnelles");
                App.Career.EnsureWorld(App.Database);App.Career.revealAttributes=false;
                var p=App.Database.players.First(p=>p.team!=App.Career.club&&p.team!="free"&&p.team!="retired"&&!p.team.StartsWith("academy-")&&p.age>=18);
                reportedPlayer=p.id;
                App.Career.world.reports.Add(new Touchline.Core.ScoutReport{player=p.id,club=App.Career.club,scout="Cellule de test",started=App.Career.life.day-20,due=App.Career.life.day-1,lastObserved=App.Career.life.day,confidence=90,estimate=72,potential=78,judging=15,uncertainty=3,potentialUncertainty=5,advice="Rapport de contrôle : comparer le profil et les conditions financières."});
            });
            foreach(var s in Screens){
                var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);SetField("recruitmentTab",reference?"Marché":"Synthèse");Call("Navigate","Recrutement");});
                if(!reference){
                    list.Add(()=>{
                        Capture(screen.tag+"-recrutement-synthese");
                        if(Path.GetFileName(Output).Contains("-polish"))foreach(var tab in Root.Query<Button>().ToList().Where(b=>b.name!=null&&b.name.StartsWith("recruit-tab-",StringComparison.Ordinal)))
                            if(tab.worldBound.xMin<Root.worldBound.xMin||tab.worldBound.xMax>Root.worldBound.xMax)throw new Exception("Onglet de recrutement hors écran : "+tab.text);
                        var candidate=Root.Q("recruit-hub-candidate-"+reportedPlayer);
                        if(candidate==null)throw new Exception("Le profil observé doit figurer dans les pistes connues");
                        var scroll=Root.Q<ScrollView>("recruit-observation");
                        var profile=Root.Q<Button>("recruit-hub-profile-"+reportedPlayer);
                        if(profile==null)throw new Exception("Bouton de fiche absent de la piste");
                        // Target the actual action, not the top of a potentially tall card.
                        // Run after the navigation's deferred scroll restoration (35 ms).
                        scroll.schedule.Execute(()=>scroll.ScrollTo(profile)).StartingIn(100);
                    });
                    list.Add(()=>{
                        var scroll=Root.Q<ScrollView>("recruit-observation");var profile=Root.Q<Button>("recruit-hub-profile-"+reportedPlayer);
                        audit.AppendLine("Piste : offset="+scroll.scrollOffset.y+" / "+scroll.verticalScroller.highValue+" viewport="+scroll.contentViewport.worldBound+" contenu="+scroll.contentContainer.worldBound+" fiche="+profile?.worldBound);
                        Capture(screen.tag+"-recrutement-pistes");
                        if(profile==null||!profile.worldBound.Overlaps(scroll.contentViewport.worldBound))throw new Exception("La piste connue reste hors du défilement visible");
                        Root.Q<ScrollView>("recruit-observation").scrollOffset=Vector2.zero;
                    });
                    if(Path.GetFileName(Output).Contains("-context")){
                        list.Add(()=>{var comparison=Root.Q("recruit-hub-comparison-"+reportedPlayer);if(comparison==null||comparison.resolvedStyle.whiteSpace!=WhiteSpace.Normal)throw new Exception("Comparaison absente ou texte non repliable");Root.Q<ScrollView>("recruit-observation").ScrollTo(comparison);});
                        list.Add(()=>Capture(screen.tag+"-comparaison-contextuelle"));
                        if(Path.GetFileName(Output).Contains("-budget")){
                            list.Add(()=>Call("Navigate","Finances"));
                            list.Add(()=>{var budget=Root.Q("finance-budget-explanation");if(budget==null)throw new Exception("Explication du budget absente");budget.GetFirstAncestorOfType<ScrollView>().ScrollTo(budget);});
                            list.Add(()=>Capture(screen.tag+"-budget-explique"));
                        }
                        continue;
                    }
                    if(Path.GetFileName(Output).Contains("-scroll"))continue;
                    list.Add(()=>{
                        var search=Root.Query<Button>().ToList().First(b=>b.name!=null&&b.name.StartsWith("recruit-hub-search-",StringComparison.Ordinal));
                        role=search.name.Substring("recruit-hub-search-".Length);
                        searchRole=role switch{"LM"=>"LW","RM"=>"RW","LWB"=>"LB","RWB"=>"RB","CF"=>"ST","SS"=>"ST",_=>role};Click(search.name);
                    });
                    list.Add(()=>{
                        if((string)Field("recruitRole")!=searchRole||Root.Q<ListView>("recruit-list")==null)throw new Exception("Le besoin ne filtre pas le marché au bon poste");
                        Capture(screen.tag+"-recrutement-marche");Call("SwitchRecruitTab","Synthèse");
                    });
                    if(Path.GetFileName(Output).Contains("-polish")){
                        list.Add(()=>{Click("recruit-hub-mission-"+role);Root.Q<NumberField>("scout-mission-wage").value=0;});
                        list.Add(()=>{
                            var notice=Root.Q("scout-mission-blocked");var send=Root.Q<Button>("scout-mission-send");
                            if(notice==null||notice.resolvedStyle.display==DisplayStyle.None||!Root.worldBound.Contains(notice.worldBound.min)||!Root.worldBound.Contains(notice.worldBound.max)||send.enabledSelf)throw new Exception("Le refus de mission doit être expliqué près du bouton visible");
                            Capture(screen.tag+"-recrutement-mission-plafond");Root.Q<NumberField>("scout-mission-wage").value=1000;
                            if(!send.enabledSelf||notice.style.display.value!=DisplayStyle.None)throw new Exception("Le plafond positif doit réactiver la proposition sans envoyer la mission");
                            Call("CloseModal");
                        });
                        list.Add(()=>Call("SwitchRecruitTab","Rapports"));
                        list.Add(()=>{Capture(screen.tag+"-recrutement-rapports");var action=Root.Query<Button>().ToList().First(b=>b.text=="Contacter l’agent");action.GetFirstAncestorOfType<ScrollView>().ScrollTo(action);});
                        list.Add(()=>Capture(screen.tag+"-recrutement-rapport-actions"));
                        continue;
                    }
                    list.Add(()=>{cash=App.Career.life.cash;missions=App.Career.world.scoutMissions.Count;Click("recruit-hub-mission-"+role);});
                    list.Add(()=>{
                        if(Root.Q<DropdownField>("scout-mission-role")?.value!=searchRole||App.Career.life.cash!=cash||App.Career.world.scoutMissions.Count!=missions)throw new Exception("Préparation mission : poste ou engagement financier incorrect");
                        Capture(screen.tag+"-recrutement-mission");Call("CloseModal");Click("recruit-hub-free");
                        audit.AppendLine("Besoin → marché au bon poste ; mission préremplie sans dépense avant confirmation : "+screen.tag);
                    });
                    list.Add(()=>{
                        var rows=Root.Q<ListView>("recruit-list")?.itemsSource;
                        if((string)Field("marketFilter")!="Libres"||rows==null||rows.Count==0||rows.Cast<Touchline.Core.PlayerData>().Any(p=>p.team!="free"))throw new Exception("Raccourci joueurs libres incohérent");
                        Capture(screen.tag+"-recrutement-libres");Call("SwitchRecruitTab","Synthèse");
                    });
                    list.Add(()=>{
                        Call("OpenRecruitmentMarket","Tous","Tous");Call("RecruitmentFilterSheet");
                        Root.Q<DropdownField>("recruit-country").value="Norvège";
                    });
                    list.Add(()=>{
                        var rows=Root.Q<ListView>("recruit-list")?.itemsSource;
                        var country=typeof(ClubData).GetField("country");
                        if(rows==null||country==null||!rows.Cast<PlayerData>().Any(p=>p.team=="2980")
                            ||rows.Cast<PlayerData>().Any(p=>!App.Database.clubs.Any(c=>c.id==p.team&&(string)country.GetValue(c)=="Norvège")))
                            throw new Exception("Le territoire Norvège doit inclure Bodø/Glimt sans joueurs d'autres pays");
                        Capture(screen.tag+"-recrutement-norvege");cash=App.Career.life.cash;missions=App.Career.world.scoutMissions.Count;
                        Call("NewScoutingMission");
                    });
                    list.Add(()=>{
                        if(Root.Q<DropdownField>("scout-mission-country")?.value!="Norvège"||App.Career.life.cash!=cash||App.Career.world.scoutMissions.Count!=missions)
                            throw new Exception("La mission doit conserver le territoire sans engagement préalable");
                        Capture(screen.tag+"-recrutement-mission-norvege");Call("CloseModal");Call("SwitchRecruitTab","Synthèse");
                        audit.AppendLine("Norvège : joueurs retrouvés, territoire conservé dans la mission sans dépense : "+screen.tag);
                    });
                    list.Add(()=>Click("recruit-hub-reports"));
                }else{
                    list.Add(()=>{Capture(screen.tag+"-recrutement-marche");Call("SwitchRecruitTab","Rapports");});
                }
                list.Add(()=>{
                    if(Root.Q("scout-report-"+reportedPlayer)==null)throw new Exception("Rapport connu inaccessible");
                    Capture(screen.tag+"-recrutement-rapports");
                    if(App.Career.revealAttributes)throw new Exception("Le parcours a désactivé le masquage des attributs");
                    audit.AppendLine("Rapport observé accessible, option d'attributs masqués préservée : "+screen.tag);
                });
                if(!reference){
                    list.Add(()=>{
                        var report=Root.Q("scout-report-"+reportedPlayer);
                        var agent=report.Query<Button>().ToList().Single(b=>b.text=="Contacter l’agent");
                        report.GetFirstAncestorOfType<ScrollView>().ScrollTo(agent);
                    });
                    list.Add(()=>Capture(screen.tag+"-recrutement-rapport-actions"));
                }
            }
            return list;
        }

        // film/ui-recruitment-depth… : report cards with ranges/grades, sort, generated league market, comparison.
        static List<Action> BuildFocusedDepthSteps()
        {
            audit.AppendLine("Parcours ciblé profondeur du recrutement : cartes de rapport (fourchettes, note A–E, forces/faiblesses, concurrence), tri, ligue générée Suède, comparaison ; deux résolutions natives, carrière en mémoire.");
            var list=new List<Action>();string generated=null,real=null;
            list.Add(()=>{
                var safe=typeof(TouchlineApp).GetProperty("VisualValidation",BindingFlags.Instance|BindingFlags.NonPublic);
                if(safe==null||!(bool)safe.GetValue(App))throw new Exception("La validation doit isoler les sauvegardes personnelles");
                var c=App.Career;c.EnsureWorld(App.Database);c.revealAttributes=false;
                if(!App.Database.leagues.Any(l=>GeneratedWorld.IsGeneratedLeague(l)))throw new Exception("Ligues générées absentes du catalogue chargé");
                var g=App.Database.players.First(p=>p.team.StartsWith("fic-swe1-",StringComparison.Ordinal)&&p.age>=20&&!p.Goalkeeper);generated=g.id;
                var r=App.Database.players.First(p=>p.team!=c.club&&p.team!="free"&&p.team!="retired"&&!p.team.StartsWith("academy-")&&!GeneratedWorld.IsGenerated(p.team)&&p.age>=18&&!p.Goalkeeper);real=r.id;
                int day=c.life.day;
                c.world.reports.Add(new ScoutReport{player=generated,club=c.club,scout="Cellule de test",started=day-20,due=day-1,lastObserved=day-1,confidence=90,judging=12,depth=1,estimate=60,potential=66,uncertainty=4,potentialUncertainty=7,advice="Rapport de contrôle."});
                c.world.reports.Add(new ScoutReport{player=real,club=c.club,scout="Cellule de test",started=day-200,due=day-190,lastObserved=day-190,confidence=90,judging=16,estimate=70,potential=72,uncertainty=2,potentialUncertainty=5,advice="Rapport ancien de contrôle."});
                if(!c.shortlist.Contains(generated))c.ToggleShortlist(generated);if(!c.shortlist.Contains(real))c.ToggleShortlist(real);
                c.rivalBids.Add(new RivalBid{player=real,club=App.Database.clubs.First(t=>t.id!=c.club&&t.id!=r.team&&t.playable).id,seller=r.team,day=day,decision=day+10,fee=r.value,wage=r.wage});
                audit.AppendLine("Joueur fictif "+generated+" ("+g.team+"), joueur réel "+real+" avec rapport ancien et offre rivale fictive de test.");
            });
            foreach(var s in Screens){
                var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);SetField("scoutReportFilter","Tous");SetField("recruitmentTab","Rapports");Call("Navigate","Recrutement");});
                list.Add(()=>{
                    foreach(var id in new[]{generated,real}){if(Root.Q("scout-grade-"+id)==null||Root.Q("scout-range-ability-"+id)==null)throw new Exception("Carte de rapport incomplète : "+id);}
                    if(Root.Q("scout-rival-"+real)==null)throw new Exception("Concurrence non affichée");
                    var card=App.Career.ScoutReportCard(App.Database,generated);var old=App.Career.ScoutReportCard(App.Database,real);
                    audit.AppendLine(screen.tag+" : fictif note "+card.grade+" niveau "+card.ability+" potentiel "+card.potential+" familiarité "+card.familiarityLabel+" ; ancien note "+old.grade+" niveau "+old.ability+" à actualiser="+old.stale);
                    Capture(screen.tag+"-profondeur-rapports");
                    var target=Root.Q("scout-report-"+generated);target.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(target);
                });
                list.Add(()=>{Capture(screen.tag+"-profondeur-carte-fictive");Root.Q<DropdownField>("scout-report-sort").value="Note";});
                list.Add(()=>{Capture(screen.tag+"-profondeur-tri-note");Call("OpenRecruitmentMarket","Tous","Tous");Call("RecruitmentFilterSheet");Root.Q<DropdownField>("recruit-country").value="Suède";});
                list.Add(()=>{
                    var rows=Root.Q<ListView>("recruit-list")?.itemsSource;
                    if(rows==null||!rows.Cast<PlayerData>().Any(p=>p.team.StartsWith("fic-swe1-",StringComparison.Ordinal)))throw new Exception("Le territoire Suède doit inclure la ligue générée");
                    Call("CloseModal");
                    audit.AppendLine(screen.tag+" : Suède "+rows.Count+" profils, dont "+rows.Cast<PlayerData>().Count(p=>GeneratedWorld.IsGenerated(p.team))+" fictifs.");
                    Capture(screen.tag+"-profondeur-marche-suede");Call("ComparePlayer",generated);
                });
                list.Add(()=>{if(Root.Q("player-comparison")==null)throw new Exception("Comparaison absente");Capture(screen.tag+"-profondeur-comparaison");Call("CloseModal");});
            }
            return list;
        }

        // film/ui-recruitment-cell… : scouting department, assignment, recommendations, report personality/interest,
        // signings' settling and the negotiation's interest line. Synthetic in-memory data, never a personal save.
        static List<Action> BuildFocusedCellSteps()
        {
            audit.AppendLine("Parcours ciblé cellule de recrutement : recruteurs et affectation, recommandations, personnalité/intérêt dans le rapport, intégration des recrues, intérêt en négociation ; deux résolutions natives, données synthétiques en mémoire.");
            var list=new List<Action>();string target=null,local=null,extraKey=null;
            list.Add(()=>{
                var safe=typeof(TouchlineApp).GetProperty("VisualValidation",BindingFlags.Instance|BindingFlags.NonPublic);
                if(safe==null||!(bool)safe.GetValue(App))throw new Exception("La validation doit isoler les sauvegardes personnelles");
                var c=App.Career;var db=App.Database;c.EnsureWorld(db);c.revealAttributes=false;c.match=null;c.world.managerStatus="employed";c.EnsureStaffMarket(db);
                string home=ScoutingGeography.Country(db,db.clubs.First(x=>x.id==c.club));
                string abroad=home=="Espagne"?"Italie":"Espagne";
                var abroadClubs=new HashSet<string>(ScoutingGeography.ClubIds(db,abroad));var homeClubs=new HashSet<string>(ScoutingGeography.ClubIds(db,home));
                bool Usable(PlayerData p)=>p.team!=c.club&&p.age>=20&&p.age<=28&&!p.Goalkeeper&&p.wage>0;
                var t=db.players.Where(p=>abroadClubs.Contains(p.team)&&Usable(p)).OrderByDescending(p=>p.rating).First();target=t.id;
                var l=db.players.Where(p=>homeClubs.Contains(p.team)&&Usable(p)).OrderByDescending(p=>p.rating).First();local=l.id;
                if(c.ScoutSlots<2)throw new Exception("Le club de validation doit pouvoir employer deux recruteurs");
                var extra=c.staffMarket.First(m=>m.role=="scout"&&m.club==null);extra.club=c.club;extra.wage=Math.Max(extra.wage,400);extra.until=c.life.day+700;c.life.staff.members.Add(extra);extraKey=extra.id;
                c.AssignScout(db,c.ScoutingDepartment(db).First(x=>x.chief).key,"needs");c.AssignScout(db,extraKey,"territory",abroad);
                c.scoutRegions.Add(new ScoutRegionKnowledge{staff=extraKey,country=abroad,level=46});
                int day=c.life.day;
                c.world.reports.Add(new ScoutReport{player=target,club=c.club,scout=extra.name,mission="assign-"+extraKey,started=day-25,due=day-2,lastObserved=day-2,confidence=90,judging=extra.judging,depth=1,estimate=t.rating+t.development,potential=Math.Max(t.potential,t.rating),uncertainty=2.4f,potentialUncertainty=6.7f,advice="Rapport de contrôle."});
                c.world.reports.Add(new ScoutReport{player=local,club=c.club,scout=c.Staff("scout").name,started=day-40,due=day-20,lastObserved=day-20,confidence=90,judging=c.Staff("scout").judging,estimate=l.rating+l.development,potential=Math.Max(l.potential,l.rating),uncertainty=2.4f,potentialUncertainty=5.4f,advice="Rapport de contrôle."});
                c.scoutRecommendations.Add(local);c.scoutRecommendations.Add(target);
                var own=db.Squad(c.club).Where(p=>!p.Goalkeeper).OrderByDescending(p=>p.rating).Take(2).ToArray();
                c.signings.Add(new SigningRecord{player=own[0].id,from="test",fromCountry=abroad,day=day-30,settleDays=120,penalty=.05f,knowledge=90,estimate=own[0].rating+own[0].development-2,actual=own[0].rating+own[0].development});
                c.signings.Add(new SigningRecord{player=own[1].id,from="test",fromCountry=home,day=day-200,settleDays=45,penalty=.02f,knowledge=0,actual=own[1].rating+own[1].development,settled=true});
                audit.AppendLine("Cible étrangère "+target+" ("+t.team+", "+abroad+"), cible locale "+local+" ; deux recrues synthétiques ("+own[0].id+", "+own[1].id+") ; recruteur ajouté "+extraKey+".");
            });
            foreach(var s in Screens){
                var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);SetField("recruitmentTab","Synthèse");Call("Navigate","Recrutement");});
                list.Add(()=>{
                    if(Root.Q("recruit-hub-recommendation-"+target)==null)throw new Exception("Recommandation de la cellule absente");
                    if(Root.Q("recruit-hub-signings")==null)throw new Exception("Intégration des recrues absente");
                    var section=Root.Q("recruit-hub-recommendations");section.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(section);
                });
                list.Add(()=>{Capture(screen.tag+"-cellule-recommandations");var section=Root.Q("recruit-hub-signings");section.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(section);});
                list.Add(()=>{Capture(screen.tag+"-cellule-integration");SetField("recruitmentTab","Missions");Call("Navigate","Recrutement");});
                list.Add(()=>{var panel=Root.Q("scout-department");panel?.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(panel);});
                list.Add(()=>{Capture(screen.tag+"-cellule-chef");var member=Root.Q("scout-member-"+extraKey);member?.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(member);});
                list.Add(()=>{
                    if(Root.Q("scout-department")==null||Root.Q("scout-member-"+extraKey)==null||Root.Q("scout-skill-potential-"+extraKey)==null)throw new Exception("Cellule de recrutement incomplète");
                    var assignment=Root.Q<Label>("scout-assignment-"+extraKey);if(assignment==null||!assignment.text.Contains("Exploration"))throw new Exception("Affectation non affichée");
                    Capture(screen.tag+"-cellule-recruteurs");Click("scout-assign-"+extraKey);
                });
                list.Add(()=>{if(Root.Q("scout-assignment-dialog")==null||Root.Q("scout-assignment-hint")==null)throw new Exception("Dialogue d’affectation absent");Capture(screen.tag+"-cellule-affectation");Call("CloseModal");SetField("scoutReportFilter","Tous");SetField("recruitmentTab","Rapports");Call("Navigate","Recrutement");});
                list.Add(()=>{
                    foreach(var name in new[]{"scout-personality-","scout-interest-","scout-comparable-"})if(Root.Q(name+target)==null)throw new Exception("Rapport incomplet : "+name+target);
                    var card=App.Career.ScoutReportCard(App.Database,target);
                    audit.AppendLine(screen.tag+" : note "+card.grade+" niveau "+card.ability+" ambition "+card.ambition+" adaptabilité "+card.adaptability+" · "+card.comparable+" · intérêt "+card.interest);
                    var report=Root.Q("scout-report-"+target);report.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(report);
                });
                list.Add(()=>{Capture(screen.tag+"-cellule-rapport");Call("TransferDialog",target);});
                list.Add(()=>{if(Root.Q("negotiation-interest")==null)throw new Exception("Intérêt du joueur absent de la négociation");Capture(screen.tag+"-cellule-negociation");Call("CloseModal");});
            }
            return list;
        }

        static List<Action> BuildFocusedLoanSteps()
        {
            audit.AppendLine("Parcours ciblé : droits du prêteur, fiche, contrat de prêt et ancien accord. Carrière de validation en mémoire ; six captures natives, pas de sauvegarde personnelle ni d’achat exécuté.");
            var list=new List<Action>();string playerId=null,ownerName=null;Employment loan=null;TransferOffer legacy=null;long cash=0;
            list.Add(()=>{
                var validation=typeof(TouchlineApp).GetProperty("VisualValidation",BindingFlags.Instance|BindingFlags.NonPublic);
                if(validation==null||!(bool)validation.GetValue(App))throw new Exception("La carrière de validation sans sauvegarde est obligatoire");
                var career=App.Career;career.EnsureWorld(App.Database);career.match=null;career.world.managerStatus="employed";career.life.managerBanUntil=career.life.day;
                var player=App.Database.Squad(career.club).Where(p=>!p.Goalkeeper).OrderBy(p=>p.id,StringComparer.Ordinal).First();playerId=player.id;
                var owner=App.Database.clubs.Where(c=>c.id!=career.club&&c.playable).OrderBy(c=>c.id,StringComparer.Ordinal).First();ownerName=owner.name;
                loan=career.Contract(App.Database,playerId);loan.parent=owner.id;loan.parentUntil=loan.until;loan.club=career.club;loan.loanUntil=career.life.day+90;loan.until=loan.loanUntil;
                // Representative UI fixture only: borrowing does not create ownership.
                loan.terms=new MarketTerms{loanEndDay=loan.loanUntil,loanWagePercent=50,optionFee=100000};
                legacy=new TransferOffer{player=playerId,seller=career.club,destination=career.club,status="accepted",renewal=true,wage=player.wage,years=3,role="starter",due=career.life.day};
                career.world.offers.Add(legacy);cash=career.life.cash;
            });
            foreach(var s in Screens){
                var screen=s;
                list.Add(()=>{Resize(screen.width,screen.height);Call("Navigate","Club");App.PlayerProfile(playerId);});
                list.Add(()=>{
                    if(!Root.Query<Button>().ToList().Any(b=>b.text=="Contrat de prêt")||Root.Query<Button>().ToList().Any(b=>b.text=="Contrat / prolonger"))
                        throw new Exception("La fiche du joueur emprunté propose encore une prolongation");
                    Capture(screen.tag+"-fiche-joueur-prete");Click("Contrat de prêt");
                });
                list.Add(()=>{
                    var panel=Root.Q("loan-contract-ownership");var purchase=panel?.Q<Button>("loan-contract-purchase");
                    if(panel==null||purchase==null||!purchase.enabledSelf||!panel.Query<TextElement>().ToList().Any(t=>t.text==ownerName))
                        throw new Exception("Le contrat de prêt ne montre pas le propriétaire et l’option d’achat disponible");
                    audit.AppendLine(screen.tag+" : fiche sans prolongation, contrat du prêteur et option de 100 000 € accessibles.");
                    Capture(screen.tag+"-contrat-pret");Call("CloseModal");Call("TransferAgreementReview",legacy);
                });
                list.Add(()=>{
                    var sign=Root.Q<Button>("agreement-sign-transfer");
                    if(sign==null||sign.enabledSelf||!App.Career.HasActiveLoan(playerId)||loan.parent==null||App.Career.life.cash!=cash)
                        throw new Exception("L’ancien accord ne protège pas les droits ou la trésorerie du prêt");
                    audit.AppendLine(screen.tag+" : ancien accord affiché, signature désactivée, parent et trésorerie inchangés.");
                    Capture(screen.tag+"-ancien-accord-bloque");Call("CloseModal");
                });
            }
            return list;
        }

        static void AssertQuickPressing(int level,bool paused)
        {
            float expected=level==2?.8f:.5f;float speed=Arena.Speed;
            if(Arena.Paused!=paused)throw new Exception("L'ouverture des consignes a changé la pause");
            Click("quick-tactic-Pressing-"+level);
            if(App.Career.tactic.pressing!=expected||App.Career.match.homeTactic.pressing!=expected||Arena.Paused!=paused||Arena.Speed!=speed||Root.Q("match-instructions")!=null)
                throw new Exception("Consigne en deux touches : application/retour/pause/vitesse incorrects");
            audit.AppendLine("Consigne en deux touches validée : pressing "+expected.ToString(CultureInfo.InvariantCulture)+", pause "+paused+", vitesse "+speed.ToString(CultureInfo.InvariantCulture)+", retour au match.");
        }

        // Attend la fin du rendu à chaque image. Sans cela, une étape sans changement d'écran soumet des dizaines d'images d'avance
        // au rendu logiciel (4 à 6 s chacune) et l'étape suivante reste bloquée 5 à 25 minutes.
        static Texture2D syncPixel;
        static void SyncGpu()
        {
            if(target==null||!target.IsCreated())return;var previous=RenderTexture.active;RenderTexture.active=target;
            if(syncPixel==null)syncPixel=new Texture2D(1,1,TextureFormat.RGB24,false);syncPixel.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=previous;
        }

        static void Tick()
        {
            if(!SessionState.GetBool(Flag,false)||!EditorApplication.isPlaying)return;
            float now=Time.realtimeSinceStartup;if(startedAt<0){startedAt=now;Application.logMessageReceived+=(m,st,t)=>{if(log.Length<200000)log.AppendLine(t+": "+m+(t==LogType.Exception?"\n"+st:""));};}
            SyncGpu();
            if(TouchlineApp.Instance==null){if(now-startedAt>BootTimeoutSeconds)Finish("TouchlineApp absent");return;}
            if(now-startedAt>(IsAudit?6900:RefonteFilm?RefonteTimeoutSeconds:RunTimeoutSeconds)){Finish("délai dépassé à l'étape "+stage);return;}
            if(++frames<(IsAudit?FocusedStepFrames:RefonteFilm?RefonteStepFrames:FocusedTactics||FocusedRecruitment||FocusedLoan||FocusedNegotiation||FocusedBoard||FocusedCups||FocusedDepth||FocusedCareer||FocusedImmersion||FocusedTv||FocusedImmersionFilm||FocusedFold||FocusedMatchBugs||FocusedCine?FocusedStepFrames:StepFrames)||now-stepAt<StepSeconds)return;frames=0;stepAt=now;
            steps??=BuildSteps();
            if(stage<0)stage=0;
            if(stage>=steps.Count){Finish(failures==0?null:failures+" étape(s) en échec");return;}
            File.AppendAllText(Path.Combine(Output,"progress.txt"),DateTime.UtcNow.ToString("O")+" START "+stage+"\n");
            var timer=System.Diagnostics.Stopwatch.StartNew();
            try{steps[stage]();}
            catch(Exception e){failures++;var inner=e is TargetInvocationException t&&t.InnerException!=null?t.InnerException:e;audit.AppendLine("ERREUR étape "+stage+" : "+inner.Message);Debug.LogException(inner);}
            File.AppendAllText(Path.Combine(Output,"progress.txt"),DateTime.UtcNow.ToString("O")+" END "+stage+" "+timer.ElapsedMilliseconds+" ms\n");
            File.WriteAllText(Path.Combine(Output,"audit-progress.txt"),audit.ToString());stage++;
        }

        static void Finish(string failure)
        {
            SessionState.SetBool(Flag,false);
            if(IsAudit){try{var gate=AuditFinish();if(failure==null)failure=gate;}catch(Exception e){Debug.LogException(e);}}
            try{
                File.WriteAllText(Path.Combine(Output,"audit.txt"),"Audit d'interface Touchline · 1 dp = "+DevicePixelsPerDp+" px physiques · seuils : cible tactile "+MinTouchDp+" dp, texte "+MinTextSp+" sp\n"+(failure!=null?"ÉCHEC : "+failure+"\n":"")+"\n"+audit);
                File.WriteAllText(Path.Combine(Output,"unity-messages.txt"),log.ToString());
            }catch(Exception e){Debug.LogException(e);}
            Debug.Log(failure==null?"TOUCHLINE_UI_SCREENS_OK "+Output:"TOUCHLINE_UI_SCREENS_FAILED "+failure);
            EditorApplication.Exit(failure==null?0:1);
        }

        // Générique TV (film/ui-tv…) : vidéo image par image à 30 i/s (horloge du générique positionnée à chaque image),
        // pour un vrai match de Ligue 1 (le prochain du club) et un vrai match de Premier League du calendrier,
        // puis quelques captures pliées/dépliées. Le workflow encode tv-*/frame-%04d.jpg en MP4.
        const int TvFilmFps=24; // 24 i/s : un clip tient dans le délai du tournage logiciel (~9 s par image)
        const float TvFilmSeconds=12f;const int TvFilmWidth=1092,TvFilmHeight=984; // moitié de l'écran déplié
        // Bugs de match signalés (film/ui-matchbugs…) : direct, replay de but, célébration et vestiaire, plié (1080×2520) et
        // déplié (2448×1848). Le plié passe d'abord : le film garde au moins ces images s'il atteint le délai.
        static List<Action> BuildMatchBugsSteps()
        {
            var list=new List<Action>();int waited=0;
            list.Add(()=>{App.Career.EnsureWorld(App.Database);Resize(1080,2520);Call("FilmStartMatch");});
            list.Add(()=>{if(!(bool)Call("FilmMatchReady")&&++waited<ImmersionWaitSteps)stage--;});
            list.Add(()=>{});list.Add(()=>{Call("FinishTvIntro",false);Call("CloseScene",false);Call("Navigate","Match");});list.Add(()=>{});
            // La présentation d'avant-match recouvre tout : coup d'envoi, puis pause.
            list.Add(()=>{if(Root.Q<Button>("prematch-kickoff")!=null)Click("prematch-kickoff");});list.Add(()=>{});
            list.Add(()=>{Call("CloseScene",false);Arena.Paused=true;if(Root.Q("prematch-presentation")!=null)throw new Exception("Présentation d'avant-match encore affichée");});list.Add(()=>{});
            list.Add(()=>Capture("plie-direct"));
            // Historique d'une attaque puis but : le ralenti démarre comme en match (présentation seule).
            list.Add(()=>{var m=Arena.Simulation.State;Arena.SetAutomaticGoalReplays(true);
                void Frame(float x,float z){m.clock+=.1f;m.ball.owner=null;m.ball.position=m.ball.previous=new Point(x,z);Arena.RenderFrame(.1f);}
                for(int i=0;i<30;i++)Frame(30+i*.75f,8-i*.25f);
                m.score[0]++;for(int i=0;i<15&&!Arena.GoalReplayActive;i++)Frame(53,.5f);
                if(!Arena.GoalReplayActive)throw new Exception("Replay non déclenché");Arena.RenderFrame(1.2f);});
            list.Add(()=>{});list.Add(()=>Capture("plie-replay-1"));
            list.Add(()=>Arena.RenderFrame(1.5f));list.Add(()=>{});list.Add(()=>Capture("plie-replay-2"));
            list.Add(()=>{Resize(2448,1848);});list.Add(()=>{});list.Add(()=>Capture("fold-replay"));
            list.Add(()=>{Arena.SkipGoalReplay();Resize(1080,2520);if(!Arena.FilmCeremony("but"))throw new Exception("Célébration non lancée");});
            foreach(var t in new[]{2f,4f,6.5f}){var time=t;list.Add(()=>Arena.CeremonySeek(time-.2f));list.Add(()=>Arena.CeremonySeek(time));list.Add(()=>{});
                list.Add(()=>Capture("plie-celebration-"+time.ToString("0.0",CultureInfo.InvariantCulture)));}
            list.Add(()=>{Arena.SkipCeremony();});
            foreach(var s in new[]{("plie",1080,2520),("fold",2448,1848)}){var screen=s;
                list.Add(()=>{Resize(screen.Item2,screen.Item3);Call("FilmLocker");});list.Add(()=>{});list.Add(()=>Call("TvSceneSeek",4f));list.Add(()=>{});
                list.Add(()=>{Capture(screen.Item1+"-vestiaire");Call("CloseScene",false);});}
            list.Add(()=>{Resize(2448,1848);Call("Navigate","Match");});list.Add(()=>{});
            list.Add(()=>Capture("fold-direct"));
            return list;
        }

        // Cinématique de but pré-calculée (film/ui-cine…) : la vidéo teintée remplace la vue 3D, plié (1080×2520, but des
        // recevants) puis déplié (2448×1848, but des visiteurs), et la vue 3D revient quand on la passe.
        static List<Action> BuildCinematicSteps()
        {
            var list=new List<Action>();int waited=0;
            list.Add(()=>{App.Career.EnsureWorld(App.Database);Resize(1080,2520);Call("FilmStartMatch");});
            list.Add(()=>{if(!(bool)Call("FilmMatchReady")&&++waited<ImmersionWaitSteps)stage--;});
            list.Add(()=>{});list.Add(()=>{Call("FinishTvIntro",false);Call("CloseScene",false);Call("Navigate","Match");});list.Add(()=>{});
            list.Add(()=>{if(Root.Q<Button>("prematch-kickoff")!=null)Click("prematch-kickoff");});list.Add(()=>{});
            list.Add(()=>{Call("CloseScene",false);Arena.Paused=true;});list.Add(()=>{});
            list.Add(()=>Capture("plie-direct"));
            foreach(var s in new[]{("plie",1080,2520,0),("fold",2448,1848,1)}){var screen=s;
                list.Add(()=>Resize(screen.Item2,screen.Item3));list.Add(()=>{});list.Add(()=>{});
                // Rendu logiciel : une image du film dure plusieurs secondes réelles, la vidéo est donc ralentie.
                list.Add(()=>{GoalCinematic.StallTimeout=120;GoalCinematic.PlaybackSpeed=.02f;waited=0;if(!Arena.FilmGoalClip(screen.Item4))throw new Exception("Cinématique non lancée ("+screen.Item1+")");});
                list.Add(()=>{if(Arena.GoalClipActive&&!Arena.GoalClipShown&&++waited<ImmersionWaitSteps)stage--;});
                list.Add(()=>{if(!Arena.GoalClipShown)throw new Exception("Cinématique sans image ("+screen.Item1+")");});list.Add(()=>{});
                list.Add(()=>Capture(screen.Item1+"-cinematique"));
                list.Add(()=>{if(!Arena.InMatchCeremony)throw new Exception("Cinématique non passable");Arena.SkipCeremony();if(Arena.GoalClipActive)throw new Exception("Cinématique encore active après le tap");});
                list.Add(()=>{});list.Add(()=>{});
                list.Add(()=>Capture(screen.Item1+"-retour"));
            }
            return list;
        }

        static List<Action> BuildTvIntroSteps()
        {
            var list=new List<Action>();
            Fixture Ligue1()=>App.Career.NextFixture();
            Fixture PremierLeague()=>App.Career.world.fixtures.Where(f=>f.league=="eng.1"&&!f.played).OrderBy(f=>f.day).First();
            list.Add(()=>{App.Career.EnsureWorld(App.Database);});
            string film=Path.GetFileName(Output);
            foreach(var (clip,pick) in new (string,Func<Fixture>)[]{("tv-ligue1",Ligue1),("tv-premier-league",PremierLeague)}){
                if(film.Contains("-pl")&&clip=="tv-ligue1"||film.Contains("-l1")&&clip=="tv-premier-league")continue; // un clip par film (délai)
                string folder=null;int frames=Mathf.RoundToInt(TvFilmSeconds*TvFilmFps);
                list.Add(()=>{Resize(TvFilmWidth,TvFilmHeight);var f=pick();audit.AppendLine(clip+" : "+f.league+" "+f.home+" - "+f.away+" ("+f.id+")");folder=Path.Combine(Output,clip);Directory.CreateDirectory(folder);Call("FilmTvIntro",f);});list.Add(()=>{});
                for(int i=0;i<=frames;i++){int index=i;list.Add(()=>{if(index>0)CaptureJpg(Path.Combine(folder,"frame-"+(index-1).ToString("0000")+".jpg"));if(index<frames)Call("TvIntroSeek",(float)index/TvFilmFps);});}
                foreach(var s in Screens){var screen=s;foreach(var t in new[]{3.7f,6.1f}){var time=t;
                    list.Add(()=>Resize(screen.width,screen.height));list.Add(()=>{});
                    list.Add(()=>Call("TvIntroSeek",time));
                    list.Add(()=>Capture(screen.tag+"-"+clip+"-"+time.ToString("0.0",CultureInfo.InvariantCulture)));}}
                list.Add(()=>Call("FinishTvIntro",false));
            }
            return list;
        }
        // Immersion (film/ui-imm-pres|interview|vestiaire…) : vrai match de la carrière (stade 3D derrière l'interface),
        // présentation bord terrain, interview ou causerie, image par image à 15 i/s (fps.txt lu par le workflow).
        const int ImmersionFps=15;const int ImmersionWaitSteps=240;
        // Interview 3D (plateau bord terrain) : rendu 3D logiciel lent, 8 i/s ; qualité haute pour la profondeur de champ.
        const int InterviewFps=8,InterviewQuality=2;const float InterviewLength=5.8f,InterviewQuestionShot=5.7f,InterviewReplyShot=4.6f;
        static List<Action> BuildImmersionFilmSteps()
        {
            if(Path.GetFileName(Output).Contains("ceremon"))return BuildCeremonyFilmSteps();
            var list=new List<Action>();string film=Path.GetFileName(Output);int waited=0;
            string kind=film.Contains("interview")?"interview":film.Contains("vestiaire")?"vestiaire":"presentation";
            // …-dolly : seulement les travellings bord terrain (4,4 à 9,3 s), à 6 i/s et en plus petit : le rendu 3D logiciel de la CI prend ~1 min par image.
            bool dolly=film.Contains("dolly");bool brief=film.Contains("court");int fps=dolly?6:kind=="interview"?(brief?1:InterviewFps):ImmersionFps;/* …-court : interview à 1 i/s */if(kind=="interview")PlayerPrefs.SetInt("render-quality",InterviewQuality);float from=dolly?4.4f:0;
            list.Add(()=>{App.Career.EnsureWorld(App.Database);if(dolly)Resize(TvFilmWidth*2/3,TvFilmHeight*2/3);else Resize(TvFilmWidth,TvFilmHeight);Call("FilmStartMatch");});
            list.Add(()=>{if(!(bool)Call("FilmMatchReady")&&++waited<ImmersionWaitSteps)stage--;}); // attend la construction de l'arène
            list.Add(()=>{});list.Add(()=>{});
            string folder=Path.Combine(Output,"tv-imm-"+kind);
            list.Add(()=>{Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"fps.txt"),fps.ToString());audit.AppendLine("immersion "+kind+" : "+App.Career.match.home+" - "+App.Career.match.away);
                if(kind=="interview"){Call("FilmInterview");audit.AppendLine((string)Call("FilmInterviewBudget"));}else if(kind=="vestiaire")Call("FilmLocker");});
            // (durée, instant de la réponse simulée ; -1 = aucune)
            float length=dolly?4.9f:kind=="presentation"?12f:kind=="interview"?InterviewLength:6f,answerAt=kind=="presentation"?-1:3f;
            // …-main : seulement les plans fixes et le gros plan de la main sur le micro (contrôle rapide de la prise).
            bool handOnly=kind=="interview"&&film.Contains("-main");
            int frames=handOnly?0:Mathf.RoundToInt(length*fps);
            if(handOnly)list.Add(()=>{Call("TvSceneSeek",3f);Call("FilmAnswer",1);}); // une réponse donnée : le plan « réponse » existe
            for(int i=0;i<=frames;i++){int index=i;list.Add(()=>{
                if(index>0)CaptureJpg(Path.Combine(folder,"frame-"+(index-1).ToString("0000")+".jpg"));if(index>=frames)return;
                float t=from+(float)index/fps;if(answerAt>=0&&index==Mathf.RoundToInt(answerAt*fps))Call("FilmAnswer",1);
                Call(kind=="presentation"?"TvIntroSeek":"TvSceneSeek",t);});}
            if(kind=="interview"&&!handOnly)foreach(var shot in new[]{("plie",.6f,"large"),("plie",InterviewQuestionShot,"question"),("plie",InterviewReplyShot,"reponse"),("deplie",InterviewReplyShot,"reponse"),("deplie",InterviewQuestionShot,"question"),("deplie",.6f,"large")}){
                var screen=Screens.First(x=>x.tag==shot.Item1);var at=shot.Item2;var name=screen.tag+"-imm-interview-"+shot.Item3;
                list.Add(()=>Resize(screen.width,screen.height));list.Add(()=>{});list.Add(()=>Call("TvSceneSeek",at));list.Add(()=>{});list.Add(()=>Capture(name));}
            if(kind=="interview")foreach(var shot in new[]{(InterviewReplyShot,"reponse"),(InterviewQuestionShot,"question")}){var at=shot.Item1;var name="deplie-imm-interview-main-"+shot.Item2;var screen=Screens.First(x=>x.tag=="deplie");
                list.Add(()=>{Resize(screen.width,screen.height);Call("FilmInterviewHand",true);});list.Add(()=>{});list.Add(()=>Call("TvSceneSeek",at));list.Add(()=>{});list.Add(()=>{Capture(name);Call("FilmInterviewHand",false);});}
            else if(!dolly)foreach(var s in Screens){var screen=s;
                list.Add(()=>Resize(screen.width,screen.height));list.Add(()=>{});
                list.Add(()=>Call(kind=="presentation"?"TvIntroSeek":"TvSceneSeek",kind=="presentation"?6.2f:length-.2f));
                list.Add(()=>Capture(screen.tag+"-imm-"+kind));}
            return list;
        }
        // Cérémonies (film/ui-imm-ceremonies-<tunnel|but|fin…>-<n>) : sortie du tunnel, célébration de but, fin de match,
        // horloge de la scène imposée image par image (2 i/s, demi-écran déplié), puis une capture pliée et dépliée par scène.
        const int CeremonyFps=2;
        static List<Action> BuildCeremonyFilmSteps()
        {
            var list=new List<Action>();string film=Path.GetFileName(Output);int waited=0;
            // (nom, scène, captures dépliées (s) ; la dernière aussi pliée)
            var kinds=new[]{("tunnel","walkout",new[]{3.5f,9.6f}),("but","but",new[]{2.5f,6.5f}),("fin","fin",new[]{5f,9.5f})}.Where(k=>film.Contains(k.Item1)).ToList();
            if(kinds.Count==0)throw new Exception("Scène absente du nom : tunnel, but ou fin");
            list.Add(()=>{App.Career.EnsureWorld(App.Database);Resize(TvFilmWidth,TvFilmHeight);Call("FilmStartMatch");});
            list.Add(()=>{if(!(bool)Call("FilmMatchReady")&&++waited<ImmersionWaitSteps)stage--;});
            list.Add(()=>{});list.Add(()=>{});
            list.Add(()=>{Call("FinishTvIntro",false);audit.AppendLine("cérémonies : "+App.Career.match.home+" - "+App.Career.match.away+" stade "+(Arena.BowlVariant??"procédural"));});
            foreach(var (name,scene,stills) in kinds){
                string folder=Path.Combine(Output,"tv-imm-"+name);float length=0;var frames=new List<float>();
                list.Add(()=>{Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"fps.txt"),(film.Contains("-1ips")?1:CeremonyFps).ToString());
                    if(!(bool)Call("FilmCeremony",scene))throw new Exception("Cérémonie non lancée : "+scene);length=(float)Call("FilmCeremonyLength");audit.AppendLine(name+" : "+length.ToString("0.0",CultureInfo.InvariantCulture)+" s");});
                int fps=film.Contains("-1ips")?1:CeremonyFps; // …-1ips : une image par seconde (délai de 3 300 s du film)
                int count=Mathf.CeilToInt(14f*fps); // au plus 14 s (scène plus courte : dernières images figées sur sa fin)
                for(int i=0;i<=count;i++){int index=i;list.Add(()=>{
                    if(index>0&&(index-1f)/fps<=length)CaptureJpg(Path.Combine(folder,"frame-"+(index-1).ToString("0000")+".jpg"));
                    if(index<count&&(float)index/fps<=length)Call("FilmCeremonySeek",Mathf.Min((float)index/fps,length-.05f));});}
                for(int k=0;k<stills.Length;k++){float at=stills[k];foreach(var s in Screens){var screen=s;if(screen.tag=="plie"&&k<stills.Length-1)continue;
                    list.Add(()=>Resize(screen.width,screen.height));list.Add(()=>Call("FilmCeremonySeek",at));list.Add(()=>{});list.Add(()=>Capture(screen.tag+"-imm-"+name+"-"+at.ToString("0.0",CultureInfo.InvariantCulture)));}}
                list.Add(()=>{Resize(TvFilmWidth,TvFilmHeight);if(scene=="walkout")Call("CloseScene",false);else Arena.SkipCeremony();});
            }
            return list;
        }
        static void CaptureJpg(string path)
        {
            var previous=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToJPG(90));
            UnityEngine.Object.Destroy(image);RenderTexture.active=previous;
        }
        static void Capture(string name)
        {
            var previous=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);RenderTexture.active=previous;Audit(name);
        }

        static bool Visible(VisualElement e)
        {
            for(var v=e;v!=null;v=v.parent)if(v.resolvedStyle.display==DisplayStyle.None||v.resolvedStyle.visibility==Visibility.Hidden||v.resolvedStyle.opacity<.05f)return false;
            return true;
        }
        static string Short(string text){text=(text??"").Replace("\n"," / ");return text.Length>48?text.Substring(0,47)+"…":text;}

        // Mesure ce qui est réellement affiché : boutons trop petits pour un doigt,
        // textes trop petits, éléments coupés par le bord de l'écran.
        public static void Audit(string name)
        {
            var c=CultureInfo.InvariantCulture;var root=Root;var screen=root.worldBound;float dp=Document.panelSettings.scale/DevicePixelsPerDp;
            var buttons=root.Query<Button>().ToList().Where(b=>Visible(b)&&b.worldBound.width>1&&b.worldBound.height>1&&b.worldBound.Overlaps(screen)).ToList();
            var small=buttons.Where(b=>b.worldBound.height*dp<MinTouchDp-.5f||b.worldBound.width*dp<MinTouchDp-.5f).ToList();
            var texts=root.Query<TextElement>().ToList().Where(t=>Visible(t)&&!string.IsNullOrWhiteSpace(t.text)&&t.worldBound.Overlaps(screen)).ToList();
            var tiny=texts.Where(t=>t.resolvedStyle.fontSize*dp<MinTextSp-.05f).ToList();
            var clipped=texts.Where(t=>t.worldBound.xMax>screen.xMax+1||t.worldBound.xMin<screen.xMin-1).ToList();
            float minFont=texts.Count==0?0:texts.Min(t=>t.resolvedStyle.fontSize)*dp;
            audit.AppendLine("## "+name+" · "+target.width+"×"+target.height+" px · échelle "+Document.panelSettings.scale.ToString("0.00",c)+" · 1 unité UI = "+dp.ToString("0.00",c)+" dp · largeur logique "+screen.width.ToString("0",c)+" · hauteur "+screen.height.ToString("0",c));
            audit.AppendLine("   boutons visibles "+buttons.Count+" · < "+MinTouchDp+" dp : "+small.Count+" · textes "+texts.Count+" · < "+MinTextSp+" sp : "+tiny.Count+" · plus petit texte "+minFont.ToString("0.0",c)+" sp · coupés au bord : "+clipped.Count);
            foreach(var g in small.GroupBy(b=>Short(string.IsNullOrEmpty(b.text)?"#"+b.name:b.text)).Take(25)){var b=g.First();audit.AppendLine("   petit bouton ×"+g.Count()+" « "+g.Key+" » "+(b.worldBound.width*dp).ToString("0",c)+"×"+(b.worldBound.height*dp).ToString("0",c)+" dp");}
            foreach(var g in tiny.GroupBy(t=>string.Join(".",t.GetClasses().Take(2))+" "+(t.resolvedStyle.fontSize*dp).ToString("0.0",c)+" sp").OrderBy(g=>g.Key).Take(20))audit.AppendLine("   petit texte ×"+g.Count()+" ["+g.Key+"] ex. « "+Short(g.First().text)+" »");
            foreach(var t in clipped.Take(10))audit.AppendLine("   coupé « "+Short(t.text)+" » x "+t.worldBound.xMin.ToString("0",c)+"–"+t.worldBound.xMax.ToString("0",c));
            audit.AppendLine();
        }
    }
}
