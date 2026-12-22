using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Parts;
using JetBrains.Application.Progress;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Resolve;
using JetBrains.ReSharper.Refactorings.Rename;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Rename;

[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class HandlerRenameEvaluator : IDerivedRenamesEvaluator
{
    private readonly MessageNavigationService _navService;

    public HandlerRenameEvaluator(MessageNavigationService navService)
    {
        _navService = navService;
    }

    // When true the rename workflow derives the handler's new name from the new message name:
    // CreateOrderCommand → PlaceOrderCommand implies CreateOrderCommandHandler → PlaceOrderCommandHandler.
    public bool SuggestedElementsHaveDerivedName => true;

    public IEnumerable<IDeclaredElement> CreateFromElement(
        IEnumerable<IDeclaredElement> initialElements,
        DerivedElement derivedElement,
        IProgressIndicator pi)
    {
        if (derivedElement.DeclaredElement is not ITypeElement { Module: { } module } typeElement)
            return [];

        var targets = _navService.FindTargetsForMessageType(typeElement, module);
        return targets
            .Where(target => target.Kind is TargetKind.Handler or TargetKind.Consumer or TargetKind.Validator or TargetKind.Test)
            .Select(target => target.Target)
            // ReSharper disable once RedundantEnumerableCastCall
            .OfType<IDeclaredElement>();
    }

    public IEnumerable<IDeclaredElement> CreateFromReference(
        IReference reference,
        IDeclaredElement declaredElement,
        IProgressIndicator pi)
        => [];
}
