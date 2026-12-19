using System;
using System.Text;
using JetBrains.Application.Progress;
using JetBrains.DocumentModel;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.QuickFixes;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.TextControl;
using ReSharperPlugin.HandlerJump.Analysis;

namespace ReSharperPlugin.HandlerJump.NoHandler;

[QuickFix]
public sealed class CreateHandlerQuickFix : QuickFixBase
{
    private readonly NoHandlerGutterHighlighting _highlighting;

    public CreateHandlerQuickFix(NoHandlerGutterHighlighting highlighting)
    {
        _highlighting = highlighting;
    }

    public override string Text => $"Create handler for '{_highlighting.MessageTypeName}'";

    public override bool IsAvailable(JetBrains.Util.IUserDataHolder cache) => _highlighting.IsValid();

    protected override Action<ITextControl> ExecutePsiTransaction(ISolution solution, IProgressIndicator progress)
    {
        var invocation = _highlighting.InvocationPointer.GetTreeNode();
        if (invocation?.IsValid() != true)
            return _ => { };

        var module = invocation.GetPsiModule();
        var messageTypeName = _highlighting.MessageTypeName;
        var classBody = HandlerScaffoldBuilder.Build(messageTypeName,
            assembly => SymbolLookupHelper.IsAssemblyReferenced(module, assembly));

        // Detect namespace style to decide how to wrap the insertion.
        var nsDecl = invocation.GetContainingNode<ICSharpNamespaceDeclaration>();
        var isFileScoped = nsDecl?.IsFileScoped == true;

        string insertionText;
        if (nsDecl == null || isFileScoped)
        {
            // File-scoped namespace: appended class is automatically in scope.
            // No namespace: global namespace, insert as-is.
            insertionText = Environment.NewLine + classBody;
        }
        else
        {
            // Block-style namespace: wrap in a matching namespace block at the end.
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
