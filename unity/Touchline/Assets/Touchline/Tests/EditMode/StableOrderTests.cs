using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class StableOrderTests
    {
        [Test] public void AnActionOnARowDoesNotMoveTheList()
        {
            var order=new StableOrder();
            CollectionAssert.AreEqual(new[]{"a","b","c"},order.Apply("mood",new[]{"a","b","c"},x=>x));
            CollectionAssert.AreEqual(new[]{"a","b","c"},order.Apply("mood",new[]{"c","a","b"},x=>x));
        }

        [Test] public void NewRowsGoLastAndGoneRowsDisappear()
        {
            var order=new StableOrder();order.Apply("medical",new[]{"a","b"},x=>x);
            CollectionAssert.AreEqual(new[]{"b","d","c"},order.Apply("medical",new[]{"d","b","c"},x=>x));
        }

        [Test] public void ForgettingRestoresTheSort()
        {
            var order=new StableOrder();order.Apply("mood",new[]{"a","b"},x=>x);order.Forget();
            CollectionAssert.AreEqual(new[]{"b","a"},order.Apply("mood",new[]{"b","a"},x=>x));
        }
    }
}
