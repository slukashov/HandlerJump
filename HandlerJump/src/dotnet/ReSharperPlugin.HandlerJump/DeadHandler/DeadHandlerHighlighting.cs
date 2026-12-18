using JetBrains.DocumentModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Pointers;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.DeadHandler;

[RegisterHighlighter(
    DeadHandlerHighlighting.AttributeId,
    GroupId = "HandlerJump",
    Layer = HighlighterLayer.SYNTAX,
    GutterMarkType = typeof(DeadHandlerGutterMarkType),
    EffectType = EffectType.NONE)]
[StaticSeverityHighlighting(
    Severity.WARNING,
    typeof(HighlightingGroupIds.GutterMarks),
    AttributeId = DeadHandlerHighlighting.AttributeId,
    OverlapResolve = OverlapResolveKind.NONE,
    ShowToolTipInStatusBar = false)]
public sealed class DeadHandlerHighlighting : IHighlighting
{
    public const string AttributeId = "HandlerJump.DeadHandler";

    public ITreeNodePointer<IClassDeclaration> ClassPointer { get; }
    public string MessageTypeName { get; }

    public string ToolTip => $"No dispatch call found for '{MessageTypeName}'";
    public string ErrorStripeToolTip => ToolTip;

    public DeadHandlerHighlighting(IClassDeclaration classDecl, string messageTypeName)
    {
        ClassPointer = classDecl.CreateTreeElementPointer();
        MessageTypeName = messageTypeName;
    }

    public bool IsValid() => ClassPointer.GetTreeNode()?.IsValid() == true;

    public DocumentRange CalculateRange()
    {
        var classDecl = ClassPointer.GetTreeNode();
        return classDecl?.NameIdentifier != null
            ? classDecl.NameIdentifier.GetDocumentRange()
            : DocumentRange.InvalidRange;
    }
}
