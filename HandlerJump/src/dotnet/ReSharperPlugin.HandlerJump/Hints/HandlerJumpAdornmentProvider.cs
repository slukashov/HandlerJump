using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Parts;
using JetBrains.Application.Threading;
using JetBrains.Application.UI.Controls.BulbMenu.Items;
using JetBrains.Application.UI.Controls.Utils;
using JetBrains.Application.UI.PopupLayout;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Navigation.NavigationExtensions;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.TextControl.DocumentMarkup;
using JetBrains.TextControl.DocumentMarkup.Adornments;
using JetBrains.UI.RichText;
using JetBrains.Util;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Hints;

[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class HandlerJumpAdornmentProvider : IHighlighterAdornmentProvider
{
    private readonly ISolution _solution;
    private readonly MessageNavigationService _navService;

    public HandlerJumpAdornmentProvider(ISolution solution, MessageNavigationService navService)
    {
        _solution = solution;
        _navService = navService;
    }

    public bool IsValid(IHighlighter highlighter)
        => highlighter.UserData is HandlerJumpInlayHintHighlighting;

    public IAdornmentDataModel? CreateDataModel(IHighlighter highlighter)
    {
        if (highlighter.UserData is not HandlerJumpInlayHintHighlighting hint)
            return null;
        return new HandlerJumpAdornmentDataModel(hint, _solution, _navService);
    }
}

public sealed class HandlerJumpAdornmentDataModel : IAdornmentDataModel
{
    private readonly ITreeNodePointer<IInvocationExpression> _pointer;
    private readonly ISolution _solution;
    private readonly MessageNavigationService _navService;

    public AdornmentData Data { get; }
    public IPresentableItem ContextMenuTitle => null;
    public IEnumerable<BulbMenuItem> ContextMenuItems => EmptyList<BulbMenuItem>.Instance;
    public TextRange? SelectionRange => null;

    public HandlerJumpAdornmentDataModel(
        HandlerJumpInlayHintHighlighting hint,
        ISolution solution,
        MessageNavigationService navService)
    {
        _pointer = hint.InvocationPointer;
        _solution = solution;
        _navService = navService;

        Data = new AdornmentData(
            new RichText(hint.HintText),
            null,
            AdornmentFlags.IsNavigable | AdornmentFlags.IsCtrlNotRequiredForNavigation,
            AdornmentPlacement.DefaultAfterPrevChar,
            PushToHintMode.Always,
            AdornmentKind.Default);
    }

    public void ExecuteNavigation(PopupWindowContextSource popupWindowContextSource)
    {
        _solution.GetComponent<IShellLocks>().ExecuteOrQueueReadLock(
            "HandlerJump.HintNavigate",
            () =>
            {
                var invocation = _pointer.GetTreeNode();
                if (invocation?.IsValid() != true)
                    return;

                var module = invocation.GetPsiModule();
                var targets = _navService.FindTargets(invocation, module);
                if (targets.Count == 0)
                    return;

                // Prefer a handler/consumer; fall back to the first target.
                var best = targets.FirstOrDefault(t =>
                    t.Kind is TargetKind.Handler or TargetKind.Consumer)
                    ?? targets[0];

                var decls = best.Target.GetDeclarations();
                if (decls.Count > 0)
                    decls[0].NavigateToNode(activate: true);
            });
    }
}
