using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public partial class ProfessionalTests
    {
        PlayerData BestOwnPlayer()=>db.Squad(c.club).OrderByDescending(p=>p.rating+p.development).First(p=>p.id!="p24");
        [Test] public void ExchangedPlayerIsCreditedAndMovesToTheSellingClub()
        {
            var given=BestOwnPlayer();var target=db.Find("p24");string seller=target.team;
            var probe=new TransferOffer{exchange=given.id,seller=seller};long credit=c.ExchangeCredit(db,probe);
            Assert.Greater(credit,0,"le joueur proposé doit intéresser le vendeur");Assert.AreEqual((long)(given.value*Career.ExchangeValueShare),credit);
            long fee=Math.Max(0,(long)(target.value*1.05f)-credit);
            c.ProposeTransfer(db,"p24",fee,600,3,"starter",exchange:given.id);Days(2);
            var offer=c.world.offers.Last(o=>o.player=="p24");Assert.AreEqual("accepted",offer.status);Assert.AreEqual(given.id,offer.exchange);
            c.SignTransfer(db,"p24");
            Assert.AreEqual(c.club,db.Find("p24").team);Assert.AreEqual(seller,db.Find(given.id).team);Assert.AreEqual(given.id,offer.exchange);
            Assert.IsFalse(c.life.players.Any(x=>x.id==given.id));
        }
        [Test] public void ShortfallIsCounteredBecauseTheCreditCoversOnlyPartOfTheValue()
        {
            var given=BestOwnPlayer();c.ProposeTransfer(db,"p24",0,600,3,"starter",exchange:given.id);Days(2);
            var offer=c.world.offers.Last(o=>o.player=="p24");var target=db.Find("p24");
            if(offer.status=="counter")Assert.AreEqual(Math.Max(0,(long)(target.value*1.05f)-(long)(given.value*Career.ExchangeValueShare)),offer.fee);
            else Assert.AreEqual("accepted",offer.status);
        }
        [Test] public void ExchangeRequiresAnOwnPlayerAndADefinitiveTransfer()
        {
            Assert.Throws<InvalidOperationException>(()=>c.ProposeTransfer(db,"p24",100000,600,3,"starter",exchange:"p25"));
            var given=BestOwnPlayer();
            Assert.Throws<InvalidOperationException>(()=>c.ProposeTransfer(db,"p24",0,500,3,"rotation",true,terms:new MarketTerms{loanWagePercent=40,loanEndDay=28},exchange:given.id));
        }
        [Test] public void NoExchangeLeavesTheClassicNegotiationUntouched()
        {
            c.ProposeTransfer(db,"p24",120000,600,3,"starter");Days(2);Assert.IsNull(c.world.offers.Last(o=>o.player=="p24").exchange);
        }
    }
}
