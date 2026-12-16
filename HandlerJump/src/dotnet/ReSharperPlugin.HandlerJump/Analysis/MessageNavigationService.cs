using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Parts;
using JetBrains.Metadata.Reader.API;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Modules;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Analysis;

[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class MessageNavigationService
{
    private readonly InterfaceHandlerProvider _interfaceProvider;
    private readonly WolverineConventionProvider _wolverineProvider;
    private readonly FluentValidationProvider _fluentProvider;
    private readonly CustomCqrsFallbackProvider _fallbackProvider;

    public MessageNavigationService(
        InterfaceHandlerProvider interfaceProvider,
        WolverineConventionProvider wolverineProvider,
        FluentValidationProvider fluentProvider,
        CustomCqrsFallbackProvider fallbackProvider)
    {
        _interfaceProvider = interfaceProvider;
        _wolverineProvider = wolverineProvider;
        _fluentProvider = fluentProvider;
        _fallbackProvider = fallbackProvider;
    }

    // Returns true when the invocation matches any known dispatch signature.
    // Does NOT require handlers to exist.
    public bool IsKnownDispatchCall(IInvocationExpression invocation, IPsiModule module)
    {
        var allProviders = new IMessageNavigationProvider[]
        {
            _interfaceProvider,
            _wolverineProvider,
            _fallbackProvider
        };
        return allProviders.Where(provider => provider.IsActiveForProject(module))
            .Any(provider => provider.TryExtractMessageType(invocation, out _));
    }

    // Returns all navigation targets for a dispatch call invocation.
    // Wraps the entire lookup in a compilation context so cross-module type
    // resolution (GetTypeElementsByCLRName, GetPossibleInheritors) works
    // regardless of which thread or daemon phase the caller runs on.
    public IReadOnlyList<NavigationTarget> FindTargets(
        IInvocationExpression invocation,
        IPsiModule module)
    {
        using var _ = CompilationContextCookie.GetOrCreate(UniversalModuleReferenceContext.Instance);
        var scope = SymbolLookupHelper.GetSolutionScope(module);
        ITypeElement? messageType = null;

        // Try ordered primary providers
        var primaryProviders = new IMessageNavigationProvider[] { _interfaceProvider, _wolverineProvider };

        foreach (var provider in primaryProviders)
        {
            if (!provider.IsActiveForProject(module))
                continue;

            if (provider.TryExtractMessageType(invocation, out messageType))
                break;
        }

        // Last resort: custom fallback
        if (messageType == null &&
            _fallbackProvider.IsActiveForProject(module) &&
            _fallbackProvider.TryExtractMessageType(invocation, out messageType))
        {
            // messageType was set by fallback
        }

        if (messageType == null)
            return Array.Empty<NavigationTarget>();

        var results = new List<NavigationTarget>();

        // Primary targets from whichever provider matched
        if (_interfaceProvider.IsActiveForProject(module))
            results.AddRange(_interfaceProvider.FindTargets(messageType, scope));

        if (_wolverineProvider.IsActiveForProject(module))
            results.AddRange(_wolverineProvider.FindTargets(messageType, scope));

        // If still empty, try fallback handlers
        if (results.Count == 0 && _fallbackProvider.IsActiveForProject(module))
            results.AddRange(_fallbackProvider.FindTargets(messageType, scope));

        // Cross-cutting: validators always appended
        if (_fluentProvider.IsActiveForProject(module))
            results.AddRange(_fluentProvider.FindTargets(messageType, scope));

        // Convention-based test class lookup (after handlers/validators are known).
        results.AddRange(TestClassFinder.FindTests(messageType, results, scope));

        return Deduplicate(results);
    }

    // Returns all navigation targets for reverse navigation: message type + related tests.
    public IReadOnlyList<NavigationTarget> FindReverseTargets(
        IClassDeclaration classDecl,
        IPsiModule module)
    {
        using var _ = CompilationContextCookie.GetOrCreate(UniversalModuleReferenceContext.Instance);

        if (!TryGetMessageTypeFromHandler(classDecl, module, out var messageType) || messageType == null)
            return Array.Empty<NavigationTarget>();

        var scope = SymbolLookupHelper.GetSolutionScope(module);
        var results = new List<NavigationTarget>
        {
            new(messageType, TargetKind.MessageType, messageType.ShortName)
        };

        // Build a handler list for TestClassFinder so it can generate "{HandlerName}Tests" candidates.
        var handlerElement = classDecl.DeclaredElement;
        var handlerTargets = handlerElement != null
            ? new NavigationTarget[] { new(handlerElement, TargetKind.Handler, handlerElement.ShortName) }
            : Array.Empty<NavigationTarget>();

        results.AddRange(TestClassFinder.FindTests(messageType, handlerTargets, scope));

        return Deduplicate(results);
    }

    // Returns targets for reverse navigation (handler/validator → message).
    public bool TryGetMessageTypeFromHandler(
        IClassDeclaration classDecl,
        IPsiModule module,
        out ITypeElement? messageType)
    {
        messageType = null;
        var providers = new IMessageNavigationProvider[]
        {
            _interfaceProvider,
            _wolverineProvider,
            _fluentProvider,
            _fallbackProvider
        };

        foreach (var provider in providers)
        {
            if (!provider.IsActiveForProject(module))
                continue;

            if (provider.TryExtractMessageFromHandler(classDecl, out messageType))
                return true;
        }

        return false;
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static IReadOnlyList<NavigationTarget> Deduplicate(List<NavigationTarget> targets)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<NavigationTarget>(targets.Count);

        // Sort: non-test projects first, then alphabetical
        var ordered = targets
            .OrderBy(target => IsTestProject(target.Target) ? 1 : 0)
            .ThenBy(target => target.DisplayLabel, StringComparer.OrdinalIgnoreCase);

        foreach (var target in ordered)
        {
            switch (target.Target)
            {
                // Filter out abstract classes and interfaces
                case IClass { IsAbstract: true }:
                case IInterface:
                    continue;
            }

            if (seen.Add(target.Target.GetClrName().FullName))
                result.Add(target);
        }

        return result;
    }

    private static bool IsTestProject(ITypeElement type)
        => type.Module.Name?.IndexOf("Test", StringComparison.OrdinalIgnoreCase) >= 0;
}
