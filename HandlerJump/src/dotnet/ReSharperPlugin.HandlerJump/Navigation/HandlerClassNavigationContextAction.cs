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
    Name = "HandlerJump.NavigateToMessage",
    Description = "Navigate to the CQRS message type handled by this class and its related tests.")]
public sealed class HandlerClassNavigationContextAction : ContextActionBase
{
    private static readonly SubmenuAnchor _testsSubmenuAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Related Tests"));

    private static readonly SubmenuAnchor _dispatchSitesAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Dispatch sites"));

    private readonly ICSharpContextActionDataProvider _provider;
    private IReadOnlyList<NavigationTarget>? _targets;
    private ITypeElement? _messageType;
    private List<(IInvocationExpression Node, string Label)>? _dispatchSites;

    public HandlerClassNavigationContextAction(ICSharpContextActionDataProvider provider)
    {
        _provider = provider;
    }

    public override string Text
    {
        get
        {
            var msg = _targets?.FirstOrDefault(t => t.Kind == TargetKind.MessageType);
            return msg != null ? $"Go to {msg.Target.ShortName}" : "Go to message type";
        }
    }

    public override bool IsAvailable(IUserDataHolder cache)
    {
        var classDecl = _provider.GetSelectedElement<IClassDeclaration>();
        if (classDecl?.IsValid() != true)
            return false;

        if (_provider.GetSelectedElement<ICSharpIdentifier>() != classDecl.NameIdentifier)
            return false;

        var module = classDecl.GetPsiModule();
        var navService = _provider.Solution.GetComponent<MessageNavigationService>();
        navService.TryGetMessageTypeFromHandler(classDecl, module, out _messageType);
        _targets = navService.FindReverseTargets(classDecl, module);
        if (_targets.Count == 0)
            return false;

        if (_messageType == null)
            return true;

        var sites = navService.FindDispatchSites(_messageType, _provider.Solution);
        _dispatchSites = sites
            .Where(n => n.IsValid())
            .Select(n => (n, DispatchSiteLabel(n)))
            .ToList();

        return true;
    }

    public override IEnumerable<IntentionAction> CreateBulbItems()
    {
        if (_targets == null || _messageType == null)
            yield break;

        foreach (var target in _targets.Where(t => t.Kind != TargetKind.Test))
        {
            yield return new IntentionAction(
                new NavAction(target.Target),
                new RichText($"Go to {target.Target.ShortName}"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                BulbMenuAnchors.PermanentItem);
        }

        foreach (var test in _targets.Where(t => t.Kind == TargetKind.Test))
        {
            yield return new IntentionAction(
                new NavAction(test.Target),
                new RichText($"Go to {test.Target.ShortName}"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                new InvisibleAnchor(_testsSubmenuAnchor));
        }

        if (_dispatchSites is { Count: > 0 })
        {
            foreach (var (node, label) in _dispatchSites)
            {
                yield return new IntentionAction(
                    new NavToNodeAction(node, label),
                    new RichText(label),
                    CodeInsightsThemedIcons.InsightNavigate.Id,
                    new InvisibleAnchor(_dispatchSitesAnchor));
            }
        }
    }

    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
        => _ => { };

    private static string DispatchSiteLabel(IInvocationExpression node)
    {
        var method = node.GetContainingNode<ITypeMemberDeclaration>();
        var file = node.GetSourceFile()?.DisplayName ?? string.Empty;
        if (method != null)
            return $"{method.DeclaredName} ({file})";
        return file;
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
