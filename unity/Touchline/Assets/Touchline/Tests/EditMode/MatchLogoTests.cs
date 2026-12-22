using System.Linq;
using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    // Les logos livrés (Resources/Logos) doivent se charger partout, y compris dans la scène de match (LogoPackStore.Load).
    public sealed class MatchLogoTests
    {
        [Test] public void ResourceNamesFollowTheShippedFiles()
        {
            Assert.AreEqual("Logos/club-176",LogoPack.ResourceName(LogoPack.Clubs,"176"));
            Assert.AreEqual("Logos/ucl",LogoPack.ResourceName(LogoPack.Leagues,"ucl"));
            Assert.IsNull(LogoPack.ResourceName(LogoPack.Sponsors,"x"));Assert.IsNull(LogoPack.ResourceName(LogoPack.Clubs,""));
        }
        [Test] public void ShippedClubCrestsLoadThroughTheStoreUsedByTheMatchScreens()
        {
            foreach(var id in new[]{"176","15784"}){
                LogoPackStore.Reload();
                Assert.IsNotNull(LogoPackStore.Load(LogoPack.Clubs,id),"écusson du club "+id+" introuvable (initiales affichées à tort)");
            }
            Assert.IsNotNull(LogoPackStore.Load(LogoPack.Leagues,"ucl"));
        }
        [Test] public void EveryClubWithAShippedFileLoadsAndNoneIsSilentlyDropped()
        {
            var database=TouchlineCatalogue.Load();int withFile=0,loaded=0;
            foreach(var club in database.clubs){
                bool shipped=Resources.Load<Texture2D>("Logos/club-"+club.id)!=null;if(!shipped)continue;withFile++;
                if(LogoPackStore.Load(LogoPack.Clubs,club.id,LogoPack.ClubAlias(club.logo))!=null)loaded++;
            }
            Assert.Greater(withFile,500);Assert.AreEqual(withFile,loaded);
        }
    }
}
