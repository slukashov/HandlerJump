using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Parts;
using JetBrains.Metadata.Reader.Impl;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Caches;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Psi.Util;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Settings;

namespace ReSharperPlugin.HandlerJump.Providers;

[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class FluentValidationProvider : IMessageNavigationProvider
{
    private const string FLUENT_VALIDATION_ASSEMBLY = "FluentValidation";
    private const string ABSTRACT_VALIDATOR_CLR_NAME = "FluentValidation.AbstractValidator`1";
    private const string VALIDATOR_CLR_NAME = "FluentValidation.IValidator`1";

    private readonly HandlerJumpSettingsCache _settings;

    public FluentValidationProvider(HandlerJumpSettingsCache settings)
    {
        _settings = settings;
    }

    public bool IsActiveForProject(IPsiModule module)
    {
        if (!_settings.EnableFluentValidation)
            return false;
        return SymbolLookupHelper.IsAssemblyReferenced(module, FLUENT_VALIDATION_ASSEMBLY);
    }

    // FluentValidation is cross-cutting: does not detect dispatch calls itself.
    // The orchestrator always calls FindTargets on it after a primary provider resolves TMessage.
    public bool TryExtractMessageType(IInvocationExpression invocation, out ITypeElement? messageType)
    {
        messageType = null;
        return false;
    }

    public IEnumerable<NavigationTarget> FindTargets(ITypeElement messageType, ISymbolScope scope)
    {
        var abstractValidator = scope.GetTypeElementByCLRName(new ClrTypeName(ABSTRACT_VALIDATOR_CLR_NAME));
        var iValidator = scope.GetTypeElementByCLRName(new ClrTypeName(VALIDATOR_CLR_NAME));

        var seen = new HashSet<string>(System.StringComparer.Ordinal);

        // Use inheritor index — far faster than GetAllShortNames() scan.
        foreach (var candidate in scope.GetPossibleInheritors("AbstractValidator")
            .Concat(scope.GetPossibleInheritors("IValidator")))
        {
            if (candidate is not IClass cls || cls.IsAbstract)
                continue;

            var isMatch = (abstractValidator != null && SymbolLookupHelper.ImplementsWithFirstTypeArg(cls, abstractValidator, messageType)) ||
                          (iValidator != null && SymbolLookupHelper.ImplementsWithFirstTypeArg(cls, iValidator, messageType));

            if (isMatch && seen.Add(cls.GetClrName().FullName))
                yield return new NavigationTarget(cls, TargetKind.Validator, SymbolLookupHelper.FormatLabel(cls));
        }
    }

    public bool TryExtractMessageFromHandler(IClassDeclaration classDecl, out ITypeElement? messageType)
    {
        messageType = null;
        var cls = classDecl.DeclaredElement;
        if (cls == null)
            return false;

        var scope = SymbolLookupHelper.GetSolutionScope(classDecl.GetPsiModule());
        var abstractValidator = scope.GetTypeElementByCLRName(new ClrTypeName(ABSTRACT_VALIDATOR_CLR_NAME));
        var iValidator = scope.GetTypeElementByCLRName(new ClrTypeName(VALIDATOR_CLR_NAME));

        foreach (var superType in cls.GetAllSuperTypes())
        {
            var typeElem = superType.GetTypeElement();
            if (typeElem == null)
                continue;

            if ((abstractValidator == null || !typeElem.Equals(abstractValidator)) &&
                (iValidator == null || !typeElem.Equals(iValidator)))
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
