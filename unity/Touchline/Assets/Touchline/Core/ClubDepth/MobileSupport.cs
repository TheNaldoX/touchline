using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Notifications locales : quels messages du club deviennent une notification, et lesquels l'utilisateur a activees (Reglages).
    public enum NotificationKind { MatchReady, OfferReceived, PlayerInjured, ContractExpiring }
    public class NotificationRequest { public NotificationKind kind;public string title,body;public int messageId; }
    public static class MobileNotifications
    {
        public static readonly NotificationKind[] All={NotificationKind.MatchReady,NotificationKind.OfferReceived,NotificationKind.PlayerInjured,NotificationKind.ContractExpiring};
        public static string PreferenceKey(NotificationKind kind)=>"notify-"+kind.ToString().ToLowerInvariant();
        public static string Label(NotificationKind kind)=>kind==NotificationKind.MatchReady?"Match prêt":kind==NotificationKind.OfferReceived?"Offre reçue":kind==NotificationKind.PlayerInjured?"Joueur blessé":"Contrat qui expire";
        public const string ForegroundKey="notify-foreground";
        public static bool TryClassify(ClubMessage m,out NotificationKind kind)
        {
            kind=NotificationKind.MatchReady;if(m==null||string.IsNullOrEmpty(m.subject))return false;
            if(m.sender=="Staff médical"&&m.subject.EndsWith("• blessure",StringComparison.Ordinal)){kind=NotificationKind.PlayerInjured;return true;}
            if(m.subject.StartsWith("Offre pour ",StringComparison.Ordinal)){kind=NotificationKind.OfferReceived;return true;}
            if(m.subject.StartsWith("Contrat : ",StringComparison.Ordinal)||m.subject=="Six mois de contrat"||m.subject.StartsWith("Précontrat proposé",StringComparison.Ordinal)){kind=NotificationKind.ContractExpiring;return true;}
            return false;
        }
        // Messages arrives apres sinceMessageId, filtres par les types actives. Un seul par type pour eviter une rafale.
        public static List<NotificationRequest> FromMessages(IEnumerable<ClubMessage> messages,int sinceMessageId,Func<NotificationKind,bool> enabled)
        {
            var list=new List<NotificationRequest>();var seen=new HashSet<NotificationKind>();
            foreach(var m in (messages??Enumerable.Empty<ClubMessage>()).Where(x=>x.id>sinceMessageId&&!x.read).OrderBy(x=>x.id)){
                if(!TryClassify(m,out var kind)||!enabled(kind)||!seen.Add(kind))continue;
                list.Add(new NotificationRequest{kind=kind,title=m.subject,body=m.text==null?"":m.text.Length>140?m.text.Substring(0,137)+"…":m.text,messageId=m.id});
            }
            return list;
        }
    }
    public partial class Career
    {
        // Rencontre a jouer aujourd'hui (ou en retard) et non commencee : base de la notification « match prêt ».
        public NotificationRequest MatchReadyNotification(Database db)
        {
            if(world==null||life==null||world.managerStatus!="employed"||match!=null&&!match.finished)return null;
            var next=NextFixture();if(next==null||next.day>life.day)return null;
            string opponent=db.clubs.FirstOrDefault(c=>c.id==(next.home==club?next.away:next.home))?.name??"l’adversaire";
            return new NotificationRequest{kind=NotificationKind.MatchReady,title="Match prêt",body=CompetitionName(db,next.league)+" contre "+opponent+" : votre équipe vous attend."};
        }
    }

    // Mode match rapide : temps forts d'une rencontre (buts, grosses occasions, arrets, poteaux, expulsions, blessures).
    public class MatchHighlight { public int minute,homeScore,awayScore,side;public string kind,player,text;public float xg; }
    public static class QuickMatch
    {
        public const float KeyChanceXg=.12f;       // une frappe compte comme grosse occasion a partir de cet xG
        const float GoalShotWindow=1.5f;            // s : une frappe suivie d'un but du meme joueur n'est pas comptee deux fois
        public static readonly string[] Kinds={"goal","shot","save","woodwork","red","injury"};
        // Extrait les temps forts des evenements a partir de fromEvent ; next est l'index a repasser a l'appel suivant (lecture progressive).
        public static List<MatchHighlight> Extract(MatchState m,int fromEvent,out int next)
        {
            var list=new List<MatchHighlight>();var events=m.events;next=events.Count;
            int h=0,a=0;for(int i=0;i<Math.Min(fromEvent,events.Count);i++)if(events[i].kind=="goal"){if(events[i].side==0)h++;else a++;}
            for(int i=fromEvent;i<events.Count;i++){
                var e=events[i];
                if(e.kind=="goal"){if(e.side==0)h++;else a++;}
                else if(e.kind=="shot"){
                    if(e.xg<KeyChanceXg)continue;
                    bool becameGoal=false;for(int j=i+1;j<events.Count&&events[j].time-e.time<=GoalShotWindow;j++)if(events[j].kind=="goal"&&events[j].player==e.player){becameGoal=true;break;}
                    if(becameGoal)continue;
                }
                else if(e.kind!="save"&&e.kind!="woodwork"&&e.kind!="red"&&!(e.kind=="injury"&&e.side==0))continue;
                else if(e.kind=="save"&&events.Take(i).Reverse().Take(3).All(x=>x.kind!="shot"||x.xg<KeyChanceXg))continue;
                list.Add(new MatchHighlight{minute=m.MinuteAt(e.time),kind=e.kind,side=e.side,player=e.player,text=e.text,xg=e.xg,homeScore=h,awayScore=a});
            }
            return list;
        }
        public static string KindLabel(string kind)=>kind=="goal"?"BUT":kind=="shot"?"Grosse occasion":kind=="save"?"Arrêt":kind=="woodwork"?"Poteau":kind=="red"?"Carton rouge":"Blessure";
    }
}
