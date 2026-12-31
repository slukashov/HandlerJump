# Changelog
All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

## [1.3.0](https://github.com/slukashov/HandlerJump/releases/tag/v1.3.0)

### Added
- **Test-coverage indicator in inlay hints** — in Full verbosity, the inlay hint appended `· no tests` when `TestClassFinder` finds no `*Tests` / `*Spec` class named after the dispatched message type or any of its resolved handlers (e.g. `// 1 handler · no tests`). When at least one matching test class exists the hint is unchanged, so the annotation is purely additive and only appears when coverage is missing.
- **Multiple-handlers gutter warning** — when a non-notification dispatch call (e.g. `ISender.Send`) resolves to more than one `IRequestHandler`, a yellow gutter icon appears on the dispatch line with the tooltip *"X handlers found for 'MessageTypeName' — expected exactly one"*. Fan-out publish calls (`IPublisher.Publish`, `IBus.Publish`, etc.) are intentionally excluded because having multiple notification handlers is correct behaviour.
- **Dead Message warning** — the symmetric counterpart to the existing Dead Handler warning. When a message class or record has at least one handler but zero production dispatch call sites, a yellow gutter icon appears on the type declaration with the tooltip *"'MessageTypeName' is never dispatched in production code"*. `Alt+Enter` on the warning offers a *Suppress* quick-fix that inserts a `// HandlerJump disable DeadMessage` comment above the declaration.
- **"Create validator" quick-fix** — when a dispatch call's message type has handlers but no `AbstractValidator<T>` or `IValidator<T>`, a gutter icon appears with the tooltip *"No validator found for 'MessageTypeName'"*. The icon only appears when FluentValidation is referenced by the project. `Alt+Enter` offers *"Create validator for 'X'"*, which scaffolds a minimal `AbstractValidator<T>` subclass at the bottom of the current file — namespace-aware, matching the existing "Create handler" behaviour.
- **Validator → dispatch site reverse navigation** — `AbstractValidator<T>` and `IValidator<T>` class declarations now receive a gutter icon (navigation arrow). Clicking it opens a bulb menu with *"Go to MessageTypeName"* at the top and a *"Dispatch sites"* sub-menu listing every call site that dispatches the validated message type, mirroring the reverse navigation already available on handler classes.
- **Cascading rename for handlers, validators, and tests** — when the IDE rename refactoring is invoked on a message type (e.g. `CreateOrderCommand → PlaceOrderCommand`), HandlerJump automatically offers to co-rename the matching handler classes, validator classes, and test classes (e.g. `CreateOrderCommandHandler → PlaceOrderCommandHandler`, `CreateOrderCommandValidator → PlaceOrderCommandValidator`). The new names are derived automatically — no manual typing required. The feature hooks into ReSharper's `IDerivedRenamesEvaluator` extension point so the candidates appear as pre-checked items in the standard rename dialog.

### Changed
- **Notification classification in `frameworks.xml`** — all fan-out publish mappings across MediatR, Mediator, MassTransit, Cortex.Mediator, ConduitR, NServiceBus, Rebus, and Paramore.Brighter are now tagged `notification="true"`, which is used to suppress the multiple-handlers warning for those dispatchers.
- **Real-time gutter warning updates** — adding or removing a handler class in a different file now reflects immediately in the gutter without needing to edit the dispatch call file or reopen the project. The `MessageNavigationService` now subscribes to the platform `ChangeManager` to invalidate its navigation cache and request a daemon re-run on every PSI change.

### Fixed
- Deprecated `ToolWindowFactory.isApplicable(Project)` and `isDoNotActivateOnStart()` Kotlin API usages removed. `doNotActivateOnStart="false"` is now declared in `plugin.xml`, and the override is kept with `@Suppress("OVERRIDE_DEPRECATION")` to satisfy the interface contract without compiler warnings.

## [1.2.0](https://github.com/slukashov/HandlerJump/releases/tag/v1.2.0)

### Added
- **Settings page** — a dedicated **Settings → Tools → HandlerJump** page lets you configure every aspect of the plugin without editing config files. Changes apply immediately — no IDE restart required.
  - **Providers** — toggle each navigation provider on or off individually: Interface-based handlers (MediatR / Wolverine / MassTransit), Wolverine convention-based handlers, FluentValidation validators, and the heuristic fallback for custom dispatchers.
  - **Navigation** — show or hide test classes in the navigation popup.
  - **Inlay Hints** — choose hint verbosity: *Full* (`// 2 handlers · 1 validator → OrderResult`), *Count only* (`// 3`), or *Off*.
  - **Custom Dispatch Methods** — supply additional method names (semicolon-separated) that HandlerJump should treat as dispatch calls alongside the built-in set.
  - **Custom Framework Entries** — define entirely custom framework mappings in `DispatchInterface|HandlerInterface|MethodName` format, one per line, for in-house CQRS dispatchers not covered by the heuristic fallback.
