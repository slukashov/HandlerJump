using NUnit.Framework;
using ReSharperPlugin.HandlerJump.NoHandler;

namespace ReSharperPlugin.HandlerJump.Tests;

/// <summary>
/// Unit tests for <see cref="HandlerScaffoldBuilder.Build(string,string)"/>.
/// Verifies that each supported framework produces a correctly shaped handler stub,
/// and that the generic fallback fires when nothing matches.
/// </summary>
[TestFixture]
public class CreateHandlerScaffoldTests
{
    // ── MediatR / ConduitR ────────────────────────────────────────────────────

    [TestCase("MediatR")]
    [TestCase("ConduitR")]
    public void Scaffold_MediatROrConduitR_ContainsIRequestHandler(string framework)
    {
        var result = HandlerScaffoldBuilder.Build("CreateOrder", framework);

        Assert.That(result, Does.Contain("IRequestHandler<CreateOrder>"),
            $"{framework} scaffold must implement IRequestHandler<T>");
    }

    [TestCase("MediatR")]
    [TestCase("ConduitR")]
    public void Scaffold_MediatROrConduitR_ClassNameIsMessagePlusHandler(string framework)
    {
        var result = HandlerScaffoldBuilder.Build("CreateOrder", framework);

        Assert.That(result, Does.Contain("class CreateOrderHandler"),
            $"{framework} scaffold class must be named CreateOrderHandler");
    }

    [TestCase("MediatR")]
    [TestCase("ConduitR")]
    public void Scaffold_MediatROrConduitR_HandleMethodPresent(string framework)
    {
        var result = HandlerScaffoldBuilder.Build("CreateOrder", framework);

        Assert.That(result, Does.Contain("Handle(CreateOrder"),
            $"{framework} scaffold must contain Handle(CreateOrder …)");
    }

    // ── Mediator (source-gen) ─────────────────────────────────────────────────

    [Test]
    public void Scaffold_Mediator_ContainsICommandHandler()
    {
        var result = HandlerScaffoldBuilder.Build("MyCommand", "Mediator");

        Assert.That(result, Does.Contain("ICommandHandler<MyCommand>"));
    }

    [Test]
    public void Scaffold_Mediator_ReturnsValueTask()
    {
        var result = HandlerScaffoldBuilder.Build("MyCommand", "Mediator");

        Assert.That(result, Does.Contain("ValueTask<Unit>"));
    }

    // ── MassTransit ───────────────────────────────────────────────────────────

    [Test]
    public void Scaffold_MassTransit_ConsumerClassNamingAndInterface()
    {
        var result = HandlerScaffoldBuilder.Build("OrderPlaced", "MassTransit");

        Assert.That(result, Does.Contain("class OrderPlacedConsumer"),
            "MassTransit scaffold class must end in Consumer");
        Assert.That(result, Does.Contain("IConsumer<OrderPlaced>"),
            "MassTransit scaffold must implement IConsumer<T>");
    }

    [Test]
    public void Scaffold_MassTransit_ConsumeMethodPresent()
    {
        var result = HandlerScaffoldBuilder.Build("OrderPlaced", "MassTransit");

        Assert.That(result, Does.Contain("Consume(ConsumeContext<OrderPlaced>"));
    }

    // ── NServiceBus ───────────────────────────────────────────────────────────

    [Test]
    public void Scaffold_NServiceBus_ImplementsIHandleMessages()
    {
        var result = HandlerScaffoldBuilder.Build("ShipOrder", "NServiceBus");

        Assert.That(result, Does.Contain("IHandleMessages<ShipOrder>"));
    }

    [Test]
    public void Scaffold_NServiceBus_HandleMethodIncludesContext()
    {
        var result = HandlerScaffoldBuilder.Build("ShipOrder", "NServiceBus");

        Assert.That(result, Does.Contain("IMessageHandlerContext context"));
    }

    // ── Rebus ─────────────────────────────────────────────────────────────────

    [Test]
    public void Scaffold_Rebus_ImplementsIHandleMessages()
    {
        var result = HandlerScaffoldBuilder.Build("SendEmail", "Rebus");

        Assert.That(result, Does.Contain("IHandleMessages<SendEmail>"));
    }

    [Test]
    public void Scaffold_Rebus_HandleMethodHasNoContext()
    {
        var result = HandlerScaffoldBuilder.Build("SendEmail", "Rebus");

        // Rebus Handle takes only the message, not a context parameter
        Assert.That(result, Does.Contain("Handle(SendEmail message)"));
        Assert.That(result, Does.Not.Contain("Context"),
            "Rebus Handle must not receive a context parameter");
    }

    // ── Paramore.Brighter ─────────────────────────────────────────────────────

