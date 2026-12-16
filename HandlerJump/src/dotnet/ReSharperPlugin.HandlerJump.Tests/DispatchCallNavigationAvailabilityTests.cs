using JetBrains.ReSharper.Feature.Services.ContextActions;
using JetBrains.ReSharper.FeaturesTestFramework.Intentions;
using JetBrains.ReSharper.TestFramework;
using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Navigation;

namespace ReSharperPlugin.HandlerJump.Tests;

/// <summary>
/// Verifies that <see cref="DispatchCallNavigationContextAction"/> is available
/// exactly at dispatch-call invocation sites, and absent elsewhere.
/// </summary>
[TestFixture]
public class DispatchCallNavigationAvailabilityTests
    : CSharpContextActionAvailabilityTestBase<DispatchCallNavigationContextAction>
{
    protected override string ExtraPath => "";
    protected override string RelativeTestDataPath => "ContextActions/DispatchCallNavigation";

    /// <summary>
    /// Action IS available when the caret is on a heuristic dispatch method (Send) call
    /// that has a resolvable first argument and at least one reachable handler class.
    /// </summary>
    [Test]
    public void TestMediatRSendAvailable() => DoNamedTest();

    /// <summary>
    /// Action is NOT available when the caret is on a regular non-dispatch method call
    /// (Console.WriteLine), which is not in the heuristic dispatch method list.
    /// </summary>
    [Test]
    public void TestNotAvailableOnRegularCall() => DoNamedTest();

    /// <summary>
    /// Action is NOT available when the caret is on a string literal — no invocation
    /// expression is selected at that position.
    /// </summary>
    [Test]
    public void TestNotAvailableOnStringLiteral() => DoNamedTest();
}
