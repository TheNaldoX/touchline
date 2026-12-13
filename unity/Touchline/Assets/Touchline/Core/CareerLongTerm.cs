using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Career projections anchored once to the loaded roster; these are not verified future salaries.
    [Serializable] public class ClubDevelopmentReference
    {
        public string club; public float rating; public long wage,value,revenue; public int squadSize;
    }
    public partial class Career
    {
        public static int RetirementThreshold(PlayerData player)=>(player.Goalkeeper?40:37)+(player.rating>=80?3:player.rating>=72?1:0);
        // Chance that an outfield player retires at a given age when his contract
        // ends (or he is without a club); goalkeepers three years later. Most
        // professionals stop between 32 and 36; the best play on longer.
        // Renewal: share of his current wage a player accepts before leaving at expiry;
        // from VeteranRenewalAge the market offers less, so he accepts a deeper cut.
        const float AcceptedWageShare=.75f,VeteranAcceptedWageShare=.6f;const int VeteranRenewalAge=30;
        // From this age an expiring player rated below the club reference leaves.
        const int VeteranReleaseAge=32;
        // Youth graduates per computer-run club and summer, extra places they may
        // take above the reference squad size, and rating below a replacement.
        const int YouthIntakePerSeason=1,YouthSquadAllowance=2;const float YouthRatingGap=8f;
        const int YouthMinAge=17,YouthAgeSpread=2;const float YouthPotentialSpread=8f,YouthMinRating=30f,MaxPotential=94f;
        // Retirement chance multipliers: established (72+) and star (80+) players
        // play on longer; a player already without a club stops sooner.
        const float RetireEstablished=.7f,RetireStar=.4f,RetireWithoutClub=1.5f;
        // Condition physique : un joueur usé (condition basse, ou longue indisponibilité à 33 ans et plus) s'arrête plus tôt.
        const float RetireLowFitness=1.25f,RetireLowFitnessBelow=70f,RetireLongInjuryChance=.5f;const int RetireLongInjuryDays=180,RetireLongInjuryAge=33;
        static readonly float[] RetirementByAge={.04f,.10f,.18f,.28f,.40f,.55f}; // ages 31 to 36
        public bool ChoosesToRetire(PlayerData p,Employment contract)
        {
            int age=p.age-(p.Goalkeeper?3:0);if(age<31||string.IsNullOrEmpty(p.team)||p.team=="retired"||p.team.StartsWith("academy-"))return false;
            // A player who has agreed a move (pre-contract, scheduled transfer) carries on.
            if(world.offers.Any(o=>o.player==p.id&&(o.status=="scheduled"||o.status=="accepted")))return false;
            // Only at the end of a deal: nobody walks away from a running contract.
            bool free=p.team=="free"||contract==null||contract.club!=p.team;
            if(!free&&(contract.until>life.day+21||contract.IsLoan))return false;
            float chance=RetirementByAge[Math.Min(age-31,RetirementByAge.Length-1)]*(p.rating>=80?RetireStar:p.rating>=72?RetireEstablished:1f)*(free&&p.team=="free"?RetireWithoutClub:1f);
            if(p.fitness<RetireLowFitnessBelow)chance*=RetireLowFitness;
            if(age>=RetireLongInjuryAge&&p.unavailableDays>=RetireLongInjuryDays)chance=Math.Max(chance,RetireLongInjuryChance);
            // Stable per player and season: no draw from the career generator.
            return StableIdentity("retire:"+p.id+":"+world.year)%1000<chance*1000;
        }
        void AnnualPlayerDevelopment(Database db)
        {
            ProcessAiEmployment(db);
            // Daily training is an accrued improvement, not a temporary match modifier.
            // Settle it once before aging/renewals so ability, salary and attributes agree.
            foreach(var person in life.players){
                var player=db.Find(person.id);if(player==null||player.team!=club)continue;
                float gain=Math.Min(Math.Max(0,person.growth),Math.Max(0,player.potential-player.rating));
                player.rating+=gain;foreach(var attribute in player.attributes??Array.Empty<AttributeValue>())attribute.value=Math.Min(99,attribute.value+gain);
                person.growth=0;player.development=0;
            }
            ApplyAnnualProgress(db);
            world.developmentReferences ??= new List<ClubDevelopmentReference>();
            var references=world.developmentReferences.ToDictionary(x=>x.club);
            var squads=db.players.Where(p=>p.team!="retired").GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.ToList());
            foreach(var team in db.clubs){
                if(references.ContainsKey(team.id)||!squads.TryGetValue(team.id,out var squad)||squad.Count==0)continue;
                var reference=new ClubDevelopmentReference{club=team.id,rating=squad.Average(p=>p.rating),wage=(long)squad.Average(p=>p.wage),value=(long)squad.Average(p=>p.value),revenue=Math.Max(1,team.annualRevenue),squadSize=Math.Max(22,Math.Min(32,squad.Count))};
                references.Add(team.id,reference);world.developmentReferences.Add(reference);
            }
            var contracts=world.contracts.ToDictionary(c=>c.player);
            var facilities=(world.aiAccounts??new List<AiClubAccount>()).ToDictionary(a=>a.club);
            foreach(var p in db.players.Where(p=>p.team!="retired")){
                // Known birthdays advance with the actual date, never a
                // second time at season rollover. Unknown ages keep the
                // existing annual simulation rather than inventing a birthday.
                p.age=PlayerChronology.TryAge(p,Date,out int datedAge)?datedAge:p.age+1;
                // Managed players develop through daily training; do not apply the AI increment twice.
                if((p.team!=club||world.managerStatus!="employed")&&p.team!="free"&&!p.team.StartsWith("academy-")&&p.age<=26){
                    float training=facilities.TryGetValue(p.team,out var infrastructure)?1+(infrastructure.training-1)*.06f:1;
                    float gain=Math.Min(Math.Max(0,p.potential-p.rating),(p.age<22?2.8f:p.age<25?1.8f:.7f)*(.8f+StableIdentity(p.id)%41/100f)*training*AiCoachFactor(p.team,PlayerStats.Group(p.position)));
                    p.rating+=gain;foreach(var a in p.attributes??Array.Empty<AttributeValue>())a.value=Math.Min(99,a.value+gain);
                }
                if(p.age>31){p.rating=Math.Max(25,p.rating-(p.Goalkeeper?.5f:1.3f));p.potential=Math.Max(p.rating,p.potential-1);foreach(var a in p.attributes??Array.Empty<AttributeValue>()){bool physical=a.key=="sprintSpeed"||a.key=="acceleration"||a.key=="stamina";a.value=Mathx.Clamp(a.value-(physical?1.8f:p.Goalkeeper?.35f:.6f),10,99);}}
                if(p.age>=RetirementThreshold(p)||ChoosesToRetire(p,contracts.TryGetValue(p.id,out var endingContract)?endingContract:null)||contracts.TryGetValue(p.id,out var retirementContract)&&retirementContract.retirement>=0&&retirementContract.retirement<=life.day){
                    bool managed=p.team==club;string formerTeam=p.team;ArchiveRetiredPlayer(p);p.team="retired";SecondCareerAtRetirement(db,p,formerTeam);if(contracts.TryGetValue(p.id,out var employment)){employment.club="retired";CloseRetiredLoan(employment);}
                    life.players.RemoveAll(x=>x.id==p.id);
                    if(managed)Mail("Secrétariat","Retraite effective",p.name+" met un terme à sa carrière.",p.id);
                }else if(p.team.StartsWith("academy-")&&p.age>=22){
                    bool managed=p.team=="academy-"+club;p.team="free";p.wage=Math.Max(250,p.wage);
                    var path=world.youth.FirstOrDefault(y=>y.player==p.id);if(path!=null){path.group="released";path.mentor=null;}
                    if(managed)Mail("Formation","Fin du parcours au centre",p.name+" quitte le centre à 22 ans et recherche un contrat senior. Il reste accessible sur le marché libre.",p.id,"academy");
                }
            }
            var additions=new List<PlayerData>();
            // Replace retiring roles, then fill vacancies left by sales. Never take control of the user's squad.
            foreach(var team in db.clubs.Where(t=>t.id!=club||world.managerStatus!="employed")){
                if(!references.TryGetValue(team.id,out var reference)||!squads.TryGetValue(team.id,out var before))continue;
                var live=before.Where(p=>p.team==team.id).ToList();long wageCeiling=AiGrossWageCeiling(team);
                int squadSize=Math.Min(reference.squadSize,AiSquadTargetMax);
                foreach(var retired in before.Where(p=>p.team=="retired")){
                    if(live.Count>=squadSize)break;
                    // A free agent of the role first; his terms are set with the renewals below.
                    var free=FreeAgentReplacement(db,reference,retired,contracts);if(free!=null){free.team=team.id;live.Add(free);continue;}
                    var newcomer=CreateReplacement(db,team,reference,retired,additions.Count);additions.Add(newcomer);live.Add(newcomer);
                }
                while(live.Count<squadSize){
                    var template=before.OrderBy(p=>live.Count(x=>x.Goalkeeper==p.Goalkeeper&&x.position==p.position)).First();
                    var candidate=db.players.Where(p=>p.team=="free"&&p.age>=18&&p.age<32&&p.Goalkeeper==template.Goalkeeper&&p.position==template.position&&p.rating>=reference.rating-9&&p.rating<=reference.rating+5&&(!contracts.TryGetValue(p.id,out var activeLoan)||!activeLoan.IsLoan)&&!world.offers.Any(o=>o.player==p.id&&o.status=="scheduled")).OrderBy(p=>Math.Abs(p.rating-reference.rating)).FirstOrDefault();
                    if(candidate==null){candidate=CreateReplacement(db,team,reference,template,additions.Count);additions.Add(candidate);}else candidate.team=team.id;
                    live.Add(candidate);
                }
                // Academy graduates join every summer, even with a full squad: the
                // expiring fringe below is then released rather than renewed.
                for(int k=0;k<YouthIntakePerSeason&&live.Count<squadSize+YouthSquadAllowance;k++){
                    var youth=CreateReplacement(db,team,reference,live[(int)(Roll()*live.Count)],additions.Count);youth.age=YouthMinAge+(int)(Roll()*YouthAgeSpread);
                    youth.rating=Math.Max(YouthMinRating,youth.rating-YouthRatingGap);foreach(var a in youth.attributes??Array.Empty<AttributeValue>())a.value=Math.Max(10,a.value-YouthRatingGap);
                    youth.potential=Math.Min(MaxPotential,Math.Max(youth.potential,youth.rating+YouthRatingGap+Roll()*YouthPotentialSpread));
                    additions.Add(youth);live.Add(youth);
                }
                var surplus=new HashSet<string>();int remaining=live.Count,keepers=live.Count(p=>p.Goalkeeper);
                foreach(var fringe in live.Where(p=>contracts.TryGetValue(p.id,out var e)&&!e.IsLoan&&e.until<=life.day+21).OrderBy(p=>p.rating)){
                    if(remaining<=squadSize)break;if(fringe.Goalkeeper&&keepers<=2)continue;
                    // Do not empty a role merely to reduce payroll; wait for a different expiry.
                    if(live.Count(p=>p.position==fringe.position&&!surplus.Contains(p.id))<=1)continue;
                    surplus.Add(fringe.id);remaining--;if(fringe.Goalkeeper)keepers--;
                }
                double weights=live.Where(p=>!surplus.Contains(p.id)).Sum(p=>Math.Max(p.wage,reference.wage*Math.Pow(1.075,p.rating-reference.rating)));
                var departing=new List<PlayerData>();
                foreach(var p in live){
                    if(contracts.TryGetValue(p.id,out var contract)&&contract.IsLoan)continue;
                    if(surplus.Contains(p.id)){contract.aiRelease=true;continue;}
                    bool newEmployment=contract==null||contract.club!=team.id;
                    if(newEmployment||contract.until<=life.day+21){
                        // A declining veteran below the club's level is not offered a new deal.
                        if(!newEmployment&&p.age>=VeteranReleaseAge&&p.rating<reference.rating){contract.aiRelease=true;departing.Add(p);continue;}
                        float level=(float)Math.Pow(1.075,p.rating-reference.rating),resources=Mathx.Clamp(team.annualRevenue/(float)reference.revenue,.45f,2);
                        double expected=reference.wage*level*resources*(AiWagePremiumMin+AiWagePremiumRange*AiAmbition(team.id));if(!newEmployment)expected=Math.Max(expected,p.wage*(p.age<30?1.02:.95));
                        double share=Math.Max(p.wage,reference.wage*level)/Math.Max(1,weights);long offer=Math.Max(250,(long)Math.Min(expected,wageCeiling*share));
                        AiContractTerms aiTerms=null;
                        if(!newEmployment&&p.wage>0){
                            aiTerms=AiRenewalTerms(p,team,reference,live.Count(x=>x.rating>p.rating),offer,(long)(wageCeiling*share));
                            if(!aiTerms.accepted||offer<p.wage*(p.age>=VeteranRenewalAge?VeteranAcceptedWageShare:AcceptedWageShare)*.9){contract.aiRelease=true;departing.Add(p);continue;}
                            offer=aiTerms.wage;
                        }
                        p.value=Math.Max(25000,(long)(reference.value*level*(p.age>30?.55f:1)));
                        p.salarySource="Projection de carrière : contrat estimé, niveau et plafond salarial du club";p.valueSource="Estimation de simulation, hors cotation réelle";
                        if(contract==null){contract=new Employment{player=p.id,club=team.id};world.contracts.Add(contract);contracts.Add(p.id,contract);}
                        if(!newEmployment&&contract.until>life.day){contract.nextWage=offer;contract.wageChangeDay=contract.until+1;}else {p.wage=offer;contract.wage=offer;contract.nextWage=0;contract.wageChangeDay=0;}
                        contract.club=team.id;contract.until=life.day+365*(p.age>=31?1:p.age>=29?2:3);contract.estimated=true;contract.aiRelease=false;
                        if(aiTerms!=null){ApplyAiTerms(contract,aiTerms);if(aiTerms.agentFee>0&&facilities.TryGetValue(team.id,out var agentAccount)){AiEntry(agentAccount,-aiTerms.agentFee,"Honoraires agent IA · renouvellement "+p.name);AiDepth().agentFeesPaid+=aiTerms.agentFee;AiDepth().agentFeesRenewals+=aiTerms.agentFee;}}
                    }
                }
                // Announced non-renewals are replaced only up to the reference squad size:
                // first by a free agent of the same role and level (an experienced,
                // affordable player), else by an academy pathway. The departing player
                // keeps his signed wage until expiry. No unplayable squad in August.
                int staying=live.Count-surplus.Count-departing.Count;
                foreach(var leaving in departing){
                    if(staying>=squadSize)break;staying++;
                    long replacementWage=Math.Max(250,(long)(wageCeiling*.85/Math.Max(22,reference.squadSize)));
                    var free=FreeAgentReplacement(db,reference,leaving,contracts);
                    if(free!=null){
                        float level=(float)Math.Pow(1.075,free.rating-reference.rating);
                        free.team=team.id;free.wage=Math.Max(250,(long)Math.Min(reference.wage*level,replacementWage*Math.Max(1,level)));
                        free.salarySource="Projection de carrière : joueur libre recruté, enveloppe du club";
                        if(!contracts.TryGetValue(free.id,out var signed)){signed=new Employment{player=free.id};world.contracts.Add(signed);contracts.Add(free.id,signed);}
                        signed.club=team.id;signed.wage=free.wage;signed.until=life.day+365*FreeAgentContractYears;signed.joined=life.day;signed.estimated=true;signed.aiRelease=false;signed.nextWage=0;signed.wageChangeDay=0;signed.retirement=-1;
                        continue;
                    }
                    // A budget share is a ceiling, not the salary of an unproven graduate.
                    // Use the same club-reference level scale as other new contracts.
                    var p=CreateReplacement(db,team,reference,leaving,additions.Count);
                    p.wage=Math.Max(250,(long)Math.Min(reference.wage*Math.Pow(1.075,p.rating-reference.rating),replacementWage));p.value=Math.Max(25000,reference.value/2);
                    p.salarySource="Premier contrat simulé, enveloppe du club";additions.Add(p);
                    world.contracts.Add(new Employment{player=p.id,club=team.id,wage=p.wage,until=life.day+365*3,estimated=true});
                }
            }
            db.players=db.players.Concat(additions).ToArray();
            var retiredIds=new HashSet<string>(db.players.Where(p=>p.team=="retired").Select(p=>p.id));world.contracts.RemoveAll(c=>retiredIds.Contains(c.player));
            var saved=world.rosterChanges.ToDictionary(p=>p.id);foreach(var p in db.players)saved[p.id]=p;world.rosterChanges=saved.Values.ToList();
            world.youth.RemoveAll(y=>db.Find(y.player)?.team=="retired");
        }
        // A free agent replacing an announced departure signs for two seasons; he must
        // fit the role and sit within this band of the club's reference level (0–100).
        const int FreeAgentContractYears=2,FreeAgentMaxAge=29;const float FreeAgentBelowReference=9f,FreeAgentAboveReference=5f;
        PlayerData FreeAgentReplacement(Database db,ClubDevelopmentReference reference,PlayerData leaving,Dictionary<string,Employment> contracts)
        {
            string role=leaving.positions?.FirstOrDefault()??leaving.position;
            return db.players.Where(p=>p.team=="free"&&p.age>=18&&p.age<=FreeAgentMaxAge&&p.Goalkeeper==leaving.Goalkeeper&&(p.position==leaving.position||p.positions?.FirstOrDefault()==role)
                    &&p.rating>=reference.rating-FreeAgentBelowReference&&p.rating<=reference.rating+FreeAgentAboveReference
                    &&(!contracts.TryGetValue(p.id,out var loan)||!loan.IsLoan)&&!world.offers.Any(o=>o.player==p.id&&o.status=="scheduled"))
                .OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault();
        }
        void ProcessAiEmployment(Database db)
        {
            foreach(var contract in world.contracts){
                if(contract.nextWage<=0&&!contract.aiRelease)continue;
                var p=db.Find(contract.player);if(p==null||p.team!=contract.club||contract.IsLoan)continue;
                if(contract.nextWage>0&&contract.wageChangeDay<=life.day){p.wage=contract.nextWage;contract.wage=p.wage;contract.nextWage=0;contract.wageChangeDay=0;SavePlayer(p);}
                if(contract.aiRelease&&contract.until<=life.day&&!(contract.retirement>=0&&contract.retirement<=life.day)&&!world.offers.Any(o=>o.player==p.id&&o.status=="scheduled")){
                    bool managed=p.team==club;SettlePermanentDepartureGrowth(p);p.team="free";contract.club="free";contract.aiRelease=false;life.players.RemoveAll(x=>x.id==p.id);SavePlayer(p);
                    if(managed)Mail("Secrétariat","Départ en fin de contrat",p.name+" n’a pas accepté la proposition de renouvellement et quitte le club à l’échéance.",p.id,"transfer");
                }
            }
        }
        PlayerData CreateReplacement(Database db,ClubData team,ClubDevelopmentReference reference,PlayerData template,int serial)
        {
            string[] first={"Alex","Noah","Elias","Adam","Gabriel","Sacha","Amine","Leo","Mathis","Ilyes","Nolan","Hugo"};
            string[] last={"Martin","Morel","Bernard","Petit","Roux","Diallo","Laurent","Perrin","Henry","Simon","Benoit","Garcia"};
            var nationalNames=db.players.Where(p=>p.nationality==template.nationality&&!p.id.StartsWith("gen-")&&!p.id.StartsWith("regen-")&&!string.IsNullOrWhiteSpace(p.name)).Select(p=>p.name).Distinct().ToArray();
            if(nationalNames.Length>0){first=nationalNames.Select(n=>n.Split(' ')[0]).Distinct().ToArray();last=nationalNames.Select(n=>n.Split(' ').Last()).Distinct().ToArray();}
            float rating=Mathx.Clamp(reference.rating-10+Roll()*10,30,83);
            var p=new PlayerData{id="regen-"+team.id+"-"+world.year+"-"+serial,name=first[(int)(Roll()*first.Length)]+" "+last[(int)(Roll()*last.Length)],team=team.id,age=18+(int)(Roll()*4),position=template.position,positions=template.positions?.ToArray(),nationality=template.nationality,number=template.number,preferredFoot=Roll()<.24f?"Left":"Right",rating=rating,potential=Mathx.Clamp(reference.rating+Roll()*9, rating,94),fitness=100,morale=75,heightCm=(template.Goalkeeper?184:170)+(int)(Roll()*17),weightKg=67+(int)(Roll()*20),source="Joueur fictif généré par la carrière",assessment="Niveau et potentiel simulés à partir de la référence initiale du club",physiqueSource="Morphologie fictive générée"};
            var academy=world.aiAccounts?.FirstOrDefault(a=>a.club==team.id);if(academy!=null)p.potential=Math.Min(94,p.potential+(academy.academy-1)*.35f);
            p.attributes=(template.attributes??Array.Empty<AttributeValue>()).Select(a=>new AttributeValue{key=a.key,value=Mathx.Clamp(rating+(a.value-template.rating)*.65f+(Roll()-.5f)*8,10,95)}).ToArray();return p;
        }
    }
}
