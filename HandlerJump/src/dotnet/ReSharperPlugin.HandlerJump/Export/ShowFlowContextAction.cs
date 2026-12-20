using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Progress;
using JetBrains.Application.UI.Controls.BulbMenu.Anchors;
using JetBrains.Metadata.Reader.API;
using JetBrains.Metadata.Reader.Impl;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Bulbs;
using JetBrains.ReSharper.Feature.Services.ContextActions;
using JetBrains.ReSharper.Feature.Services.CSharp.ContextActions;
using JetBrains.ReSharper.Feature.Services.Intentions;
using JetBrains.ReSharper.Feature.Services.Resources;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Resources.Shell;
using JetBrains.TextControl;
using JetBrains.UI.RichText;
using JetBrains.Util;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Export;

/// <summary>
/// Alt+Enter context action that previews the dependency flow for the message
/// dispatched at the caret. Uses the same IBulbAction.Execute() pattern as
/// DispatchCallNavigationContextAction — Execute() fires directly on click
/// without going through ExecutePsiTransaction, which may not be called.
/// </summary>
[ContextAction(
    GroupType = typeof(CSharpContextActions),
    Name = "HandlerJump.PreviewFlow",
    Description = "Preview the dependency graph for the dispatched message",
    Priority = -10)]
public sealed class ShowFlowContextAction : ContextActionBase
{
    private readonly ICSharpContextActionDataProvider _provider;
    private string? _messageName;
    private IInvocationExpression? _invocation;
    private IPsiModule? _module;

    public ShowFlowContextAction(ICSharpContextActionDataProvider provider)
        => _provider = provider;

    // Shown as the action group header; the actual clickable text comes from
    // PreviewFlowAction.Text via the IntentionAction returned by CreateBulbItems().
    public override string Text =>
        _messageName != null ? $"Preview dependency flow for '{_messageName}'..." : "Preview dependency flow...";

    public override bool IsAvailable(IUserDataHolder cache)
    {
        // Always re-check the invocation so the captured message name is fresh.
        // The stale-cache guard (_messageName != null → return true) was removed:
        // with IBulbAction.Execute() the framework never re-calls IsAvailable before
        // Execute(), so the guard is unnecessary and can produce a wrong name when
        // the same instance is reused across Alt+Enter openings.
        var invocation = _provider.GetSelectedElement<IInvocationExpression>(true, true);
        if (invocation?.IsValid() != true)
            return false;

        var module = invocation.GetPsiModule();
        var navService = _provider.Solution.GetComponent<MessageNavigationService>();

        using (CompilationContextCookie.GetOrCreate(UniversalModuleReferenceContext.Instance))
        {
            if (!navService.TryExtractMessageType(invocation, module, out var msgType) || msgType == null)
                return false;
            _messageName = msgType.ShortName;
        }

        _invocation = invocation;
        _module = module;
        return true;
    }

    // Return a custom IBulbAction whose Execute() fires directly when the user clicks
    // the item — no ExecutePsiTransaction involved. This is the same pattern NavAction
    // uses in DispatchCallNavigationContextAction.
    public override IEnumerable<IntentionAction> CreateBulbItems()
    {
        if (_messageName == null || _invocation == null || _module == null)
            yield break;

        yield return new IntentionAction(
            new PreviewFlowAction(_messageName, _invocation, _module),
            new RichText($"Preview dependency flow for '{_messageName}'..."),
            CodeInsightsThemedIcons.InsightNavigate.Id,
            BulbMenuAnchors.PermanentItem);
    }

    // Required by ContextActionBase but never reached — execution goes through
    // PreviewFlowAction.Execute() instead.
    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
        => _ => { };

    private sealed class PreviewFlowAction : IBulbAction
    {
        private readonly string _messageName;
        private readonly IInvocationExpression _invocation;
        private readonly IPsiModule _module;

        public PreviewFlowAction(string messageName, IInvocationExpression invocation, IPsiModule module)
        {
            _messageName = messageName;
            _invocation = invocation;
            _module = module;
        }

        public string Text => $"Preview dependency flow for '{_messageName}'...";

        // Called directly by ReSharper when the user clicks the item.
        // The heavy PSI lookup (inheritor index — fast, O(handlers)) is done here
        // under a brief read lock so the background watcher never needs to call
        // BuildGraph (which walks all files) for single-flow previews.
        public void Execute(ISolution solution, ITextControl textControl)
        {
            IReadOnlyList<GraphEdge> edges;
            try
            {
                using (ReadLockCookie.Create())
                using (CompilationContextCookie.GetOrCreate(UniversalModuleReferenceContext.Instance))
                {
                    if (!_invocation.IsValid())
                    {
                        edges = Array.Empty<GraphEdge>();
                    }
                    else
                    {
                        var navService = solution.GetComponent<MessageNavigationService>();
                        var targets = navService.FindTargets(_invocation, _module);
                        edges = targets
                            .Where(t => t.Kind is not TargetKind.Test and not TargetKind.MessageType)
                            .Select(t => new GraphEdge(_messageName, t.Target.ShortName, t.Kind.ToString()))
                            .ToList();
                    }
                }
            }
            catch
            {
                edges = Array.Empty<GraphEdge>();
            }

            solution.GetComponent<DependencyGraphExportWatcher>().EnqueuePreview(_messageName, edges);
        }
    }
}
