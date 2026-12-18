using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Threading;
using JetBrains.Application.UI.Controls.BulbMenu.Anchors;
using JetBrains.Application.UI.Controls.BulbMenu.Items;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Navigation.NavigationExtensions;
using JetBrains.ReSharper.Feature.Services.Resources;
using JetBrains.ReSharper.Psi;
using JetBrains.TextControl.DocumentMarkup;
using JetBrains.UI.RichText;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Hints;

public sealed class MessageTypeGutterMarkType : IconGutterMarkType
{
    public MessageTypeGutterMarkType()
        : base(CodeInsightsThemedIcons.InsightNavigate.Id) { }

    public override IEnumerable<BulbMenuItem> GetBulbMenuItems(IHighlighter highlighter)
    {
        if (highlighter.UserData is not MessageTypeGutterHighlighting hint)
            return [];

        var typeDecl = hint.ClassPointer.GetTreeNode();
        if (typeDecl?.IsValid() != true)
            return [];

        var solution = hint.Solution;
        var navService = solution.GetComponent<MessageNavigationService>();
        var module = typeDecl.GetPsiModule();
        var typeElement = typeDecl.DeclaredElement as ITypeElement;
        if (typeElement == null)
            return [];

        var targets = navService.FindTargetsForMessageType(typeElement, module);
        if (targets.Count == 0)
            return [];

        var items = new List<BulbMenuItem>();
        var locks = solution.GetComponent<IShellLocks>();

        foreach (var target in targets.Where(t => t.Kind is TargetKind.Handler or TargetKind.Consumer))
        {
            var captured = target.Target;
            items.Add(new BulbMenuItem(
                new ExecutableItem(() =>
                {
                    locks.ExecuteOrQueueReadLock("HandlerJump.GutterNavigate", () =>
                    {
                        if (!captured.IsValid())
                            return;
                        var decls = captured.GetDeclarations();
                        if (decls.Count > 0)
                            decls[0].NavigateToNode(activate: true);
                    });
                }),
                new RichText($"Go to {captured.ShortName}"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                BulbMenuAnchors.PermanentItem));
        }

        foreach (var target in targets.Where(t => t.Kind == TargetKind.Validator))
        {
            var captured = target.Target;
            items.Add(new BulbMenuItem(
                new ExecutableItem(() =>
                {
                    locks.ExecuteOrQueueReadLock("HandlerJump.GutterNavigate", () =>
                    {
                        if (!captured.IsValid())
                            return;
                        var decls = captured.GetDeclarations();
                        if (decls.Count > 0)
                            decls[0].NavigateToNode(activate: true);
                    });
                }),
                new RichText($"Go to {captured.ShortName} (validator)"),
                CodeInsightsThemedIcons.InsightNavigate.Id,
                BulbMenuAnchors.PermanentItem));
        }

        return items;
    }
}
