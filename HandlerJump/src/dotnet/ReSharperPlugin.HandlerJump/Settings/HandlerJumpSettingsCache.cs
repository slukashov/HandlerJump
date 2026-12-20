using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Parts;
using JetBrains.Application.Settings;
using JetBrains.Lifetimes;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Daemon;

namespace ReSharperPlugin.HandlerJump.Settings;

[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class HandlerJumpSettingsCache
{
    private readonly IContextBoundSettingsStoreLive _store;

    public HandlerJumpSettingsCache(ISettingsStore store, Lifetime lifetime, IDaemon daemon)
    {
        _store = store.BindToContextLive(lifetime, ContextRange.ApplicationWide);
        _store.Changed.Advise(lifetime, _ => daemon.Invalidate("HandlerJump settings changed"));
        _adviseChanged = (lt, handler) => _store.Changed.Advise(lt, _ => handler());
    }

    private readonly Action<Lifetime, Action> _adviseChanged;

    public void AdviseChanged(Lifetime lifetime, Action handler) => _adviseChanged(lifetime, handler);

    public bool EnableInterfaceProvider    => _store.GetValue((HandlerJumpSettings s) => s.EnableInterfaceProvider);
    public bool EnableWolverineConvention  => _store.GetValue((HandlerJumpSettings s) => s.EnableWolverineConventionProvider);
    public bool EnableFluentValidation     => _store.GetValue((HandlerJumpSettings s) => s.EnableFluentValidationProvider);
    public bool EnableHeuristicFallback    => _store.GetValue((HandlerJumpSettings s) => s.EnableHeuristicFallbackProvider);
    public bool ShowTestClasses            => _store.GetValue((HandlerJumpSettings s) => s.ShowTestClassesInNavigation);
    public HintVerbosity HintVerbosity     => _store.GetValue((HandlerJumpSettings s) => s.HintVerbosity);

    public IReadOnlyList<string> GetCustomDispatchMethods()
    {
        var raw = _store.GetValue((HandlerJumpSettings s) => s.CustomDispatchMethods) ?? "";
        return raw.Split(';', ',').Select(part => part.Trim()).Where(trimmed => trimmed.Length > 0).ToList();
    }

    public IReadOnlyList<(string DispatchInterface, string HandlerInterface, string MethodName)> GetCustomFrameworkEntries()
    {
        var raw = _store.GetValue((HandlerJumpSettings s) => s.CustomFrameworkEntries) ?? "";
        var result = new List<(string, string, string)>();
        foreach (var line in raw.Split('\n', '\r'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal))
                continue;
            var parts = trimmed.Split('|');
            if (parts.Length == 3)
                result.Add((parts[0].Trim(), parts[1].Trim(), parts[2].Trim()));
        }
        return result;
    }
}
