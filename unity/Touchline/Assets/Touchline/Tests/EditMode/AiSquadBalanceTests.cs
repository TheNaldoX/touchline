using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Effectifs IA cohérents : une ligne sous son minimum est prioritaire au mercato.
    public sealed class AiSquadBalanceTests
    {
        static List<PlayerData> Squad(int gk,int df,int mf,int fw)
        {
            var list=new List<PlayerData>();int n=0;
            void Add(int count,string pos){for(int i=0;i<count;i++)list.Add(new PlayerData{id="s"+n++,position=pos,positions=new[]{pos}});}
            Add(gk,"GK");Add(df,"CB");Add(mf,"CM");Add(fw,"ST");return list;
        }
        [Test] public void LineShortageCountsMissingPlayersPerLine()
        {
            var squad=Squad(1,8,6,2);
            Assert.AreEqual(Career.AiMinKeepers-1,Career.AiLineShortage(squad,"GK"));
            Assert.AreEqual(0,Career.AiLineShortage(squad,"DF"));
            Assert.AreEqual(0,Career.AiLineShortage(squad,"MF"));
            Assert.AreEqual(Career.AiMinForwards-2,Career.AiLineShortage(squad,"FW"));
        }
        [Test] public void BalancedSquadHasNoShortage()
        {
            var squad=Squad(Career.AiMinKeepers,Career.AiMinDefenders,Career.AiMinMidfielders,Career.AiMinForwards);
            Assert.IsTrue(new[]{"GK","DF","MF","FW"}.All(g=>Career.AiLineShortage(squad,g)==0));
        }
    }
}
