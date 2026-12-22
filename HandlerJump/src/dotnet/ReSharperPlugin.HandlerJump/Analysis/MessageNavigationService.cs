using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using JetBrains.Application.changes;
using JetBrains.Application.Parts;
using JetBrains.Lifetimes;
using JetBrains.Metadata.Reader.API;
using JetBrains.Metadata.Reader.Impl;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Files;
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.ReSharper.Psi.Util;
using ReSharperPlugin.HandlerJump.Providers;
using ReSharperPlugin.HandlerJump.Settings;

namespace ReSharperPlugin.HandlerJump.Analysis;

[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class MessageNavigationService
{
    // ConditionalWeakTable keys on PSI node identity. When a file is edited, old nodes
    // are replaced and become unreachable → GC'd automatically.
    // _cacheGeneration is bumped when settings change so stale entries from the same
    // PSI node (file not edited, but settings toggled) are recomputed on next access.
    private readonly ConditionalWeakTable<IInvocationExpression, CacheEntry> _targetsCache = new();
    private int _cacheGeneration;

    private sealed class CacheEntry
    {
        public int Generation;
        public IReadOnlyList<NavigationTarget> Targets = Array.Empty<NavigationTarget>();
    }

    private readonly InterfaceHandlerProvider _interfaceProvider;
    private readonly WolverineConventionProvider _wolverineProvider;
    private readonly FluentValidationProvider _fluentProvider;
    private readonly CustomCqrsFallbackProvider _fallbackProvider;
    private readonly AttributeHandlerProvider _attributeProvider;
    private readonly UserDefinedFrameworkProvider _userDefinedProvider;
    private readonly HandlerJumpSettingsCache _settings;

    public MessageNavigationService(
        Lifetime lifetime,
        ChangeManager changeManager,
        IDaemon daemon,
        InterfaceHandlerProvider interfaceProvider,
        WolverineConventionProvider wolverineProvider,
        FluentValidationProvider fluentProvider,
        CustomCqrsFallbackProvider fallbackProvider,
        AttributeHandlerProvider attributeProvider,
        UserDefinedFrameworkProvider userDefinedProvider,
        HandlerJumpSettingsCache settings)
    {
        _interfaceProvider = interfaceProvider;
        _wolverineProvider = wolverineProvider;
        _fluentProvider = fluentProvider;
        _fallbackProvider = fallbackProvider;
        _attributeProvider = attributeProvider;
        _userDefinedProvider = userDefinedProvider;
        _settings = settings;
        settings.AdviseChanged(lifetime, () => Interlocked.Increment(ref _cacheGeneration));
        // When any file in the solution changes (e.g. a handler class added in another file),
        // bump the cache generation so stale "1 handler" results are recomputed, and ask the
        // daemon to re-run on visible documents so the gutter warning appears without reopening.
        changeManager.Changed.Advise(lifetime, _ =>
        {
            Interlocked.Increment(ref _cacheGeneration);
            daemon.Invalidate("HandlerJump: handler file changed");
        });
    }

    // Returns true when the invocation matches any known dispatch signature.
    // Does NOT require handlers to exist.
    public bool IsKnownDispatchCall(IInvocationExpression invocation, IPsiModule module)
    {
        var allProviders = new IMessageNavigationProvider[]
        {
            _interfaceProvider,
            _wolverineProvider,
            _fallbackProvider,
            _userDefinedProvider
        };
        if (allProviders.Where(provider => provider.IsActiveForProject(module))
            .Any(provider => provider.TryExtractMessageType(invocation, out _)))
            return true;

        // Also check attribute-based cloud dispatch (string-keyed, not type-keyed).
        return _attributeProvider.IsActiveForProject(module) &&
               _attributeProvider.TryExtractDispatchKey(invocation, out _);
    }

    // Returns all navigation targets for a dispatch call invocation.
    // Results are cached by PSI node identity: when a file is edited, the old
    // IInvocationExpression is replaced and the stale entry is GC'd automatically.
    // This makes repeated calls (daemon inlay hint + context action IsAvailable) instant.
    public IReadOnlyList<NavigationTarget> FindTargets(
        IInvocationExpression invocation,
        IPsiModule module)
    {
        var gen = Volatile.Read(ref _cacheGeneration);
        if (_targetsCache.TryGetValue(invocation, out var entry) && entry.Generation == gen)
            return entry.Targets;

        var result = FindTargetsCore(invocation, module);
        // GetOrCreateValue races; last writer wins — both values are equivalent at the same generation.
        var stored = _targetsCache.GetOrCreateValue(invocation);
        stored.Generation = gen;
        stored.Targets = result;
        return result;
    }

    private IReadOnlyList<NavigationTarget> FindTargetsCore(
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

        // User-defined framework provider
        if (messageType == null &&
            _userDefinedProvider.IsActiveForProject(module) &&
            _userDefinedProvider.TryExtractMessageType(invocation, out messageType))
        {
            // messageType was set by user-defined provider
        }

        // Attribute-based cloud dispatch path: string-keyed, runs independently of type-based path.
        if (_attributeProvider.IsActiveForProject(module) &&
            _attributeProvider.TryExtractDispatchKey(invocation, out var dispatchKey) &&
            dispatchKey != null)
        {
            var cloudResults = new List<NavigationTarget>(
                _attributeProvider.FindTargets(dispatchKey, scope));
            if (cloudResults.Count > 0)
                return Deduplicate(cloudResults);
        }

        if (messageType == null)
            return Array.Empty<NavigationTarget>();

        var results = new List<NavigationTarget>();

        // Primary targets from whichever provider matched
        if (_interfaceProvider.IsActiveForProject(module))
            results.AddRange(_interfaceProvider.FindTargets(messageType, scope));

        if (_wolverineProvider.IsActiveForProject(module))
            results.AddRange(_wolverineProvider.FindTargets(messageType, scope));

        if (_userDefinedProvider.IsActiveForProject(module))
            results.AddRange(_userDefinedProvider.FindTargets(messageType, scope));

        // If still empty, try fallback handlers
        if (results.Count == 0 && _fallbackProvider.IsActiveForProject(module))
            results.AddRange(_fallbackProvider.FindTargets(messageType, scope));

        // Cross-cutting: pipeline behaviors and validators always appended.
        if (_wolverineProvider.IsActiveForProject(module))
            results.AddRange(_wolverineProvider.FindPipelineBehaviors(scope));

        if (_fluentProvider.IsActiveForProject(module))
            results.AddRange(_fluentProvider.FindTargets(messageType, scope));

        // Convention-based test class lookup (after handlers/validators are known).
        if (_settings.ShowTestClasses)
            results.AddRange(TestClassFinder.FindTests(messageType, results, scope));

        return Deduplicate(results);
    }

    // Returns all handlers, consumers, pipeline behaviors, validators, and tests for a known message type.
    // Used by MessageTypeNavigationContextAction when the caret is on the message class itself.
    public IReadOnlyList<NavigationTarget> FindTargetsForMessageType(
        ITypeElement messageType,
        IPsiModule module)
    {
        using var _ = CompilationContextCookie.GetOrCreate(UniversalModuleReferenceContext.Instance);
        var scope = SymbolLookupHelper.GetSolutionScope(module);
        var results = new List<NavigationTarget>();

        if (_interfaceProvider.IsActiveForProject(module))
            results.AddRange(_interfaceProvider.FindTargets(messageType, scope));

        if (_wolverineProvider.IsActiveForProject(module))
            results.AddRange(_wolverineProvider.FindTargets(messageType, scope));

        if (_userDefinedProvider.IsActiveForProject(module))
            results.AddRange(_userDefinedProvider.FindTargets(messageType, scope));

        if (results.Count == 0 && _fallbackProvider.IsActiveForProject(module))
            results.AddRange(_fallbackProvider.FindTargets(messageType, scope));

        if (_wolverineProvider.IsActiveForProject(module))
            results.AddRange(_wolverineProvider.FindPipelineBehaviors(scope));

        if (_fluentProvider.IsActiveForProject(module))
            results.AddRange(_fluentProvider.FindTargets(messageType, scope));

        if (_settings.ShowTestClasses)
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

        if (_settings.ShowTestClasses)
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
            _fallbackProvider,
            _userDefinedProvider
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

    public bool IsFluentValidationActive(IPsiModule module) =>
        _fluentProvider.IsActiveForProject(module);

    // Returns true + sets messageType when classDecl is a FluentValidation validator (AbstractValidator<T> / IValidator<T>).
    // Distinct from TryGetMessageTypeFromHandler so callers can tell validators apart from handlers.
    public bool TryGetMessageTypeFromValidator(
        IClassDeclaration classDecl,
        IPsiModule module,
        out ITypeElement? messageType)
    {
        messageType = null;
        if (!_fluentProvider.IsActiveForProject(module))
            return false;
        return _fluentProvider.TryExtractMessageFromHandler(classDecl, out messageType);
    }

    // Returns true when the invocation targets a notification/fan-out dispatch (Publish-style).
    // Returns false for request/command dispatches (Send-style) that must have exactly one handler.
    public bool IsNotificationDispatch(IInvocationExpression invocation, IPsiModule module)
    {
        if (!_interfaceProvider.IsActiveForProject(module))
            return false;
        return _interfaceProvider.TryGetDispatchIsNotification(invocation, out var isNotification) && isNotification;
    }

    // Returns true + sets messageType when a dispatch call invocation maps to a known message type.
    public bool TryExtractMessageType(
        IInvocationExpression invocation,
        IPsiModule module,
        out ITypeElement? messageType)
    {
        messageType = null;
        var primaryProviders = new IMessageNavigationProvider[] { _interfaceProvider, _wolverineProvider };

        foreach (var provider in primaryProviders)
        {
            if (!provider.IsActiveForProject(module))
                continue;
            if (provider.TryExtractMessageType(invocation, out messageType))
                return true;
        }

        if (_fallbackProvider.IsActiveForProject(module) &&
            _fallbackProvider.TryExtractMessageType(invocation, out messageType))
            return true;

        if (_userDefinedProvider.IsActiveForProject(module) &&
            _userDefinedProvider.TryExtractMessageType(invocation, out messageType))
            return true;

        return false;
    }

    // Returns the response type for a dispatch call, if the message carries a typed response
    // (e.g. MediatR IRequestHandler<TRequest, TResponse> → TResponse).
    // Returns IType (not ITypeElement) to preserve generic substitution for display (e.g. IReadOnlyList<OrderDto>).
    public IType? FindResponseType(IInvocationExpression invocation, IPsiModule module)
    {
        using var _ = CompilationContextCookie.GetOrCreate(UniversalModuleReferenceContext.Instance);

        if (!TryExtractMessageType(invocation, module, out var messageType) || messageType == null)
            return null;

        var scope = SymbolLookupHelper.GetSolutionScope(module);

        foreach (var (_, handlers) in FrameworkDescriptors.Mappings)
        {
            foreach (var handlerDesc in handlers)
            {
                if (!handlerDesc.ClrName.EndsWith("`2", StringComparison.Ordinal))
                    continue;

                var handlerInterfaces = scope.GetTypeElementsByCLRName(new ClrTypeName(handlerDesc.ClrName));
                foreach (var handlerInterface in handlerInterfaces)
                {
                    foreach (var handler in SymbolLookupHelper.FindImplementors(scope, handlerInterface, messageType, messageType.Module))
                    {
                        foreach (var superType in handler.GetAllSuperTypes())
                        {
                            var elem = superType.GetTypeElement();
                            if (elem == null)
                                continue;
                            if (!ClrNameHelper.ClrNamesMatch(elem.GetClrName().FullName, handlerDesc.ClrName))
                                continue;

                            var subst = superType.GetSubstitution();
                            if (subst.Domain.Count >= 2)
                                return subst[subst.Domain[1]];
                        }
                    }
                }
            }
        }

        return null;
    }

    // Returns all dispatch site invocations in the solution that dispatch the given message type.
    public IReadOnlyList<IInvocationExpression> FindDispatchSites(
        ITypeElement messageType,
        ISolution solution)
    {
        using var _ = CompilationContextCookie.GetOrCreate(UniversalModuleReferenceContext.Instance);
        var results = new List<IInvocationExpression>();
        var targetClrName = messageType.GetClrName().FullName;

        var psiServices = solution.GetPsiServices();
        // Use the word index to restrict to files that actually contain the message type name.
        // This avoids opening PSI trees for the entire solution (can be 1000s of files).
        var candidateFiles = new HashSet<IPsiSourceFile>(
            psiServices.WordIndex.GetFilesContainingAllSubwords(messageType.ShortName));

        foreach (var project in solution.GetAllProjects())
        {
            foreach (var psiModule in psiServices.Modules.GetPsiModules(project))
            {
                if (!_interfaceProvider.IsActiveForProject(psiModule) &&
                    !_wolverineProvider.IsActiveForProject(psiModule) &&
                    !_fallbackProvider.IsActiveForProject(psiModule))
                    continue;

                foreach (var sourceFile in psiModule.SourceFiles)
                {
                    if (!candidateFiles.Contains(sourceFile))
                        continue;
                    if (sourceFile.GetPrimaryPsiFile() is not ICSharpFile csharpFile)
                        continue;

                    WalkInvocations(csharpFile, invocation =>
                    {
                        var module = invocation.GetPsiModule();
                        if (!TryExtractMessageType(invocation, module, out var extracted))
                            return;
                        if (extracted?.GetClrName().FullName == targetClrName)
                            results.Add(invocation);
                    });
                }
            }
        }

        return results;
    }

    private static void WalkInvocations(ITreeNode node, Action<IInvocationExpression> visitor)
    {
        if (node is IInvocationExpression inv)
            visitor(inv);

        for (var child = node.FirstChild; child != null; child = child.NextSibling)
            WalkInvocations(child, visitor);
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

            // Skip types with no source declarations — they live in referenced assemblies
            // and cannot be navigated to by the user (e.g. library pipeline behaviors).
            if (target.Target.GetDeclarations().Count == 0)
                continue;

            if (seen.Add(target.Target.GetClrName().FullName))
                result.Add(target);
        }

        return result;
    }

    private static bool IsTestProject(ITypeElement type)
        => type.Module.Name?.IndexOf("Test", StringComparison.OrdinalIgnoreCase) >= 0;
}
