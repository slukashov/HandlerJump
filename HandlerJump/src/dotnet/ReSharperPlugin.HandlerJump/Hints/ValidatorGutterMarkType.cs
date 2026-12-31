using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Threading;
using JetBrains.Application.UI.Controls.BulbMenu.Anchors;
using JetBrains.Application.UI.Controls.BulbMenu.Items;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Navigation.NavigationExtensions;
using JetBrains.ReSharper.Feature.Services.Resources;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl.DocumentMarkup;
using JetBrains.UI.RichText;
using ReSharperPlugin.HandlerJump.Analysis;

namespace ReSharperPlugin.HandlerJump.Hints;

public sealed class ValidatorGutterMarkType : IconGutterMarkType
{
    private static readonly SubmenuAnchor _dispatchSitesAnchor =
        new(BulbMenuAnchors.PermanentItem, new RichText("Dispatch sites"));

    public ValidatorGutterMarkType()
        : base(CodeInsightsThemedIcons.InsightNavigate.Id) { }

    public override IEnumerable<BulbMenuItem> GetBulbMenuItems(IHighlighter highlighter)
    {
        if (highlighter.UserData is not ValidatorGutterHighlighting hint)
            return [];

        var classDecl = hint.ClassPointer.GetTreeNode();
        if (classDecl?.IsValid() != true)
            return [];

        var solution = hint.Solution;
        var navService = solution.GetComponent<MessageNavigationService>();
        var module = classDecl.GetPsiModule();

        if (!navService.TryGetMessageTypeFromValidator(classDecl, module, out var messageType) || messageType == null)
            return [];

        var items = new List<BulbMenuItem>();
        var locks = solution.GetComponent<IShellLocks>();

        // Navigate to the validated message type.
        var capturedMsg = messageType;
        items.Add(new BulbMenuItem(
            new ExecutableItem(() =>
            {
                locks.ExecuteOrQueueReadLock("HandlerJump.GutterNavigate", () =>
                {
                    if (!capturedMsg.IsValid())
                        return;
                    var decls = capturedMsg.GetDeclarations();
                    if (decls.Count > 0)
                        decls[0].NavigateToNode(activate: true);
                });
            }),
            new RichText($"Go to {capturedMsg.ShortName}"),
            CodeInsightsThemedIcons.InsightNavigate.Id,
            BulbMenuAnchors.PermanentItem));

        // Dispatch sites sub-menu.
        var sites = navService.FindDispatchSites(messageType, solution);
        foreach (var site in sites.Where(s => s.IsValid()))
        {
            var captured = site;
            var label = DispatchSiteLabel(site);
            items.Add(new BulbMenuItem(
                new ExecutableItem(() =>
                {
                    locks.ExecuteOrQueueReadLock("HandlerJump.GutterNavigate", () =>
                    {
                        if (captured.IsValid())
                            captured.NavigateToNode(activate: true);
                    });
                }),
                new RichText(label),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                new InvisibleAnchor(_dispatchSitesAnchor)));
        }

        return items;
    }

    private static string DispatchSiteLabel(IInvocationExpression node)
    {
        var method = node.GetContainingNode<ITypeMemberDeclaration>();
        var file = node.GetSourceFile()?.DisplayName ?? string.Empty;
        return method != null ? $"{method.DeclaredName} ({file})" : file;
    }
}
