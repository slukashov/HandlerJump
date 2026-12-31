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
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl;
using JetBrains.UI.RichText;
using JetBrains.Util;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Navigation;

[ContextAction(
    GroupType = typeof(CSharpContextActions),
    Name = "HandlerJump.NavigateFromMessageType",
    Description = "Navigate to CQRS handlers and validators for this message type.")]
public sealed class MessageTypeNavigationContextAction : ContextActionBase
{
    private static readonly SubmenuAnchor _testsSubmenuAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Related Tests"));

    private static readonly SubmenuAnchor _dispatchSitesAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Dispatch sites"));

    private readonly ICSharpContextActionDataProvider _provider;
    private IReadOnlyList<NavigationTarget>? _targets;
    private ITypeElement? _messageTypeElement;
    private List<(IInvocationExpression Node, string Label)>? _dispatchSites;

    public MessageTypeNavigationContextAction(ICSharpContextActionDataProvider provider)
    {
        _provider = provider;
    }

    public override string Text => "Go to handlers / validators";

    public override bool IsAvailable(IUserDataHolder cache)
    {
        var classDecl = _provider.GetSelectedElement<IClassDeclaration>();
        if (classDecl?.IsValid() != true)
            return false;

        if (_provider.GetSelectedElement<ICSharpIdentifier>() != classDecl.NameIdentifier)
            return false;

        var declaredElement = classDecl.DeclaredElement;
        if (declaredElement == null)
            return false;

        var module = classDecl.GetPsiModule();
        var navService = _provider.Solution.GetComponent<MessageNavigationService>();
        if (navService.TryGetMessageTypeFromHandler(classDecl, module, out _))
            return false;

        _messageTypeElement = declaredElement;
        _targets = navService.FindTargetsForMessageType(declaredElement, module);
        if (_targets.Count == 0)
            return false;

        var sites = navService.FindDispatchSites(_messageTypeElement, _provider.Solution);
        _dispatchSites = sites
            .Where(expression => expression.IsValid())
            .Select(expression => (n: expression, DispatchSiteLabel(expression)))
            .ToList();

        return true;
    }

    public override IEnumerable<IntentionAction> CreateBulbItems()
    {
        if (_targets == null || _messageTypeElement == null)
            yield break;

        foreach (var target in _targets.Where(target => target.Kind != TargetKind.Test))
        {
            yield return new IntentionAction(
                new NavAction(target.Target),
                new RichText($"Go to {target.DisplayLabel}"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                BulbMenuAnchors.PermanentItem);
        }

        foreach (var test in _targets.Where(target => target.Kind == TargetKind.Test))
        {
            yield return new IntentionAction(
                new NavAction(test.Target),
                new RichText($"Go to {test.Target.ShortName} ({test.Target.Module.DisplayName})"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                new InvisibleAnchor(_testsSubmenuAnchor));
        }

        if (_dispatchSites is not { Count: > 0 })
            yield break;

        foreach (var (node, label) in _dispatchSites)
        {
            yield return new IntentionAction(
                new NavToNodeAction(node, label),
                new RichText(label),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                new InvisibleAnchor(_dispatchSitesAnchor));
        }
    }

    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
        => _ => { };

    private static string DispatchSiteLabel(IInvocationExpression node)
    {
        var method = node.GetContainingNode<ITypeMemberDeclaration>();
        var file = node.GetSourceFile()?.DisplayName ?? string.Empty;
        return method != null ? $"{method.DeclaredName} ({file})" : file;
    }

    private sealed class NavAction : IBulbAction
    {
        private readonly ITypeElement _target;

        public NavAction(ITypeElement target)
        {
            _target = target;
        }

        public string Text => $"Go to {_target.ShortName}";

        public void Execute(ISolution solution, ITextControl textControl)
        {
            if (!_target.IsValid())
                return;
            var decls = _target.GetDeclarations();
            if (decls.Count > 0)
                decls[0].NavigateToNode(activate: true);
        }
    }

    private sealed class NavToNodeAction : IBulbAction
    {
        private readonly IInvocationExpression _node;

        public string Text { get; }

        public NavToNodeAction(IInvocationExpression node, string label)
        {
            _node = node;
            Text = label;
        }

        public void Execute(ISolution solution, ITextControl textControl)
        {
            if (_node.IsValid())
                _node.NavigateToNode(activate: true);
        }
    }
}
