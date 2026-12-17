using System;
using System.Linq;
using System.Collections.Generic;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Hub Formation : aperçu (réputation, prochaine promotion, quota de formés), équipes U19/U21 (classement, résultats, montées/descentes),
    // espoirs, prêts suivis, plans et tuteurs, staff, affiliations. L'onglet « Parcours » garde la liste d'origine (AcademyWorkspaceUI.cs).
    public sealed partial class TouchlineApp
    {
        string academyTab;string academyTeam=DepthTeams.U19;
        static readonly string[] AcademyTabs={"Aperçu","Équipes","Espoirs","Prêts","Plans","Staff","Parcours"};
        const float PepiteMargin=8;   // potentiel estimé au-dessus de la force de l'équipe première : « pépite »
        const int HubTopProspects=12,HubProgressBars=12,HubResultsShown=6;   // espoirs listés, points de la courbe, derniers résultats
        void AcademyHub()
        {
            academyTab??=VisualValidation?"Parcours":"Aperçu";if(!AcademyTabs.Contains(academyTab))academyTab="Aperçu";
            var scroll=Scroll(content);scroll.name="academy-workspace";var a=Career.Academy();float rep=Career.AcademyReputation(Database);
            var paths=Career.AcademyPaths(Database).ToArray();int homegrown=Career.HomegrownInSquad(Database);
            var head=Card(scroll,"academy-hero");var top=Row(head,"academy-heading");Heading(top,"Le centre de formation");
            var go=Row(top,"academy-actions");Button(go,"Infrastructures",()=>Navigate("Infrastructures"));Button(go,"Staff",()=>Navigate("Staff et délégation"));
            StatStrip(head,"academy-stats",("Réputation",rep.ToString("0")+" / 100",rep>=70?ToneLime:null),("Jeunes suivis",paths.Length.ToString(),null),("Formés au club",homegrown+" / "+Core.Career.HomegrownTarget,homegrown>=Core.Career.HomegrownTarget?ToneLime:ToneOrange),("Installations","Niv. "+Career.Level("academy"),null));
            TabStrip(scroll,AcademyTabs.Select(t=>(t,t,"academy-tab-"+t)).ToArray(),academyTab,k=>{academyTab=k;Build();});
            var body=new VisualElement{name="academy-body"};scroll.Add(body);
            switch(academyTab){
                case "Équipes":AcademyTeamsTab(body);break;case "Espoirs":AcademyProspectsTab(body);break;case "Prêts":AcademyLoansTab(body);break;
                case "Plans":AcademyPlansTab(body);break;case "Staff":AcademyStaffTab(body,a);break;case "Parcours":AcademyWorkspace(body);break;default:AcademyOverviewTab(body,a,rep,homegrown);break;
            }
        }
        string YouthName(string id)=>Database.Find(id)?.name??id;
        void YouthRow(VisualElement parent,PlayerData p,string sub,string tag=null,string tone=null)
        {
            ListItem(parent,p.name+" · "+p.age+" ans",sub,()=>AcademyPlayerPlan(p.id),null,string.Concat(p.name.Split(' ').Take(2).Select(x=>x.Length>0?x[0].ToString():"")),tag,tone,"academy-row-"+p.id);
        }
        string PotentialText(PlayerData p)
        {
            float lvl=Career.AcademyEstimate(Database,p.id),pot=Career.AcademyEstimate(Database,p.id,true);
            return lvl>0?"Niveau ~"+lvl.ToString("0")+" · potentiel estimé ~"+pot.ToString("0")+" (±"+(Career.Staff("youth").wage>0?(4+(20-Career.Staff("youth").judging)*.35f).ToString("0"):"?")+")":"Avis indisponible : recrutez un directeur du centre.";
        }

        void AcademyOverviewTab(VisualElement body,YouthAcademyState a,float rep,int homegrown)
        {
            var (main,aside)=SplitColumns(body,"academy-overview");
            var card=SectionCard(main,"Réputation du centre");Meter(card,Core.Career.ReputationLabel(rep),rep/100f,rep.ToString("0")+" / 100",rep>=70?ToneLime:ToneBlue);
            Text(card,"Elle monte avec le niveau des installations et les jeunes formés qui s’imposent en équipe première ; elle améliore l’effectif et le potentiel des prochaines promotions.","muted");
            var f=Career.IntakeForecastNow(Database);var next=SectionCard(main,"Prochaine promotion",null,null,"academy-forecast");
            KeyValue(next,"Arrivée prévue",Core.Career.Epoch.AddDays(f.day).ToString("d MMM yyyy",French));KeyValue(next,"Jeunes attendus","≈ "+f.count);KeyValue(next,"Potentiel probable","≈ "+f.potentialLow.ToString("0")+" – "+f.potentialHigh.ToString("0"));
            Text(next,"Estimation du directeur du centre, selon la réputation, les installations et les clubs affiliés ; non garantie.","footnote");
            var last=a.cls.LastOrDefault();var cls=SectionCard(main,"Dernière promotion",null,null,"academy-last-class");
            if(last==null)Text(cls,"Aucune promotion enregistrée.","empty-state");
            else{
                var row=Row(cls,"tl-row");Text(row,last.year+" · "+Career.ClassProspects(Database,last).Count+" jeunes","tl-row-title");if(last.golden)Badge(row,"Génération dorée",ToneLime);
                Text(cls,Career.ClassNote(last),"body-text");var best=Career.ClassProspects(Database,last).FirstOrDefault();if(best!=null){Button(cls,"Le plus prometteur : "+best.name,()=>AcademyPlayerPlan(best.id));KeyValue(cls,"Potentiel estimé du meilleur",Career.AcademyEstimate(Database,best.id,true).ToString("0"));}
            }
            var moments=SectionCard(aside,"Moments");
            if(a.log.Count==0)Text(moments,"Premier match pro, premier but, contrat pro, sélection : ils apparaîtront ici.","muted");
            foreach(var m in a.log.OrderByDescending(x=>x.day).Take(6)){var row=Row(moments,"tl-row");Badge(row,YouthMoments.Label(m.kind),m.kind==YouthMoments.Jewel?ToneLime:ToneBlue);Text(row,m.text,"tl-row-sub");}
            var quota=SectionCard(aside,"Formés au club");Meter(quota,"Quota",Mathf.Clamp01(homegrown/(float)Core.Career.HomegrownTarget),homegrown+" / "+Core.Career.HomegrownTarget,homegrown>=Core.Career.HomegrownTarget?ToneLime:ToneOrange);
            foreach(var p in Career.ClubTrainedPros(Database).OrderByDescending(p=>p.rating).Take(5))Text(quota,p.name+" · "+p.age+" ans · "+FrenchFootballPositions.Label(p.position),"muted");
            var jewel=a.log.FirstOrDefault(m=>m.kind==YouthMoments.Jewel);Badge(quota,jewel!=null?"Joyau de l’académie : "+YouthName(jewel.player):"Joyau de l’académie : à découvrir",jewel!=null?ToneLime:ToneNeutral);
        }

        void AcademyTeamsTab(VisualElement body)
        {
            var d=Career.Depth();Tabs(body,new[]{DepthTeams.U19,DepthTeams.Reserve},DepthTeams.Label,academyTeam,k=>{academyTeam=k;Build();},"academy-team-");
            var (main,aside)=SplitColumns(body,"academy-teams");var table=Career.DepthTable(academyTeam);
            var league=SectionCard(main,"Championnat "+DepthTeams.Label(academyTeam)+" · "+(Career.CompetitionName(Database,d.leagueId)??d.leagueId),"Équipes",()=>Navigate("Équipes"),"academy-league");
            if(table.Count==0||table.All(t=>t.played==0))Text(league,"Le championnat commence après la reprise. Résultats simulés en bloc.","muted");
            int own=table.FindIndex(t=>t.club==Career.club)+1;
            foreach(var t in table.Select((x,i)=>new{x,i}).Where(r=>r.i<5||Math.Abs(r.i+1-own)<=1)){var row=Row(league,"teams-row");if(t.x.club==Career.club)row.AddToClassList("active");Text(row,(t.i+1)+". "+ClubName(t.x.club),"body-text").style.flexGrow=1;Text(row,t.x.played+" j · "+t.x.points+" pts · "+(t.x.gf-t.x.ga>=0?"+":"")+(t.x.gf-t.x.ga),"muted");}
            var res=SectionCard(main,"Résultats et calendrier");var matches=Career.DepthOwnMatches(academyTeam);
            foreach(var m in matches.Where(m=>m.played).Reverse().Take(HubResultsShown)){bool homeSide=m.home==Career.club;int gf=homeSide?m.hg:m.ag,ga=homeSide?m.ag:m.hg;var row=Row(res,"tl-row");Badge(row,gf>ga?"V":gf<ga?"D":"N",gf>ga?ToneLime:gf<ga?ToneRed:ToneNeutral);Text(row,ClubName(m.home)+" "+m.hg+"–"+m.ag+" "+ClubName(m.away),"tl-row-sub");}
            var nextMatch=matches.FirstOrDefault(m=>!m.played);if(nextMatch!=null)Text(res,"Prochain : "+ClubName(nextMatch.home)+" – "+ClubName(nextMatch.away)+" le "+Core.Career.Epoch.AddDays(nextMatch.day).ToString("d MMM",French),"muted");
            var scorers=SectionCard(aside,"Meilleurs joueurs · "+DepthTeams.Label(academyTeam));var stats=Career.DepthStatsOf(academyTeam,Career.world.year);
            if(stats.Count==0)Text(scorers,"Aucun match cette saison.","muted");
            foreach(var s in stats.Take(5)){var p=Database.Find(s.player);if(p!=null)KeyValue(scorers,p.name,s.goals+" b · "+s.assists+" pd · note "+s.Rating.ToString("0.0",French));}
            var sug=SectionCard(aside,"Montées et descentes",null,null,"academy-suggestions");var list=Career.DepthSuggestions(Database);
            if(list.Count==0)Text(sug,"Aucun mouvement conseillé pour l’instant.","muted");
            foreach(var s in list){var p=Database.Find(s.player);var row=Card(sug,"tl-subcard");Text(row,p.name+" : "+DepthTeams.Label(s.from)+" → "+DepthTeams.Label(s.to),"tl-row-title");Text(row,s.reason,"tl-row-sub");var item=s;Button(row,"Appliquer",()=>RunDecision(()=>Career.ApplyDepthSuggestion(Database,item))).name="academy-apply-"+s.player;}
            var seasons=d.seasons.Where(x=>x.team==academyTeam).OrderByDescending(x=>x.year).Take(4).ToList();
            if(seasons.Count>0){var h=SectionCard(aside,"Saisons passées");foreach(var x in seasons)KeyValue(h,x.year+"–"+(x.year+1),x.rank+"e / "+x.teams+" · "+x.points+" pts");}
        }

        void AcademyProspectsTab(VisualElement body)
        {
            var list=SectionCard(body,"Meilleurs espoirs (potentiel estimé par le staff)",null,null,"academy-prospects");
            foreach(var p in Career.TopProspects(Database,HubTopProspects)){
                float pot=Career.AcademyEstimate(Database,p.id,true);var y=Career.world.youth.FirstOrDefault(x=>x.player==p.id);
                YouthRow(list,p,FrenchFootballPositions.Label(p.position)+" · "+PotentialText(p),pot>=Career.FirstTeamStrength(Database)+PepiteMargin?"Pépite":null,ToneLime);
                Meter(list,"Progression vers le palier",y?.progress??0,((y?.progress??0)*100).ToString("0")+" %",ToneBlue);
            }
            if(!Career.TopProspects(Database,1).Any())Text(list,"Aucun jeune au centre.","empty-state");
        }

        void AcademyLoansTab(VisualElement body)
        {
            var loaned=Career.LoanedYouth(Database);var card=SectionCard(body,"Prêts de développement suivis",null,null,"academy-loans");
            if(loaned.Count==0)Text(card,"Aucun jeune prêté. Un prêt se prépare depuis la fiche d’un jeune intégré de 18 à 23 ans.","empty-state");
            foreach(var p in loaned){
                var reports=Career.LoanReportsOf(p.id);var last=reports.LastOrDefault();
                YouthRow(card,p,ClubName(p.team)+" · "+(last==null?"premier rapport dans 4 semaines":last.minutes+" min · "+last.verdict),last==null?null:last.rating>=6.8f?"Réussi":last.minutes<270?"À surveiller":null,last==null||last.rating>=6.8f?ToneLime:ToneOrange);
                if(reports.Count>1)BarChart(card,"academy-loan-chart-"+p.id,reports.Select(r=>r.rating).ToList(),reports.Select(r=>Core.Career.Epoch.AddDays(r.day).ToString("MM/yy")).ToList(),4f);
            }
            Text(body,"Les rapports sont mensuels ; minutes et notes sont estimées d’après le poste, la concurrence et les rencontres du club hôte.","footnote");
        }

        void AcademyPlansTab(VisualElement body)
        {
            var (main,aside)=SplitColumns(body,"academy-plans");var plans=SectionCard(main,"Plans de développement",null,null,"academy-plan-list");
            foreach(var y in Career.AcademyPaths(Database).Where(y=>y.group=="academy").Take(30)){
                var p=Database.Find(y.player);string plan=(Career.PlanPosition(y)==""?"poste libre":FrenchFootballPositions.Label(Career.PlanPosition(y)))+" · "+Core.Career.PlanAttributeLabel(Career.PlanAttribute(y))+" · "+(y.focus=="balanced"?"équilibré":y.focus);
                YouthRow(plans,p,plan,y.mentor!=null?"Tuteur":null,ToneBlue);
            }
            var tutors=SectionCard(aside,"Tuteurs");var any=false;
            foreach(var m in Career.PotentialTutors(Database)){var kids=Career.TutoredYouth(Database,m.id);if(kids.Count==0)continue;any=true;KeyValue(tutors,m.name+" ("+m.age+" ans)",string.Join(", ",kids.Select(k=>k.name.Split(' ').Last()))+" · +"+(Career.TutorBonus(Database,kids[0].id)*100).ToString("0")+" %");}
            if(!any)Text(tutors,"Aucun tuteur affecté. Choisissez un cadre de 26 ans ou plus dans le plan d’un jeune.","muted");
        }

        void AcademyStaffTab(VisualElement body,YouthAcademyState a)
        {
            var (main,aside)=SplitColumns(body,"academy-staff-tab");var staff=SectionCard(main,"Encadrement",null,null,"academy-staff-card");
            foreach(var role in new[]{"youth",StaffRoles.YouthCoach,"scout"}){var m=Career.Staff(role);
                KeyValue(staff,StaffRoles.Label(role),m.wage>0?m.name+" · "+StaffRoles.SkillLabel(role)+" "+StaffRoles.Skill(m)+" / 20":"Poste vacant",m.wage>0?null:ToneOrange);}
            Text(staff,"Le directeur du centre estime les jeunes ; l’entraîneur des jeunes accélère leur progression. Recrutez-les depuis Staff et délégation.","muted");
            Button(staff,"Staff et délégation",()=>Navigate("Staff et délégation"));
            var aff=SectionCard(aside,"Clubs affiliés",null,null,"academy-affiliates");
            Text(aff,"Chaque club affilié envoie "+Core.Career.AffiliateIntakeBonus+" jeunes de plus à la promotion. Cotisation : "+Money(Core.Career.AffiliateAnnualFee)+" par an et par club ("+a.affil.Count+" / "+Core.Career.AffiliateMax+").","muted");
            foreach(var id in a.affil.ToArray()){var cid=id;var row=Row(aff,"tl-row");Text(row,ClubName(cid),"tl-row-title").style.flexGrow=1;Button(row,"Rompre",()=>RunDecision(()=>Career.RemoveAffiliate(cid)));}
            var candidates=Database.clubs.Where(c=>c.id!=Career.club&&!c.reserve&&Career.AffiliateIssue(Database,c.id)==null&&c.league==Own.league).OrderBy(c=>c.name).Take(40).ToList();
            if(candidates.Count>0&&a.affil.Count<Core.Career.AffiliateMax){
                var pick=new DropdownField("Nouveau club",candidates.Select(c=>c.name).ToList(),0){name="academy-affiliate-pick"};aff.Add(pick);
                Button(aff,"Proposer l’affiliation",()=>RunDecision(()=>Career.AddAffiliate(Database,candidates[Math.Max(0,pick.index)].id))).name="academy-affiliate-add";
            }
            Button(aff,"Journée de détection",()=>Navigate("Recrutement"));
        }

        // Sous-section du plan individuel : poste visé, attribut ciblé, bonus du tuteur et courbe de progression.
        void AcademyPlanExtras(VisualElement s,YouthPath y,PlayerData p,bool delegated)
        {
            Heading(s,"Plan de développement");
            var positions=new[]{""}.Concat(new[]{"GK","CB","LB","RB","DM","CM","AM","LW","RW","ST"}).ToList();
            var pos=new DropdownField("Poste visé",positions.Select(x=>x==""?"Libre":FrenchFootballPositions.Label(x)).ToList(),Math.Max(0,positions.IndexOf(Career.PlanPosition(y)))){name="academy-target-position"};s.Add(pos);
            var attrs=Core.Career.PlanAttributes.ToList();var attr=new DropdownField("Attribut prioritaire",attrs.Select(Core.Career.PlanAttributeLabel).ToList(),Math.Max(0,attrs.IndexOf(Career.PlanAttribute(y)))){name="academy-target-attribute"};s.Add(attr);
            pos.SetEnabled(!delegated);attr.SetEnabled(!delegated);
            Button(s,"Enregistrer le plan de poste",()=>RunDecision(()=>Career.SetYouthDevelopmentPlan(Database,p.id,positions[pos.index],attrs[attr.index]))).name="academy-save-target";
            float tutor=Career.TutorBonus(Database,p.id);Text(s,y.mentor==null?"Pas de tuteur : un cadre expérimenté peut accélérer sa progression de "+(Core.Career.TutorBonusBase*100).ToString("0")+" à "+(Core.Career.TutorBonusMax*100).ToString("0")+" %.":"Tuteur : "+YouthName(y.mentor)+" · bonus de progression +"+(tutor*100).ToString("0.0",French)+" %.","muted");
            var hist=Career.YouthProgressOf(p.id);
            if(hist.Count>1){Text(s,"Niveau estimé (un point par mois)","eyebrow");BarChart(s,"academy-progress-chart",hist.TakeLast(HubProgressBars).Select(h=>h.level).ToList(),hist.TakeLast(HubProgressBars).Select(h=>Core.Career.Epoch.AddDays(h.day).ToString("MM")).ToList(),Mathf.Max(0,hist.Min(h=>h.level)-3));}
            foreach(var m in Career.Academy().log.Where(m=>m.player==p.id))Badge(s,YouthMoments.Label(m.kind),ToneLime);
        }
    }
}
