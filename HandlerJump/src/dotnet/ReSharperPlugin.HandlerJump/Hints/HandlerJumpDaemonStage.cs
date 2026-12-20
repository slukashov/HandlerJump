using JetBrains.Application.Settings;
using JetBrains.ReSharper.Feature.Services.CSharp.Daemon;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.TextControl.DocumentMarkup.Adornments.IntraTextAdornments;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.Settings;

namespace ReSharperPlugin.HandlerJump.Hints;

[DaemonStage(StagesBefore = new[] { typeof(GlobalFileStructureCollectorStage) })]
public sealed class HandlerJumpDaemonStage : CSharpDaemonStageBase
{
    private readonly MessageNavigationService _navService;
    private readonly HandlerJumpSettingsCache _settings;

    public HandlerJumpDaemonStage(MessageNavigationService navService, HandlerJumpSettingsCache settings)
    {
        _navService = navService;
        _settings = settings;
    }

    protected override IDaemonStageProcess? CreateProcess(
        IDaemonProcess process,
        IContextBoundSettingsStore settings,
        DaemonProcessKind processKind,
        ICSharpFile file)
    {
        if (processKind != DaemonProcessKind.VISIBLE_DOCUMENT)
            return null;

        var hintsEnabled = settings.GetValue<GeneralInlayHintsOptions, bool>(s => s.EnableInlayHints);
        var verbosity = _settings.HintVerbosity;
        return new HandlerJumpDaemonStageProcess(process, file, _navService, hintsEnabled, verbosity);
    }
}
