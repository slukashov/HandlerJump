using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Analysis;

namespace ReSharperPlugin.HandlerJump.Tests;

[TestFixture]
public class ClrNameHelperTests
{
    // ── Exact matches ─────────────────────────────────────────────────────────

    [Test]
    public void ClrNamesMatch_ExactSameString_ReturnsTrue()
    {
        Assert.That(ClrNameHelper.ClrNamesMatch(
            "MediatR.IRequestHandler`1",
            "MediatR.IRequestHandler`1"),
            Is.True);
    }

    [Test]
    public void ClrNamesMatch_NonGenericExactMatch_ReturnsTrue()
    {
        Assert.That(ClrNameHelper.ClrNamesMatch("MyHandler", "MyHandler"), Is.True);
    }

    // ── Arity-stripped matches ────────────────────────────────────────────────

    [Test]
    public void ClrNamesMatch_ArityMismatch_SameBase_ReturnsTrue()
    {
        Assert.That(ClrNameHelper.ClrNamesMatch(
            "MediatR.IRequestHandler`1",
            "MediatR.IRequestHandler`2"),
            Is.True,
            "IRequestHandler`1 and IRequestHandler`2 share the same base name");
    }

    [Test]
    public void ClrNamesMatch_ActualHasNoArity_DescriptorHasArity_ReturnsTrue()
    {
        // Defensive: an unresolved or stripped actual name should still match.
        Assert.That(ClrNameHelper.ClrNamesMatch(
            "MediatR.IRequestHandler",
            "MediatR.IRequestHandler`1"),
            Is.True);
    }

    [Test]
    public void ClrNamesMatch_ActualHasArity_DescriptorHasNoArity_ReturnsTrue()
    {
        Assert.That(ClrNameHelper.ClrNamesMatch(
            "MediatR.IRequestHandler`1",
            "MediatR.IRequestHandler"),
            Is.True);
    }

    // ── Negative cases ────────────────────────────────────────────────────────

    [Test]
    public void ClrNamesMatch_DifferentBaseNames_ReturnsFalse()
    {
        Assert.That(ClrNameHelper.ClrNamesMatch(
            "MediatR.IRequestHandler`1",
            "MediatR.INotificationHandler`1"),
            Is.False,
            "Different interface names must not match");
    }

    [Test]
    public void ClrNamesMatch_DifferentNamespaces_ReturnsFalse()
    {
        Assert.That(ClrNameHelper.ClrNamesMatch(
            "A.B.MyHandler",
            "A.C.MyHandler"),
            Is.False,
            "Same short name in different namespaces must not match");
    }

    [Test]
    public void ClrNamesMatch_EmptyActual_NonEmptyDescriptor_ReturnsFalse()
    {
        Assert.That(ClrNameHelper.ClrNamesMatch("", "MediatR.IRequestHandler`1"), Is.False);
    }

    [Test]
    public void ClrNamesMatch_BothEmpty_ReturnsTrue()
    {
        Assert.That(ClrNameHelper.ClrNamesMatch("", ""), Is.True);
    }

    // ── Backtick in namespace (edge case) ────────────────────────────────────

    [Test]
    public void ClrNamesMatch_MultipleBackticks_UsesLastOne()
    {
        // Contrived: "Ns`weird.IHandler`1" vs "Ns`weird.IHandler`2"
        // LastIndexOf('`') strips the arity suffix correctly.
        Assert.That(ClrNameHelper.ClrNamesMatch(
            "Ns`weird.IHandler`1",
            "Ns`weird.IHandler`2"),
            Is.True);
    }
}
