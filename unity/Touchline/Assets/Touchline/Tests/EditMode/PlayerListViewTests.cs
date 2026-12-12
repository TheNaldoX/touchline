using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class PlayerListViewTests
    {
        static PlayerData P(string id,string name,string pos,int age,float rating,long value,int number=1)=>new PlayerData{id=id,name=name,position=pos,positions=new[]{pos},age=age,rating=rating,value=value,number=number};
        static List<PlayerData> Squad()=>new List<PlayerData>{
            P("a","Élie Dupont","GK",31,70,1000,1),P("b","Hugo Martin","CB",24,74,5000,4),P("c","Zoé Lefèvre","ST",19,66,3000,9),P("d","Anaïs Roux","CM",28,80,9000,8)};

        [Test] public void SearchIgnoresCaseAndAccents()
        {
            var r=PlayerListView.Apply(Squad(),new PlayerListQuery{text="elie"});
            Assert.AreEqual(new[]{"a"},r.Select(p=>p.id).ToArray());
            Assert.AreEqual(1,PlayerListView.Apply(Squad(),new PlayerListQuery{text="  LEFEVRE "}).Count);
            Assert.AreEqual(4,PlayerListView.Apply(Squad(),new PlayerListQuery{text="   "}).Count);
            Assert.AreEqual(0,PlayerListView.Apply(Squad(),new PlayerListQuery{text="zzz"}).Count);
        }
        [Test] public void PositionFilterUsesCanonicalRoles()
        {
            Assert.AreEqual(new[]{"a"},PlayerListView.Apply(Squad(),new PlayerListQuery{position="GB"}).Select(p=>p.id).ToArray());
            Assert.AreEqual(4,PlayerListView.Apply(Squad(),new PlayerListQuery{position="Tous postes"}).Count);
        }
        [Test] public void SortsByLevelValueAgeAndNameWithStableTies()
        {
            var s=Squad();
            Assert.AreEqual("dbac",string.Concat(PlayerListView.Apply(s,new PlayerListQuery{sort=PlayerSort.Level}).Select(p=>p.id)));
            Assert.AreEqual("dbca",string.Concat(PlayerListView.Apply(s,new PlayerListQuery{sort=PlayerSort.Value}).Select(p=>p.id)));
            Assert.AreEqual("cbda",string.Concat(PlayerListView.Apply(s,new PlayerListQuery{sort=PlayerSort.Age}).Select(p=>p.id)));
            // Anaïs, Élie, Hugo, Zoé : l'accent initial ne rejette pas Élie en fin de liste.
            Assert.AreEqual("dabc",string.Concat(PlayerListView.Apply(s,new PlayerListQuery{sort=PlayerSort.Name}).Select(p=>p.id)));
            Assert.AreEqual("cbda",string.Concat(PlayerListView.Apply(s,new PlayerListQuery{sort=PlayerSort.Age,descending=true}).Select(p=>p.id).Reverse()));
        }
        [Test] public void PositionSortGoesFromGoalkeeperToStriker()
        {
            Assert.AreEqual("abdc",string.Concat(PlayerListView.Apply(Squad(),new PlayerListQuery{sort=PlayerSort.Position}).Select(p=>p.id)));
        }
        [Test] public void GroupsUseAvailabilityFitnessAndFavourites()
        {
            var s=Squad();var tired=new HashSet<string>{"b"};var out_=new HashSet<string>{"c"};
            bool Avail(PlayerData p)=>!out_.Contains(p.id);float Fit(PlayerData p)=>tired.Contains(p.id)?60:95;
            Assert.AreEqual("abd",string.Concat(PlayerListView.Apply(s,new PlayerListQuery{group=PlayerGroup.Available,sort=PlayerSort.Name},Avail,Fit).Select(p=>p.id).OrderBy(x=>x)));
            Assert.AreEqual(new[]{"b"},PlayerListView.Apply(s,new PlayerListQuery{group=PlayerGroup.Rest},Avail,Fit).Select(p=>p.id).ToArray());
            Assert.AreEqual(new[]{"c"},PlayerListView.Apply(s,new PlayerListQuery{group=PlayerGroup.Unavailable},Avail,Fit).Select(p=>p.id).ToArray());
            Assert.AreEqual(0,PlayerListView.Apply(s,new PlayerListQuery{group=PlayerGroup.Favourites}).Count);
            Assert.AreEqual(new[]{"d"},PlayerListView.Apply(s,new PlayerListQuery{group=PlayerGroup.Favourites},Avail,Fit,null,new[]{"d","zz"}).Select(p=>p.id).ToArray());
        }
        [Test] public void SelectionOrderPutsStartersFirst()
        {
            var order=new Dictionary<string,int>{{"c",0},{"a",1}};
            var r=PlayerListView.Apply(Squad(),new PlayerListQuery(),null,null,p=>order.TryGetValue(p.id,out var i)?i:99);
            Assert.AreEqual("ca",string.Concat(r.Take(2).Select(p=>p.id)));
        }
        [Test] public void FavouritesToggleAndCountActiveFilters()
        {
            var career=new Career();
            Assert.IsFalse(career.IsFavourite("a"));
            Assert.IsTrue(career.ToggleFavourite("a"));Assert.IsTrue(career.IsFavourite("a"));
            Assert.IsFalse(career.ToggleFavourite("a"));Assert.IsFalse(career.IsFavourite("a"));
            career.favouritePlayers=null;Assert.IsFalse(career.IsFavourite("a"));Assert.IsTrue(career.ToggleFavourite("b"));
            Assert.AreEqual(0,PlayerListView.ActiveFilters(new PlayerListQuery()));
            Assert.AreEqual(3,PlayerListView.ActiveFilters(new PlayerListQuery{text="x",position="GB",group=PlayerGroup.Rest}));
        }
        [Test] public void FormGuideReadsResultsFromTheClubPointOfView()
        {
            Assert.AreEqual("V",FormGuide.Letter(true,2,1));Assert.AreEqual("D",FormGuide.Letter(true,0,1));
            Assert.AreEqual("V",FormGuide.Letter(false,0,3));Assert.AreEqual("N",FormGuide.Letter(false,1,1));
            var seq=new[]{"V","V","N","D","V"};
            Assert.AreEqual(10,FormGuide.Points(seq));Assert.AreEqual("3V 1N 1D",FormGuide.Summary(seq));Assert.AreEqual("0V 0N 0D",FormGuide.Summary(null));
        }
        [Test] public void QuickAccessPutsRecentFirstAndSkipsBarAndCurrentPage()
        {
            var bar=new[]{"Club","Effectif","Tactique","Messages","Plus"};
            var r=QuickAccess.Pick(new[]{"Finances","Effectif","Réglages","Finances","Direction"},bar,"Direction",5);
            Assert.AreEqual(new[]{"Finances","Match","Recrutement","Calendrier","Statistiques"},r.ToArray());
            Assert.AreEqual(2,QuickAccess.Pick(null,bar,null,2).Count);
            Assert.IsFalse(QuickAccess.Pick(new[]{"Match"},bar,"Match",8).Contains("Match"));
        }
    }
}