    [Test]
    public void Scaffold_ParamoreBrighter_ImplementsIHandleRequestsAsync()
    {
        var result = HandlerScaffoldBuilder.Build("ProcessPayment", "Paramore.Brighter");

        Assert.That(result, Does.Contain("IHandleRequestsAsync<ProcessPayment>"));
    }

    [Test]
    public void Scaffold_ParamoreBrighter_HasSuccessorProperty()
    {
        var result = HandlerScaffoldBuilder.Build("ProcessPayment", "Paramore.Brighter");

        Assert.That(result, Does.Contain("Successor"));
    }

    // ── Wolverine ─────────────────────────────────────────────────────────────

    [Test]
    public void Scaffold_Wolverine_NoHandlerInterface()
    {
        var result = HandlerScaffoldBuilder.Build("DispatchEvent", "Wolverine");

        Assert.That(result, Does.Not.Contain(": I"),
            "Wolverine uses convention-based handlers — no interface should appear");
    }

    [Test]
    public void Scaffold_Wolverine_StaticHandleMethod()
    {
        var result = HandlerScaffoldBuilder.Build("DispatchEvent", "Wolverine");

        Assert.That(result, Does.Contain("static Task Handle(DispatchEvent"));
    }

    // ── Cortex.Mediator ───────────────────────────────────────────────────────

    [Test]
    public void Scaffold_CortexMediator_ImplementsICommandHandler()
    {
        var result = HandlerScaffoldBuilder.Build("ImportData", "Cortex.Mediator");

        Assert.That(result, Does.Contain("ICommandHandler<ImportData>"));
    }

    [Test]
    public void Scaffold_CortexMediator_ExecuteAsyncMethod()
    {
        var result = HandlerScaffoldBuilder.Build("ImportData", "Cortex.Mediator");

        Assert.That(result, Does.Contain("ExecuteAsync(ImportData"));
    }

    // ── Generic fallback ──────────────────────────────────────────────────────

    [TestCase("")]
    [TestCase("UnknownFramework")]
    public void Scaffold_UnknownOrEmpty_FallbackHandlerClassWithHandleMethod(string framework)
    {
        var result = HandlerScaffoldBuilder.Build("CustomMessage", framework);

        Assert.That(result, Does.Contain("class CustomMessageHandler"),
            "Fallback scaffold must produce a class named {Message}Handler");
        Assert.That(result, Does.Contain("Handle(CustomMessage"),
            "Fallback scaffold must contain a Handle method");
        Assert.That(result, Does.Not.Contain(": I"),
            "Fallback scaffold must not add a framework-specific interface");
    }

    // ── Predicate-based overload (used by CreateHandlerQuickFix) ─────────────

    [Test]
    public void Build_Predicate_MediatRAssemblyReferenced_ProducesMediatRScaffold()
    {
        var result = HandlerScaffoldBuilder.Build("CreateOrder", a => a == "MediatR");

        Assert.That(result, Does.Contain("IRequestHandler<CreateOrder>"));
    }

    [Test]
    public void Build_Predicate_ConduitRAssemblyReferenced_ProducesMediatRScaffold()
    {
        var result = HandlerScaffoldBuilder.Build("CreateOrder", a => a == "ConduitR");

        Assert.That(result, Does.Contain("IRequestHandler<CreateOrder>"));
    }

    [Test]
    public void Build_Predicate_MassTransitAssemblyReferenced_ProducesMassTransitScaffold()
    {
        var result = HandlerScaffoldBuilder.Build("OrderPlaced", a => a == "MassTransit");

        Assert.That(result, Does.Contain("IConsumer<OrderPlaced>"));
    }

    [Test]
    public void Build_Predicate_NServiceBusAssemblyReferenced_ProducesNServiceBusScaffold()
    {
        var result = HandlerScaffoldBuilder.Build("ShipOrder", a => a == "NServiceBus");

        Assert.That(result, Does.Contain("IHandleMessages<ShipOrder>"));
        Assert.That(result, Does.Contain("IMessageHandlerContext"));
    }

    [Test]
    public void Build_Predicate_RebusAssemblyReferenced_ProducesRebusScaffold()
    {
        var result = HandlerScaffoldBuilder.Build("SendEmail", a => a == "Rebus");

        Assert.That(result, Does.Contain("IHandleMessages<SendEmail>"));
        Assert.That(result, Does.Not.Contain("Context"));
    }

    [Test]
    public void Build_Predicate_WolverineAssemblyReferenced_ProducesWolverineScaffold()
    {
        var result = HandlerScaffoldBuilder.Build("DispatchEvent", a => a == "Wolverine");

        Assert.That(result, Does.Contain("static Task Handle(DispatchEvent"));
    }

    [Test]
    public void Build_Predicate_NoAssemblyReferenced_ProducesFallbackScaffold()
    {
        var result = HandlerScaffoldBuilder.Build("CustomMessage", _ => false);

        Assert.That(result, Does.Contain("class CustomMessageHandler"));
        Assert.That(result, Does.Contain("Handle(CustomMessage"));
        Assert.That(result, Does.Not.Contain(": I"));
    }

