using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class FixtureOutlookTests
    {
        [Test] public void TeamLevelKeepsTheBestCore()
        {
            var ratings=Enumerable.Repeat(80f,FixtureOutlook.SquadCore).Concat(new[]{20f,10f});
            Assert.AreEqual(80f,FixtureOutlook.TeamLevel(ratings),1e-4f);Assert.AreEqual(0f,FixtureOutlook.TeamLevel(null));
        }
        [Test] public void DifficultyAccountsForHomeAdvantage()
        {
            Assert.AreEqual(FixtureOutlook.Even,FixtureOutlook.Difficulty(70,72,true));
            Assert.AreEqual(FixtureOutlook.Hard,FixtureOutlook.Difficulty(70,72,false));
            Assert.AreEqual(FixtureOutlook.Easy,FixtureOutlook.Difficulty(75,70,true));
            Assert.AreEqual("Difficile",FixtureOutlook.Label(FixtureOutlook.Hard));
        }
        [Test] public void WeeklyBalanceRebuildsPastCash()
        {
            var ledger=new[]{new AccountEntry{day=10,amount=-100},new AccountEntry{day=16,amount=300},new AccountEntry{day=30,amount=999}};
            var series=FixtureOutlook.WeeklyBalance(1000,ledger,20,3);
            CollectionAssert.AreEqual(new long[]{800,700,1000},series); // jours 6, 13, 20 ; le mouvement du jour 30 (futur) est ignoré
        }
    }
}
