using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    // Passes décisives : la dernière passe d'un partenaire vers le buteur, moins de AssistWindow s avant le but, sans perte de balle entre-temps.
    public sealed partial class MatchSimulation
    {
        public const float AssistWindow=6f;      // s entre la passe et le but pour qu'elle soit décisive
        static readonly HashSet<string> AssistKinds=new HashSet<string>{"pass","through","cross","cutback","switch"};

        void RecordAssistCandidate(Actor from,Actor to,string kind)
        {
            if(from==null)return;
            if(to==null||to==from||!AssistKinds.Contains(kind))return;
            State.assistFrom=from.id;State.assistTo=to.id;State.assistAt=State.clock;State.assistSide=from.side;
        }
        string AssistFor(int attackingSide,string scorer)
        {
            var m=State;
            return m.assistFrom!=null&&m.assistTo==scorer&&m.assistSide==attackingSide&&m.assistFrom!=scorer&&m.clock-m.assistAt<=AssistWindow?m.assistFrom:null;
        }
    }

    // Buts et passes décisives par joueur, lus dans les évènements (les anciens évènements sans passeur comptent zéro passe décisive).
    public static class MatchContributions
    {
        public sealed class Line { public int goals,assists; }
        public static Dictionary<string,Line> Count(IEnumerable<MatchEvent> events)
        {
            var result=new Dictionary<string,Line>();
            foreach(var e in events){
                if(e.kind!="goal"||string.IsNullOrEmpty(e.player))continue;
                if(e.text!=null&&e.text.Contains("propre but"))continue;   // contre son camp : le fautif ne marque pas (e.player est dans l'autre camp)
                if(!result.TryGetValue(e.player,out var scorer))result[e.player]=scorer=new Line();scorer.goals++;
                if(!string.IsNullOrEmpty(e.assist)){if(!result.TryGetValue(e.assist,out var passer))result[e.assist]=passer=new Line();passer.assists++;}
            }
            return result;
        }
    }
}
