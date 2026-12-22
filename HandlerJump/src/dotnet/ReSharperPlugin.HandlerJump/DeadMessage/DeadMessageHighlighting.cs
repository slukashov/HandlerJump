using JetBrains.DocumentModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Pointers;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.DeadMessage;

[RegisterHighlighter(
    DeadMessageHighlighting.AttributeId,
    GroupId = "HandlerJump",
    Layer = HighlighterLayer.SYNTAX,
    GutterMarkType = typeof(DeadMessageGutterMarkType),
    EffectType = EffectType.NONE)]
[StaticSeverityHighlighting(
    Severity.WARNING,
    typeof(HighlightingGroupIds.GutterMarks),
    AttributeId = DeadMessageHighlighting.AttributeId,
    OverlapResolve = OverlapResolveKind.NONE,
    ShowToolTipInStatusBar = false)]
public sealed class DeadMessageHighlighting : IHighlighting
{
    public const string AttributeId = "HandlerJump.DeadMessage";

    public ITreeNodePointer<IClassLikeDeclaration> ClassPointer { get; }
    public string MessageTypeName { get; }

    public string ToolTip => $"'{MessageTypeName}' is never dispatched in production code";
    public string ErrorStripeToolTip => ToolTip;

    public DeadMessageHighlighting(IClassLikeDeclaration typeDecl, string messageTypeName)
    {
        ClassPointer = typeDecl.CreateTreeElementPointer();
        MessageTypeName = messageTypeName;
    }

    public bool IsValid() => ClassPointer.GetTreeNode()?.IsValid() == true;

    public DocumentRange CalculateRange()
    {
        var typeDecl = ClassPointer.GetTreeNode();
        return typeDecl?.NameIdentifier != null
            ? typeDecl.NameIdentifier.GetDocumentRange()
            : DocumentRange.InvalidRange;
    }
}
