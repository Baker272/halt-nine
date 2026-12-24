#nullable enable
using Halt.Core;
using NUnit.Framework;

public sealed class ReplayCheckTests
{
    [Test]
    public void ThisMachinePlaysTheSameRunAsTheCloud() => Assert.That(ReplayCheck.Passes(), Is.True);
}
