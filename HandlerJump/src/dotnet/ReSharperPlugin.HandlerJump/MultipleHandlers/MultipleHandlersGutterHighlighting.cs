using JetBrains.DocumentModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Pointers;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.MultipleHandlers;

[RegisterHighlighter(
    MultipleHandlersGutterHighlighting.AttributeId,
    GroupId = "HandlerJump",
    Layer = HighlighterLayer.SYNTAX,
    GutterMarkType = typeof(MultipleHandlersGutterMarkType),
    EffectType = EffectType.NONE)]
[StaticSeverityHighlighting(
    Severity.WARNING,
    typeof(HighlightingGroupIds.GutterMarks),
    AttributeId = MultipleHandlersGutterHighlighting.AttributeId,
    OverlapResolve = OverlapResolveKind.NONE,
    ShowToolTipInStatusBar = false)]
public sealed class MultipleHandlersGutterHighlighting : IHighlighting
{
    public const string AttributeId = "HandlerJump.MultipleHandlers";

    public ITreeNodePointer<IInvocationExpression> InvocationPointer { get; }
    public string MessageTypeName { get; }
    public int HandlerCount { get; }

    public string ToolTip => $"{HandlerCount} handlers found for '{MessageTypeName}' — expected exactly one";
    public string ErrorStripeToolTip => ToolTip;

    public MultipleHandlersGutterHighlighting(IInvocationExpression invocation, string messageTypeName, int handlerCount)
    {
        InvocationPointer = invocation.CreateTreeElementPointer();
        MessageTypeName = messageTypeName;
        HandlerCount = handlerCount;
    }

    public bool IsValid() => InvocationPointer.GetTreeNode()?.IsValid() == true;

    public DocumentRange CalculateRange()
    {
        var inv = InvocationPointer.GetTreeNode();
        return inv?.IsValid() == true ? inv.GetDocumentRange() : DocumentRange.InvalidRange;
    }
}
