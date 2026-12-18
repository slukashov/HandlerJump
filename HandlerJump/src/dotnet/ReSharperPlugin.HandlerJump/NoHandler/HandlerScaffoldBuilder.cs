using System;
using System.Collections.Generic;
using System.Linq;

namespace ReSharperPlugin.HandlerJump.NoHandler;

internal static class HandlerScaffoldBuilder
{
    private static readonly IHandlerScaffoldStrategy[] _all =
    [
        new MediatRScaffoldStrategy(),
        new MediatorScaffoldStrategy(),
        new MassTransitScaffoldStrategy(),
        new NServiceBusScaffoldStrategy(),
        new RebusScaffoldStrategy(),
        new ParamoreBrighterScaffoldStrategy(),
        new WolverineScaffoldStrategy(),
        new CortexMediatorScaffoldStrategy(),
    ];

    private static readonly Dictionary<string, IHandlerScaffoldStrategy> _handlerScaffoldStrategies = BuildIndex();
    private static readonly IHandlerScaffoldStrategy _fallback = new GenericScaffoldStrategy();

    private static Dictionary<string, IHandlerScaffoldStrategy> BuildIndex()
    {
        var index = new Dictionary<string, IHandlerScaffoldStrategy>();
        foreach (var strategy in _all)
            foreach (var marker in strategy.Markers)
                index[marker] = strategy;
        return index;
    }

    // Used by unit tests (no PSI dependency).
    internal static string Build(string messageTypeName, string frameworkMarker)
    {
        return _handlerScaffoldStrategies.GetValueOrDefault(frameworkMarker, _fallback).Build(messageTypeName);
    }

    // Used by CreateHandlerQuickFix; predicate keeps this method PSI-free.
    internal static string Build(string messageTypeName, Func<string, bool> isAssemblyReferenced)
    {
        foreach (var strategy in _all)
            if (strategy.AssemblyNames.Any(isAssemblyReferenced))
                return strategy.Build(messageTypeName);
        return _fallback.Build(messageTypeName);
    }
}
