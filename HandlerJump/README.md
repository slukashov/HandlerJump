# HandlerJump for Rider and ReSharper

[![Rider](https://img.shields.io/jetbrains/plugin/v/37418.svg?label=Rider&colorB=0A7BBB&style=for-the-badge&logo=rider)](https://plugins.jetbrains.com/plugin/37418)
[![ReSharper](https://img.shields.io/jetbrains/plugin/v/37418.svg?label=ReSharper&colorB=0A7BBB&style=for-the-badge&logo=resharper)](https://plugins.jetbrains.com/plugin/37418)

Instant navigation and discovery for .NET CQRS and message-driven codebases.  
Jump between dispatch calls and their handlers in one keystroke — across MediatR, MassTransit, NServiceBus, and many more.

---

## Features

### Dispatch call navigation
Press **Alt+Enter** on any `Send()` / `Publish()` / `InvokeAsync()` call to navigate directly to the matching handler, consumer, **cloud handler**, saga, FluentValidation validator, or **pipeline behavior**. The popup is organized into groups:

| Group | Contents |
|---|---|
| *(top level)* | Handlers and Consumers |
| **Cloud Handlers** | Classes annotated with `[Topic("…")]`, `[Queue("…")]`, `[ServiceBusTrigger("…")]`, `[SqsTrigger("…")]`, etc. matching the dispatched string literal (Azure Service Bus, AWS SQS, MassTransit SQS) |
| **Sagas** | MassTransit plain sagas (`ISaga` + `IAmStartedByMessages<T>`) and state machine sagas (`MassTransitStateMachine<TState>`) matched by `Event<T>` field declarations |
| **Pipeline Behaviors** | `IPipelineBehavior<TRequest,TResponse>` implementations (MediatR); Wolverine `IWolverineExtension` implementors and `[MiddlewarePolicy]` classes |
| *(top level)* | Validators |
| **Related Tests** | Matching test classes |

Open-generic behaviors (e.g. `class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>`) are matched when the dispatched message type satisfies the type parameter's constraints, so cross-cutting logging, validation, and transaction behaviors are always surfaced.

### Handler count inlay hints
A dimmed inline hint appears next to every dispatch call:

```
sender.Send(new CreateOrder());   // 1 handler → Unit
```

The hint shows the handler count, validator count, and the response type with full generic arguments (e.g. `→ IReadOnlyList<OrderDto>`). Click the hint to navigate.

### "No handler" inline warning
When a dispatch call has no registered handler, the hint turns into a warning-coloured `// no handler` annotation so the gap is immediately visible.

### No-handler gutter warning + "Create handler" quick-fix
When a dispatch call is recognised but no handler exists, a **yellow warning gutter icon** appears with the tooltip *"No handler found for 'MessageTypeName'"*. Press **Alt+Enter** on the icon to scaffold the missing handler class at the bottom of the current file — the generated stub uses the correct interface and method signature for the detected framework.

### Gutter icon on message types
A gutter icon is rendered on every `class` or `record` used as a CQRS message. Click it to open a popup listing **Handlers**, **Validators**, and **Dispatch Sites**.

### Dispatch sites sub-menu
The **Alt+Enter** popup on both handler classes and message types includes a *Dispatch sites* sub-menu listing every call site that dispatches the message.

### Handler → message navigation
Press **Alt+Enter** on a handler class name to navigate back to the message type, its dispatch sites, and related tests.

### Dead Handler Warning
A **yellow gutter warning icon** appears on any handler class whose message type has no production dispatch call site. Handlers called only from test projects are still flagged.  
Hover to see *"No dispatch call found for 'MessageTypeName'"*.

### Suppress Dead Handler Warning
**Alt+Enter** on a flagged handler offers *"Suppress: add `// HandlerJump disable DeadHandler` comment"*, which inserts a suppression comment above the class and clears the warning.

---

## Supported frameworks

| Framework | Dispatch methods | Handler / Behavior interface |
|---|---|---|
| **MediatR** (v11 & v12+) | `Send`, `Publish` | `IRequestHandler<T>`, `INotificationHandler<T>`, `IPipelineBehavior<TRequest,TResponse>` ✦ |
| **Mediator** (source-gen) | `Send`, `Publish` | `ICommandHandler<T>`, `IQueryHandler<T,R>` |
| **MassTransit** | `Send`, `Publish` | `IConsumer<T>`, `ISaga` + `IAmStartedByMessages<T>` ✧, `MassTransitStateMachine<TState>` via `Event<T>` ✧ |
| **Wolverine** | `InvokeAsync`, `SendAsync`, `PublishAsync` | Convention-based (`*Handler`), `IWolverineExtension` ✦, `[MiddlewarePolicy]` ✦ |
| **NServiceBus** | `Send`, `Publish` | `IHandleMessages<T>`, `IHandleTimeouts<T>` |
| **Rebus** | `Send`, `Publish`, `SendLocal` | `IHandleMessages<T>` |
| **Paramore.Brighter** | `Send`, `SendAsync`, `Publish`, `PublishAsync` | `IHandleRequests<T>`, `IHandleRequestsAsync<T>` |
| **Cortex.Mediator** | `Execute`, `ExecuteAsync` | `ICommandHandler<T>` |
| **ConduitR** | `Send` | `IRequestHandler<T>` |
| **Azure Service Bus** | Any `Send`/`Publish`/`Enqueue` call with a string topic literal | `[Topic("…")]`, `[ServiceBusTrigger("…")]` ⊛ |
| **AWS SQS** | Any `Send`/`Publish`/`Enqueue` call with a string queue literal | `[Queue("…")]`, `[SqsTrigger("…")]`, `[SqsMessage("…")]` ⊛ |
| **FluentValidation** | — | `IValidator<T>` (cross-cutting) |
| **Custom dispatchers** | Heuristic fallback | — |

✦ Shown in the **Pipeline Behaviors** sub-menu.
✧ Shown in the **Sagas** sub-menu.
⊛ Shown in the **Cloud Handlers** sub-menu.

---

## Installation

Install from the JetBrains Marketplace inside Rider:

**Settings → Plugins → Marketplace** → search for **HandlerJump**

---

## Quick start

1. Open any CQRS or message-driven .NET solution.
2. Place the caret on a dispatch call — a gutter icon and an inlay hint appear automatically.
3. Press **Alt+Enter** to navigate or to scaffold a missing handler.
4. Place the caret on a handler class name and press **Alt+Enter** to navigate back to the message type and its dispatch sites.

---

## Contributing

Contributions are welcome. See [AGENTS.md](AGENTS.md) for the project architecture and coding standards.
