using System;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Tests;

[TestFixture]
public class FrameworkDescriptorsTests
{
    // ── Embedded-resource smoke tests ────────────────────────────────────────

    [Test]
    public void Mappings_IsNotEmpty_AfterStaticInitialization()
    {
        Assert.That(FrameworkDescriptors.Mappings, Is.Not.Empty,
            "frameworks.xml must load at least one mapping");
    }

    [Test]
    public void MappingsMediatRISenderSend_MapsToIRequestHandler1And2()
    {
        var mapping = FrameworkDescriptors.Mappings
            .FirstOrDefault(m =>
                m.Dispatch.InterfaceName == "MediatR.ISender" &&
                m.Dispatch.MethodName == "Send");

        Assert.That(mapping.Dispatch, Is.Not.Null,
            "Expected a mapping for MediatR.ISender.Send");

        var handlerClrNames = mapping.Handlers.Select(h => h.ClrName).ToArray();
        Assert.That(handlerClrNames, Contains.Item("MediatR.IRequestHandler`1"),
            "MediatR.ISender.Send must include IRequestHandler`1");
        Assert.That(handlerClrNames, Contains.Item("MediatR.IRequestHandler`2"),
            "MediatR.ISender.Send must include IRequestHandler`2");
    }

    [Test]
    public void MappingsMediatRISenderSend_RequestHandlerEntriesHaveKindHandler()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MediatR.ISender" &&
                m.Dispatch.MethodName == "Send");

        Assert.That(mapping.Handlers, Is.Not.Empty);
        foreach (var handler in mapping.Handlers.Where(h => h.ClrName.StartsWith("MediatR.IRequestHandler", StringComparison.Ordinal)))
            Assert.That(handler.Kind, Is.EqualTo(TargetKind.Handler),
                $"Handler {handler.ClrName} should have kind Handler");
    }

    [Test]
    public void MappingsMediatRISenderSend_IncludesIPipelineBehavior2_WithKindPipelineBehavior()
    {
        var mapping = FrameworkDescriptors.Mappings
            .First(m =>
                m.Dispatch.InterfaceName == "MediatR.ISender" &&
                m.Dispatch.MethodName == "Send");

        var pipeline = mapping.Handlers.FirstOrDefault(h => h.ClrName == "MediatR.IPipelineBehavior`2");
        Assert.That(pipeline, Is.Not.Null,
            "MediatR.ISender.Send must include IPipelineBehavior`2");
        Assert.That(pipeline!.Kind, Is.EqualTo(TargetKind.PipelineBehavior));
    }

    [Test]
    public void MappingsMediatRIMediatorPublish_MapsToINotificationHandler1()
    {
        var mapping = FrameworkDescriptors.Mappings
            .FirstOrDefault(m =>
                m.Dispatch.InterfaceName == "MediatR.IMediator" &&
                m.Dispatch.MethodName == "Publish");

        Assert.That(mapping.Dispatch, Is.Not.Null,
            "Expected a mapping for MediatR.IMediator.Publish");

        var clrNames = mapping.Handlers.Select(h => h.ClrName).ToArray();
        Assert.That(clrNames, Contains.Item("MediatR.INotificationHandler`1"));
    }

    [Test]
    public void MappingsMassTransitIPublishEndpointPublish_MapsToIConsumer1WithKindConsumer()
    {
        var mapping = FrameworkDescriptors.Mappings
            .FirstOrDefault(m =>
                m.Dispatch.InterfaceName == "MassTransit.IPublishEndpoint" &&
                m.Dispatch.MethodName == "Publish");

        Assert.That(mapping.Dispatch, Is.Not.Null,
            "Expected a mapping for MassTransit.IPublishEndpoint.Publish");

        Assert.That(mapping.Handlers, Has.Length.GreaterThanOrEqualTo(1));
        var consumer = mapping.Handlers.First();
        Assert.That(consumer.ClrName, Is.EqualTo("MassTransit.IConsumer`1"));
        Assert.That(consumer.Kind, Is.EqualTo(TargetKind.Consumer));
    }

    [Test]
    public void MappingsNServiceBusIMessageSessionSend_MapsToIHandleMessagesAndTimeouts()
    {
        var mapping = FrameworkDescriptors.Mappings
            .FirstOrDefault(m =>
                m.Dispatch.InterfaceName == "NServiceBus.IMessageSession" &&
                m.Dispatch.MethodName == "Send");

        Assert.That(mapping.Dispatch, Is.Not.Null,
            "Expected a mapping for NServiceBus.IMessageSession.Send");

        var clrNames = mapping.Handlers.Select(h => h.ClrName).ToArray();
        Assert.That(clrNames, Contains.Item("NServiceBus.IHandleMessages`1"),
            "NServiceBus Send must include IHandleMessages`1");
        Assert.That(clrNames, Contains.Item("NServiceBus.IHandleTimeouts`1"),
            "NServiceBus Send must include IHandleTimeouts`1");
        Assert.That(mapping.Handlers.All(h => h.Kind == TargetKind.Handler), Is.True);
    }

    [Test]
    public void MappingsNServiceBusIMessageSessionPublish_MapsToIHandleMessages1()
    {
        var mapping = FrameworkDescriptors.Mappings
            .FirstOrDefault(m =>
                m.Dispatch.InterfaceName == "NServiceBus.IMessageSession" &&
                m.Dispatch.MethodName == "Publish");

        Assert.That(mapping.Dispatch, Is.Not.Null,
            "Expected a mapping for NServiceBus.IMessageSession.Publish");

        var clrNames = mapping.Handlers.Select(h => h.ClrName).ToArray();
        Assert.That(clrNames, Contains.Item("NServiceBus.IHandleMessages`1"),
            "NServiceBus Publish must include IHandleMessages`1");
    }

    [Test]
    public void MappingsRebusIBusSend_MapsToIHandleMessages1WithKindHandler()
    {
        var mapping = FrameworkDescriptors.Mappings
            .FirstOrDefault(m =>
                m.Dispatch.InterfaceName == "Rebus.Bus.IBus" &&
                m.Dispatch.MethodName == "Send");

        Assert.That(mapping.Dispatch, Is.Not.Null,
            "Expected a mapping for Rebus.Bus.IBus.Send");

        var clrNames = mapping.Handlers.Select(h => h.ClrName).ToArray();
        Assert.That(clrNames, Contains.Item("Rebus.Handlers.IHandleMessages`1"),
            "Rebus.Bus.IBus.Send must include IHandleMessages`1");
        Assert.That(mapping.Handlers.All(h => h.Kind == TargetKind.Handler), Is.True);
    }

    [Test]
    public void MappingsRebusIBus_AllThreeMethodsMapped()
    {
        var methods = FrameworkDescriptors.Mappings
            .Where(m => m.Dispatch.InterfaceName == "Rebus.Bus.IBus")
            .Select(m => m.Dispatch.MethodName)
            .ToArray();

        Assert.That(methods, Contains.Item("Send"),      "Rebus IBus must map Send");
        Assert.That(methods, Contains.Item("Publish"),   "Rebus IBus must map Publish");
        Assert.That(methods, Contains.Item("SendLocal"), "Rebus IBus must map SendLocal");
    }

    [Test]
    public void MappingsBrighterIAmACommandProcessorSend_MapsToIHandleRequestsAndAsync()
    {
        var mapping = FrameworkDescriptors.Mappings
            .FirstOrDefault(m =>
                m.Dispatch.InterfaceName == "Paramore.Brighter.IAmACommandProcessor" &&
                m.Dispatch.MethodName == "Send");

        Assert.That(mapping.Dispatch, Is.Not.Null,
            "Expected a mapping for Paramore.Brighter.IAmACommandProcessor.Send");

        var clrNames = mapping.Handlers.Select(h => h.ClrName).ToArray();
        Assert.That(clrNames, Contains.Item("Paramore.Brighter.IHandleRequests`1"),
            "Brighter Send must include IHandleRequests`1");
        Assert.That(clrNames, Contains.Item("Paramore.Brighter.IHandleRequestsAsync`1"),
            "Brighter Send must include IHandleRequestsAsync`1");
    }

    [Test]
    public void MappingsBrighterIAmACommandProcessor_AllFourMethodsMapped()
    {
        var methods = FrameworkDescriptors.Mappings
            .Where(m => m.Dispatch.InterfaceName == "Paramore.Brighter.IAmACommandProcessor")
            .Select(m => m.Dispatch.MethodName)
            .ToArray();

        Assert.That(methods, Contains.Item("Send"),         "Brighter must map Send");
        Assert.That(methods, Contains.Item("SendAsync"),    "Brighter must map SendAsync");
        Assert.That(methods, Contains.Item("Publish"),      "Brighter must map Publish");
        Assert.That(methods, Contains.Item("PublishAsync"), "Brighter must map PublishAsync");
    }

    [Test]
    public void HeuristicDispatchMethodNames_ContainsExpectedNames()
    {
        var names = FrameworkDescriptors.HeuristicDispatchMethodNames;

        Assert.That(names, Contains.Item("Send"), "Must contain Send");
        Assert.That(names, Contains.Item("Publish"), "Must contain Publish");
        Assert.That(names, Contains.Item("Dispatch"), "Must contain Dispatch");
        Assert.That(names, Contains.Item("Execute"), "Must contain Execute");
    }

    // ── ParseMappings (internal, tested with inline XML) ─────────────────────

    private static XDocument ParseXml(string xml) => XDocument.Parse(xml);

    [Test]
    public void ParseMappings_MinimalXml_ProducesExpectedDescriptor()
    {
        var xml = ParseXml("""
            <Frameworks>
              <Framework assembly="TestLib">
                <Mapping dispatch="TestLib.ISender" method="Send">
                  <Handler clrName="TestLib.IRequestHandler`1" kind="Handler" />
                </Mapping>
              </Framework>
            </Frameworks>
            """);

        var result = FrameworkDescriptors.ParseMappings(xml);

        Assert.That(result, Has.Count.EqualTo(1));

        var (dispatch, handlers) = result[0];
        Assert.That(dispatch.InterfaceName, Is.EqualTo("TestLib.ISender"));
        Assert.That(dispatch.MethodName, Is.EqualTo("Send"));
        Assert.That(dispatch.AssemblyMarker, Is.EqualTo("TestLib"));

        Assert.That(handlers, Has.Length.EqualTo(1));
        Assert.That(handlers[0].ClrName, Is.EqualTo("TestLib.IRequestHandler`1"));
        Assert.That(handlers[0].Kind, Is.EqualTo(TargetKind.Handler));
    }

    [Test]
    public void ParseMappings_MultipleFrameworks_ProducesAllMappings()
    {
        var xml = ParseXml("""
            <Frameworks>
              <Framework assembly="LibA">
                <Mapping dispatch="LibA.IBus" method="Send">
                  <Handler clrName="LibA.IHandler`1" kind="Handler" />
                </Mapping>
              </Framework>
              <Framework assembly="LibB">
                <Mapping dispatch="LibB.IBus" method="Publish">
                  <Handler clrName="LibB.IConsumer`1" kind="Consumer" />
                </Mapping>
              </Framework>
            </Frameworks>
            """);

        var result = FrameworkDescriptors.ParseMappings(xml);

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result[0].Item1.InterfaceName, Is.EqualTo("LibA.IBus"));
        Assert.That(result[1].Item1.InterfaceName, Is.EqualTo("LibB.IBus"));
        Assert.That(result[1].Item2[0].Kind, Is.EqualTo(TargetKind.Consumer));
    }

    [Test]
    public void ParseMappings_HandlerKindValidator_IsSupported()
    {
        var xml = ParseXml("""
            <Frameworks>
              <Framework assembly="FluentValidation">
                <Mapping dispatch="FluentValidation.IValidator`1" method="Validate">
                  <Handler clrName="FluentValidation.AbstractValidator`1" kind="Validator" />
                </Mapping>
              </Framework>
            </Frameworks>
            """);

        var result = FrameworkDescriptors.ParseMappings(xml);
        Assert.That(result[0].Item2[0].Kind, Is.EqualTo(TargetKind.Validator));
    }

    [Test]
    public void ParseMappings_UnknownKindAttribute_ThrowsArgumentException()
    {
        var xml = ParseXml("""
            <Frameworks>
              <Framework assembly="TestLib">
                <Mapping dispatch="TestLib.ISender" method="Send">
                  <Handler clrName="TestLib.IRequestHandler`1" kind="UnknownKind" />
                </Mapping>
              </Framework>
            </Frameworks>
            """);

        Assert.That(() => FrameworkDescriptors.ParseMappings(xml),
            Throws.InstanceOf<ArgumentException>(),
            "An unrecognised 'kind' attribute value should throw");
    }

    [Test]
    public void ParseMappings_EmptyFrameworks_ReturnsEmptyList()
    {
        var xml = ParseXml("<Frameworks />");

        var result = FrameworkDescriptors.ParseMappings(xml);

        Assert.That(result, Is.Empty);
    }

    // ── ParseHeuristicMethods (internal, tested with inline XML) ─────────────

    [Test]
    public void ParseHeuristicMethods_PopulatedXml_ReturnsMethodNames()
    {
        var xml = ParseXml("""
            <Frameworks>
              <HeuristicDispatchMethods>
                <Method name="Send" />
                <Method name="Dispatch" />
              </HeuristicDispatchMethods>
            </Frameworks>
            """);

        var result = FrameworkDescriptors.ParseHeuristicMethods(xml);

        Assert.That(result, Is.EquivalentTo(new[] { "Send", "Dispatch" }));
    }

    [Test]
    public void ParseHeuristicMethods_MissingSection_ReturnsEmptyList()
    {
        var xml = ParseXml("<Frameworks />");

        var result = FrameworkDescriptors.ParseHeuristicMethods(xml);

        Assert.That(result, Is.Empty,
            "Absent <HeuristicDispatchMethods> element must yield an empty list");
    }

    [Test]
    public void ParseHeuristicMethods_EmptySection_ReturnsEmptyList()
    {
        var xml = ParseXml("""
            <Frameworks>
              <HeuristicDispatchMethods />
            </Frameworks>
            """);

        var result = FrameworkDescriptors.ParseHeuristicMethods(xml);

        Assert.That(result, Is.Empty);
    }
}
