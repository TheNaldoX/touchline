using System;
using System.Linq;

namespace Touchline.Core
{
    // Catalogue des systèmes. Les quatre historiques (4-3-3, 4-4-2, 4-2-3-1, 3-4-2-1) restent définis par
    // Tactic.SetFormation ; les autres sont décrits ici, avec les mêmes rôles (GK, LB, CB, RB, DM, CM, AM, LM, RM,
    // LW, RW, ST) et la même échelle (x : 0 gauche - 100 droite, y : 5 gardien - 83 pointe).
    public static class Formations
    {
        public static readonly string[] All={"4-3-3","4-4-2","4-2-3-1","3-4-2-1","4-1-4-1","4-3-1-2","4-4-1-1","4-1-2-1-2","4-2-2-2","3-5-2","3-4-3","5-3-2","5-4-1"};
        public static readonly string[] Historic={"4-3-3","4-4-2","4-2-3-1","3-4-2-1"};
        // Coût d'un joueur hors de son rôle dans la correspondance entre deux systèmes (mètres-équivalents de la grille 0-100).
        const float RoleChangeCost=12f;

        public static bool IsKnown(string shape)=>shape!=null&&All.Contains(shape);
        static Slot S(string role,float x,float y)=>new Slot(role,x,y);
        static Slot[] Back4()=>new[]{S("LB",13,28),S("CB",37,25),S("CB",63,25),S("RB",87,28)};
        static Slot[] Make(params Slot[][] parts)=>new[]{S("GK",50,5)}.Concat(parts.SelectMany(p=>p)).ToArray();
        static Slot[] Row(params Slot[] s)=>s;

        // Postes sans ballon d'un système non historique ; null pour un système historique ou inconnu.
        public static Slot[] Extra(string shape)
        {
            switch(shape)
            {
                case "4-1-4-1": return Make(Back4(),Row(S("DM",50,40)),Row(S("LM",12,56),S("CM",38,54),S("CM",62,54),S("RM",88,56)),Row(S("ST",50,81)));
                case "4-3-1-2": return Make(Back4(),Row(S("CM",50,42),S("CM",26,52),S("CM",74,52)),Row(S("AM",50,64)),Row(S("ST",36,78),S("ST",64,78)));
                case "4-4-1-1": return Make(Back4(),Row(S("LM",14,53),S("CM",38,49),S("CM",62,49),S("RM",86,53)),Row(S("AM",50,68)),Row(S("ST",50,82)));
                case "4-1-2-1-2": return Make(Back4(),Row(S("DM",50,38)),Row(S("CM",31,50),S("CM",69,50)),Row(S("AM",50,62)),Row(S("ST",38,78),S("ST",62,78)));
                case "4-2-2-2": return Make(Back4(),Row(S("DM",35,42),S("DM",65,42)),Row(S("AM",28,66),S("AM",72,66)),Row(S("ST",38,81),S("ST",62,81)));
                case "3-5-2": return Make(Row(S("CB",24,25),S("CB",50,24),S("CB",76,25)),Row(S("LM",8,52),S("CM",33,47),S("DM",50,41),S("CM",67,47),S("RM",92,52)),Row(S("ST",38,80),S("ST",62,80)));
                case "3-4-3": return Make(Row(S("CB",24,25),S("CB",50,24),S("CB",76,25)),Row(S("LM",8,48),S("CM",38,46),S("CM",62,46),S("RM",92,48)),Row(S("LW",18,76),S("ST",50,82),S("RW",82,76)));
                case "5-3-2": return Make(Row(S("LB",8,34),S("CB",28,25),S("CB",50,23),S("CB",72,25),S("RB",92,34)),Row(S("CM",28,50),S("DM",50,45),S("CM",72,50)),Row(S("ST",38,80),S("ST",62,80)));
                case "5-4-1": return Make(Row(S("LB",8,36),S("CB",28,25),S("CB",50,23),S("CB",72,25),S("RB",92,36)),Row(S("LM",14,52),S("CM",38,48),S("CM",62,48),S("RM",86,52)),Row(S("ST",50,80)));
                default: return null;
            }
        }

        // Postes sans ballon de n'importe quel système connu (copie indépendante).
        public static Slot[] WithoutBall(string shape)
        {
            var extra=Extra(shape);if(extra!=null)return extra;
            var t=new Tactic();t.SetFormation(shape);return t.withoutBall.Select(s=>s.Copy()).ToArray();
        }

        // Nombre de défenseurs, milieux, attaquants d'un système (ex. "4-2-3-1" : 4, 5, 1).
        public static (int def,int mid,int att) Lines(string shape)
        {
            var parts=(shape??"").Split('-').Select(x=>int.TryParse(x,out var v)?v:0).ToArray();
            if(parts.Length<3)return (4,3,3);
            return (parts[0],parts.Skip(1).Take(parts.Length-2).Sum(),parts[parts.Length-1]);
        }

        // Associe chaque poste du système avec ballon au poste du système sans ballon le plus proche
        // (le gardien reste gardien). Résultat : indice du poste sans ballon pour chaque poste avec ballon.
        public static int[] MatchShapes(Slot[] attack,Slot[] defence)
        {
            int n=attack.Length;var result=new int[n];if(n!=11||defence.Length!=11){for(int i=0;i<n;i++)result[i]=i;return result;}
            const int outfield=10;int full=(1<<outfield)-1;
            float Cost(int a,int d){var x=attack[a];var y=defence[d];float dx=x.x-y.x,dy=x.y-y.y;return (float)Math.Sqrt(dx*dx+dy*dy)+(x.role==y.role?0:RoleChangeCost);}
            var best=new float[full+1];var choice=new int[full+1];var ready=new bool[full+1];ready[full]=true;
            float Solve(int mask)
            {
                if(ready[mask])return best[mask];int a=0;for(int m=mask;m!=0;m>>=1)a+=m&1;float score=float.MaxValue;int pick=-1;
                for(int d=0;d<outfield;d++){if((mask&(1<<d))!=0)continue;float v=Cost(a+1,d+1)+Solve(mask|(1<<d));if(v<score-1e-6f){score=v;pick=d;}}
                ready[mask]=true;best[mask]=score;choice[mask]=pick;return score;
            }
            Solve(0);result[0]=0;int used=0;for(int a=0;a<outfield;a++){int d=choice[used];result[a+1]=d+1;used|=1<<d;}
            return result;
        }
    }
}
