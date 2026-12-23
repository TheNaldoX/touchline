using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Liste triée qui ne bouge pas après une action sur une ligne : l'ordre vu à l'ouverture est gardé jusqu'à l'oubli
    // (changement de page). Les nouveaux venus se placent à la fin, dans l'ordre du tri.
    public sealed class StableOrder
    {
        readonly Dictionary<string,List<string>> seen=new Dictionary<string,List<string>>();
        public void Forget()=>seen.Clear();
        public List<T> Apply<T>(string key,IEnumerable<T> sorted,Func<T,string> id)
        {
            var list=sorted.ToList();
            if(seen.TryGetValue(key,out var order))list=list.OrderBy(x=>{int i=order.IndexOf(id(x));return i<0?int.MaxValue:i;}).ToList();
            seen[key]=list.Select(id).ToList();return list;
        }
    }
}
