using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Bulbs;
using JetBrains.ReSharper.Feature.Services.Navigation.NavigationExtensions;
using JetBrains.ReSharper.Psi;
using JetBrains.TextControl;
using ReSharperPlugin.HandlerJump.Analysis;

namespace ReSharperPlugin.HandlerJump.Navigation;

// Kept for potential future use; dispatch sites are now shown as submenu items
// in HandlerClassNavigationContextAction and MessageTypeNavigationContextAction.
public sealed class FindDispatchSitesAction : IBulbAction
{
    private readonly ITypeElement _messageType;

    public FindDispatchSitesAction(ITypeElement messageType)
    {
        _messageType = messageType;
    }

    public string Text => $"Find dispatch sites for {_messageType.ShortName}";

    public void Execute(ISolution solution, ITextControl textControl)
    {
        if (!_messageType.IsValid())
            return;

        var navService = solution.GetComponent<MessageNavigationService>();
        var sites = navService.FindDispatchSites(_messageType, solution);

        if (sites.Count == 0)
            return;

        var first = sites[0];
        if (first.IsValid())
            first.NavigateToNode(activate: true);
    }
}
