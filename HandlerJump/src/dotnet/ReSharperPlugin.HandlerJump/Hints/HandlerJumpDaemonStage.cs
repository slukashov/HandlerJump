using JetBrains.Application.Settings;
using JetBrains.ReSharper.Feature.Services.CSharp.Daemon;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.TextControl.DocumentMarkup.Adornments.IntraTextAdornments;
using ReSharperPlugin.HandlerJump.Analysis;

namespace ReSharperPlugin.HandlerJump.Hints;

[DaemonStage(StagesBefore = new[] { typeof(GlobalFileStructureCollectorStage) })]
public sealed class HandlerJumpDaemonStage : CSharpDaemonStageBase
{
    private readonly MessageNavigationService _navService;

    public HandlerJumpDaemonStage(MessageNavigationService navService)
    {
        _navService = navService;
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
        return new HandlerJumpDaemonStageProcess(process, file, _navService, hintsEnabled);
    }
}
