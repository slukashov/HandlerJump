using JetBrains.Application.BuildScript.Application.Zones;
using JetBrains.Application.UI.Options;
using JetBrains.Application.UI.Options.OptionPages;
using JetBrains.Application.UI.Options.OptionsDialog;
using JetBrains.IDE.UI.Extensions;
using JetBrains.IDE.UI.Options;
using JetBrains.Lifetimes;

namespace ReSharperPlugin.HandlerJump.Settings;

[OptionsPage(PID, "HandlerJump", null, ParentId = ToolsPage.PID)]
[ZoneMarker(typeof(IHandlerJumpZone))]
public sealed class HandlerJumpOptionsPage : BeSimpleOptionsPage
{
    private const string PID = "HandlerJump.OptionsPage";

    public HandlerJumpOptionsPage(Lifetime lifetime, OptionsPageContext context, OptionsSettingsSmartContext settings)
        : base(lifetime, context, settings)
    {
        AddHeader("Providers");
        AddBoolOption((HandlerJumpSettings s) => s.EnableInterfaceProvider,
            "Interface-based handlers (MediatR, Wolverine, MassTransit)");
        AddBoolOption((HandlerJumpSettings s) => s.EnableWolverineConventionProvider,
            "Wolverine convention-based handlers");
        AddBoolOption((HandlerJumpSettings s) => s.EnableFluentValidationProvider,
            "FluentValidation validators");
        AddBoolOption((HandlerJumpSettings s) => s.EnableHeuristicFallbackProvider,
            "Heuristic fallback (custom naming conventions)");

        AddEmptyLine();
        AddHeader("Navigation");
        AddBoolOption((HandlerJumpSettings s) => s.ShowTestClassesInNavigation,
            "Show test classes in navigation popup");

        AddEmptyLine();
        AddHeader("Inlay Hints");
        AddComboOptionFromEnum((HandlerJumpSettings s) => s.HintVerbosity,
            value => value switch
            {
                HintVerbosity.Full => "Full (e.g. // 2 handlers · 1 validator)",
                HintVerbosity.Count => "Count only (e.g. // 3)",
                HintVerbosity.Off => "Off",
                _ => value.ToString()
            });

        AddEmptyLine();
        AddHeader("Custom Dispatch Methods");
        AddStringOption((HandlerJumpSettings s) => s.CustomDispatchMethods,
            "Method names (semicolon-separated):");

        AddEmptyLine();
        AddHeader("Custom Framework Entries");
        AddCommentText("Format: DispatchInterface|HandlerInterface|MethodName — one entry per line");
        var entriesProperty = settings.GetValueProperty(lifetime, (HandlerJumpSettings s) => s.CustomFrameworkEntries);
        AddControl(BeControls.GetTextArea(lifetime, entriesProperty), isStar: true);
    }
}
