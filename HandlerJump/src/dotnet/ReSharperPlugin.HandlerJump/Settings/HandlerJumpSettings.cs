using System.Reflection;
using JetBrains.Application.Settings;

namespace ReSharperPlugin.HandlerJump.Settings;

[SettingsKey(typeof(Missing), "HandlerJump plugin settings")]
public sealed class HandlerJumpSettings
{
    [SettingsEntry(true, "Enable interface-based handler lookup (MediatR, Wolverine, MassTransit)")]
    public bool EnableInterfaceProvider { get; set; }

    [SettingsEntry(true, "Enable Wolverine convention-based handler lookup")]
    public bool EnableWolverineConventionProvider { get; set; }

    [SettingsEntry(true, "Enable FluentValidation validator lookup")]
    public bool EnableFluentValidationProvider { get; set; }

    [SettingsEntry(true, "Enable heuristic fallback provider")]
    public bool EnableHeuristicFallbackProvider { get; set; }

    [SettingsEntry(true, "Show test classes in navigation popup")]
    public bool ShowTestClassesInNavigation { get; set; }

    [SettingsEntry(HintVerbosity.Full, "Inlay hint verbosity")]
    public HintVerbosity HintVerbosity { get; set; }

    [SettingsEntry("", "Custom dispatch method names (semicolon-separated, e.g. Send;Dispatch)")]
    public string? CustomDispatchMethods { get; set; }

    [SettingsEntry("", "Custom framework entries (one per line: DispatchInterface|HandlerInterface|MethodName)")]
    public string? CustomFrameworkEntries { get; set; }
}
