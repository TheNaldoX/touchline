using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class FinanceMonthTests
    {
        static AccountEntry E(int day,long amount,string label)=>new AccountEntry{day=day,amount=amount,label=label};

        [Test] public void KeepsOnlyTheLastThirtyDaysAndGroupsByNature()
        {
            var m=FinanceMonth.Summarize(new[]{E(69,999,"Billetterie • ancien"),E(71,100,"Billetterie • fra.1"),E(90,50,"Billetterie • coupe"),E(100,-400,"Salaires de l’effectif"),E(101,7,"Futur")},100);
            Assert.AreEqual(150,m.income);Assert.AreEqual(400,m.spent);Assert.AreEqual(-250,m.Net);
            Assert.AreEqual(2,m.moves.Count);Assert.AreEqual("Salaires de l’effectif",m.moves[0].label);
            Assert.AreEqual("Billetterie",m.moves[1].label);Assert.AreEqual(150,m.moves[1].amount);Assert.AreEqual(2,m.moves[1].count);
        }

        [Test] public void GroupsTheSmallestNaturesAndAcceptsAnEmptyLedger()
        {
            var m=FinanceMonth.Summarize(new[]{E(1,500,"A"),E(1,-300,"B"),E(1,20,"C"),E(1,-5,"D")},1,2);
            Assert.AreEqual(3,m.moves.Count);Assert.AreEqual(FinanceMonth.OtherLabel,m.moves[2].label);Assert.AreEqual(15,m.moves[2].amount);Assert.AreEqual(2,m.moves[2].count);
            Assert.AreEqual(0,FinanceMonth.Summarize(null,10).moves.Count);
        }
    }
}
