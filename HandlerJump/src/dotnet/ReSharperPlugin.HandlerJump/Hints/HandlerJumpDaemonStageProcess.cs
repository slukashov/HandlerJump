using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.ReSharper.Daemon.CSharp.Stages;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;
using ReSharperPlugin.HandlerJump.Analysis;
using ReSharperPlugin.HandlerJump.DeadHandler;
using ReSharperPlugin.HandlerJump.DeadMessage;
using ReSharperPlugin.HandlerJump.MultipleHandlers;
using ReSharperPlugin.HandlerJump.NoHandler;
using ReSharperPlugin.HandlerJump.NoValidator;
using ReSharperPlugin.HandlerJump.Providers;
using ReSharperPlugin.HandlerJump.Settings;

namespace ReSharperPlugin.HandlerJump.Hints;

public sealed class HandlerJumpDaemonStageProcess : CSharpDaemonStageProcessBase
{
    private readonly MessageNavigationService _navService;
    private readonly bool _hintsEnabled;
    private readonly HintVerbosity _verbosity;

    public HandlerJumpDaemonStageProcess(
        IDaemonProcess process,
        ICSharpFile file,
        MessageNavigationService navService,
        bool hintsEnabled,
        HintVerbosity verbosity = HintVerbosity.Full)
        : base(process, file)
    {
        _navService = navService;
        _hintsEnabled = hintsEnabled;
        _verbosity = verbosity;
    }

    public override void Execute(Action<DaemonStageResult> committer)
    {
        var consumer = new FilteringHighlightingConsumer(
            DaemonProcess.SourceFile,
            File,
            DaemonProcess.ContextBoundSettingsStore);

        File.ProcessThisAndDescendants(this, consumer);

        committer(new DaemonStageResult(consumer.CollectHighlightings()));
    }

    public override void VisitClassDeclaration(
        IClassDeclaration classDecl,
        IHighlightingConsumer consumer)
    {
        TryAddGutterMark(classDecl, consumer);
        TryAddDeadHandlerWarning(classDecl, consumer);
        TryAddDeadMessageWarning(classDecl, consumer);
        TryAddValidatorGutterMark(classDecl, consumer);
    }

    public override void VisitRecordDeclaration(
        IRecordDeclaration recordDecl,
        IHighlightingConsumer consumer)
    {
        TryAddGutterMark(recordDecl, consumer);
        TryAddDeadMessageWarning(recordDecl, consumer);
    }

    private void TryAddDeadHandlerWarning(IClassDeclaration classDecl, IHighlightingConsumer consumer)
    {
        if (classDecl.NameIdentifier == null)
            return;

        var module = classDecl.GetPsiModule();

        // Skip test projects
        if (module.Name?.IndexOf("Test", StringComparison.OrdinalIgnoreCase) >= 0)
            return;

        if (!_navService.TryGetMessageTypeFromHandler(classDecl, module, out var messageType) || messageType == null)
            return;

        // Check for suppress comment in the lines preceding the class declaration
        if (HasSuppressComment(classDecl))
            return;

        var solution = classDecl.GetSolution();
        var dispatchSites = _navService.FindDispatchSites(messageType, solution);
        var hasProductionDispatch = dispatchSites.Any(site =>
            site.GetPsiModule().Name?.IndexOf("Test", StringComparison.OrdinalIgnoreCase) < 0);
        if (hasProductionDispatch)
            return;

        consumer.AddHighlighting(new DeadHandlerHighlighting(classDecl, messageType.ShortName));
    }

    private static bool HasSuppressComment(IClassDeclaration classDecl)
        => HasSuppressCommentMarker(classDecl, "HandlerJump disable DeadHandler");

    private static bool HasDeadMessageSuppressComment(IClassLikeDeclaration typeDecl)
        => HasSuppressCommentMarker(typeDecl, "HandlerJump disable DeadMessage");

    private static bool HasSuppressCommentMarker(ITreeNode typeDecl, string marker)
    {
        var node = typeDecl.PrevSibling;
        while (node != null)
        {
            if (node is ICommentNode comment &&
                comment.GetText().Contains(marker, StringComparison.Ordinal))
                return true;

            if (node is IWhitespaceNode || (node is ITokenNode && node.GetText() is "\r\n" or "\n" or "\r"))
            {
                node = node.PrevSibling;
                continue;
            }

            break;
        }
        return false;
    }

