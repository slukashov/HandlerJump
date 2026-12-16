using JetBrains.ReSharper.Feature.Services.ContextActions;
using JetBrains.ReSharper.FeaturesTestFramework.Intentions;
using JetBrains.ReSharper.TestFramework;
using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Navigation;

namespace ReSharperPlugin.HandlerJump.Tests;

/// <summary>
/// Verifies that <see cref="HandlerClassNavigationContextAction"/> is available
/// only when the caret is on the class-name identifier of a handler class, and
/// absent when the caret is inside method bodies or on non-handler classes.
/// </summary>
[TestFixture]
public class HandlerClassNavigationAvailabilityTests
    : CSharpContextActionAvailabilityTestBase<HandlerClassNavigationContextAction>
{
    protected override string ExtraPath => "";
    protected override string RelativeTestDataPath => "ContextActions/HandlerClassNavigation";

    /// <summary>
    /// Action IS available when the caret is on the class-name identifier of a handler class
    /// (a class implementing an I*Handler interface).
    /// </summary>
    [Test]
    public void TestAvailableOnHandlerClassName() => DoNamedTest();

    /// <summary>
    /// Action is NOT available when the caret is inside a handler class method body.
    /// The guard check ensures only the class-name identifier activates the action
    /// to prevent duplicate entries in the Alt+Enter menu alongside
    /// <see cref="DispatchCallNavigationContextAction"/>.
    /// </summary>
    [Test]
    public void TestNotAvailableInsideHandlerMethod() => DoNamedTest();

    /// <summary>
    /// Action is NOT available when the caret is on the class-name identifier of a class
    /// that does not implement any I*Handler interface.
    /// </summary>
    [Test]
    public void TestNotAvailableOnNonHandlerClass() => DoNamedTest();
}
