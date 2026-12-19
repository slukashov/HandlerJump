using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Tests;

/// <summary>
/// Unit tests for the MassTransit saga navigation feature:
///   - <see cref="TargetKind.Saga"/> parsing in frameworks.xml
///   - ISaga and SagaStateMachine`1 entries in IPublishEndpoint.Publish and ISendEndpoint.Send
/// </summary>
[TestFixture]
public class SagaNavigationTests
{
    // ── TargetKind.Saga via ParseMappings ────────────────────────────────────

    [Test]
    public void ParseMappings_KindSaga_IsSupported()
    {
        var xml = XDocument.Parse("""
            <Frameworks>
              <Framework assembly="MassTransit">
                <Mapping dispatch="MassTransit.IPublishEndpoint" method="Publish">
                  <Handler clrName="MassTransit.ISaga"              kind="Saga" />
                  <Handler clrName="MassTransit.SagaStateMachine`1" kind="Saga" />
                </Mapping>
              </Framework>
            </Frameworks>
            """);

        var result = FrameworkDescriptors.ParseMappings(xml);

        Assert.That(result, Has.Count.EqualTo(1));
        var (_, handlers) = result[0];
        Assert.That(handlers, Has.Length.EqualTo(2));
        Assert.That(handlers.All(h => h.Kind == TargetKind.Saga), Is.True);
    }

    // ── Embedded frameworks.xml — IPublishEndpoint.Publish ──────────────────

    [Test]
    public void MappingsMassTransitIPublishEndpointPublish_IncludesISaga_WithKindSaga()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MassTransit.IPublishEndpoint" &&
                m.Dispatch.MethodName == "Publish");

        var saga = mapping.Handlers.FirstOrDefault(h => h.ClrName == "MassTransit.ISaga");
        Assert.That(saga, Is.Not.Null, "IPublishEndpoint.Publish must include ISaga");
        Assert.That(saga!.Kind, Is.EqualTo(TargetKind.Saga));
    }

    [Test]
    public void MappingsMassTransitIPublishEndpointPublish_IncludesSagaStateMachine1_WithKindSaga()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MassTransit.IPublishEndpoint" &&
                m.Dispatch.MethodName == "Publish");

        var stateMachine = mapping.Handlers.FirstOrDefault(h => h.ClrName == "MassTransit.SagaStateMachine`1");
        Assert.That(stateMachine, Is.Not.Null, "IPublishEndpoint.Publish must include SagaStateMachine`1");
        Assert.That(stateMachine!.Kind, Is.EqualTo(TargetKind.Saga));
    }

    // ── Embedded frameworks.xml — ISendEndpoint.Send ────────────────────────

    [Test]
    public void MappingsMassTransitISendEndpointSend_IncludesISaga_WithKindSaga()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MassTransit.ISendEndpoint" &&
                m.Dispatch.MethodName == "Send");

        var saga = mapping.Handlers.FirstOrDefault(h => h.ClrName == "MassTransit.ISaga");
        Assert.That(saga, Is.Not.Null, "ISendEndpoint.Send must include ISaga");
        Assert.That(saga!.Kind, Is.EqualTo(TargetKind.Saga));
    }

    [Test]
    public void MappingsMassTransitISendEndpointSend_IncludesSagaStateMachine1_WithKindSaga()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MassTransit.ISendEndpoint" &&
                m.Dispatch.MethodName == "Send");

        var stateMachine = mapping.Handlers.FirstOrDefault(h => h.ClrName == "MassTransit.SagaStateMachine`1");
        Assert.That(stateMachine, Is.Not.Null, "ISendEndpoint.Send must include SagaStateMachine`1");
        Assert.That(stateMachine!.Kind, Is.EqualTo(TargetKind.Saga));
    }

    // ── Consumer entries must still have Consumer kind ───────────────────────

    [Test]
    public void MappingsMassTransitIPublishEndpointPublish_IConsumer1_StillHasKindConsumer()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MassTransit.IPublishEndpoint" &&
                m.Dispatch.MethodName == "Publish");

        var consumer = mapping.Handlers.FirstOrDefault(h => h.ClrName == "MassTransit.IConsumer`1");
        Assert.That(consumer, Is.Not.Null, "IPublishEndpoint.Publish must still include IConsumer`1");
        Assert.That(consumer!.Kind, Is.EqualTo(TargetKind.Consumer));
    }
}
