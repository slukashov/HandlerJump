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
    private static readonly SubmenuAnchor TestsSubmenuAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Related Tests"));

    private readonly ICSharpContextActionDataProvider _provider;
    private IReadOnlyList<NavigationTarget>? _targets;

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
        var classDecl = _provider.GetSelectedElement<IClassDeclaration>(true, true);
        if (classDecl?.IsValid() != true)
            return false;

        // Only activate when caret is on the class name identifier — not inside method/field bodies.
        // Without this guard, the action fires on every dispatch call inside a handler class,
        // producing duplicate "Related Tests" entries alongside DispatchCallNavigationContextAction.
        // GetSelectedElement<ICSharpIdentifier>() returns the identifier token the caret sits on.
        // Comparing it to the class name node ensures we only fire when the user is on the class
        // name, not inside method bodies (which would double-fire with DispatchCallContextAction).
        if (_provider.GetSelectedElement<ICSharpIdentifier>() != classDecl.NameIdentifier)
            return false;

        var module = classDecl.GetPsiModule();
        var navService = _provider.Solution.GetComponent<MessageNavigationService>();
        _targets = navService.FindReverseTargets(classDecl, module);
        return _targets.Count > 0;
    }

    public override IEnumerable<IntentionAction> CreateBulbItems()
    {
        if (_targets == null) yield break;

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
                new InvisibleAnchor(TestsSubmenuAnchor));
        }
    }

    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
        => _ => { };

    private sealed class NavAction : IBulbAction
    {
        private readonly ITypeElement _target;

        public NavAction(ITypeElement target) => _target = target;

        public string Text => $"Go to {_target.ShortName}";

        public void Execute(ISolution solution, ITextControl textControl)
        {
            if (!_target.IsValid()) return;
            var decls = _target.GetDeclarations();
            if (decls.Count > 0)
                decls[0].NavigateToNode(activate: true);
        }
    }
}
