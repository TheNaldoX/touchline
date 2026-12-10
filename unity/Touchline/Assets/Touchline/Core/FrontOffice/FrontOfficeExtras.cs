using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    [Serializable] public class SatelliteClub { public string club;public int sinceDay;public float salaryShare;public bool declined;public List<string> loaned=new List<string>(); }
    [Serializable] public class ElectionState { public int nextYear;public List<string> promises=new List<string>();public float lastScore; }
}
namespace Touchline.Core
{
    public partial class Career
    {
        void FoSatellitesAndElections(Database db){}
    }
}
namespace Touchline.Core
{
    public partial class Career
    {
        // Accès de test aux tâches internes (même assembly dans CoreTests, InternalsVisibleTo ailleurs).
        public void FrontOfficeMonthForTests(Database db)=>FrontOfficeMonth(db);
        public void FoSeasonEndForTests(Database db)=>FoSeasonEnd(db);
    }
}