    [Test]
    public void Build_Predicate_FirstMatchWins_MediatRBeforeMassTransit()
    {
        // Both assemblies "referenced" — the strategy registered first (MediatR) must win.
        var result = HandlerScaffoldBuilder.Build("MyMessage", _ => true);

        Assert.That(result, Does.Contain("IRequestHandler<MyMessage>"),
            "When multiple assemblies match, the first registered strategy must win");
    }

    // ── AssemblyNames declared by each strategy ───────────────────────────────

    [TestCase("MediatR")]
    [TestCase("ConduitR")]
    public void AssemblyNames_MediatRStrategy_ContainsExpectedAssembly(string assembly)
    {
        var result = HandlerScaffoldBuilder.Build("X", a => a == assembly);

        Assert.That(result, Does.Contain("IRequestHandler<X>"),
            $"MediatR strategy must declare '{assembly}' in AssemblyNames");
    }

    [Test]
    public void AssemblyNames_MediatorStrategy_ContainsMediatorAssembly()
    {
        var result = HandlerScaffoldBuilder.Build("X", a => a == "Mediator");

        Assert.That(result, Does.Contain("ICommandHandler<X>"));
    }

    [Test]
    public void AssemblyNames_MassTransitStrategy_ContainsMassTransitAssembly()
    {
        var result = HandlerScaffoldBuilder.Build("X", a => a == "MassTransit");

        Assert.That(result, Does.Contain("IConsumer<X>"));
    }

    [Test]
    public void AssemblyNames_NServiceBusStrategy_ContainsNServiceBusAssembly()
    {
        var result = HandlerScaffoldBuilder.Build("X", a => a == "NServiceBus");

        Assert.That(result, Does.Contain("IHandleMessages<X>"));
        Assert.That(result, Does.Contain("IMessageHandlerContext"));
    }

    [Test]
    public void AssemblyNames_RebusStrategy_ContainsRebusAssembly()
    {
        var result = HandlerScaffoldBuilder.Build("X", a => a == "Rebus");

        Assert.That(result, Does.Contain("IHandleMessages<X>"));
        Assert.That(result, Does.Not.Contain("Context"));
    }

    [Test]
    public void AssemblyNames_ParamoreBrighterStrategy_ContainsParamoreAssembly()
    {
        var result = HandlerScaffoldBuilder.Build("X", a => a == "Paramore.Brighter");

        Assert.That(result, Does.Contain("IHandleRequestsAsync<X>"));
    }

    [Test]
    public void AssemblyNames_WolverineStrategy_ContainsWolverineAssembly()
    {
        var result = HandlerScaffoldBuilder.Build("X", a => a == "Wolverine");

        Assert.That(result, Does.Contain("static Task Handle(X"));
    }

    [Test]
    public void AssemblyNames_CortexMediatorStrategy_ContainsCortexMediatorAssembly()
    {
        var result = HandlerScaffoldBuilder.Build("X", a => a == "Cortex.Mediator");

        Assert.That(result, Does.Contain("ICommandHandler<X>"));
        Assert.That(result, Does.Contain("ExecuteAsync(X"));
    }

    // ── Class structure invariants ────────────────────────────────────────────

    [TestCase("MediatR")]
    [TestCase("MassTransit")]
    [TestCase("NServiceBus")]
    [TestCase("Rebus")]
    [TestCase("Wolverine")]
    [TestCase("")]
    public void Scaffold_AllFrameworks_ContainsSealedKeyword(string framework)
    {
        var result = HandlerScaffoldBuilder.Build("Foo", framework);

        Assert.That(result, Does.Contain("sealed class"),
            $"Scaffold for '{framework}' must produce a sealed class");
    }

    [TestCase("MediatR")]
    [TestCase("MassTransit")]
    [TestCase("NServiceBus")]
    [TestCase("Rebus")]
    [TestCase("Wolverine")]
    [TestCase("")]
    public void Scaffold_AllFrameworks_ContainsNotImplementedException(string framework)
    {
        var result = HandlerScaffoldBuilder.Build("Foo", framework);

        Assert.That(result, Does.Contain("NotImplementedException"),
            $"Scaffold for '{framework}' must throw NotImplementedException");
    }

    [TestCase("MediatR")]
    [TestCase("MassTransit")]
    [TestCase("NServiceBus")]
    [TestCase("Rebus")]
    [TestCase("Wolverine")]
    [TestCase("")]
    public void Scaffold_AllFrameworks_MessageTypeNameAppearsInOutput(string framework)
    {
        const string msg = "UniqueMessageType";
        var result = HandlerScaffoldBuilder.Build(msg, framework);

        Assert.That(result, Does.Contain(msg),
            $"Scaffold for '{framework}' must reference the message type name");
    }
}
