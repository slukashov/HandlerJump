using System;
using JetBrains.Application.Progress;
using JetBrains.DocumentModel;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.QuickFixes;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl;

namespace ReSharperPlugin.HandlerJump.DeadMessage;

[QuickFix]
public sealed class SuppressDeadMessageFix : QuickFixBase
{
    private readonly DeadMessageHighlighting _highlighting;

    public SuppressDeadMessageFix(DeadMessageHighlighting highlighting)
    {
        _highlighting = highlighting;
    }

    public override string Text => "Suppress: add // HandlerJump disable DeadMessage comment";

    public override bool IsAvailable(JetBrains.Util.IUserDataHolder cache) => _highlighting.IsValid();

    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
    {
        var typeDecl = _highlighting.ClassPointer.GetTreeNode();
        if (typeDecl == null)
            return _ => { };

        var docRange = typeDecl.GetDocumentRange();
        if (!docRange.IsValid())
            return _ => { };

        var startOffset = docRange.StartOffset;

        return textControl =>
        {
            var document = textControl.Document;
            var line = startOffset.ToDocumentCoords().Line;
            var lineStartOffsetInt = document.GetLineStartOffset(line);
            DocumentExtensions.InsertText(document, new DocumentOffset(document, lineStartOffsetInt), "// HandlerJump disable DeadMessage" + Environment.NewLine);
        };
    }
}