    private void TryAddDeadMessageWarning(IClassLikeDeclaration typeDecl, IHighlightingConsumer consumer)
    {
        if (typeDecl.NameIdentifier == null)
            return;

        if (typeDecl.DeclaredElement is not { } typeElement)
            return;

        var module = typeDecl.GetPsiModule();

        // Skip test projects.
        if (module.Name?.IndexOf("Test", StringComparison.OrdinalIgnoreCase) >= 0)
            return;

        // Only message types that have at least one handler are relevant.
        var targets = _navService.FindTargetsForMessageType(typeElement, module);
        var hasHandler = targets.Any(target => target.Kind is TargetKind.Handler or TargetKind.Consumer);
        if (!hasHandler)
            return;

        if (HasDeadMessageSuppressComment(typeDecl))
            return;

        var solution = typeDecl.GetSolution();
        var dispatchSites = _navService.FindDispatchSites(typeElement, solution);
        var hasProductionDispatch = dispatchSites.Any(site =>
            site.GetPsiModule().Name?.IndexOf("Test", StringComparison.OrdinalIgnoreCase) < 0);
        if (hasProductionDispatch)
            return;

        consumer.AddHighlighting(new DeadMessageHighlighting(typeDecl, typeElement.ShortName));
    }

    private void TryAddValidatorGutterMark(IClassDeclaration classDecl, IHighlightingConsumer consumer)
    {
        if (classDecl.NameIdentifier == null)
            return;

        var module = classDecl.GetPsiModule();
        if (!_navService.TryGetMessageTypeFromValidator(classDecl, module, out _))
            return;

        var solution = classDecl.GetSolution();
        consumer.AddHighlighting(new ValidatorGutterHighlighting(classDecl, solution));
    }

    private void TryAddGutterMark(IClassLikeDeclaration typeDecl, IHighlightingConsumer consumer)
    {
        if (typeDecl.NameIdentifier == null)
            return;
        if (typeDecl.DeclaredElement is not { } typeElement)
            return;

        var module = typeDecl.GetPsiModule();
        var targets = _navService.FindTargetsForMessageType(typeElement, module);
        if (targets.Count == 0)
            return;

        var solution = typeDecl.GetSolution();
        consumer.AddHighlighting(new MessageTypeGutterHighlighting(typeDecl, solution));
    }

    public override void VisitInvocationExpression(
        IInvocationExpression invocation,
        IHighlightingConsumer consumer)
    {
        var module = invocation.GetPsiModule();

        if (!_navService.IsKnownDispatchCall(invocation, module))
            return;

        var targets = _navService.FindTargets(invocation, module);
        if (targets.Count == 0)
        {
            if (_navService.TryExtractMessageType(invocation, module, out var messageType) && messageType != null)
                consumer.AddHighlighting(new NoHandlerGutterHighlighting(invocation, messageType.ShortName));

            if (_hintsEnabled)
                consumer.AddHighlighting(new HandlerJumpInlayHintHighlighting(invocation, "// no handler", isNoHandler: true));
            return;
        }

        var handlerOnlyCount = targets.Count(target => target.Kind == TargetKind.Handler);
        if (handlerOnlyCount > 1 &&
            !_navService.IsNotificationDispatch(invocation, module) &&
            _navService.TryExtractMessageType(invocation, module, out var multiMsgType) &&
            multiMsgType != null)
        {
            consumer.AddHighlighting(new MultipleHandlersGutterHighlighting(invocation, multiMsgType.ShortName, handlerOnlyCount));
        }

        if (_navService.IsFluentValidationActive(module) &&
            targets.All(target => target.Kind != TargetKind.Validator) &&
            _navService.TryExtractMessageType(invocation, module, out var noValMsgType) &&
            noValMsgType != null)
        {
            consumer.AddHighlighting(new NoValidatorGutterHighlighting(invocation, noValMsgType.ShortName));
        }

        if (!_hintsEnabled || _verbosity == HintVerbosity.Off)
            return;

        string hintText;

        if (_verbosity == HintVerbosity.Count)
        {
            var total = targets.Count(target => target.Kind is not TargetKind.Test);
            if (total == 0)
                return;
            hintText = $"// {total}";
        }
        else
        {
            var handlerCount = targets.Count(target => target.Kind is TargetKind.Handler or TargetKind.Consumer);
            var validatorCount = targets.Count(target => target.Kind == TargetKind.Validator);
            var testCount = targets.Count(target => target.Kind == TargetKind.Test);

            var parts = new List<string>();
            if (handlerCount > 0)
                parts.Add($"{handlerCount} handler{(handlerCount == 1 ? "" : "s")}");
            if (validatorCount > 0)
                parts.Add($"{validatorCount} validator{(validatorCount == 1 ? "" : "s")}");

            // response type from first handler with 2-param response interface
            var responseType = _navService.FindResponseType(invocation, module);
            if (responseType != null)
                if (CSharpLanguage.Instance != null)
                    parts.Add($"→ {responseType.GetPresentableName(CSharpLanguage.Instance)}");

            if (parts.Count == 0)
                return;

            if (testCount == 0)
                parts.Add("no tests");

            hintText = $"// {string.Join(" · ", parts)}";
        }

        consumer.AddHighlighting(new HandlerJumpInlayHintHighlighting(invocation, hintText));
    }
}
