using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // « Simuler jusqu'au prochain evenement important » : avance jour apres jour, s'arrete sur un match, une decision requise, une offre,
    // une blessure, un succes ou la fin d'une saison, et rend un resume des jours simules.
    public sealed class SimulationSummary
    {
        public int startDay,endDay,days,newMessages,injuries,rankBefore,rankAfter;public long cashDelta;
        public string stopReason;public bool stoppedOnDecision;
        public List<string> highlights=new List<string>();
        public List<string> Lines(Database db)
        {
            var lines=new List<string>{days==0?"Aucun jour simulé.":days+" jour"+(days>1?"s":"")+" simulé"+(days>1?"s":"")+" (jusqu’au "+Career.Epoch.AddDays(endDay).ToString("dd MMM yyyy",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))+")"};
            if(!string.IsNullOrEmpty(stopReason))lines.Add("Arrêt : "+stopReason);
            if(rankBefore>0&&rankAfter>0)lines.Add("Classement : "+rankBefore+"e → "+rankAfter+"e");
            if(cashDelta!=0)lines.Add("Trésorerie : "+(cashDelta>0?"+":"−")+Math.Abs(cashDelta/1000)+" k€");
            if(injuries>0)lines.Add(injuries+" nouvelle(s) blessure(s)");
            lines.Add(newMessages+" nouveau(x) message(s)");lines.AddRange(highlights);return lines;
        }
    }
    public partial class Career
    {
        public const int MaxSimulatedDays=90,MaxSummaryHighlights=5;   // garde-fou : une intersaison dure environ 70 jours
        int OwnRank(){var div=world?.divisions.FirstOrDefault(d=>d.clubs.Contains(club));if(div==null)return 0;var t=Table(div.id);int i=t.FindIndex(x=>x.club==club);return i<0?0:i+1;}
        public SimulationSummary SimulateUntilImportant(Database db,int maxDays=MaxSimulatedDays)
        {
            var sum=new SimulationSummary{startDay=life.day,endDay=life.day,rankBefore=OwnRank()};long cash=life.cash;int serial=life.serial,year=world?.year??0,achieved=AchievementsUnlocked,medical=life.medical.Count;
            while(sum.days<maxDays){
                if(life.day>=life.nextFixture){sum.stopReason="un match vous attend";break;}
                if(NationalMatchBlocking()){sum.stopReason="un match de sélection vous attend";break;}
                int before=life.serial;
                try{AdvanceDay(db);}catch(InvalidOperationException e){sum.stopReason=e.Message;break;}
                sum.days++;sum.endDay=life.day;
                var fresh=life.messages.Where(m=>m.id>before).ToList();
                if(fresh.Any(m=>MessageNeedsDecision(m))){sum.stoppedOnDecision=true;sum.stopReason="une décision est requise";break;}
                if(world!=null&&world.managerStatus!="employed"){sum.stopReason="vous n’êtes plus en poste";break;}
                if(ChallengeNeedsEndScreen){sum.stopReason="fin de défi";break;}
                if(AchievementsUnlocked>achieved){sum.stopReason="succès débloqué";break;}
                if(fresh.Any(m=>MobileNotifications.TryClassify(m,out var kind)&&(kind==NotificationKind.OfferReceived||kind==NotificationKind.PlayerInjured))){sum.stopReason="offre ou blessure à traiter";break;}
                if(world!=null&&world.year!=year){sum.stopReason="nouvelle saison";break;}
            }
            if(sum.stopReason==null)sum.stopReason="limite de "+maxDays+" jours";
            sum.rankAfter=OwnRank();sum.cashDelta=life.cash-cash;sum.newMessages=life.messages.Count(m=>m.id>serial);sum.injuries=life.medical.Skip(medical).Count();
            sum.highlights=life.messages.Where(m=>m.id>serial&&!string.IsNullOrEmpty(m.subject)).OrderByDescending(m=>MessagePriority(m)).ThenByDescending(m=>m.id).Take(MaxSummaryHighlights).Select(m=>"• "+m.sender+" : "+m.subject).ToList();
            return sum;
        }
    }
}
