using NUnit.Framework;
using Touchline.Core;

public sealed class MatchPaceTests
{
    [Test]
    public void RunIntentIsReadFromTheFirstMetresButAJogIsNotARun()
    {
        var o=new Actor{velocity=new Point(-1.5f,0),intent="run-behind"};
        Assert.IsTrue(MatchSimulation.IsRunner(o,1));
        o.intent="support";
        Assert.IsFalse(MatchSimulation.IsRunner(o,1));
    }
}
