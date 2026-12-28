using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        PortraitStore portraits;
        bool PlayerManagementAvailable=>(Career.world==null||Career.world.managerStatus=="employed")&&(Career.match==null||Career.match.finished)&&Career.life.managerBanUntil<=Career.life.day;
        Button PlayerManagementButton(VisualElement parent,string text,Action action)
        {
            var button=Button(parent,text,action);button.SetEnabled(PlayerManagementAvailable);
            if(!PlayerManagementAvailable)button.tooltip=Career.world!=null&&Career.world.managerStatus!="employed"?"Vous n’êtes plus en poste dans ce club.":Career.match?.finished==false?"Cette décision sera disponible après le match.":"L’adjoint gère les décisions jusqu’à votre retour de suspension.";
            return button;
        }
        float PlayerFitness(PlayerData p)=>Career.match?.actors.FirstOrDefault(a=>a.id==p.id)?.fitness??p.fitness;
        string profileStartTab; // onglet ouvert au prochain affichage d’une fiche (QA, liens directs)
        public void PlayerProfile(string id)=>PlayerProfile(id,null);
        string[] profileSiblings; // liste d'origine de la prochaine fiche : Précédent / Suivant sans refermer
        void ProfileFromList(System.Collections.Generic.IEnumerable<string> ids,string id){profileSiblings=ids.ToArray();PlayerProfile(id);}
        public void PlayerProfile(string id,Action returnToContext,string returnLabel="Retour à l’analyse")
        {
            var siblings=profileSiblings;profileSiblings=null;if(siblings!=null&&Array.IndexOf(siblings,id)<0)siblings=null;
            var p=Database.Find(id);if(p==null){Message("Ce joueur n’est plus disponible dans la base.");return;}
            if(arena!=null)arena.Paused=true;
            UseSquadStyles();string currentTab=null;void Reopen(){profileSiblings=siblings;profileStartTab=currentTab;PlayerProfile(id,returnToContext,returnLabel);}
            var panel=Modal(p.name);panel.AddToClassList("player-profile");panel.name="player-profile";panel.Children().First().AddToClassList("profile-top");
            int knowledge=Career.world==null?(p.team==Career.club||Career.revealAttributes?100:0):Career.Knowledge(id);
            bool own=p.team==Career.club;
            var hero=Row(panel,"profile-hero");var portrait=new VisualElement();portrait.AddToClassList("profile-portrait");hero.Add(portrait);
            var initials=string.Concat(p.name.Split(' ').Where(s=>s.Length>0).Take(2).Select(s=>s.Substring(0,1)));Text(portrait,initials,"portrait-initials");Text(portrait,"Sans portrait","portrait-missing");
            void ShirtNumber(){if(p.number>0&&p.team!="retired")Text(portrait,p.number.ToString(),"tl-shirt-number").name="profile-shirt-number";}ShirtNumber();
            portraits??=gameObject.AddComponent<PortraitStore>();var credit=portraits.Credit(id);var creditLine=new Label(credit??"");creditLine.AddToClassList("profile-photo-credit");creditLine.name="photo-credit";creditLine.style.display=DisplayStyle.None;portraits.Load(id,texture=>{if(texture==null)return;portrait.Clear();var image=new Image{image=texture,scaleMode=ScaleMode.ScaleAndCrop,name="player-photo"};image.style.flexGrow=1;image.style.width=Length.Percent(100);image.style.height=Length.Percent(100);portrait.Add(image);creditLine.style.display=credit!=null?DisplayStyle.Flex:DisplayStyle.None;ShirtNumber();});
            var identity=new VisualElement();identity.AddToClassList("profile-identity");hero.Add(identity);identity.Add(creditLine);
            Text(identity,p.team=="retired"?"Retraité":ClubName(p.team),"profile-club");Text(identity,p.age+" ans"+(p.heightCm>0?" · "+(p.heightCm/100f).ToString("0.00",French)+" m":"")+" · "+Core.Career.NationLabel(p.nationality),"muted");Text(identity,ProfilePositionText(p)+" · "+(string.IsNullOrEmpty(p.preferredFoot)?"Pied non renseigné":"Pied "+(p.preferredFoot=="Left"?"gauche":p.preferredFoot=="Right"?"droit":p.preferredFoot.ToLower(French))),"muted").name="profile-positions";var repertoire=Core.FootballPositions.Repertoire(p).ToList();if(repertoire.Count>0){var badges=new VisualElement{name="profile-position-badges"};badges.AddToClassList("position-badges");identity.Add(badges);foreach(var role in repertoire.Take(MaxPositionBadges)){var badge=new Label(FrenchFootballPositions.Short(role.Key));badge.AddToClassList("position-badge");badge.AddToClassList(role.Value==Core.PositionFamiliarity.Natural?"position-natural":role.Value==Core.PositionFamiliarity.Accomplished?"position-accomplished":"position-competent");badge.tooltip=FrenchFootballPositions.Label(role.Key)+" · "+Core.PositionFamiliarity.Label(role.Value);badges.Add(badge);}if(repertoire.Count>MaxPositionBadges){var more=new Label("+"+(repertoire.Count-MaxPositionBadges));more.AddToClassList("position-badge");more.AddToClassList("position-more");more.tooltip=string.Join(", ",repertoire.Skip(MaxPositionBadges).Select(r=>FrenchFootballPositions.Label(r.Key)));badges.Add(more);}}
            ProfileOrigin(identity,p);
            float baseline=Database.Squad(Career.club).OrderByDescending(x=>x.rating+x.development).Take(11).Select(x=>x.rating+x.development).DefaultIfEmpty(65).Average();
            var report=Career.ReportFor(id);float level=Career.world!=null?Career.AssessedLevel(Database,id):p.rating+p.development;
            var evaluation=new VisualElement();evaluation.AddToClassList("profile-evaluation");hero.Add(evaluation);
            if(p.team=="retired")Text(evaluation,"Carrière de joueur terminée","profile-stars");
            else{
                Text(evaluation,knowledge>=40?Stars(level,baseline)+"  Niveau dans votre club":"Niveau à observer","profile-stars");
                Text(evaluation,knowledge>=65?Stars(Career.AssessedLevel(Database,id,true),baseline)+"  Potentiel estimé · incertain":"Potentiel encore incertain","profile-potential");
            }
            {var listingText=Career.world==null?null:Career.ListingLabel(id);if(listingText!=null){var tag=Text(evaluation,listingText+" · "+Career.ListingReasonLabel(id),"profile-listing");tag.name="profile-listing";tag.AddToClassList("tl-text-orange");tag.style.whiteSpace=WhiteSpace.Normal;}}
            VisualElement kpis=null;if(p.team!="retired"){ProfileKpis(panel,p,own);kpis=panel.Q("profile-kpis");}
            bool constrained=root.ClassListContains("narrow")||root.ClassListContains("short-wide")||root.ClassListContains("compact");
            if(kpis!=null&&!constrained){var top=panel.Children().First();top.Insert(1,kpis);} // large écran : Forme, Condition, Valeur dans la barre de titre
            float screenHeight=root.layout.height;
            bool heroScrolls=constrained||screenHeight>0&&screenHeight<ProfileShortHeight; // Fold déplié : l'identité défile avec la vue d'ensemble
            var tabs=new VisualElement{name="profile-tab-scroll"};tabs.AddToClassList("profile-tabs");tabs.AddToClassList("sq-tabs");panel.Add(tabs);var body=Scroll(panel);body.name="profile-body";body.AddToClassList("profile-body");
            void Show(string requested){var tab=ProfileBrowse.Tab(requested);currentTab=tab;foreach(var button in tabs.Query<Button>().ToList())button.EnableInClassList("active",button.name=="profile-tab-"+tab);body.Clear();body.scrollOffset=Vector2.zero;
                // Peu de hauteur : identité sur le seul aperçu (le nom reste dans la barre de titre), les autres onglets gardent toute la place.
                if(heroScrolls){hero.RemoveFromHierarchy();if(constrained)kpis?.RemoveFromHierarchy();if(tab==ProfileBrowse.Overview){body.Add(hero);if(constrained&&kpis!=null)body.Add(kpis);}}
                body.name="profile-body";
                VisualElement Section(string name){var e=new VisualElement{name=name};body.Add(e);return e;}
                switch(tab){
                    case ProfileBrowse.Attributes:ProfileAttributes(body,p,knowledge);break;
                    case ProfileBrowse.Season:ProfileStats(Section("profile-season-stats"),p);ProfileNotes(Section("profile-season-notes"),p);break;
                    case ProfileBrowse.Career:ProfileCareer(body,p);break;
                    case ProfileBrowse.Contract:ProfileContract(Section("profile-contract"),p);var talk=Section("profile-relations");Text(talk,"Relations","section-title");ProfileRelations(talk,p);break;
                    case ProfileBrowse.Sources:ProfileProvenance(body,p,knowledge);break;
                    default:ProfileOverview(body,p,knowledge);
                        if(p.team==Career.club){var progress=Section("profile-progress");Text(progress,"Progression","section-title");ProfileProgress(progress,p);}
                        Button(body,"Sources et fiabilité des données",()=>Show(ProfileBrowse.Sources)).name="profile-sources-link";body.Q<Button>("profile-sources-link").AddToClassList("sq-link");break;
                }
                AnimateEntry(body);
            }
            foreach(var (key,label) in new[]{(ProfileBrowse.Overview,"Aperçu"),(ProfileBrowse.Attributes,"Attributs"),(ProfileBrowse.Season,"Saison"),(ProfileBrowse.Career,"Carrière"),(ProfileBrowse.Contract,"Contrat")})Button(tabs,label,()=>Show(key)).name="profile-tab-"+key;
            Show(profileStartTab);profileStartTab=null;
            if(siblings!=null&&siblings.Length>1){
                var top=panel.Children().First();var close=top.Children().OfType<Button>().Last();var pager=new VisualElement{name="profile-pager"};pager.AddToClassList("sq-pager");top.Insert(top.IndexOf(close),pager);
                void Step(int step,string text,string name,string tooltip){var next=ProfileBrowse.Neighbour(siblings,id,step);var b=Button(pager,text,()=>{profileSiblings=siblings;profileStartTab=currentTab;PlayerProfile(next,returnToContext,returnLabel);});b.name=name;b.tooltip=tooltip;b.SetEnabled(next!=null);}
                Step(-1,"‹","profile-previous","Joueur précédent");Step(1,"›","profile-next","Joueur suivant");
            }
            var actions=Row(panel,"profile-actions");actions.AddToClassList("sq-actions");if(returnToContext!=null)Button(actions,returnLabel,returnToContext);Button(actions,"Partager",()=>SharePlayerCard(p)).name="profile-share";Button(actions,"Comparer",()=>ComparePlayer(id)).name="profile-compare";if(Career.world!=null&&p.team!="retired"&&Career.match?.finished!=false)Button(actions,"Remplacer",()=>OpenReplacement(id)).name="profile-replace";var pin=Button(actions,Career.IsFavourite(id)?"★ Favori":"☆ Épingler",null);pin.name="profile-favourite";pin.clicked+=()=>{bool now=Career.ToggleFavourite(id);SaveSoon();pin.text=now?"★ Favori":"☆ Épingler";Toast(p.name+(now?" ajouté aux favoris":" retiré des favoris"));};if(Career.world!=null&&Career.world.managerStatus=="employed"){if(own){PlayerManagementButton(actions,Career.HasActiveLoan(id)?"Contrat de prêt":"Contrat / prolonger",()=>TransferDialog(id));PlayerManagementButton(actions,"SMS / Appeler",()=>Conversation(id)).AddToClassList("primary");
                var mine=Career.ListingFor(id);
                if(mine!=null&&mine.club==Career.club)PlayerManagementButton(actions,"Retirer de la liste",()=>{try{Career.UnlistMyPlayer(Database,id);SaveSoon();Reopen();}catch(Exception e){Message(FriendlyError(e));}}).name="profile-unlist";
                else if(mine==null&&!Career.HasActiveLoan(id))PlayerManagementButton(actions,"Lister",()=>{
                    var choice=Modal("Liste : "+p.name);choice.Add(new Label("Les offres arrivent pendant le mercato. Rien n’est signé sans votre accord."));
                    void Put(bool loan){try{Career.ListMyPlayer(Database,id,loan);SaveSoon();CloseModal();Reopen();}catch(Exception e){Message(FriendlyError(e));}}
                    PlayerManagementButton(choice,"Liste des transferts",()=>Put(false)).name="profile-list-sale";PlayerManagementButton(choice,"Liste des prêts",()=>Put(true)).name="profile-list-loan";
                }).name="profile-list";
            }else if(p.team!="retired"){var observe=Button(actions,"Observer",()=>{try{Career.Scout(Database,id);SaveSoon();Reopen();}catch(Exception e){Message(FriendlyError(e));}});bool observing=Career.ReportFor(id)?.confidence<90;observe.SetEnabled(PlayerManagementAvailable&&!observing&&knowledge<90);if(!PlayerManagementAvailable)observe.tooltip="L’observation pourra être lancée lorsque vos décisions de manager seront disponibles, après le match ou votre retour en poste.";observe.text=observing?"Observation en cours":knowledge>=90?"Rapport complet":report!=null?"Actualiser l’observation":"Observer";Button(actions,Career.shortlist.Contains(id)?"★ Suivi":"☆ Suivre",()=>{Career.ToggleShortlist(id);SaveSoon();Reopen();});PlayerManagementButton(actions,"Négocier",()=>TransferDialog(id)).AddToClassList("primary");}}
        }
        const float ProfileShortHeight=800; // hauteur logique sous laquelle l'en-tête de la fiche ne reste pas fixe
        const int MaxPositionBadges=3,MaxPositionNames=3; // postes montrés dans l'en-tête de la fiche ; le reste en « +N »
        static string ProfilePositionText(PlayerData p)
        {
            var roles=FrenchFootballPositions.PlayerRoles(p);if(roles.Length<=MaxPositionNames)return FrenchFootballPositions.PlayerList(p);
            return FrenchFootballPositions.List(roles.Take(MaxPositionNames))+" +"+(roles.Length-MaxPositionNames);
        }
        static string Stars(float rating,float baseline)=>ClubRatingScale.Stars(rating,baseline);
        // Forme (note moyenne de la saison), condition et valeur en trois tuiles.
        void ProfileKpis(VisualElement panel,PlayerData p,bool own)
        {
            var row=Row(panel,"tl-kpis");row.name="profile-kpis";int year=Career.world?.year??0;
            var lines=Career.PlayerStatHistory(p.id).Where(l=>l.season==year).ToList();int apps=lines.Sum(l=>l.apps);
            void Kpi(string label,string value,string tone=null){var tile=new VisualElement();tile.AddToClassList("tl-kpi");row.Add(tile);Text(tile,label,"tl-kpi-label");var v=Text(tile,value,"tl-kpi-value");if(tone!=null)v.AddToClassList("tl-text-"+tone);}
            float form=apps==0?0:lines.Sum(l=>l.ratingSum)/apps;
            Kpi("Forme",apps==0?"—":form.ToString("0.0",French),apps==0?null:form>=GoodMatchRating?ToneLime:form<PoorMatchRating?ToneOrange:null);
            Kpi(own?"Condition":"Matchs",own?PlayerFitness(p).ToString("0")+" %":apps.ToString(),own&&PlayerFitness(p)<TiredFitness?ToneOrange:null);
            Kpi("Valeur",Money(p.value));
        }
        const float GoodMatchRating=7f,PoorMatchRating=6f; // notes de match sur 10
        // Points forts : les six meilleurs attributs connus, en barres sur 20.
        void ProfileStrengths(VisualElement body,PlayerData p)
        {
            if(p.attributes==null||p.attributes.Length==0)return;
            var known=p.attributes.Select(a=>(key:a.key,value:Career.AssessedAttribute(Database,p.id,a.key))).Where(a=>a.value.known&&AttributeNames.ContainsKey(a.key)).OrderByDescending(a=>a.value.low+a.value.high).Take(StrengthCount).ToList();
            if(known.Count==0)return;
            var card=Card(body,"tl-card");card.name="profile-strengths";Text(card,"Points forts","section-title");
            foreach(var a in known){var row=Row(card,"tl-attr-row");Text(row,AttributeNames[a.key],"tl-attr-name");int mid=(a.value.low+a.value.high)/2;
                var track=new VisualElement();track.AddToClassList("tl-attr-track");row.Add(track);var fill=new VisualElement();fill.AddToClassList("tl-attr-fill");fill.AddToClassList(ToneClass(AttributeTone(mid)));fill.style.width=Length.Percent(Mathf.Clamp01(mid/AttributeScale)*100);track.Add(fill);
                Text(row,a.value.ToString(),"tl-attr-value");}
        }
        const int StrengthCount=6;
        static readonly System.Collections.Generic.Dictionary<string,string> AttributeNames=new System.Collections.Generic.Dictionary<string,string>{
            {"ballControl","Contrôle"},{"dribbling","Dribble"},{"shortPassing","Passes courtes"},{"longPassing","Passes longues"},{"finishing","Finition"},{"shotPower","Puissance de frappe"},{"longShots","Tirs de loin"},{"crossing","Centres"},{"headingAccuracy","Jeu de tête"},{"standingTackle","Tacle debout"},{"slidingTackle","Tacle glissé"},{"freeKickAccuracy","Coups francs"},{"penalties","Penalty"},{"curve","Effet"},{"volleys","Reprises"},
            {"vision","Vision du jeu"},{"composure","Sang-froid"},{"reactions","Réactivité"},{"positioning","Placement offensif"},{"defensiveAwareness","Placement défensif"},{"interceptions","Anticipation"},{"aggression","Agressivité"},
            {"acceleration","Accélération"},{"sprintSpeed","Vitesse"},{"agility","Agilité"},{"balance","Équilibre"},{"stamina","Endurance"},{"strength","Puissance"},{"jumping","Détente"},
            {"gkDiving","Plongeon"},{"gkHandling","Prise de balle"},{"gkKicking","Relance au pied"},{"gkPositioning","Placement (GB)"},{"gkReflexes","Réflexes"}};
        void ProfileOverview(VisualElement body,PlayerData p,int knowledge)
        {
            var metrics=Row(body,"profile-metrics");if(p.team=="retired"){ProfileMetric(metrics,"ÂGE",p.age+" ans");ProfileMetric(metrics,"DERNIÈRE VALEUR ESTIMÉE",Money(p.value));} // âge et valeur déjà dans l'identité et les tuilesProfileMetric(metrics,p.team=="retired"?"DERNIER SALAIRE CONTRACTUEL MENSUEL":p.team=="free"?"PRÉTENTIONS / MOIS":"SALAIRE EN JEU / MOIS",Money(Core.Career.MonthlySalary(p.wage)));
            var contract=Career.world?.contracts?.FirstOrDefault(x=>x.player==p.id&&x.club==p.team&&!x.IsLoan);if(contract!=null&&p.team!="free"&&p.team!="retired")ProfileMetric(metrics,"FIN DE CONTRAT",Core.Career.Epoch.AddDays(contract.until).ToString("MMMM yyyy",French));
            if(p.team==Career.club){var state=Career.Person(p.id);ProfileGauge(body,"Moral",state.morale);var actor=Career.match?.actors.FirstOrDefault(a=>a.id==p.id);Text(body,actor?.sentOff==true?"Exclu de la rencontre":actor?.injured==true?"Blessé pendant la rencontre":Career.Available(p.id)?"Disponible pour la sélection":Career.Injury(p.id)!=null?"Blessé · consultez le dossier médical":state.restUntil>Career.life.day?"Repos convenu jusqu’au "+Core.Career.Epoch.AddDays(state.restUntil).ToString("dd MMM",French):state.banUntil>Career.life.day?"Suspendu · indisponible pour la sélection":"Indisponible pour la sélection","profile-availability");if(actor!=null)Text(body,"Condition mesurée pendant le match en cours.","muted");if(Career.Injury(p.id)!=null)Button(body,"Dossier médical",()=>MedicalDetail(p.id));}
            if(knowledge>=40){ProfileRadar(body,p);ProfileStrengths(body,p);}
            var info=Card(body);Text(info,p.team=="retired"?"Dossier conservé":"Avis du recruteur","section-title");Text(info,"Connaissance du joueur : "+knowledge+" %","muted");var report=Career.ReportFor(p.id);Text(info,p.team=="retired"?"La fiche conserve les informations connues avant la retraite. Le joueur ne peut plus être observé ni recruté ; les attributs inconnus restent masqués.":report?.advice??(knowledge>=90?"Les étoiles comparent ce joueur à votre onze actuel. Elles peuvent évoluer avec votre effectif. Le potentiel reste une estimation de développement.":"Envoyez un recruteur pour préciser le niveau et les attributs. Les valeurs masquées ne sont pas révélées par cette fiche."));
            if(report!=null){Text(info,(report.scout??"Recruteur")+" · jugement "+(report.judging>0?report.judging.ToString():"non renseigné")+" / 20 · "+(report.confidence<90?"rapport prévu le ":"observation du ")+Core.Career.Epoch.AddDays(report.confidence<90?report.due:report.lastObserved>0?report.lastObserved:report.due).ToString("dd MMM yyyy",French),"footnote");if(p.team!="retired"&&knowledge<report.confidence)Text(info,"Observation ancienne : actualisez le rapport pour réduire l’incertitude.","notice");}
            if(!string.IsNullOrEmpty(p.assessment))Text(body,p.assessment,"footnote");
            var physique=Card(body);physique.name="profile-physique";Text(physique,"Gabarit","section-title");ProfileFact(physique,"Taille",p.heightCm>0?(p.heightCm/100f).ToString("0.00",French)+" m":"Non renseignée");ProfileFact(physique,"Poids",p.weightKg>0?p.weightKg+" kg":"Non renseigné");if(!string.IsNullOrEmpty(p.physiqueSource))Text(physique,"Données annoncées par ESPN · valeurs arrondies à partir du relevé importé.","footnote");
        }
        static void ProfileMetric(VisualElement parent,string title,string value){var card=Card(parent,"profile-metric");Text(card,title,"eyebrow");Text(card,value,"profile-metric-value");}
        static void ProfileGauge(VisualElement parent,string label,float value){var row=Row(parent,"profile-gauge");Text(row,label);Text(row,Mathf.RoundToInt(value)+" %","profile-gauge-value");var bar=new ProgressBar{lowValue=0,highValue=100,value=value};bar.style.width=Length.Percent(100);row.Add(bar);}
        void ProfileContract(VisualElement body,PlayerData p)
        {
            var retirement=Career.world?.contracts?.FirstOrDefault(x=>x.player==p.id&&x.retirement>=0);
            if(p.team!="retired"&&retirement!=null){ProfileFact(body,"Retraite annoncée",Core.Career.Epoch.AddDays(retirement.retirement).ToString("dd MMMM yyyy",French));Text(body,"La carrière du joueur prendra fin à cette date. Une arrivée par précontrat prévue après sa retraite sera annulée ; les frais déjà payés ne sont pas remboursés.","notice");}
            if(p.team=="retired"){
                ProfileFact(body,"Statut","Retraité · aucun salaire actuellement dû");ProfileFact(body,"Dernier salaire contractuel mensuel",Money(Core.Career.MonthlySalary(p.wage)));
                Text(body,"Source : retraite effective dans votre carrière. Le montant conservé est historique ; les clauses de prêt et d’achat ne sont plus exécutables. Les frais déjà payés ne sont pas remboursés.","footnote");
                var archived=Career.life?.retiredPlayers?.FirstOrDefault(x=>x.id==p.id)??Career.previousClubs?.Where(x=>x.life?.retiredPlayers!=null).SelectMany(x=>x.life.retiredPlayers).FirstOrDefault(x=>x.id==p.id);
                if(archived!=null)ProfileFact(body,"Apparitions conservées dans un club dirigé",archived.appearances.ToString());
                else Text(body,"Les apparitions individuelles de ce joueur n’ont pas été enregistrées dans un club que vous dirigiez.","muted");
                return;
            }
            if(p.team=="free"){
                ProfileFact(body,"Statut","Libre · aucun employeur");ProfileFact(body,"Indemnité de transfert","Aucune");ProfileFact(body,"Prétentions mensuelles estimées",Money(Core.Career.MonthlySalary(p.wage)));ProfileFact(body,"Valeur économique estimée",Money(p.value));
                Text(body,"La valeur économique n’est pas une indemnité : négociez salaire, prime à la signature, commission d’agent et rôle dans l’équipe.","notice");
                Text(body,p.salarySource??"Prétentions estimées dans la simulation, à confirmer avec l’agent.","footnote");return;
            }
            var contract=Career.world==null?null:Career.Contract(Database,p.id);
            if(contract!=null&&!string.IsNullOrWhiteSpace(contract.conditionsSource))Text(body,contract.conditionsSource,contract.parentConditionsUnavailable?"notice":"footnote");
            if(contract?.IsLoan==true){int parentEnd=contract.parentConditions?.until??contract.parentUntil;if(parentEnd>0)ProfileFact(body,"Échéance du contrat parent",Core.Career.Epoch.AddDays(parentEnd).ToString("dd MMMM yyyy",French));if(contract.parentConditions==null)Text(body,"Ancienne partie : les conditions personnelles du contrat parent n’ont pas été enregistrées.","notice");if(contract.purchaseConditions!=null&&(contract.terms?.optionFee>0||contract.terms?.obligationFee>0))Text(body,contract.purchaseConditions.source+" · échéance prévue : "+Core.Career.Epoch.AddDays(contract.purchaseConditions.until).ToString("dd MMMM yyyy",French),contract.purchaseConditions.estimated?"notice":"footnote");}

            ProfileFact(body,"Club",ClubName(p.team));ProfileFact(body,"Salaire mensuel",Money(Core.Career.MonthlySalary(contract?.wage??p.wage)));ProfileFact(body,"Valeur de transfert estimée",Money(p.value));
            if(contract!=null){ProfileFact(body,"Fin du contrat",Core.Career.Epoch.AddDays(contract.until).ToString("dd MMMM yyyy",French));ProfileFact(body,"Temps de jeu promis",PlayingTimeRoles.Label(contract.role));Text(body,PlayingTimeRoles.Description(contract.role),"muted").name="profile-playing-time-description";ProfileFact(body,"Prime de présence",Money(contract.appearanceBonus));ProfileFact(body,"Clause libératoire",contract.releaseClause>0?Money(contract.releaseClause):"Aucune");if(contract.IsLoan){ProfileFact(body,"Prêté par",ClubName(contract.parent));ProfileFact(body,"Salaire pris en charge",(contract.terms?.loanWagePercent??50)+" %");ProfileFact(body,"Fin du prêt",Core.Career.Epoch.AddDays(contract.loanUntil).ToString("dd MMMM yyyy",French));ProfileFact(body,"Option d’achat",Money(contract.terms?.optionFee??0));ProfileFact(body,"Obligation d’achat",Money(contract.terms?.obligationFee??0));}}
            if(p.team==Career.club&&contract!=null)Text(body,Career.PlayingTimeProgress(p.id),"notice").name="profile-playing-time-progress";
            if(contract?.parent==Career.club){var path=Career.world.youth.FirstOrDefault(y=>y.player==p.id);ProfileFact(body,"Apparitions de prêt simulées",Math.Max(0,(path?.loanAppearances??0)-contract.appearancesAtSigning).ToString());Text(body,!contract.loanAppearanceTracking||contract.loanAppearanceHistoryEstimated?"Ancienne partie : les apparitions antérieures ne sont pas vérifiées. La clause compte uniquement le nouveau suivi depuis sa reprise.":"Apparitions estimées lors des rencontres réellement jouées du club emprunteur ; sa composition n’est pas simulée en 3D.","footnote");}
            Text(body,contract?.estimated!=false?"Montants et échéance issus de la simulation : ce ne sont pas des données contractuelles privées vérifiées.":"Conditions contractuelles de votre carrière.","footnote");
            var announced=Career.world==null?null:Career.AnnouncedFreeAgentRelease(Database,p.id);if(announced!=null){Text(body,"Libération annoncée · "+(string.IsNullOrEmpty(announced.contractEndsOn)?"échéance contractuelle individuelle non vérifiée, disponibilité appliquée à la borne estivale de simulation":"contrat annoncé jusqu’au "+DateTime.Parse(announced.contractEndsOn).ToString("dd MMM yyyy",French)),"notice");Text(body,"Source : "+announced.sourceUrl+" · publication "+announced.announcedAt,"footnote");if(Career.CanPrecontract(Database,p.id))PlayerManagementButton(body,"Discuter d’un précontrat",()=>TransferDialog(p.id)).AddToClassList("primary");}
            if(p.team==Career.club&&Career.world!=null&&!Career.HasActiveLoan(p.id)){var row=Row(body);PlayerManagementButton(row,"Proposer un prêt",()=>YouthLoanDialog(p.id));PlayerManagementButton(row,"Proposer à la vente",()=>RunDecision(()=>Career.ListForSale(Database,p.id)));}
        }
        // Radar FM : forme du joueur d'un coup d'œil ; la zone claire montre le haut de la fourchette du recruteur.
        void ProfileRadar(VisualElement body,PlayerData p)
        {
            var axes=Career.PlayerRadar(Database,p.id);if(axes.Count(a=>a.known)<3)return;
            var card=Card(body,"radar-card");card.name="profile-radar";Text(card,"PROFIL","eyebrow");var chart=new RadarChartElement();chart.name="profile-radar-chart";card.Add(chart);chart.SetSeries(axes);
            if(axes.Any(a=>a.known&&a.high-a.low>=1))Text(card,"Zone claire : haut de la fourchette estimée. Elle se resserre avec les observations.","footnote");
        }
        static void ProfileFact(VisualElement parent,string label,string value){var row=Row(parent,"profile-fact");Text(row,label,"profile-fact-label");Text(row,value,"profile-fact-value");}
        void ProfileRelations(VisualElement body,PlayerData p)
        {
            if(p.team!=Career.club){Text(body,"Vous ne dirigez pas ce joueur. Discutez avec son agent depuis Négocier pour connaître ses attentes.","notice");return;}
            var person=Career.Person(p.id);Text(body,Career.PlayerSituation(Database,p.id),"notice");if(person.promiseUntil>=0)Text(body,Career.PlayerPromiseStatus(p.id),Career.PlayerPromiseFulfilled(p.id)?"positive":"status-warning");ProfileGauge(body,"Confiance envers vous",person.trust);ProfileGauge(body,"Moral",person.morale);PlayerManagementButton(body,"SMS / Appeler",()=>Conversation(p.id));
            if(person.discussionFocus=="development")PlayerManagementButton(body,"Parcours et travail",()=>DevelopmentConversationPlan(p.id));
            Text(body,"Échanges récents","section-title");var messages=Career.life.messages.Where(m=>m.player==p.id).Reverse().Take(5).ToArray();foreach(var message in messages){var card=Card(body);Text(card,message.sender+" · "+Core.Career.Epoch.AddDays(message.day).ToString("dd MMM",French),"eyebrow");Text(card,message.subject);Button(card,"Lire le message",()=>OpenMessage(message.id));}if(messages.Length==0)Text(body,"Aucun échange enregistré pour le moment.","muted");
        }
        void ProfileAttributes(VisualElement body,PlayerData p,int knowledge)
        {
            bool exact=Career.revealAttributes||p.team==Career.club;Text(body,knowledge<40?"Attributs masqués · observation nécessaire":exact?"Attributs sur 20 · évaluation de simulation":"Rapport du recruteur · fourchettes estimées sur 20","muted");ProfileRadar(body,p);var columns=Row(body,"attribute-columns");
            var groups=new[]{("Technique",new[]{"ballControl|Contrôle","dribbling|Dribble","shortPassing|Passes courtes","longPassing|Passes longues","finishing|Finition","shotPower|Puissance de frappe","longShots|Tirs de loin","crossing|Centres","headingAccuracy|Jeu de tête","standingTackle|Tacle debout","slidingTackle|Tacle glissé","freeKickAccuracy|Coups francs","fkAccuracy|Coups francs","penalties|Penalty","curve|Effet","volleys|Reprises"}),
                ("Mental",new[]{"vision|Vision du jeu","composure|Sang-froid","reactions|Réactivité","positioning|Placement offensif","defensiveAwareness|Placement défensif","interceptions|Anticipation des passes","aggression|Agressivité"}),
                ("Physique",new[]{"acceleration|Accélération","sprintSpeed|Vitesse","agility|Agilité","balance|Équilibre","stamina|Endurance","strength|Puissance","jumping|Détente"}),
                ("Gardien",new[]{"gkDiving|Plongeon","gkHandling|Prise de balle","gkKicking|Relance au pied","gkPositioning|Placement","gkReflexes|Réflexes"})};
            if(p.attributes==null||p.attributes.Length==0){Text(body,"Les attributs détaillés de ce joueur ne sont pas encore disponibles.","notice");return;}
            foreach(var group in groups.OrderBy(g=>p.Goalkeeper&&g.Item1=="Gardien"?0:1)){if(group.Item1=="Gardien"&&!p.Goalkeeper)continue;var card=Card(columns,"attribute-group");Text(card,group.Item1,"section-title");foreach(var spec in group.Item2){var parts=spec.Split('|');if(!(p.attributes?.Any(a=>a.key==parts[0])??false))continue;var row=Row(card,"profile-attribute");Text(row,parts[1],"attribute-name");var assessment=Career.AssessedAttribute(Database,p.id,parts[0]);var text=Text(row,assessment.ToString(),"attribute-score");if(exact&&assessment.known)text.AddToClassList(assessment.low>=15?"attribute-strong":assessment.low>=10?"attribute-average":"attribute-low");}}
            if(!exact&&knowledge>=40)Text(body,"L’incertitude dépend du jugement du recruteur, de la durée et de l’ancienneté de l’observation. Une observation complète ne rend pas le potentiel certain.","footnote");
            Text(body,"Regroupements adaptés aux attributs disponibles dans la base ; les notes ne sont pas celles de Football Manager.","footnote");
        }
    }
}
