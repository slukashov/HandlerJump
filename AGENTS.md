# AGENTS.md — HandlerJump

Instructions and guardrails for AI coding agents (Claude Code, Codex, Cursor, Gemini CLI) working on **HandlerJump** (CQRS & Message Bus Navigator for JetBrains Rider).

---

## 1. Project Overview & Architecture

- **Goal:** Framework-agnostic JetBrains Rider plugin that adds gutter icons and bidirectional navigation from CQRS/message dispatch calls (`Send`, `Publish`, `InvokeAsync`, etc.) to their handlers, consumers, and FluentValidation validators.
- **Architecture Rule:** **95% C# Backend (ReSharper SDK), 5% Kotlin Frontend (Template Boilerplate).**
  - Rider automatically renders ReSharper backend `IconGutterMarkType` icons and native navigation popups.
  - **Do not** introduce custom `Rd` protocol models or custom Kotlin Swing UI unless explicitly requested.
- **Roadmap:** Follow [`PLAN.md`](./PLAN.md) phase by phase. Never advance to the next phase until the current phase compiles cleanly.

---

## 2. Required Skills, Plugins & MCP Servers

Install and enable these tools before starting substantial work in this repository:

### A. Graphify (Mandatory — Codebase Knowledge Graph)
Use **Graphify** to map and query the repository structure instead of repeatedly grepping raw files.

- **Local CLI Install (recommended):**
  ```bash
  uv tool install graphifyy
  graphify install --project
  ```
- **Hosted Claude Code Plugin (optional alternative):**
  ```bash
  claude plugin marketplace add Graphify-Labs/graphify-claude-plugin
  claude plugin install graphify@graphify
  ```
- **Agent Workflow Rules for Graphify:**
  1. **Query the graph first:** Before running broad `grep`/file scans, check `graphify-out/GRAPH_REPORT.md` or query `graphify-out/graph.json` (via `/graphify` or MCP tools like `query_graph`, `graphify_callers`, `graphify_impact`).
  2. **Check impact before refactoring:** When modifying `IMessageNavigationProvider`, `MessageNavigationService`, or `CqrsGutterMarkType`, run an impact/neighbor check in Graphify to see all affected analyzers and tests.
  3. **Keep the graph fresh:** Re-run `/graphify .` after completing each phase in `PLAN.md` or after adding new provider classes.
  4. **Never commit secrets** into Graphify notes (`remember`), and keep `graphify-out/` git-ignored unless the team explicitly opts to commit `GRAPH_REPORT.md`.

### B. Context7 MCP (Strongly Recommended — Live SDK Docs)
ReSharper SDK, IntelliJ Platform SDK, MediatR, Wolverine, and MassTransit APIs change frequently across versions.
- **Why:** Prevents hallucinated ReSharper PSI APIs (`ElementProblemAnalyzer`, `IconGutterMarkType`, `ISymbolScope`, `IFinder`).
- **Rule:** Always query Context7 (or official JetBrains SDK docs) when unsure about a ReSharper SDK method signature or Gradle IntelliJ Platform plugin DSL property.

### C. JetBrains / Rider MCP (Optional — Live IDE Feedback)
If running alongside an open JetBrains Rider instance, use the JetBrains MCP server to inspect real-time C# compiler diagnostics, symbol hierarchies, and test runner output.

### D. Core Developer Skills & CLI Tools
- **`.NET SDK` (`dotnet`)**: Building/testing the C# backend and `test-solution/`.
- **`Gradle` (`./gradlew`)**: Packaging the plugin (`:buildPlugin`) and launching the sandboxed IDE (`:runIde`).
- **GitHub CLI (`gh`)**: Creating PRs, checking CI runs, and managing releases.
- **TDD / Verification Skill**: Write or update `CSharpHighlightingTestBase` tests alongside every new provider or analyzer.

---

## 3. Build, Run & Test Commands

Always verify changes with these commands before finishing a task:

```bash
# Build C# backend + Kotlin wrapper & package plugin
./gradlew :buildPlugin

# Run automated tests
./gradlew :test

# Launch sandboxed Rider with HandlerJump pre-installed (manual verification)
./gradlew :runIde
```

---

## 4. Coding Standards & ReSharper PSI Guardrails

### C# Backend (`src/dotnet/HandlerJump/`)
- **PSI Safety:**
  - Always check `element.IsValid()` before calling `Navigate(true)` or accessing PSI properties across threads/actions.
  - **Never** cache raw PSI nodes (`ITypeElement`, `IInvocationExpression`, `IClassDeclaration`) across daemon passes. Store lightweight identifiers or re-resolve safely on click.
- **Performance & Interruptibility:**
  - Check `process.InterruptFlag` (or `Interruption.Current.CheckAndThrow()`) inside any symbol-search loop.
  - Gate every framework-specific provider with `IsActiveForProject(IPsiModule module)` so unused frameworks add **zero** analysis overhead.
  - Prefer ReSharper's indexed `ISymbolScope` and `IFinder` over manual syntax-tree walks.
- **Highlighting UX:**
  - Gutter navigation highlightings must be **gutter-only** (`Severity.INFO` without editor squiggly underlines).
  - Always filter out `abstract` classes and interfaces from navigation targets, and sort production projects ahead of `*Tests` projects.
- **Null & Generic Safety:**
  - Guard against open-generic handlers (e.g., `IRequestHandler<T, Unit>`), unresolved types, and incomplete code while the user is mid-keystroke.

### Kotlin Frontend (`src/rider/`)
- Keep `src/rider/` minimal—only `plugin.xml`, plugin icons/resources, and Gradle configuration.

---

## 5. Git & Commit Conventions

- Use **Conventional Commits**: `feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`.
- Keep PRs/commits scoped to a single phase or provider (e.g., `feat(providers): add Wolverine convention handler lookup`).
- Do not commit `build/`, `.gradle/`, `bin/`, `obj/`, or `graphify-out/` artifacts.