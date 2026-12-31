using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Parts;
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
public sealed class CustomCqrsFallbackProvider : IMessageNavigationProvider
{
    private readonly HandlerJumpSettingsCache _settings;

    public CustomCqrsFallbackProvider(HandlerJumpSettingsCache settings)
    {
        _settings = settings;
    }

    public bool IsActiveForProject(IPsiModule module) => _settings.EnableHeuristicFallback;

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

        if (!FrameworkDescriptors.HeuristicDispatchMethodNames.Contains(method.ShortName, StringComparer.Ordinal) &&
            !(_settings.GetCustomDispatchMethods() ?? Array.Empty<string>()).Contains(method.ShortName, StringComparer.Ordinal))
            return false;

        var args = invocation.Arguments;
        if (args.Count == 0)
            return false;

        messageType = args[0].Value?.GetExpressionType().ToIType()?.GetTypeElement();
        return messageType != null;
    }

    public IEnumerable<NavigationTarget> FindTargets(ITypeElement messageType, ISymbolScope scope)
    {
        // Enumerate only short names that look like handler interfaces (I*Handler),
        // then use GetPossibleInheritors to find candidate implementors via the inheritor index.
        // The global scope (LibrarySymbolScope.FULL) may not index source-file types in its
        // inheritor cache, so we also query per-module scopes to cover user-defined handlers.
        var extraScopes = messageType.Module.GetPsiServices().Modules.GetModules()
            .Select(m => messageType.Module.GetPsiServices().Symbols
                .GetSymbolScope(m, withReferences: false, caseSensitive: true))
            .ToList();

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var shortName in scope.GetAllShortNames())
        {
            if (!shortName.StartsWith("I", StringComparison.Ordinal) ||
                (shortName.IndexOf("Handler", StringComparison.Ordinal) < 0 &&
                 shortName.IndexOf("Consumer", StringComparison.Ordinal) < 0))
                continue;

            var inheritors = scope.GetPossibleInheritors(shortName).ToList();
            foreach (var extra in extraScopes)
                inheritors.AddRange(extra.GetPossibleInheritors(shortName));

            foreach (var candidate in inheritors)
            {
                if (candidate is not IClass cls || cls.IsAbstract)
                    continue;

                foreach (var superType in cls.GetAllSuperTypes())
                {
                    if (superType.GetTypeElement() is not IInterface typeElem)
                        continue;

                    var ifName = typeElem.ShortName;
                    // Match I*Handler OR I*Consumer (covers MassTransit IConsumer<T>).
                    var isHandlerLike = ifName.StartsWith("I", StringComparison.Ordinal) &&
                                        (ifName.IndexOf("Handler", StringComparison.Ordinal) >= 0 ||
                                         ifName.IndexOf("Consumer", StringComparison.Ordinal) >= 0);
                    if (!isHandlerLike)
                        continue;

                    var subst = superType.GetSubstitution();
                    var domain = subst.Domain;
                    if (domain.Count == 0)
                        continue;

                    var firstArg = subst[domain[0]].GetTypeElement();
                    if (firstArg == null)
                        continue;
                    var typeArgOk = firstArg.Equals(messageType) ||
                                    firstArg.GetClrName().FullName == messageType.GetClrName().FullName;
                    if (!typeArgOk)
                        continue;

                    if (seen.Add(cls.GetClrName().FullName))
                        yield return new NavigationTarget(cls, TargetKind.Handler, SymbolLookupHelper.FormatLabel(cls));
                    break;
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
            if (superType.GetTypeElement() is not IInterface typeElem)
                continue;

            var ifName = typeElem.ShortName;
            if (!ifName.StartsWith("I", StringComparison.Ordinal) ||
                ifName.IndexOf("Handler", StringComparison.Ordinal) < 0)
                continue;

            var subst = superType.GetSubstitution();
            var domain = subst.Domain;
            if (domain.Count == 0)
                continue;

            messageType = subst[domain[0]].GetTypeElement();
            if (messageType != null)
                return true;
        }
        return false;
    }
}
