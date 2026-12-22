#if UNITY_EDITOR
using System;
using IdleFactory.Unity.Bootstrap;
using NUnit.Framework;

/// <summary>
/// T250: the Play Mode suites run inside the editor, which the lifecycle treats as a desktop (focus loss is not a departure).
/// The lifecycle, rotation, short-return and host tests were written for the phone and tablet behaviour (Feature 001
/// FR-037, R20, T246), so the whole assembly runs as a mobile platform unless a test asks for the desktop class through
/// <see cref="LifecyclePlatform.Override"/> (see <c>RunDesktopLifecycleTests</c>). The tagged player suite is built without
/// this fixture and runs with the platform's real class. It is the only SetUpFixture of the global namespace, because the runner
/// executes one of them only; <see cref="LifecyclePlatformTestDefaultTests"/> keeps it so.
/// </summary>
[SetUpFixture]
public sealed class LifecyclePlatformTestDefault
{
    private IDisposable scope;

    [OneTimeSetUp]
    public void RunAsMobilePlatform()
    {
        scope = LifecyclePlatform.Override(true);
        LookProfileUnderTestSetUp.ApplyTheRequestedProfile();
    }

    [OneTimeTearDown]
    public void RestoreRuntimePlatform()
    {
        try
        {
            LookProfileUnderTestSetUp.VerifyAndRelease();
        }
        finally
        {
            scope?.Dispose();
            scope = null;
        }
    }
}

public sealed class LifecyclePlatformTestDefaultTests
{
    [Test]
    public void TheSuiteRunsAsAPhoneAndHasOneGlobalSetUpFixture()
    {
        Assert.That(LifecyclePlatform.IsMobile, Is.True, "the assembly-wide default is in force");
        var fixtures = System.Linq.Enumerable.Count(typeof(LifecyclePlatformTestDefault).Assembly.GetTypes(), t => t.Namespace == null && t.IsDefined(typeof(SetUpFixtureAttribute), false));
        Assert.That(fixtures, Is.EqualTo(1), "a second global SetUpFixture would silently replace this one");
    }
}
#endif
