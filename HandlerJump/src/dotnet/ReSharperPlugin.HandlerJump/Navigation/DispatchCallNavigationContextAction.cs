using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Progress;
using JetBrains.Application.UI.Controls.BulbMenu.Anchors;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Bulbs;
using JetBrains.ReSharper.Feature.Services.ContextActions;
using JetBrains.ReSharper.Feature.Services.CSharp.ContextActions;
using JetBrains.ReSharper.Feature.Services.Intentions;
using JetBrains.ReSharper.Feature.Services.Navigation.NavigationExtensions;
using JetBrains.ReSharper.Feature.Services.Resources;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.TextControl;
using JetBrains.UI.RichText;
using JetBrains.Util;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Navigation;

[ContextAction(
    GroupType = typeof(CSharpContextActions),
    Name = "HandlerJump.NavigateToHandlers",
    Description = "Navigate to CQRS handlers, consumers, and validators for the message being dispatched.")]
public sealed class DispatchCallNavigationContextAction : ContextActionBase
{
    private static readonly SubmenuAnchor _cloudHandlersSubmenuAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Cloud Handlers"));

    private static readonly SubmenuAnchor _sagasSubmenuAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Sagas"));

    private static readonly SubmenuAnchor _pipelineBehaviorsSubmenuAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Pipeline Behaviors"));

    private static readonly SubmenuAnchor _testsSubmenuAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Related Tests"));

    private readonly ICSharpContextActionDataProvider _provider;
    private IReadOnlyList<NavigationTarget>? _targets;

    public DispatchCallNavigationContextAction(ICSharpContextActionDataProvider provider)
    {
        _provider = provider;
    }

    public override string Text => "Go to handlers / validators";

    public override bool IsAvailable(IUserDataHolder cache)
    {
        var invocation = _provider.GetSelectedElement<IInvocationExpression>();
        if (invocation?.IsValid() != true)
            return false;

        var module = invocation.GetPsiModule();
        var navService = _provider.Solution.GetComponent<MessageNavigationService>();
        if (!navService.IsKnownDispatchCall(invocation, module))
            return false;

        _targets = navService.FindTargets(invocation, module);
        return _targets.Count > 0;
    }

    public override IEnumerable<IntentionAction> CreateBulbItems()
    {
        if (_targets == null)
            yield break;

        foreach (var target in _targets.Where(t => t.Kind == TargetKind.CloudMessageHandler))
        {
            yield return new IntentionAction(
                new NavAction(target),
                new RichText($"Go to {target.Target.ShortName} ({target.Target.Module.DisplayName})"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                new InvisibleAnchor(_cloudHandlersSubmenuAnchor));
        }

        foreach (var target in _targets.Where(t => t.Kind is TargetKind.Handler or TargetKind.Consumer))
        {
            yield return new IntentionAction(
                new NavAction(target),
                new RichText($"Go to {target.Target.ShortName} ({target.Target.Module.DisplayName})"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                BulbMenuAnchors.PermanentItem);
        }

        foreach (var target in _targets.Where(t => t.Kind == TargetKind.Saga))
        {
            yield return new IntentionAction(
                new NavAction(target),
                new RichText($"Go to {target.Target.ShortName} ({target.Target.Module.DisplayName})"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                new InvisibleAnchor(_sagasSubmenuAnchor));
        }

        foreach (var target in _targets.Where(t => t.Kind == TargetKind.PipelineBehavior))
        {
            yield return new IntentionAction(
                new NavAction(target),
                new RichText($"Go to {target.Target.ShortName} ({target.Target.Module.DisplayName})"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                new InvisibleAnchor(_pipelineBehaviorsSubmenuAnchor));
        }

        foreach (var target in _targets.Where(t => t.Kind == TargetKind.Validator))
        {
            yield return new IntentionAction(
                new NavAction(target),
                new RichText($"Go to {target.Target.ShortName} ({target.Target.Module.DisplayName})"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                BulbMenuAnchors.PermanentItem);
        }

        foreach (var test in _targets.Where(t => t.Kind == TargetKind.Test))
        {
            yield return new IntentionAction(
                new NavAction(test),
                new RichText($"Go to {test.Target.ShortName} ({test.Target.Module.DisplayName})"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                new InvisibleAnchor(_testsSubmenuAnchor));
        }
    }

    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
        => _ => { };

    private sealed class NavAction : IBulbAction
    {
        private readonly NavigationTarget _target;

        public NavAction(NavigationTarget target)
        {
            _target = target;
        }

        public string Text => $"Go to {_target.DisplayLabel}";

        public void Execute(ISolution solution, ITextControl textControl)
        {
            if (!_target.Target.IsValid())
                return;
            var decls = _target.Target.GetDeclarations();
            if (decls.Count > 0)
                decls[0].NavigateToNode(activate: true);
        }
    }
}
