using System;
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
public sealed class UserDefinedFrameworkProvider : IMessageNavigationProvider
{
    private readonly HandlerJumpSettingsCache _settings;

    public UserDefinedFrameworkProvider(HandlerJumpSettingsCache settings)
    {
        _settings = settings;
    }

    public bool IsActiveForProject(IPsiModule module)
        => _settings.GetCustomFrameworkEntries().Count > 0;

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

        var containingType = method.ContainingType;
        if (containingType == null)
            return false;

        var containingClr = containingType.GetClrName().FullName;

        foreach (var (dispatchIface, _, methodName) in _settings.GetCustomFrameworkEntries())
        {
            if (!string.Equals(method.ShortName, methodName, StringComparison.Ordinal))
                continue;

            if (!ClrNameHelper.ClrNamesMatch(containingClr, dispatchIface) &&
                !containingType.GetAllSuperTypes().Any(st =>
                    ClrNameHelper.ClrNamesMatch(st.GetTypeElement()?.GetClrName().FullName ?? "", dispatchIface)))
                continue;

            var args = invocation.Arguments;
            if (args.Count == 0)
                return false;

            messageType = args[0].Value?.GetExpressionType().ToIType()?.GetTypeElement();
            return messageType != null;
        }

        return false;
    }

    public IEnumerable<NavigationTarget> FindTargets(ITypeElement messageType, ISymbolScope scope)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (_, handlerIface, _) in _settings.GetCustomFrameworkEntries())
        {
            if (string.IsNullOrWhiteSpace(handlerIface))
                continue;

            var handlerTypes = scope.GetTypeElementsByCLRName(new ClrTypeName(handlerIface));
            foreach (var handlerType in handlerTypes)
            {
                foreach (var implementor in SymbolLookupHelper.FindImplementors(scope, handlerType, messageType, messageType.Module))
                {
                    if (implementor is not { } || implementor.IsAbstract)
                        continue;

                    var clrName = implementor.GetClrName().FullName;
                    if (seen.Add(clrName))
                        yield return new NavigationTarget(implementor, TargetKind.Handler, SymbolLookupHelper.FormatLabel(implementor));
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

        foreach (var (_, handlerIface, _) in _settings.GetCustomFrameworkEntries())
        {
            if (string.IsNullOrWhiteSpace(handlerIface))
                continue;

            foreach (var superType in cls.GetAllSuperTypes())
            {
                var elem = superType.GetTypeElement();
                if (elem == null)
                    continue;

                if (!ClrNameHelper.ClrNamesMatch(elem.GetClrName().FullName, handlerIface))
                    continue;

                var subst = superType.GetSubstitution();
                if (subst.Domain.Count == 0)
                    continue;

                messageType = subst[subst.Domain[0]].GetTypeElement();
                if (messageType != null)
                    return true;
            }
        }

        return false;
    }
}
