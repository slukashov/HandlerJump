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

namespace ReSharperPlugin.HandlerJump.Providers;

[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class InterfaceHandlerProvider : IMessageNavigationProvider
{
    private readonly ConcurrentDictionary<IPsiModule, bool> _activeCache = new();

    public bool IsActiveForProject(IPsiModule module)
        => _activeCache.GetOrAdd(module, m =>
            FrameworkDescriptors.Mappings.Any(map =>
                SymbolLookupHelper.IsAssemblyReferenced(m, map.Dispatch.AssemblyMarker)));

    public bool TryExtractMessageType(IInvocationExpression invocation, out ITypeElement? messageType)
    {
        messageType = null;
        if (!TryGetDispatchedMethod(invocation, out var method))
            return false;

        var containingType = method?.ContainingType;
        if (containingType == null)
            return false;

        if (!MatchesAnyFrameworkDispatch(containingType, method?.ShortName))
            return false;

        var args = invocation.Arguments;
        if (args.Count == 0)
            return false;

        var argType = args[0].Value?.GetExpressionType().ToIType();
        messageType = argType?.GetTypeElement();
        return messageType != null;
    }

    public IEnumerable<NavigationTarget> FindTargets(ITypeElement messageType, ISymbolScope scope)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (_, handlers) in FrameworkDescriptors.Mappings)
        {
            foreach (var handlerDesc in handlers)
            {
                // Use GetTypeElementsByCLRName (plural) — in a global scope the same
                // NuGet type can appear from multiple module contexts; we want all of them
                // so that GetPossibleInheritors covers every module's inheritor index.
                var clrName = new ClrTypeName(handlerDesc.ClrName);
                var handlerInterfaces = scope.GetTypeElementsByCLRName(clrName);
                if (handlerInterfaces.Length == 0)
                    continue;

                // Deduplicate interfaces by CLR name (they're the same type, different modules).
                var seenIfaces = new HashSet<string>(StringComparer.Ordinal);
                foreach (var handlerInterface in handlerInterfaces)
                {
                    if (!seenIfaces.Add(handlerInterface.GetClrName().FullName))
                        continue;

                    IEnumerable<IClass> implementors;
                    if (handlerDesc.Kind == TargetKind.Saga)
                    {
                        implementors = handlerDesc.ClrName.Contains("SagaStateMachine", StringComparison.Ordinal)
                            ? SymbolLookupHelper.FindStateMachineSagaImplementors(scope, handlerInterface, messageType, messageType.Module)
                            : SymbolLookupHelper.FindPlainSagaImplementors(scope, handlerInterface, messageType, messageType.Module);
                    }
                    else
                    {
                        var matchOpenGeneric = handlerDesc.Kind == TargetKind.PipelineBehavior;
                        if (matchOpenGeneric)
                        {
                            // Restrict pipeline behavior search to the message type's module and its
                            // direct references. Sibling-module behaviors (e.g. BenefitsValidationBehavior
                            // when looking at a Recruiting event) are type-compatible but are never
                            // DI-registered for unrelated message types, so they would be false positives.
                            // A module-restricted scope naturally excludes them while still including
                            // behaviors from shared/base packages that the message type's project references.
                            var localScope = messageType.Module.GetPsiServices().Symbols
                                .GetSymbolScope(messageType.Module, withReferences: true, caseSensitive: true);
                            implementors = SymbolLookupHelper.FindImplementors(localScope, handlerInterface, messageType, null, matchOpenGenericApplicable: true);
                        }
                        else
                        {
                            implementors = SymbolLookupHelper.FindImplementors(scope, handlerInterface, messageType, messageType.Module, matchOpenGenericApplicable: false);
                        }
                    }

                    foreach (var cls in implementors)
                    {
                        if (!seen.Add(cls.GetClrName().FullName))
                            continue;

                        // Pipeline behaviors from NuGet packages (e.g., MediatR, FluentValidation
                        // built-ins) are framework infrastructure; skip them so only user-owned
                        // behaviors appear in navigation and graphs.
                        if (handlerDesc.Kind == TargetKind.PipelineBehavior && cls.Module is not IProjectPsiModule)
                            continue;

                        yield return new NavigationTarget(cls, handlerDesc.Kind, SymbolLookupHelper.FormatLabel(cls));
                    }
                }
            }
        }
    }

    public bool TryExtractMessageFromHandler(IClassDeclaration classDecl, out ITypeElement? messageType)
    {
        messageType = null;
        var cls = classDecl.DeclaredElement;
        if (cls == null)
            return false;

        foreach (var superType in cls.GetAllSuperTypes())
        {
            var typeElem = superType.GetTypeElement();
            if (typeElem == null)
                continue;

            var clrName = typeElem.GetClrName().FullName;
            foreach (var (_, handlers) in FrameworkDescriptors.Mappings)
            {
                foreach (var handlerDesc in handlers)
                {
                    if (!ClrNameHelper.ClrNamesMatch(clrName, handlerDesc.ClrName))
                        continue;

                    var subst = superType.GetSubstitution();
                    var domain = subst.Domain;
                    if (domain.Count == 0)
                        continue;

                    messageType = subst[domain[0]].GetTypeElement();
                    if (messageType != null)
                        return true;
                }
            }
        }
        return false;
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static bool TryGetDispatchedMethod(IInvocationExpression invocation, out IMethod? method)
    {
        method = null;
        var reference = (invocation.InvokedExpression as IReferenceExpression)?.Reference;
        if (reference == null)
            return false;

        var result = reference.Resolve();
        if (result.ResolveErrorType != ResolveErrorType.OK &&
            result.ResolveErrorType != ResolveErrorType.MULTIPLE_CANDIDATES)
            return false;

        method = result.DeclaredElement as IMethod;
        return method != null;
    }

    private static bool MatchesAnyFrameworkDispatch(ITypeElement? containingType, string? methodName)
    {
        var typesToCheck = new[] { containingType }
            .Concat(containingType?.GetAllSuperTypes()
                .Select(t => t.GetTypeElement())
                .Where(t => t != null) ?? Enumerable.Empty<ITypeElement?>());

        foreach (var type in typesToCheck)
        {
            var clrName = type!.GetClrName().FullName;
            foreach (var (dispatch, _) in FrameworkDescriptors.Mappings)
            {
                if (dispatch.InterfaceName == clrName && dispatch.MethodName == methodName)
                    return true;
            }
        }
        return false;
    }

}
