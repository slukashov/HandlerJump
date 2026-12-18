using JetBrains.ReSharper.FeaturesTestFramework.Intentions;
using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Navigation;

namespace ReSharperPlugin.HandlerJump.Tests;

/// <summary>
/// Verifies that <see cref="MessageTypeNavigationContextAction"/> is available
/// on message type declarations that have at least one handler, and absent elsewhere.
/// </summary>
[TestFixture]
public class MessageTypeNavigationAvailabilityTests
    : CSharpContextActionAvailabilityTestBase<MessageTypeNavigationContextAction>
{
    protected override string ExtraPath => "";
    protected override string RelativeTestDataPath => "ContextActions/MessageTypeNavigation";

    /// <summary>
    /// Action IS available when the caret is on the name of a class that has
    /// at least one handler class reachable in the solution scope.
    /// </summary>
    [Test]
    public void TestAvailableOnMessageClass() => DoNamedTest();

    /// <summary>
    /// Action is NOT available when the caret is on a handler class name —
    /// HandlerClassNavigationContextAction owns that case; we must not duplicate it.
    /// </summary>
    [Test]
    public void TestNotAvailableOnHandlerClass() => DoNamedTest();

    /// <summary>
    /// Action is NOT available on a plain class that has no handler anywhere in the solution.
    /// </summary>
    [Test]
    public void TestNotAvailableOnClassWithNoHandler() => DoNamedTest();
}
