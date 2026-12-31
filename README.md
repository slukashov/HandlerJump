# HandlerJump

<p align="center">
  <img src="HandlerJump/src/rider/main/resources/META-INF/pluginIcon.svg" alt="HandlerJump" width="160" />
</p>

**CQRS & Message Bus Navigator for JetBrains Rider**

[![JetBrains Plugin Version](https://img.shields.io/jetbrains/plugin/v/37418?label=Marketplace&color=brightgreen)](https://plugins.jetbrains.com/plugin/37418)
[![JetBrains Plugin Downloads](https://img.shields.io/jetbrains/plugin/d/37418)](https://plugins.jetbrains.com/plugin/37418)
[![Publish](https://github.com/slukashov/HandlerJump/actions/workflows/publish.yml/badge.svg)](https://github.com/slukashov/HandlerJump/actions/workflows/publish.yml)
[![Build](https://github.com/slukashov/HandlerJump/actions/workflows/build.yml/badge.svg)](https://github.com/slukashov/HandlerJump/actions/workflows/build.yml)

Jump straight from `Send()`, `Publish()`, or `InvokeAsync()` calls to their handlers, consumers, **cloud handlers**, **sagas**, **pipeline behaviors**, and validators — across **MediatR**, **Mediator**, **Wolverine**, **MassTransit**, **Cortex.Mediator**, **ConduitR**, and custom CQRS codebases.

> *In Clean Architecture and message-driven .NET solutions, normal `Go to Definition` stops at `ISender.Send()` or `IMessageBus.InvokeAsync()`. HandlerJump bridges that gap with native gutter icons and instant bidirectional navigation.*

---

## Features

- **One-Click Gutter Navigation** — Adds a clean gutter icon next to dispatch calls (`Send`, `Publish`, `InvokeAsync`, `DispatchAsync`, etc.) — no squiggly underlines, no noise.
- **Smart Multi-Target Chooser** — Jumps immediately when there is a single handler, or opens a grouped Rider popup (**Handlers / Consumers** → **Cloud Handlers** → **Sagas** → **Pipeline Behaviors** → **Validators** → **Related Tests**) when multiple targets exist.
- **Cloud Handler Navigation (Azure Service Bus / AWS SQS)** — When a dispatch call passes a string topic or queue name as its first argument and the project references `Azure.Messaging.ServiceBus`, `AWSSDK.SQS`, or `MassTransit.AmazonSQS`, the popup shows a **Cloud Handlers** sub-menu listing every class annotated with `[Topic("…")]`, `[Queue("…")]`, `[ServiceBusTrigger("…")]`, `[SqsTrigger("…")]`, or equivalent attribute whose value matches the dispatched string. Parameter-level trigger attributes (Azure Functions style) are also matched.
- **Saga Navigation (MassTransit)** — The popup includes a **Sagas** sub-menu listing both plain sagas (classes implementing `ISaga` + `IAmStartedByMessages<T>` or `IHandleMessages<T>`) and state machine sagas (`MassTransitStateMachine<TState>` subclasses) where the state machine declares an `Event<TMessage>` field matching the dispatched message type.
- **Pipeline Behaviors Navigation** — The popup includes a **Pipeline Behaviors** sub-menu listing every `IPipelineBehavior<TRequest, TResponse>` implementation (MediatR) and Wolverine middleware (`IWolverineExtension`, `[MiddlewarePolicy]`). Open-generic cross-cutting behaviors are matched using module-scope filtering: only behaviors from projects reachable from the message type's project are shown, eliminating false positives from unrelated domain modules.
- **Handler Count Inlay Hints** — A dimmed inline hint appears next to every dispatch call showing the handler and validator count plus the response type (e.g. `// 2 handlers · 1 validator → OrderResult`). When no test class is found for the message type or its handlers, `· no tests` is appended (e.g. `// 1 handler · no tests`). Click the hint to navigate directly.
- **Response Type Preview** — The inlay hint resolves and displays the response type with full generic arguments (e.g. `→ IReadOnlyList<OrderDto>`).
- **"No handler" Inline Warning** — When a dispatch call has no registered handler, the hint turns into a warning-coloured `// no handler` annotation so the gap is immediately visible.
- **No-Handler Gutter Warning** — A yellow warning gutter icon appears next to any dispatch call whose message type has no handler, with the tooltip *"No handler found for 'MessageTypeName'"*.
- **Multiple-Handlers Gutter Warning** — A yellow warning gutter icon appears next to any non-notification dispatch call that resolves to more than one handler, with the tooltip *"X handlers found for 'MessageTypeName' — expected exactly one"*. Fan-out publish calls are excluded because multiple notification handlers are intentional.
- **"Create handler" Quick-Fix** — `Alt+Enter` on the warning icon scaffolds the missing handler class at the bottom of the current file using the correct interface and method signature for the detected framework.
- **"Create validator" Quick-Fix** — when a dispatch call has handlers but no FluentValidation validator, a gutter icon appears (only when FluentValidation is referenced). `Alt+Enter` scaffolds a minimal `AbstractValidator<T>` subclass at the bottom of the current file.
- **Validator Reverse Navigation** — `AbstractValidator<T>` and `IValidator<T>` class declarations now receive a navigation gutter icon. Click to open a bulb menu with *"Go to MessageTypeName"* at the top and a *"Dispatch sites"* sub-menu listing every call site that dispatches the validated message type.
- **Cascading Rename** — When you rename a message type (e.g. `CreateOrderCommand → PlaceOrderCommand`), HandlerJump automatically offers to co-rename matching handler, validator, and test classes in the same rename dialog. New names are derived automatically (`CreateOrderCommandHandler → PlaceOrderCommandHandler`, `CreateOrderCommandValidator → PlaceOrderCommandValidator`).
- **Gutter Icon on Message Types** — A gutter icon is rendered on every `class` or `record` used as a CQRS message. Click to open a popup with **Handlers**, **Validators**, and **Dispatch Sites**.
- **Dispatch Sites Sub-Menu** — The `Alt+Enter` popup on both handler classes and message types includes a *Dispatch sites* entry listing every call site that dispatches the message.
- **FluentValidation Integration** — Automatically attaches matching `AbstractValidator<T>` and `IValidator<T>` classes to the same navigation popup.
- **Bidirectional Navigation** — Click the reverse gutter icon on any handler, consumer, or validator class to jump back to the command/event definition or inspect all dispatch call sites.
- **Test Class Discovery** — Finds `*Tests` / `*Spec` classes named after the message type or handler and surfaces them in the navigation popup.
- **Zero-Overhead Detection** — Framework-specific providers only activate when the corresponding assembly is referenced by the project. Projects that don't use any supported framework pay zero analysis cost.
- **Framework-Agnostic Fallback** — Works out of the box with custom in-house `ICommandHandler<T>` / `IQueryHandler<T>` dispatchers without requiring any third-party library.
- **Dead Handler Warning** — A yellow gutter icon flags any handler class whose message type is never dispatched in production code (dispatch calls only in test projects are still flagged). `Alt+Enter` offers a *Suppress* quick-fix that inserts a `// HandlerJump disable DeadHandler` comment.
- **Dead Message Warning** — The symmetric counterpart: a yellow gutter icon appears on any message `class` or `record` that has at least one handler but no production dispatch call sites, with the tooltip *"'MessageTypeName' is never dispatched in production code"*. `Alt+Enter` offers a *Suppress* quick-fix that inserts a `// HandlerJump disable DeadMessage` comment.
- **Context Actions** — `Alt+Enter` on a dispatch call or handler class to trigger navigation without needing to click the gutter icon.
- **Dependency Graph Tool Window** — a dedicated *HandlerJump* panel (bottom bar) renders the dependency graph as a colour-coded HTML flow diagram. Each message appears as a horizontal chain: `[Message] → [Pipeline Behaviors…] → [Handlers / Consumers / Sagas]`. Validators are listed in a separate *validates:* row below the chain.
- **Alt+Enter Preview Flow** — `Alt+Enter` on any dispatch call includes *"Preview dependency flow for 'X'…"* at the top of the popup. One click opens the tool window and renders only that message's pipeline — no manual export step.
- **Diagram Export** — a toolbar button in the tool window opens a dropdown to *Copy Mermaid*, *Copy PlantUML*, *Save as .mmd…*, or *Save as .puml…* using IntelliJ's native file chooser.
- **Library Behavior Filtering** — pipeline behaviors from NuGet packages are excluded from all diagrams, keeping graphs focused on user-written code.

---

## Supported Frameworks

| Framework | Assembly Marker | Dispatch Method(s) | Resolved Targets |
| :--- | :--- | :--- | :--- |
| **MediatR** | `MediatR` | `ISender.Send`, `IMediator.Send / Publish`, `IPublisher.Publish` | `IRequestHandler<T>`, `IRequestHandler<T, TResponse>`, `INotificationHandler<T>`, `IPipelineBehavior<TRequest, TResponse>` ✦ |
| **Mediator** *(source-gen)* | `Mediator` | `IMediator.Send / Publish`, `ISender.Send` | `ICommandHandler<T>`, `ICommandHandler<T, TResult>`, `IQueryHandler<T, TResult>`, `IRequestHandler<T>`, `IRequestHandler<T, TResult>`, `INotificationHandler<T>` |
| **MassTransit** | `MassTransit` | `IPublishEndpoint.Publish`, `ISendEndpoint.Send` | `IConsumer<T>`, `ISaga` + `IAmStartedByMessages<T>` ✧, `MassTransitStateMachine<TState>` via `Event<T>` fields ✧ |
| **Azure Service Bus** | `Azure.Messaging.ServiceBus` | Any `Send`/`Publish`/`Enqueue` call with string topic | `[Topic("…")]`, `[ServiceBusTrigger("…")]` ⊛ |
| **AWS SQS / MassTransit SQS** | `AWSSDK.SQS`, `MassTransit.AmazonSQS` | Any `Send`/`Publish`/`Enqueue` call with string queue | `[Queue("…")]`, `[SqsTrigger("…")]`, `[SqsMessage("…")]` ⊛ |
| **Cortex.Mediator** | `Cortex.Mediator` | `IMediator.SendCommandAsync / SendQueryAsync / PublishAsync` | `ICommandHandler<T>`, `IQueryHandler<T, TResult>`, `INotificationHandler<T>` |
| **ConduitR** | `ConduitR` | `IMediator.Send / Publish` | `IRequestHandler<T>`, `IRequestHandler<T, TResult>`, `INotificationHandler<T>` |
| **Wolverine** | `Wolverine` | `IMessageBus.InvokeAsync / SendAsync / PublishAsync` | Convention-based: any class with a `Handle` / `HandleAsync` / `Consume` / `ConsumeAsync` method accepting the message type; `IWolverineExtension` implementors and `[MiddlewarePolicy]` classes ✦ |
| **NServiceBus** | `NServiceBus` | `IMessageSession.Send`, `IMessageSession.Publish` | `IHandleMessages<T>`, `IHandleTimeouts<T>` |
| **Rebus** | `Rebus` | `IBus.Send`, `IBus.Publish`, `IBus.SendLocal` | `IHandleMessages<T>` |
| **Paramore.Brighter** | `Paramore.Brighter` | `IAmACommandProcessor.Send`, `SendAsync`, `Publish`, `PublishAsync` | `IHandleRequests<T>`, `IHandleRequestsAsync<T>` |
| **FluentValidation** | `FluentValidation` | *(cross-cutting for all above)* | `AbstractValidator<T>`, `IValidator<T>` |
| **Custom CQRS** | *(heuristic)* | `Send*`, `Dispatch*`, `Query*`, `Publish*`, `Execute*` | Any class implementing `I*Handler<T>` or `I*Handler<T, TResult>` |

✦ Shown in the **Pipeline Behaviors** sub-menu of the navigation popup.
✧ Shown in the **Sagas** sub-menu of the navigation popup.
⊛ Shown in the **Cloud Handlers** sub-menu of the navigation popup.

---

## How It Works

HandlerJump is a **JetBrains ReSharper SDK plugin** (95% C# backend, 5% Kotlin boilerplate). It operates entirely inside Rider's existing analysis pipeline — no custom protocol models or Swing UI needed.

```
Dispatch call site              Handler / Consumer / Validator
─────────────────               ──────────────────────────────
await _sender.Send(cmd)         public class CreateOrderHandler
      ▲                                   : IRequestHandler<CreateOrderCommand>
      │  gutter icon ◄──────────────────► │  gutter icon
      │                                   │
      └── [HandlerJump: Navigate to] ─────┘
```

### Navigation Providers

| Provider | Purpose |
| :--- | :--- |
| `InterfaceHandlerProvider` | Interface-based lookup (MediatR, Mediator, MassTransit, Cortex.Mediator, ConduitR) |
| `WolverineConventionProvider` | Convention-based method lookup for Wolverine |
| `FluentValidationProvider` | Finds `AbstractValidator<T>` / `IValidator<T>` for the message type |
| `CustomCqrsFallbackProvider` | Heuristic method-name matching for custom dispatchers |
| `TestClassFinder` | Finds `*Tests` / `*Spec` classes named after the message or its handler |

The `MessageNavigationService` wires all providers together, deduplicates results, sorts production targets ahead of test projects, and caches results by PSI node identity so repeated lookups (daemon inlay hint + context-action `IsAvailable`) are instant. The cache is invalidated on every PSI change via `ChangeManager`, ensuring that adding or removing a handler in another file is reflected in gutter icons without reopening the project.

### Context Actions

| Action | Trigger |
| :--- | :--- |
| `DispatchCallNavigationContextAction` | `Alt+Enter` on a dispatch call expression |
| `HandlerClassNavigationContextAction` | `Alt+Enter` inside a handler/consumer/validator class body |
| `ShowFlowContextAction` | `Alt+Enter` → *"Preview dependency flow for 'X'…"* on a dispatch call |

---

## Settings

Open **Settings / Preferences → Tools → HandlerJump** to configure the plugin. All changes apply immediately — no IDE restart needed.

### Providers

| Setting | Default | Description |
| :--- | :---: | :--- |
| Interface-based handlers (MediatR, Wolverine, MassTransit) | ✅ | Enables `InterfaceHandlerProvider`. Disable to skip interface-based lookup entirely. |
| Wolverine convention-based handlers | ✅ | Enables `WolverineConventionProvider` (finds `Handle` / `Consume` methods). |
| FluentValidation validators | ✅ | Enables `FluentValidationProvider`. Disable to hide validators from the popup. |
| Heuristic fallback (custom naming conventions) | ✅ | Enables `CustomCqrsFallbackProvider` for in-house dispatchers not covered by other providers. |

### Navigation

| Setting | Default | Description |
| :--- | :---: | :--- |
| Show test classes in navigation popup | ✅ | Includes `*Tests` / `*Spec` classes in the **Related Tests** sub-menu. Disable to keep the popup focused on production code. |

### Inlay Hints

| Verbosity | Example |
| :--- | :--- |
| **Full** *(default)* | `// 2 handlers · 1 validator → OrderResult` |
| **Full (no tests)** | `// 1 handler · no tests` |
| **Count only** | `// 3` |
| **Off** | *(no hint shown)* |

In Full verbosity, `· no tests` is appended when `TestClassFinder` finds no `*Tests` / `*Spec` class named after the message type or any of its handlers.

### Custom Dispatch Methods

Additional method names that HandlerJump treats as dispatch calls, alongside the built-in list (`Send`, `Publish`, `InvokeAsync`, …). Enter names separated by semicolons:

```
DispatchCommand;ExecuteQuery;Enqueue
```

### Custom Framework Entries

User-defined framework mappings for in-house CQRS dispatchers not covered by the heuristic fallback. Enter one mapping per line in `DispatchInterface|HandlerInterface|MethodName` format:

```
IMyBus|IMyHandler<>|Handle
ICommandDispatcher|ICommandHandler<>|Execute
```

---

## Installation

### From JetBrains Marketplace

1. Open **Settings / Preferences → Plugins** in JetBrains Rider.
2. Search for **HandlerJump** and click **Install**.
3. Restart Rider if prompted.

### Build from Source

**Prerequisites:**
- .NET 8 SDK
- JDK 17+ (for Gradle / IntelliJ Platform build)
- JetBrains Rider (target IDE version 2026.3)

```bash
# 1. Clone
git clone https://github.com/slukashov/handler-jump.git
cd handler-jump/HandlerJump

# 2. Build the plugin distribution
./gradlew :buildPlugin

# 3. Install the generated .zip via:
#    Settings → Plugins → ⚙️ → Install Plugin from Disk...
#    File: build/distributions/HandlerJump-*.zip
```

---

## Development

### Running in a Sandboxed Rider Instance

Launches a clean Rider instance with HandlerJump pre-installed for manual verification:

```bash
./gradlew :runIde
```

### Building

```bash
# Build C# backend + Kotlin wrapper and package the plugin
./gradlew :buildPlugin
```

### Running Tests

```bash
# All tests via Gradle (runs the C# test suite)
./gradlew :test

# Pure unit tests directly (no JetBrains platform boot required)
dotnet test src/dotnet/ReSharperPlugin.HandlerJump.Tests/ReSharperPlugin.HandlerJump.UnitTests.csproj

# Full JetBrains SDK integration tests (run from Rider IDE for zone activation)
# Open the solution in Rider and run tests from the Test Explorer
```

### Project Structure

```
HandlerJump/
├── src/
│   ├── dotnet/
│   │   ├── ReSharperPlugin.HandlerJump/           # C# plugin backend (ReSharper SDK)
│   │   │   ├── Analysis/                          # MessageNavigationService, SymbolLookupHelper
│   │   │   ├── DeadHandler/                       # Dead-handler warning, gutter mark, suppress fix
│   │   │   ├── Export/                            # Dependency graph: exporter, watcher, context action
│   │   │   ├── Hints/                             # Daemon stage, inlay hints, gutter highlightings
│   │   │   ├── MultipleHandlers/                  # Multiple-handlers gutter warning
│   │   │   ├── Navigation/                        # Context actions (Alt+Enter)
│   │   │   ├── NoHandler/                         # No-handler gutter warning, Create handler quick-fix
│   │   │   └── Providers/                         # Framework-specific navigation providers
│   │   │       └── frameworks.xml                 # Embedded dispatch→handler mapping table
│   │   └── ReSharperPlugin.HandlerJump.Tests/     # NUnit integration tests (JetBrains SDK)
│   │       ├── ReSharperPlugin.HandlerJump.UnitTests.csproj  # Pure unit tests (no platform boot)
│   │       └── test/                              # C# test fixture files
│   └── rider/                                     # Kotlin boilerplate (plugin.xml, icons, Gradle)
└── build/distributions/                           # Packaged plugin .zip (after buildPlugin)
```

### Adding a New Framework

1. Add a `<Framework>` block to `src/dotnet/ReSharperPlugin.HandlerJump/Providers/frameworks.xml` with the assembly name, dispatch interface, method name, and handler CLR names.
2. If the framework uses conventions (like Wolverine) rather than interfaces, implement `IMessageNavigationProvider` and register it in `MessageNavigationService`.
3. Add tests in `ReSharperPlugin.HandlerJump.Tests/` with C# fixture files under `test/`.
4. Verify with `./gradlew :buildPlugin` and `./gradlew :runIde`.

---

## Contributing

Contributions, framework provider requests, and bug reports are welcome. Please open an issue or submit a pull request.

---

## License

This project is licensed under the **MIT License**. See the [LICENSE](./LICENSE) file for details.
