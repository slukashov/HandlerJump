using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Parts;
using JetBrains.Metadata.Reader.Impl;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Caches;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Psi.Resolve;
using JetBrains.ReSharper.Psi.Util;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Settings;

namespace ReSharperPlugin.HandlerJump.Providers;

[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class WolverineConventionProvider : IMessageNavigationProvider
{
    private static readonly IReadOnlyList<string> _dispatchMethods = new[] { "InvokeAsync", "SendAsync", "PublishAsync" };

    private static readonly IReadOnlyList<string> _handlerMethods = new[] { "Handle", "HandleAsync", "Consume", "ConsumeAsync" };

    private const string WOLVERINE_ASSEMBLY_MARKER = "Wolverine";
    private const string WOLVERINE_HANDLER_ATTRIBUTE = "Wolverine.WolverineHandlerAttribute";
    private const string WOLVERINE_MIDDLEWARE_POLICY_ATTRIBUTE = "Wolverine.MiddlewarePolicyAttribute";
    private const string WOLVERINE_EXTENSION_INTERFACE = "Wolverine.IWolverineExtension";

    // Short name suffixes used to narrow the class scan for [MiddlewarePolicy] attribution.
    private static readonly IReadOnlyList<string> _middlewareNameSuffixes =
        new[] { "Middleware", "Policy", "Behavior", "Interceptor", "Filter" };

    private readonly ConcurrentDictionary<IPsiModule, bool> _activeCache = new();
    private readonly HandlerJumpSettingsCache _settings;

    public WolverineConventionProvider(HandlerJumpSettingsCache settings)
    {
        _settings = settings;
    }

    public bool IsActiveForProject(IPsiModule module)
    {
        if (!_settings.EnableWolverineConvention)
            return false;
        return _activeCache.GetOrAdd(module, psiModule => SymbolLookupHelper.IsAssemblyReferenced(psiModule, WOLVERINE_ASSEMBLY_MARKER));
    }


    public bool TryExtractMessageType(IInvocationExpression invocation, out ITypeElement? messageType)
    {
        messageType = null;

        if (invocation.InvokedExpression is not IReferenceExpression refExpr)
            return false;

        var result = refExpr.Reference.Resolve();
        if (result.ResolveErrorType != ResolveErrorType.OK &&
            result.ResolveErrorType != ResolveErrorType.MULTIPLE_CANDIDATES)
            return false;

        if (result.DeclaredElement is not IMethod method)
            return false;

        if (!_dispatchMethods.Contains(method.ShortName, StringComparer.Ordinal))
            return false;

        // Check the type is IMessageBus (Wolverine.IMessageBus)
        var containingType = method.ContainingType;
        if (containingType == null)
            return false;

        if (!SymbolLookupHelper.TypeOrSuperTypeHasClrName(containingType, "Wolverine.IMessageBus"))
            return false;

        var args = invocation.Arguments;
        if (args.Count == 0)
            return false;

        messageType = args[0].Value?.GetExpressionType().ToIType()?.GetTypeElement();
        return messageType != null;
    }

    public IEnumerable<NavigationTarget> FindTargets(ITypeElement messageType, ISymbolScope scope)
    {
        // Wolverine handlers are identified by naming convention: ends in "Handler" or "Consumer".
        // Filtering short names before lookup avoids touching all other types in the solution.
        foreach (var shortName in scope.GetAllShortNames())
        {
            if (!shortName.EndsWith("Handler", StringComparison.Ordinal) &&
                !shortName.EndsWith("Consumer", StringComparison.Ordinal))
                continue;

            foreach (var element in scope.GetElementsByShortName(shortName))
            {
                if (element is not IClass cls || cls.IsAbstract)
                    continue;

                if (IsWolverineHandler(cls, messageType))
                    yield return new NavigationTarget(cls, TargetKind.Handler,
                        SymbolLookupHelper.FormatLabel(cls));
            }
        }
    }

    public bool TryExtractMessageFromHandler(IClassDeclaration classDecl, out ITypeElement? messageType)
    {
        messageType = null;
        if (classDecl.DeclaredElement == null)
            return false;

        if (!IsWolverineHandlerClass(classDecl.DeclaredElement))
            return false;

        // Find Handle/HandleAsync with a first param that is the message type
        foreach (var method in classDecl.DeclaredElement.Methods)
        {
            if (!_handlerMethods.Contains(method.ShortName, StringComparer.Ordinal))
                continue;

            if (method.IsStatic)
                continue;

            var parameters = method.Parameters;
            if (parameters.Count == 0)
                continue;

            messageType = parameters[0].Type.GetTypeElement();
            if (messageType != null)
                return true;
        }

        return false;
    }

    // Returns Wolverine middleware classes: implementors of IWolverineExtension and
    // classes carrying [MiddlewarePolicy]. These are cross-cutting and are shown for
    // every dispatch call in a Wolverine-enabled project.
    public IEnumerable<NavigationTarget> FindPipelineBehaviors(ISymbolScope scope)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        // IWolverineExtension implementors via the inheritor index.
        var iWolverineExt = scope.GetTypeElementByCLRName(new ClrTypeName(WOLVERINE_EXTENSION_INTERFACE));
        if (iWolverineExt != null)
        {
            foreach (var candidate in scope.GetPossibleInheritors(iWolverineExt.ShortName))
            {
                if (candidate is not IClass cls || cls.IsAbstract)
                    continue;
                if (cls.Module is IProjectPsiModule && seen.Add(cls.GetClrName().FullName))
                    yield return new NavigationTarget(cls, TargetKind.PipelineBehavior, SymbolLookupHelper.FormatLabel(cls));
            }
        }

        // [MiddlewarePolicy]-annotated classes — narrow by naming convention to avoid a
        // full solution scan; classes using this attribute typically end in a recognisable suffix.
        foreach (var shortName in scope.GetAllShortNames())
        {
            if (!_middlewareNameSuffixes.Any(suffix =>
                    shortName.EndsWith(suffix, StringComparison.Ordinal)))
                continue;

            foreach (var elem in scope.GetElementsByShortName(shortName))
            {
                if (elem is not IClass cls || cls.IsAbstract)
                    continue;
                if (cls.Module is not IProjectPsiModule)
                    continue;
                if (!cls.GetAttributeInstances(inherit: false).Any(a =>
                        a.GetAttributeType().GetClrName().FullName == WOLVERINE_MIDDLEWARE_POLICY_ATTRIBUTE))
                    continue;
                if (seen.Add(cls.GetClrName().FullName))
                    yield return new NavigationTarget(cls, TargetKind.PipelineBehavior, SymbolLookupHelper.FormatLabel(cls));
            }
        }
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static bool IsWolverineHandler(IClass cls, ITypeElement messageType)
    {
        if (!IsWolverineHandlerClass(cls))
            return false;

        foreach (var method in cls.Methods)
        {
            if (!_handlerMethods.Contains(method.ShortName, StringComparer.Ordinal))
                continue;

            if (method.IsStatic)
                continue;

            if (method.Parameters.Count == 0)
                continue;

            if (method.Parameters[0].Type.GetTypeElement()?.Equals(messageType) == true)
                return true;
        }

        return false;
    }

    private static bool IsWolverineHandlerClass(IClass cls)
    {
        if (cls.ShortName.EndsWith("Handler", StringComparison.Ordinal) ||
            cls.ShortName.EndsWith("Consumer", StringComparison.Ordinal))
            return true;

        // Check for [WolverineHandler] attribute
        return cls.GetAttributeInstances(inherit: false).Any(instance =>
            instance.GetAttributeType().GetClrName().FullName == WOLVERINE_HANDLER_ATTRIBUTE);
    }
}
