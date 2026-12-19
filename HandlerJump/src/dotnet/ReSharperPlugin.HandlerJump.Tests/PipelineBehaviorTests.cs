using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Tests;

/// <summary>
/// Unit tests for the pipeline-behavior feature:
///   - <see cref="TargetKind.PipelineBehavior"/> parsing in frameworks.xml
///   - <see cref="SymbolLookupHelper.BaseName"/> (generic arity stripping)
///   - MediatR ISender / IMediator Send mappings include IPipelineBehavior`2
/// </summary>
[TestFixture]
public class PipelineBehaviorTests
{
    // ── TargetKind.PipelineBehavior via ParseMappings ────────────────────────

    [Test]
    public void ParseMappings_KindPipelineBehavior_IsSupported()
    {
        var xml = XDocument.Parse("""
            <Frameworks>
              <Framework assembly="MediatR">
                <Mapping dispatch="MediatR.ISender" method="Send">
                  <Handler clrName="MediatR.IPipelineBehavior`2" kind="PipelineBehavior" />
                </Mapping>
              </Framework>
            </Frameworks>
            """);

        var result = FrameworkDescriptors.ParseMappings(xml);

        Assert.That(result, Has.Count.EqualTo(1));
        var (_, handlers) = result[0];
        Assert.That(handlers, Has.Length.EqualTo(1));
        Assert.That(handlers[0].ClrName, Is.EqualTo("MediatR.IPipelineBehavior`2"));
        Assert.That(handlers[0].Kind, Is.EqualTo(TargetKind.PipelineBehavior));
    }

    // ── Embedded frameworks.xml — ISender.Send ──────────────────────────────

    [Test]
    public void MappingsMediatRISenderSend_IncludesIPipelineBehavior2_WithKindPipelineBehavior()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MediatR.ISender" &&
                m.Dispatch.MethodName == "Send");

        var pipeline = mapping.Handlers.FirstOrDefault(h => h.ClrName == "MediatR.IPipelineBehavior`2");
        Assert.That(pipeline, Is.Not.Null,
            "ISender.Send must include IPipelineBehavior`2");
        Assert.That(pipeline!.Kind, Is.EqualTo(TargetKind.PipelineBehavior));
    }

    // ── Embedded frameworks.xml — IMediator.Send ────────────────────────────

    [Test]
    public void MappingsMediatRIMediatorSend_IncludesIPipelineBehavior2_WithKindPipelineBehavior()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MediatR.IMediator" &&
                m.Dispatch.MethodName == "Send");

        var pipeline = mapping.Handlers.FirstOrDefault(h => h.ClrName == "MediatR.IPipelineBehavior`2");
        Assert.That(pipeline, Is.Not.Null,
            "IMediator.Send must include IPipelineBehavior`2");
        Assert.That(pipeline!.Kind, Is.EqualTo(TargetKind.PipelineBehavior));
    }

    // ── IMediator.Publish must NOT include IPipelineBehavior ─────────────────

    [Test]
    public void MappingsMediatRIMediatorPublish_DoesNotIncludeIPipelineBehavior()
    {
        var mappings = FrameworkDescriptors.Mappings
            .Where(m =>
                m.Dispatch.InterfaceName == "MediatR.IMediator" &&
                m.Dispatch.MethodName == "Publish");

        foreach (var mapping in mappings)
            Assert.That(
                mapping.Handlers.Any(h => h.ClrName.Contains("IPipelineBehavior")),
                Is.False,
                "Publish does not run pipeline behaviors — IPipelineBehavior must not be registered for it");
    }

    // ── SymbolLookupHelper.BaseName ──────────────────────────────────────────

    [TestCase("MediatR.IRequest`1",          ExpectedResult = "MediatR.IRequest")]
    [TestCase("MediatR.IPipelineBehavior`2",  ExpectedResult = "MediatR.IPipelineBehavior")]
    [TestCase("System.Object",               ExpectedResult = "System.Object")]
    [TestCase("MyNs.MyType",                 ExpectedResult = "MyNs.MyType")]
    [TestCase("",                            ExpectedResult = "")]
    public string BaseName_StripsArityCorrectly(string clrName)
        => SymbolLookupHelper.BaseName(clrName);

    [Test]
    public void BaseName_MultipleBackticks_StripsFromFirst()
    {
        // The backtick is not a valid C# identifier character, so only one should
        // appear in real CLR names. The method strips from the FIRST occurrence.
        var result = SymbolLookupHelper.BaseName("Ns.Type`1`2");
        Assert.That(result, Is.EqualTo("Ns.Type"));
    }
}
