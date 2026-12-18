using JetBrains.DocumentModel;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Pointers;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.Hints;

[RegisterHighlighter(
    MessageTypeGutterHighlighting.AttributeId,
    GroupId = "HandlerJump",
    Layer = HighlighterLayer.SYNTAX,
    GutterMarkType = typeof(MessageTypeGutterMarkType),
    EffectType = EffectType.NONE)]
[StaticSeverityHighlighting(
    Severity.INFO,
    typeof(HighlightingGroupIds.GutterMarks),
    AttributeId = MessageTypeGutterHighlighting.AttributeId,
    OverlapResolve = OverlapResolveKind.NONE,
    ShowToolTipInStatusBar = false)]
public sealed class MessageTypeGutterHighlighting : IHighlighting
{
    public const string AttributeId = "HandlerJump.MessageTypeGutter";

    // IClassLikeDeclaration covers both class and record declarations.
    public ITreeNodePointer<IClassLikeDeclaration> ClassPointer { get; }
    public ISolution Solution { get; }

    public string ToolTip => "CQRS message type — click to navigate";
    public string ErrorStripeToolTip => string.Empty;

    public MessageTypeGutterHighlighting(IClassLikeDeclaration typeDeclaration, ISolution solution)
    {
        ClassPointer = typeDeclaration.CreateTreeElementPointer();
        Solution = solution;
    }

    public bool IsValid() => ClassPointer.GetTreeNode()?.IsValid() == true;

    public DocumentRange CalculateRange()
    {
        var typeDecl = ClassPointer.GetTreeNode();
        return typeDecl?.NameIdentifier != null
            ? typeDecl.GetDocumentRange()
            : DocumentRange.InvalidRange;
    }
}
