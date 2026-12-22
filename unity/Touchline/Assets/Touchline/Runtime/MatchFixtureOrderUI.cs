using Touchline.Core;
using UnityEngine.UIElements;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        MatchState displayedFixtureMatch;
        MatchFixtureOrder displayedFixtureOrder;
        MatchFixtureOrder FixtureDisplayOrder(MatchState match)
        {
            // Retain the confirmed order when RecordWorldMatch clears activeFixture.
            if(!ReferenceEquals(displayedFixtureMatch,match)){displayedFixtureMatch=match;displayedFixtureOrder=MatchFixtureOrder.From(Career,match);}
            return displayedFixtureOrder;
        }
        void BuildMatchScoreboard()
        {
            var order=FixtureDisplayOrder(Career.match);var score=Row(content,"scoreboard");score.name="match-scoreboard";
            // Ecusson (logo réel, repli sur les initiales seulement si le logo n'existe pas) + nom, de chaque côté du chrono.
            ScoreboardSide(score,order.HomeClub,"match-home-club",false);
            clock=new Label{name="match-score"};clock.AddToClassList("score");score.Add(clock);
            ScoreboardSide(score,order.AwayClub,"match-away-club",true);
        }
        // Côté du bandeau : conteneur "scoreboard-side" ; le Label du nom garde son nom d'élément (tests, films).
        VisualElement ScoreboardSide(VisualElement score,string club,string labelName,bool crestAfter)
        {
            var side=new VisualElement{name=labelName+"-side"};side.AddToClassList("scoreboard-side");if(crestAfter)side.AddToClassList("scoreboard-side-away");score.Add(side);
            var crest=TvClubBadge(side,club,"tv-badge-scoreboard");crest.name=labelName+"-crest";
            var label=new Label(ClubName(club)){name=labelName};
            if(crestAfter)side.Insert(0,label);else side.Add(label);
            return side;
        }
    }
}