- **Cloud-messaging handler navigation** — when Azure Service Bus (`Azure.Messaging.ServiceBus`), AWS SQS (`AWSSDK.SQS`), or MassTransit SQS (`MassTransit.AmazonSQS`) is referenced, `Alt+Enter` on a dispatch call whose first argument is a string topic/queue literal now opens a **Cloud Handlers** sub-menu. It lists all handler classes annotated with `[Topic("…")]`, `[Queue("…")]`, `[ServiceBusTrigger("…")]`, `[SqsTrigger("…")]`, or equivalent attributes that match the dispatched string key. Parameter-level trigger attributes (Azure Functions style) are also matched.

- **Dependency Graph tool window** — a dedicated *HandlerJump* panel (bottom bar) renders the dependency graph as an interactive HTML flow diagram. Each message is shown as a colour-coded horizontal chain: `[Message] → [Pipeline Behaviors…] → [Handlers / Consumers / Sagas]`. Validators are listed in a separate *validates:* row below the chain so the execution order stays accurate. A download icon button in the tool window toolbar opens a dropdown with four options: *Copy Mermaid (.mmd)*, *Copy PlantUML (.puml)*, *Save as .mmd…*, and *Save as .puml…*. The Save dialogs use IntelliJ's native file chooser, correctly themed for the IDE.
- **Alt+Enter preview** — `Alt+Enter` on any dispatch call now includes *"Preview dependency flow for 'X'…"* at the top of the popup. Clicking it opens the tool window and renders only that message's pipeline — no IDE restart or manual export step required.
- **Library behavior filtering** — pipeline behaviors from NuGet packages (assemblies not owned by the solution) are excluded from the preview, keeping the diagram focused on user-written code.
- **MassTransit Saga navigation** — the **Alt+Enter** popup on a `Publish` or `Send` dispatch call now includes a **Sagas** sub-menu, shown between Consumers and Pipeline Behaviors. It surfaces both plain sagas (classes implementing `ISaga` + `IAmStartedByMessages<T>` or `IHandleMessages<T>`) and state machine sagas (`MassTransitStateMachine<TState>` subclasses that declare an `Event<TMessage>` field for the published message type).
- **Pipeline Behaviors in navigation popup** — the **Alt+Enter** popup on a dispatch call now includes a **Pipeline Behaviors** sub-menu, shown between Handlers and Validators, listing all `IPipelineBehavior<TRequest, TResponse>` implementations (MediatR) and Wolverine middleware (`IWolverineExtension` implementors and `[MiddlewarePolicy]`-annotated classes). Open-generic behaviors (e.g. `LoggingBehavior<TRequest, TResponse>`) are matched when the dispatched message type satisfies the type parameter's constraints.
- **Same popup from message class** — the **Alt+Enter** popup on a message type class/record also surfaces pipeline behaviors, giving the same complete picture from the message declaration.
- **No-handler gutter warning** — when a dispatch call is recognised but no handler exists, a yellow warning gutter icon appears with the tooltip *"No handler found for 'MessageTypeName'"*, making the gap explicit instead of silently invisible.
- **"Create handler" quick-fix** — `Alt+Enter` on the warning icon scaffolds the missing handler class at the bottom of the current file, using the correct interface and method signature for the detected framework (MediatR, Mediator, MassTransit, NServiceBus, Rebus, Paramore.Brighter, Wolverine, Cortex.Mediator, ConduitR, or a generic fallback).
- **NServiceBus support** — `IMessageSession.Send` navigates to `IHandleMessages<T>` and `IHandleTimeouts<T>` handlers; `IMessageSession.Publish` navigates to `IHandleMessages<T>` handlers.
- **Rebus support** — `IBus.Send`, `IBus.Publish`, and `IBus.SendLocal` navigate to `Rebus.Handlers.IHandleMessages<T>` handlers.
- **Paramore.Brighter support** — `IAmACommandProcessor.Send`, `SendAsync`, `Publish`, and `PublishAsync` navigate to both `IHandleRequests<T>` and `IHandleRequestsAsync<T>` handlers.

## [1.1.0](https://github.com/slukashov/HandlerJump/releases/tag/v1.1.0)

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

## [1.0.0]()
- Initial version
