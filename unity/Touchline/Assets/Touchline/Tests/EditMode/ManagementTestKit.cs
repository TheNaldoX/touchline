using System;
using System.Linq;
using Touchline.Core;

namespace Touchline.Tests
{
    // Petit monde de test partagé par les tests de gestion approfondie (4 clubs, 24 joueurs chacun, attributs complets).
    public static class ManagementTestKit
    {
        public static readonly string[] AttributeKeys=TrainingSessions.CategoryAttributes.SelectMany(kv=>kv.Value).Distinct().ToArray();
        public static Database NewDatabase()=>new Database{
            leagues=new[]{new LeagueData{id="fra.1",name="Ligue de test"}},
            clubs=Enumerable.Range(0,4).Select(i=>new ClubData{id="c"+i,name="Club "+i,league="fra.1",stadium="Stade "+i,playable=true,annualRevenue=100000000+i*1000000}).ToArray(),
            players=Enumerable.Range(0,96).Select(i=>new PlayerData{id="p"+i,name="Joueur "+i,team="c"+(i/24),age=i%24<8?19:i%24<18?25:32,rating=65,potential=i%24<8?80:66,fitness=100,morale=75,wage=5000,value=1000000,
                position=i%24<2?"GB":i%24<10?"DEF":i%24<18?"MIL":"ATT",positions=new[]{i%24<2?"GK":i%24<10?"CB":i%24<18?"CM":"ST"},
                attributes=AttributeKeys.Select(k=>new AttributeValue{key=k,value=60}).ToArray()}).ToArray()
        };
        public static Career NewCareer(Database db)
        {
            var c=new Career{club="c0"};c.lineup=Career.Select(db,c.club,c.tactic);c.EnsureWorld(db);return c;
        }
        public static void Days(Career c,Database db,int n){for(int i=0;i<n;i++){if(c.life.day>=c.life.nextFixture)c.life.nextFixture=c.life.day+1000;c.AdvanceDay(db);}}
    }
}
