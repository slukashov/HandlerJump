using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Analysis;

namespace ReSharperPlugin.HandlerJump.Tests;

/// <summary>
/// Unit tests for <see cref="SymbolLookupHelper.FormatLabel(string,string?)"/>.
/// These tests target the string-only overload added specifically to avoid PSI
/// dependencies in pure unit test contexts.
/// </summary>
[TestFixture]
public class SymbolLookupHelperFormatLabelTests
{
    [Test]
    public void FormatLabel_NamedModule_ReturnsShortNameAndModuleName()
    {
        var result = SymbolLookupHelper.FormatLabel("MyCommandHandler", "MyProject");

        Assert.That(result, Is.EqualTo("MyCommandHandler (MyProject)"));
    }

    [Test]
    public void FormatLabel_NullModuleName_UsesQuestionMarkFallback()
    {
        var result = SymbolLookupHelper.FormatLabel("MyCommandHandler", null);

        Assert.That(result, Is.EqualTo("MyCommandHandler (?)"));
    }

    [Test]
    public void FormatLabel_EmptyModuleName_PreservesEmptyString()
    {
        // An empty string is a present (non-null) value — it is NOT substituted with '?'.
        var result = SymbolLookupHelper.FormatLabel("MyHandler", "");

        Assert.That(result, Is.EqualTo("MyHandler ()"));
    }

    [Test]
    public void FormatLabel_EmptyShortName_StillFormatsCorrectly()
    {
        var result = SymbolLookupHelper.FormatLabel("", "SomeModule");

        Assert.That(result, Is.EqualTo(" (SomeModule)"));
    }

    [Test]
    public void FormatLabel_BothNullAndEmpty_ReturnsExpectedPattern()
    {
        // Module = null → "?"
        var withNull = SymbolLookupHelper.FormatLabel("T", null);
        // Module = "" → ""
        var withEmpty = SymbolLookupHelper.FormatLabel("T", "");

        Assert.That(withNull,  Is.EqualTo("T (?)"));
        Assert.That(withEmpty, Is.EqualTo("T ()"));
        // The two are different — null and empty are treated distinctly.
        Assert.That(withNull, Is.Not.EqualTo(withEmpty));
    }
}
