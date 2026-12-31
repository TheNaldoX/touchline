using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // IA des autres clubs : staff spécialisé, blessures, contrats du modèle de gestion approfondie, clauses libératoires.
    // Tout fonctionne par lots (hebdomadaire ou mensuel), jamais par jour et par joueur.
    public partial class Career
    {
        public const float AiSpecialistShare=.30f,AiCoachInfluence=.6f,AiInjuryRatePerPlayerWeek=.013f,AiSeriousInjuryShare=.07f;   // part de l'enveloppe de staff ; effet du coach sur la progression ; blessures par joueur et semaine
        public const int AiCounterStretchPercent=115;      // un club IA accepte de payer jusqu'à 115 % de son offre pour garder un joueur, dans son plafond
        public const float AiRenewalAgentShare=.2f;       // part des honoraires d'agent d'un renouvellement supportée par le club (hypothèse de simulation : le reste est payé par le joueur) ; sans elle les clubs IA perdent ~2 % de recettes par an
        public const int AiSpecialistMinSkill=4,AiStaffContractDays=730,AiStaffReviewDays=30,AiInjuryMinDays=3,AiInjurySpread=32,AiSeriousMinDays=60,AiSeriousSpread=120;
        static readonly string[] AiSpecialistOrder={StaffRoles.Physio,StaffRoles.CoachAttack,StaffRoles.CoachDefence,StaffRoles.CoachGk};
        static readonly float[] AiSpecialistSplit={.35f,.25f,.25f,.15f};   // répartition de l'enveloppe entre les quatre rôles
        [NonSerialized] Dictionary<string,AiClubStaff> aiStaffIndex;

        static int AiStaffLevel(long revenue)=>(int)Mathx.Clamp(6+(float)Math.Log10(Math.Max(1000000,revenue)/1000000.0)*4,6,18);
        public const double AiSpecialistWageScale=.1,AiSpecialistWageExponent=4;public const long AiSpecialistMinWage=300;   // prix du marché (€/semaine) = 0,1 x compétence^4 : 1 500 € à 11, 10 000 € à 18
        public static long AiSpecialistWage(long revenue,int skill)=>Math.Max(AiSpecialistMinWage,(long)(AiSpecialistWageScale*Math.Pow(skill,AiSpecialistWageExponent)));
        public static long AiSpecialistEnvelope(long revenue)=>(long)(Math.Max(1500,revenue/52/40)*AiSpecialistShare);
        // Meilleure compétence dont le salaire tient dans la part de l'enveloppe (0 = rôle non pourvu).
        public static int AiSkillForTarget(long revenue,long target,int level,int jitter)
        {
            for(int s=Math.Min(20,level+jitter);s>=AiSpecialistMinSkill;s--)if(AiSpecialistWage(revenue,s)<=target)return s;
            return 0;
        }
        public AiClubStaff AiStaffOf(string clubId)
        {
            if(world?.aiDepth==null)return null;
            if(aiStaffIndex==null||aiStaffIndex.Count!=world.aiDepth.staff.Count){aiStaffIndex=new Dictionary<string,AiClubStaff>(StringComparer.Ordinal);foreach(var s in world.aiDepth.staff)aiStaffIndex[s.club]=s;}
            return aiStaffIndex.TryGetValue(clubId??"",out var found)?found:null;
        }
        // Facteur de progression d'un joueur d'un club IA : même qualité de coach que le club géré, atténuée (AiCoachInfluence).
        public float AiCoachFactor(string clubId,string group)
        {
            var s=AiStaffOf(clubId);if(s==null)return 1;
            int skill=group=="GK"?s.goalkeeping:group=="DF"?s.defence:s.attack;if(skill<=0)return 1;
            return 1+(TrainingSessions.QualityFromSkill(skill)-1)*AiCoachInfluence;
        }
        public float AiPhysioRiskFactor(string clubId)=>1-Math.Min(20,AiStaffOf(clubId)?.physio??0)*PhysioRiskReduction;

        // Lot hebdomadaire appelé par ManagementDay : blessures, clauses libératoires, bonus de saison ; revue mensuelle du staff.
        void AiDepthDay(Database db)
        {
            if(world==null||life==null)return;var d=AiDepth();int week=life.day/7;if(week==d.lastWeek)return;bool first=d.lastWeek<0;d.lastWeek=week;   // premier passage : l'état de départ du monde reste intact
            if(life.day-d.lastStaffReview>=AiStaffReviewDays)AiStaffReview(db);
            if(!first)AiInjuryWeek(db);AiSeedReleaseClauses(db);AiReleaseClauseWeek(db);FlushAiStats();
        }

        // ---- staff spécialisé des clubs IA ----
        // Les salaires restent dans la projection d'exploitation des clubs IA (AnnualOperatingCosts, comme le staff existant) : seule la signature d'un contrat est débitée ici.
        void AiStaffReview(Database db)
        {
            var d=AiDepth();d.lastStaffReview=life.day;
            EnsureAiClubAccounts(db);var accounts=world.aiAccounts.ToDictionary(a=>a.club);var index=new Dictionary<string,AiClubStaff>(StringComparer.Ordinal);foreach(var s in d.staff)index[s.club]=s;
            var teams=db.clubs.Where(t=>t.playable&&t.id!=club).OrderBy(t=>t.id,StringComparer.Ordinal).ToList();
            var needing=teams.Where(t=>!index.TryGetValue(t.id,out var s)||s.until<=life.day).ToList();
            var committed=needing.Count>0?AiCommittedByClub(needing.Select(t=>t.id)):new Dictionary<string,long>();
            foreach(var team in teams){
                if(!accounts.TryGetValue(team.id,out var account))continue;index.TryGetValue(team.id,out var staff);
                if(staff!=null&&staff.until>life.day)continue;
                long envelope=AiSpecialistEnvelope(team.annualRevenue);int level=AiStaffLevel(team.annualRevenue);var hired=new AiClubStaff{club=team.id,until=life.day+AiStaffContractDays};
                for(int i=0;i<AiSpecialistOrder.Length;i++){
                    int jitter=(int)(MixedIdentity("aistaff/"+team.id+"/"+AiSpecialistOrder[i]+"/"+world.year)%3)-1;
                    int skill=AiSkillForTarget(team.annualRevenue,(long)(envelope*AiSpecialistSplit[i]),level,jitter);
                    switch(AiSpecialistOrder[i]){case StaffRoles.Physio:hired.physio=skill;break;case StaffRoles.CoachAttack:hired.attack=skill;break;case StaffRoles.CoachDefence:hired.defence=skill;break;default:hired.goalkeeping=skill;break;}
                    if(skill>0)hired.wage+=AiSpecialistWage(team.annualRevenue,skill);
                }
                if(staff==null){index[team.id]=hired;continue;}   // état de départ : le staff existe déjà, aucune signature à payer
                long signing=hired.wage*2;
                if(hired.wage<=0||account.cash-team.annualRevenue/20-committed.GetValueOrDefault(team.id)<signing){staff.until=life.day+AiStaffReviewDays;continue;}   // pas les moyens : rôles inchangés jusqu'à la prochaine revue
                AiEntry(account,-signing,"Signature staff spécialisé IA");d.staffSpent+=signing;index[team.id]=hired;
            }
            d.staff=index.Values.OrderBy(s=>s.club,StringComparer.Ordinal).ToList();aiStaffIndex=null;
        }

        // ---- blessures des clubs IA ----
        void AiInjuryWeek(Database db)
        {
            var d=AiDepth();
            foreach(var injury in d.injuries.ToArray()){
                var p=db.Find(injury.player);if(p==null){d.injuries.Remove(injury);continue;}
                int left=injury.until-life.day;
                if(left<=0){p.unavailableDays=0;SavePlayer(p);d.injuries.Remove(injury);if(injury.kind!="ban"&&!string.IsNullOrEmpty(injury.type))d.recent.Add(new AiInjury{player=injury.player,type=injury.type,until=life.day});}else p.unavailableDays=left;
            }
            var squads=db.players.Where(p=>p.team!=null&&p.team!="free"&&p.team!="retired"&&!p.team.StartsWith("academy-")).GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.ToList());
            int week=life.day/7;
            foreach(var team in db.clubs.Where(t=>t.playable&&t.id!=club).OrderBy(t=>t.id,StringComparer.Ordinal)){
                if(!squads.TryGetValue(team.id,out var squad)||squad.Count<AiMatchStats.StarterCount)continue;
                float expected=squad.Count*AiInjuryRatePerPlayerWeek*AiPhysioRiskFactor(team.id);int count=(int)expected;
                if(MixedIdentity("inj/"+team.id+"/"+week)%1000<(expected-count)*1000)count++;
                int physio=Math.Min(20,AiStaffOf(team.id)?.physio??0);
                for(int i=0;i<count;i++){
                    var p=squad[(int)(MixedIdentity("injwho/"+team.id+"/"+week+"/"+i)%squad.Count)];
                    if(p.unavailableDays>0||MixedIdentity("injp/"+p.id+"/"+week)%1000>=InjuryProneness.Factor(p)/1.6f*1000)continue;
                    bool serious=MixedIdentity("injs/"+p.id+"/"+week)%1000<AiSeriousInjuryShare*1000;uint h=MixedIdentity("injd/"+p.id+"/"+week);
                    float days=serious?AiSeriousMinDays+h%AiSeriousSpread:AiInjuryMinDays+h%AiInjurySpread;
                    days*=1-physio/20f*PhysioExtraRecoveryShare;   // même économie que PhysioSavesADay, en moyenne
                    int total=Math.Max(1,(int)days);string type=serious?"ligament":MixedIdentity("injt/"+p.id+"/"+week)%1000<AiMuscleShare*1000?"muscle":"bruise";p.unavailableDays=total;d.injuries.Add(new AiInjury{player=p.id,type=type,until=life.day+total});SavePlayer(p);
                }
            }
            AiRelapseWeek(db,week);
        }

        public const float AiMuscleShare=.65f;   // part des blessures legeres IA qui sont musculaires (le reste : contusions)
        // Rechutes IA : un joueur de retour reste expose pendant la fenetre de son type.
        void AiRelapseWeek(Database db,int week)
        {
            var d=AiDepth();
            foreach(var r in d.recent.ToArray()){
                int since=life.day-r.until;if(since>=RelapseWindow(r.type)){d.recent.Remove(r);continue;}
                var p=db.Find(r.player);if(p==null||p.team==null||p.team=="free"||p.team=="retired"||p.unavailableDays>0)continue;
                float risk=AiRelapseWeeklyBase*RelapseMultiplier(r.type,since)*InjuryProneness.Factor(p);
                if(MixedIdentity("rel/"+r.player+"/"+week)%1000>=risk*1000)continue;
                int days=Math.Max(1,(int)((r.type=="ligament"?AiSeriousMinDays:r.type=="muscle"?AiInjuryMinDays+AiInjurySpread/2:AiInjuryMinDays)*RelapseDurationFactor));
                p.unavailableDays=days;d.injuries.Add(new AiInjury{player=p.id,type=r.type,until=life.day+days});d.recent.Remove(r);SavePlayer(p);
            }
        }

        // ---- contrats des clubs IA (modèle de gestion approfondie) ----
        public static float AiClubReputation(long revenue)=>Mathx.Clamp(25+16*(float)Math.Log10(Math.Max(1000000,revenue)/1000000.0),20,95);
        public sealed class AiContractTerms { public bool accepted;public long wage,goalBonus,cleanSheetBonus,releaseClause,agentFee;public int years;public ContractDecision decision; }
        public static int AiContractYears(int age)=>age>=31?1:age>=29?2:3;
        // Primes proposées par l'IA : buts pour les attaquants et milieux, clean sheets pour gardiens et défenseurs.
        public static ContractExtras AiExtras(string group,long wage)=>new ContractExtras{goalBonus=group=="FW"?wage*12/100:group=="MF"?wage*6/100:0,cleanSheetBonus=group=="GK"||group=="DF"?wage*6/100:0};
        public static long AiReleaseClauseFor(PlayerData p,float squadAverage,uint draw)
        {
            if(p.age>=32||p.rating+p.development<squadAverage+3||draw%100>=35)return 0;   // 35 % des cadres ont une clause
            return (long)(p.value*(1.5+draw/100%15/10.0));
        }
        // Renouvellement d'un contrat d'un club IA : le joueur réclame selon le modèle, le club propose dans son plafond.
        AiContractTerms AiRenewalTerms(PlayerData p,ClubData team,ClubDevelopmentReference reference,int rank,long offer,long ceilingShare)
        {
            var terms=new AiContractTerms{years=AiContractYears(p.age)};string group=PlayerStats.Group(p.position);var extras=AiExtras(group,offer);
            var ctx=new ContractContext{rating=p.rating+p.development,squadAverage=reference.rating,clubReputation=AiClubReputation(team.annualRevenue),happiness=rank<AiMatchStats.StarterCount?62:45,age=p.age,years=terms.years,value=p.value,currentWage=p.wage,legacyWage=Math.Max(p.wage,1),
                role=rank<5?"key":rank<AiMatchStats.StarterCount?"rotation":p.age<=21?"youth":"rotation",position=group=="DF"?"DF":group=="MF"?"MF":group=="FW"?"FW":"GK",renewal=true,free=false};
            terms.decision=ContractModel.Evaluate(ctx,offer,0,extras);terms.wage=offer;
            if(terms.decision.verdict==ContractVerdict.Accept)terms.accepted=true;
            else if(terms.decision.verdict==ContractVerdict.Counter){terms.accepted=true;terms.wage=Math.Max(offer,Math.Min(terms.decision.counterWage,Math.Min(ceilingShare,offer*AiCounterStretchPercent/100)));}   // il ne part que si l'offre est très en dessous de ses attentes (refus du modèle)
            if(terms.accepted){extras=AiExtras(group,terms.wage);terms.goalBonus=extras.goalBonus;terms.cleanSheetBonus=extras.cleanSheetBonus;terms.agentFee=(long)(ContractModel.AgentFee(terms.wage,terms.years,p.rating,true)*AiRenewalAgentShare);
                terms.releaseClause=AiReleaseClauseFor(p,reference.rating,MixedIdentity("clause/"+p.id+"/"+world.year));}
            return terms;
        }
        // Transfert entre clubs IA : salaire selon la demande du joueur (plafonné), honoraires d'agent du modèle, primes et clause.
        public long AiTransferWage(PlayerData candidate,ClubData buyer,float squadAverage,int rank)
        {
            var ctx=new ContractContext{rating=candidate.rating+candidate.development,squadAverage=squadAverage,clubReputation=AiClubReputation(buyer.annualRevenue),happiness=55,age=candidate.age,years=3,value=candidate.value,currentWage=candidate.wage,legacyWage=Math.Max(candidate.wage,1),
                role=rank<5?"key":"rotation",position=PlayerStats.Group(candidate.position),renewal=false,free=false};
            long demanded=ContractModel.DemandedWeekly(ctx);
            return Math.Min((long)(candidate.wage*1.35),Math.Max((long)(candidate.wage*1.1),demanded));
        }
        void ApplyAiTerms(Employment contract,AiContractTerms terms){contract.goalBonus=terms.goalBonus;contract.cleanSheetBonus=terms.cleanSheetBonus;contract.releaseClause=terms.releaseClause;}

        // Une fois par saison : primes de buts et de clean sheets des clubs IA, d'après les statistiques estimées.
        void AiPaySeasonBonuses(Database db,IEnumerable<PlayerStatLine> lines)
        {
            var byPlayer=new Dictionary<string,Employment>(StringComparer.Ordinal);foreach(var c in world.contracts)if(c.goalBonus>0||c.cleanSheetBonus>0)byPlayer[c.player]=c;
            var perClub=new Dictionary<string,long>(StringComparer.Ordinal);
            foreach(var l in lines){
                if(l.club==club&&world.managerStatus=="employed")continue;if(!byPlayer.TryGetValue(l.id,out var c)||c.club!=l.club)continue;
                perClub[l.club]=perClub.GetValueOrDefault(l.club)+c.goalBonus*l.goals+c.cleanSheetBonus*l.cleanSheets;
            }
            var accounts=world.aiAccounts.ToDictionary(a=>a.club);
            foreach(var kv in perClub.OrderBy(k=>k.Key,StringComparer.Ordinal))if(kv.Value>0&&accounts.TryGetValue(kv.Key,out var a))AiEntry(a,-kv.Value,"Primes de buts et clean sheets IA");
        }

        // ---- clauses libératoires ----
        // Donne une clause aux cadres des clubs IA qui n'en ont pas encore (tirage stable par joueur) ; une seule passe par mois.
        void AiSeedReleaseClauses(Database db)
        {
            var state=AiDepth();if(life.day-state.lastClauseSeed<AiStaffReviewDays)return;state.lastClauseSeed=life.day;
            var squads=new Dictionary<string,float>(StringComparer.Ordinal);
            foreach(var g in db.players.Where(p=>p.team!=null&&p.team!="free"&&p.team!="retired"&&!p.team.StartsWith("academy-")).GroupBy(p=>p.team))squads[g.Key]=(float)g.Average(p=>p.rating);
            foreach(var c in world.contracts){
                if(c.releaseClause>0||c.IsLoan||c.until<=life.day+60||c.club==null||!squads.TryGetValue(c.club,out var average))continue;
                if(c.club==club&&world.managerStatus=="employed")continue;
                var p=db.Find(c.player);if(p==null||p.team!=c.club)continue;
                c.releaseClause=AiReleaseClauseFor(p,average,MixedIdentity("clauseseed/"+p.id));
            }
        }
        // Un club IA plus riche active une clause libératoire d'un autre club IA, pendant le mercato.
        void AiReleaseClauseWeek(Database db)
        {
            if(!WindowOpen)return;var d=AiDepth();int week=life.day/7;
            EnsureAiClubAccounts(db);var accounts=world.aiAccounts.ToDictionary(a=>a.club);var teams=db.clubs.Where(t=>t.playable).ToDictionary(t=>t.id);
            var rich=teams.Values.Where(t=>(t.id!=club||world.managerStatus!="employed")&&AiAmbition(t.id)>.4f).OrderByDescending(t=>t.annualRevenue).ThenBy(t=>t.id,StringComparer.Ordinal).Take(60).ToList();
            var protectedPlayers=new HashSet<string>(world.offers.Where(o=>o.status=="accepted"||o.status=="scheduled"||o.status=="pending"||o.status=="sale"||o.status=="sale-pending").Select(o=>o.player));
            var byTeam=db.players.Where(p=>p.team!=null).GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.ToList());var counts=byTeam.ToDictionary(k=>k.Key,k=>k.Value.Count);var levels=new Dictionary<string,float>(StringComparer.Ordinal);
            float Level(string id){if(!levels.TryGetValue(id,out var v)){v=byTeam.TryGetValue(id,out var list)&&list.Count>0?(float)list.OrderByDescending(x=>x.rating+x.development).Take(AiMatchStats.StarterCount).Average(x=>x.rating+x.development):30;levels[id]=v;}return v;}
            foreach(var c in world.contracts.Where(c=>c.releaseClause>0&&!c.IsLoan&&c.until>life.day+60&&c.club!=null&&teams.ContainsKey(c.club)).OrderBy(c=>c.player,StringComparer.Ordinal).ToList()){
                if(c.club==club&&world.managerStatus=="employed")continue;   // le club géré a sa propre procédure (ReleaseClauseDay)
                if(MixedIdentity("clausetry/"+c.player+"/"+week)%1000>=AiClauseWeeklyChance*1000||protectedPlayers.Contains(c.player))continue;
                var p=db.Find(c.player);if(p==null||p.team!=c.club||counts.GetValueOrDefault(c.club)<=AiClauseMinSquad)continue;var seller=teams[c.club];
                foreach(var buyer in rich.OrderBy(t=>MixedIdentity("clausebuyer/"+c.player+"/"+t.id)).Take(AiClauseBuyersTried)){
                    if(buyer.id==c.club||buyer.annualRevenue<seller.annualRevenue||buyer.annualRevenue<c.releaseClause*4||!accounts.TryGetValue(buyer.id,out var payer)||!accounts.TryGetValue(c.club,out var receiver))continue;
                    if(p.rating+p.development<Level(buyer.id)-AiClauseLevelSlack)continue;
                    long fee=c.releaseClause,wage=Math.Max(p.wage,(long)(p.wage*1.15)),agent=ContractModel.AgentFee(wage,3,p.rating,false);
                    if(payer.cash-buyer.annualRevenue/4-AiCommitted(buyer.id)<fee+agent)continue;
                    AiEntry(payer,-fee,"Clause libératoire IA · "+p.name);AiEntry(receiver,fee,"Clause libératoire IA · vente de "+p.name);AiEntry(payer,-agent,"Honoraires agent IA · "+p.name);
                    string from=p.team;SettlePermanentDepartureGrowth(p);p.team=buyer.id;p.wage=wage;c.club=buyer.id;c.wage=wage;c.until=life.day+365*3;c.joined=life.day;c.releaseClause=(long)(p.value*2);c.estimated=true;
                    counts[from]=counts.GetValueOrDefault(from)-1;counts[buyer.id]=counts.GetValueOrDefault(buyer.id)+1;SavePlayer(p);
                    world.aiTransfers.Add(new AiTransferRecord{day=life.day,player=p.id,buyer=buyer.id,seller=from,year=world.year,fee=fee,agentFee=agent,wage=wage});
                    d.clauseTriggers++;d.clauseSales+=fee;d.agentFeesPaid+=agent;break;
                }
            }
        }
        public void AiStaffReviewForTests(Database db)=>AiStaffReview(db);
        public void AiInjuryWeekForTests(Database db)=>AiInjuryWeek(db);
        public void AiClauseWeekForTests(Database db){AiSeedReleaseClauses(db);AiReleaseClauseWeek(db);}
        public void AiSeasonEndForTests(Database db)=>AiStatsSeasonEnd(db);
        public AiContractTerms AiRenewalTermsForTests(PlayerData p,ClubData team,ClubDevelopmentReference reference,int rank,long offer,long ceilingShare)=>AiRenewalTerms(p,team,reference,rank,offer,ceilingShare);
        public const float AiClauseWeeklyChance=.04f;public const int AiClauseMinSquad=19,AiClauseBuyersTried=6;public const float AiClauseLevelSlack=2f;
    }
}
