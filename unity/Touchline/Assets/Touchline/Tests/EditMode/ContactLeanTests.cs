using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class ContactLeanTests
    {
        [Test] public void EnvelopeIsZeroAtBothEndsAndPeaksInTheMiddle()
        {
            Assert.That(ContactLean.Envelope(0),Is.EqualTo(0).Within(1e-6));
            Assert.That(ContactLean.Envelope(1),Is.EqualTo(0).Within(1e-5));
            Assert.That(ContactLean.Envelope(.5f),Is.EqualTo(1).Within(1e-6));
            Assert.That(ContactLean.Envelope(-3),Is.EqualTo(0).Within(1e-6));
        }
        [Test] public void DuelLeansMoreThanFootControl()
        {
            Assert.That(ContactLean.StandingDuel(.5f),Is.GreaterThan(ContactLean.FootControl(.5f)));
        }
    }
}
