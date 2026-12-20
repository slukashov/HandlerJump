# Changelog
All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- **Cloud-messaging handler navigation** — when Azure Service Bus (`Azure.Messaging.ServiceBus`), AWS SQS (`AWSSDK.SQS`), or MassTransit SQS (`MassTransit.AmazonSQS`) is referenced, `Alt+Enter` on a dispatch call whose first argument is a string topic/queue literal now opens a **Cloud Handlers** sub-menu. It lists all handler classes annotated with `[Topic("…")]`, `[Queue("…")]`, `[ServiceBusTrigger("…")]`, `[SqsTrigger("…")]`, or equivalent attributes that match the dispatched string key. Parameter-level trigger attributes (Azure Functions style) are also matched.

## [1.2.0]

### Added
- **MassTransit Saga navigation** — the **Alt+Enter** popup on a `Publish` or `Send` dispatch call now includes a **Sagas** sub-menu, shown between Consumers and Pipeline Behaviors. It surfaces both plain sagas (classes implementing `ISaga` + `IAmStartedByMessages<T>` or `IHandleMessages<T>`) and state machine sagas (`MassTransitStateMachine<TState>` subclasses that declare an `Event<TMessage>` field for the published message type).
- **Pipeline Behaviors in navigation popup** — the **Alt+Enter** popup on a dispatch call now includes a **Pipeline Behaviors** sub-menu, shown between Handlers and Validators, listing all `IPipelineBehavior<TRequest, TResponse>` implementations (MediatR) and Wolverine middleware (`IWolverineExtension` implementors and `[MiddlewarePolicy]`-annotated classes). Open-generic behaviors (e.g. `LoggingBehavior<TRequest, TResponse>`) are matched when the dispatched message type satisfies the type parameter's constraints.
- **Same popup from message class** — the **Alt+Enter** popup on a message type class/record also surfaces pipeline behaviors, giving the same complete picture from the message declaration.
- **No-handler gutter warning** — when a dispatch call is recognised but no handler exists, a yellow warning gutter icon appears with the tooltip *"No handler found for 'MessageTypeName'"*, making the gap explicit instead of silently invisible.
- **"Create handler" quick-fix** — `Alt+Enter` on the warning icon scaffolds the missing handler class at the bottom of the current file, using the correct interface and method signature for the detected framework (MediatR, Mediator, MassTransit, NServiceBus, Rebus, Paramore.Brighter, Wolverine, Cortex.Mediator, ConduitR, or a generic fallback).
- **NServiceBus support** — `IMessageSession.Send` navigates to `IHandleMessages<T>` and `IHandleTimeouts<T>` handlers; `IMessageSession.Publish` navigates to `IHandleMessages<T>` handlers.
- **Rebus support** — `IBus.Send`, `IBus.Publish`, and `IBus.SendLocal` navigate to `Rebus.Handlers.IHandleMessages<T>` handlers.
- **Paramore.Brighter support** — `IAmACommandProcessor.Send`, `SendAsync`, `Publish`, and `PublishAsync` navigate to both `IHandleRequests<T>` and `IHandleRequestsAsync<T>` handlers.

## [1.1.0]

### Added
- **Handler count inlay hints** — a dimmed inline hint appears next to every dispatch call showing the number of handlers and validators (e.g. `// 2 handlers · 1 validator → OrderResult`). Click the hint to navigate directly.
- **Response type in inlay hint** — the hint also shows the response type with full generic arguments (e.g. `→ IReadOnlyList<OrderDto>`), resolved from the handler interface's generic substitution.
- **"No handler" warning hint** — when a dispatch call has no registered handler, a warning-coloured `// no handler` hint is shown inline.
- **Gutter icon on message type** — a gutter icon is rendered on every `class` or `record` that is used as a CQRS message. Click to open a popup with Handlers, Validators, and Dispatch Sites.
- **Dispatch sites sub-menu** — the Alt+Enter popup on both handler classes and message types now includes a *Dispatch sites* sub-menu listing every call site that dispatches the message.
- **Dead Handler Warning** — a yellow gutter warning icon appears on any handler class whose message type has no production dispatch call site. Hover to see *"No dispatch call found for 'MessageTypeName'"*. Handlers that are only called from test projects are still flagged.
- **Suppress quick-fix** — `Alt+Enter` on a flagged handler offers *"Suppress: add // HandlerJump disable DeadHandler comment"*, which inserts a suppression comment above the class and clears the warning.

### Fixed
- Inlay hints are now navigable on plain click (previously required Ctrl+click).
- Gutter icon on message type now appears on `record` declarations (previously only triggered on `class`).
- Plugin icon now uses SVG format (`pluginIcon.svg`) for correct rendering on all screen densities; old PNG icons removed.

## [1.0.0]
- Initial version
