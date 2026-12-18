using JetBrains.Application.Parts;
using JetBrains.ProjectModel;
using JetBrains.TextControl.DocumentMarkup;
using JetBrains.TextControl.DocumentMarkup.Adornments;
using ReSharperPlugin.HandlerJump.Analysis;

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
