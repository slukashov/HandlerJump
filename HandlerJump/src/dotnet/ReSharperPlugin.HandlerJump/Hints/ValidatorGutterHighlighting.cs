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
    ValidatorGutterHighlighting.AttributeId,
    GroupId = "HandlerJump",
    Layer = HighlighterLayer.SYNTAX,
    GutterMarkType = typeof(ValidatorGutterMarkType),
    EffectType = EffectType.NONE)]
[StaticSeverityHighlighting(
    Severity.INFO,
    typeof(HighlightingGroupIds.GutterMarks),
    AttributeId = ValidatorGutterHighlighting.AttributeId,
    OverlapResolve = OverlapResolveKind.NONE,
    ShowToolTipInStatusBar = false)]
public sealed class ValidatorGutterHighlighting : IHighlighting
{
    public const string AttributeId = "HandlerJump.ValidatorGutter";

    public ITreeNodePointer<IClassDeclaration> ClassPointer { get; }
    public ISolution Solution { get; }

    public string ToolTip => "FluentValidation validator — click to navigate";
    public string ErrorStripeToolTip => string.Empty;

    public ValidatorGutterHighlighting(IClassDeclaration classDecl, ISolution solution)
    {
        ClassPointer = classDecl.CreateTreeElementPointer();
        Solution = solution;
    }

    public bool IsValid() => ClassPointer.GetTreeNode()?.IsValid() == true;

    public DocumentRange CalculateRange()
    {
        var classDecl = ClassPointer.GetTreeNode();
        return classDecl?.NameIdentifier != null
            ? classDecl.GetDocumentRange()
            : DocumentRange.InvalidRange;
    }
}
