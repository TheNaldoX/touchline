using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        static string Dec(float v)=>v.ToString("0.0",French);
        // Fiche de fin de match : score, buteurs, xG, tirs, possession, homme du match.
        void MatchSummaryCard(VisualElement parent,MatchSummary s,bool withTitle=true)
        {
            var card=Card(parent,"match-summary");card.name="match-summary";
            card.AddToClassList(s.goalsFor>s.goalsAgainst?"match-summary-win":s.goalsFor<s.goalsAgainst?"match-summary-loss":"match-summary-draw");
            if(withTitle)Text(card,"DERNIER MATCH · "+Career.CompetitionName(Database,s.league).ToUpper(French)+" · "+Touchline.Core.Career.Epoch.AddDays(s.day).ToString("dd MMM",French).ToUpper(French),"eyebrow");
            Text(card,ClubName(Career.club)+"  "+s.goalsFor+" – "+s.goalsAgainst+"  "+ClubName(s.opponent),"section-title");
            if(s.scorers.Count+s.opponentScorers.Count>0)Text(card,string.Join(" · ",s.scorers.Concat(s.opponentScorers)),"muted");
            var stats=Row(card,"match-summary-stats");
            void Stat(string label,string us,string them){var c=new VisualElement();c.AddToClassList("match-summary-stat");Text(c,label,"eyebrow");Text(c,us+" – "+them,"match-summary-value");stats.Add(c);}
            Stat("xG",Dec(s.xgFor),Dec(s.xgAgainst));Stat("TIRS",s.shotsFor.ToString(),s.shotsAgainst.ToString());Stat("CADRÉS",s.onTargetFor.ToString(),s.onTargetAgainst.ToString());Stat("POSSESSION",s.possessionFor+" %",(100-s.possessionFor)+" %");
            if(!string.IsNullOrEmpty(s.motm)){var id=s.motm;var b=Button(card,"Homme du match : "+s.motmName+" · "+Dec(s.motmRating),()=>PlayerProfile(id));b.name="match-summary-motm";b.AddToClassList("match-summary-motm");}
        }
        static string MatchSummaryLine(MatchSummary s)=>"xG "+Dec(s.xgFor)+"–"+Dec(s.xgAgainst)+" · tirs "+s.shotsFor+"–"+s.shotsAgainst+" · "+(string.IsNullOrEmpty(s.motmName)?"":"homme du match "+s.motmName);
    }
}
