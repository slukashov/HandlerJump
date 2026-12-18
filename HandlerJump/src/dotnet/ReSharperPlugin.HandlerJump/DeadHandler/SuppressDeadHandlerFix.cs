using System;
using JetBrains.Application.Progress;
using JetBrains.DocumentModel;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.QuickFixes;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl;

namespace ReSharperPlugin.HandlerJump.DeadHandler;

[QuickFix]
public sealed class SuppressDeadHandlerFix : QuickFixBase
{
    private readonly DeadHandlerHighlighting _highlighting;

    public SuppressDeadHandlerFix(DeadHandlerHighlighting highlighting)
    {
        _highlighting = highlighting;
    }

    public override string Text => "Suppress: add // HandlerJump disable DeadHandler comment";

    public override bool IsAvailable(JetBrains.Util.IUserDataHolder cache) => _highlighting.IsValid();

    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
    {
        var classDecl = _highlighting.ClassPointer.GetTreeNode();
        if (classDecl == null)
            return _ => { };

        var docRange = classDecl.GetDocumentRange();
        if (!docRange.IsValid())
            return _ => { };

        var startOffset = docRange.StartOffset;

        return textControl =>
        {
            var document = textControl.Document;
            var line = document.GetCoordsByOffset(startOffset.Offset).Line;
            var lineStartOffsetInt = document.GetLineStartOffset(line);
            DocumentExtensions.InsertText(document, new DocumentOffset(document, lineStartOffsetInt), "// HandlerJump disable DeadHandler" + Environment.NewLine);
        };
    }
}
