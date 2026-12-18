using JetBrains.DocumentModel;
using JetBrains.ReSharper.Daemon;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Feature.Services.Daemon.Attributes;
using JetBrains.ReSharper.Feature.Services.InlayHints;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Pointers;
using JetBrains.ReSharper.Psi.Tree;

namespace ReSharperPlugin.HandlerJump.Hints;

[DaemonAdornmentProvider(typeof(HandlerJumpAdornmentProvider))]
[DaemonTooltipProvider(typeof(InlayHintTooltipProvider))]
[StaticSeverityHighlighting(
    Severity.INFO,
    typeof(HighlightingGroupIds.IntraTextAdornments),
    AttributeId = AnalysisHighlightingAttributeIds.PARAMETER_NAME_HINT,
    OverlapResolve = OverlapResolveKind.NONE,
    ShowToolTipInStatusBar = false)]
public sealed class HandlerJumpInlayHintHighlighting : IInlayHintHighlighting
{
    private readonly DocumentRange _range;

    public string HintText { get; }
    public bool IsNoHandler { get; }

    // Kept alive for click-navigation; checked via IsValid() before use.
    public ITreeNodePointer<IInvocationExpression> InvocationPointer { get; }

    public string ToolTip => null!;
    public string ErrorStripeToolTip => null!;

    public HandlerJumpInlayHintHighlighting(IInvocationExpression invocation, string hintText, bool isNoHandler = false)
    {
        HintText = hintText;
        IsNoHandler = isNoHandler;
        InvocationPointer = invocation.CreateTreeElementPointer();
        _range = InlayHintHighlighterHelper.GetContainingLineEndOffsetNoLineBreak(
            invocation.GetDocumentRange().EndOffset);
    }

    public bool IsValid() => !string.IsNullOrEmpty(HintText);

    public DocumentRange CalculateRange() => _range;
}
