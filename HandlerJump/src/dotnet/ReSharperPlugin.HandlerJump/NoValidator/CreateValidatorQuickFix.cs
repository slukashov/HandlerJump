using System;
using System.Text;
using JetBrains.Application.Progress;
using JetBrains.DocumentModel;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.QuickFixes;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.TextControl;

namespace ReSharperPlugin.HandlerJump.NoValidator;

[QuickFix]
public sealed class CreateValidatorQuickFix : QuickFixBase
{
    private readonly NoValidatorGutterHighlighting _highlighting;

    public CreateValidatorQuickFix(NoValidatorGutterHighlighting highlighting)
    {
        _highlighting = highlighting;
    }

    public override string Text => $"Create validator for '{_highlighting.MessageTypeName}'";

    public override bool IsAvailable(JetBrains.Util.IUserDataHolder cache) => _highlighting.IsValid();

    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
    {
        var invocation = _highlighting.InvocationPointer.GetTreeNode();
        if (invocation?.IsValid() != true)
            return _ => { };

        var messageTypeName = _highlighting.MessageTypeName;
        var classBody = ValidatorScaffoldBuilder.Build(messageTypeName);

        var nsDecl = invocation.GetContainingNode<ICSharpNamespaceDeclaration>();
        var isFileScoped = nsDecl?.IsFileScoped == true;

        string insertionText;
        if (nsDecl == null || isFileScoped)
        {
            insertionText = Environment.NewLine + classBody;
        }
        else
        {
            var ns = nsDecl.QualifiedName;
            insertionText = string.IsNullOrEmpty(ns)
                ? Environment.NewLine + classBody
                : Environment.NewLine +
                  $"namespace {ns}" + Environment.NewLine +
                  "{" + Environment.NewLine +
                  IndentLines(classBody, "    ") +
                  "}" + Environment.NewLine;
        }

        return textControl =>
        {
            var document = textControl.Document;
            var endOffset = document.GetTextLength();
            document.InsertText(new DocumentOffset(document, endOffset), insertionText);
        };
    }

    private static string IndentLines(string text, string indent)
    {
        var sb = new StringBuilder();
        foreach (var line in text.Split('\n'))
        {
            if (line.TrimEnd().Length > 0)
                sb.Append(indent).Append(line.TrimEnd()).Append('\n');
            else
                sb.Append('\n');
        }
        return sb.ToString();
    }
}
