using JetBrains.DocumentModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Pointers;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.NoHandler;

[RegisterHighlighter(
    NoHandlerGutterHighlighting.AttributeId,
    GroupId = "HandlerJump",
    Layer = HighlighterLayer.SYNTAX,
    GutterMarkType = typeof(NoHandlerGutterMarkType),
    EffectType = EffectType.NONE)]
[StaticSeverityHighlighting(
    Severity.WARNING,
    typeof(HighlightingGroupIds.GutterMarks),
    AttributeId = NoHandlerGutterHighlighting.AttributeId,
    OverlapResolve = OverlapResolveKind.NONE,
    ShowToolTipInStatusBar = false)]
public sealed class NoHandlerGutterHighlighting : IHighlighting
{
    public const string AttributeId = "HandlerJump.NoHandler";

    public ITreeNodePointer<IInvocationExpression> InvocationPointer { get; }
    public string MessageTypeName { get; }

    public string ToolTip => $"No handler found for '{MessageTypeName}'";
    public string ErrorStripeToolTip => ToolTip;

    public NoHandlerGutterHighlighting(IInvocationExpression invocation, string messageTypeName)
    {
        InvocationPointer = invocation.CreateTreeElementPointer();
        MessageTypeName = messageTypeName;
    }

    public bool IsValid() => InvocationPointer.GetTreeNode()?.IsValid() == true;

    public DocumentRange CalculateRange()
    {
        var inv = InvocationPointer.GetTreeNode();
        return inv?.IsValid() == true ? inv.GetDocumentRange() : DocumentRange.InvalidRange;
    }
}
