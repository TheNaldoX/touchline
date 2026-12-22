using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Fil de messages tel que la messagerie le liste : le message montré (la décision la plus pressante, sinon le dernier).
    public sealed class InboxThread
    {
        public string key;public ClubMessage shown,latest;public int count,unread;public bool decision,pinned;
    }

    public partial class Career
    {
        public static readonly string[] InboxFilters={"Tous","À traiter","Transferts","Joueurs","Club"};
        static readonly string[] MediaSenders={"press","média","media","journal","rumeur","réseaux","supporter"};
        // Famille d'un message pour les puces : une seule par message.
        public string InboxFamily(ClubMessage m)
        {
            string sender=(m.sender??"").ToLowerInvariant();
            if(MediaSenders.Any(sender.Contains))return "Club";
            string category=MessageCategory(m);
            return category=="Recrutement"?"Transferts":category=="Joueurs"||category=="Médical"?"Joueurs":"Club";
        }
        public bool InboxMatches(ClubMessage m,string filter)=>
            filter=="À traiter"?MessageNeedsDecision(m):filter!="Transferts"&&filter!="Joueurs"&&filter!="Club"||InboxFamily(m)==filter;
        // Fils dans l'ordre de traitement (décisions d'abord, puis priorité et nouveauté). Les compteurs portent sur le fil entier.
        public List<InboxThread> InboxThreads(string filter,Func<ClubMessage,bool> search=null)
        {
            if(life==null)return new List<InboxThread>();
            var whole=life.messages.ToLookup(MessageThreadKey);
            return OrderedMessages(life.messages.Where(m=>InboxMatches(m,filter)&&(search==null||search(m)))).GroupBy(MessageThreadKey).Select(group=>
            {
                var latest=group.OrderByDescending(m=>m.id).First();bool decision=group.Any(MessageNeedsDecision);var all=whole[group.Key];
                return new InboxThread{key=group.Key,latest=latest,shown=decision?group.First():latest,decision=decision,
                    count=all.Count(),unread=all.Count(m=>!m.read),pinned=all.Any(m=>m.pinned)};
            }).ToList();
        }
        // Fil à traiter qui suit `current` (en boucle) ; null s'il n'en reste aucun autre.
        public InboxThread NextPendingThread(string current)
        {
            var pending=InboxThreads("À traiter");if(pending.Count==0)return null;
            var next=pending[(pending.FindIndex(t=>t.key==current)+1)%pending.Count];
            return next.key==current?null:next;
        }
    }
}
