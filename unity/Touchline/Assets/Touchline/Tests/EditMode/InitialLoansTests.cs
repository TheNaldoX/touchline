using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class InitialLoansTests
    {
        [Test] public void InitialLoansOfTheImportedDatabaseBecomeLoanContractsBackToTheParentClub()
        {
            Database db=new Database{leagues=new[]{new LeagueData{id="fra.1",name="L1"},new LeagueData{id="fra.2",name="L2",tier=2}},clubs=Enumerable.Range(0,8).Select(i=>new ClubData{id="c"+i,name="Club "+i,league=i<4?"fra.1":"fra.2",playable=true,annualRevenue=20000000+i*1000000}).ToArray(),players=Enumerable.Range(0,8*24).Select(i=>new PlayerData{id="p"+i,name="Alex "+i,team="c"+(i/24),age=24,position=i%24==0||i%24==12?"GB":i%24<8?"DEF":i%24<16?"MIL":"ATT",positions=new[]{i%24==0||i%24==12?"GK":i%24<8?"CB":i%24<16?"CM":"ST"},rating=65,potential=80,value=100000,wage=500,fitness=100,morale=75,attributes=new[]{new AttributeValue{key="shortPassing",value=65},new AttributeValue{key="sprintSpeed",value=65}}}).ToArray()};
            db.initialLoans=new[]{new InitialLoan{player="p100",parent="c5",until="2027-06-30"}};
            var career=new Career{club="c0"};career.lineup=Career.Select(db,career.club,career.tactic);career.EnsureWorld(db);
            var contract=career.world.contracts.First(x=>x.player=="p100");
            Assert.IsTrue(contract.IsLoan);Assert.AreEqual("c5",contract.parent);Assert.AreEqual("c4",contract.club);Assert.AreEqual("c4",db.Find("p100").team);
            Assert.Greater(contract.loanUntil,0);Assert.GreaterOrEqual(contract.until,contract.loanUntil);
            Assert.IsFalse(career.world.contracts.First(x=>x.player=="p101").IsLoan);
        }
    }
}
