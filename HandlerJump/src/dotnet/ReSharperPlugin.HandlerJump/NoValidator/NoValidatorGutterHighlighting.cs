using JetBrains.DocumentModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Pointers;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.NoValidator;

[RegisterHighlighter(
    NoValidatorGutterHighlighting.AttributeId,
    GroupId = "HandlerJump",
    Layer = HighlighterLayer.SYNTAX,
    GutterMarkType = typeof(NoValidatorGutterMarkType),
    EffectType = EffectType.NONE)]
[StaticSeverityHighlighting(
    Severity.INFO,
    typeof(HighlightingGroupIds.GutterMarks),
    AttributeId = NoValidatorGutterHighlighting.AttributeId,
    OverlapResolve = OverlapResolveKind.NONE,
    ShowToolTipInStatusBar = false)]
public sealed class NoValidatorGutterHighlighting : IHighlighting
{
    public const string AttributeId = "HandlerJump.NoValidator";

    public ITreeNodePointer<IInvocationExpression> InvocationPointer { get; }
    public string MessageTypeName { get; }

    public string ToolTip => $"No validator found for '{MessageTypeName}'";
    public string ErrorStripeToolTip => ToolTip;

    public NoValidatorGutterHighlighting(IInvocationExpression invocation, string messageTypeName)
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
