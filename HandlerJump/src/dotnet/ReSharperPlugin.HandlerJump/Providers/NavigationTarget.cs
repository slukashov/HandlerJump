using JetBrains.ReSharper.Psi;

namespace ReSharperPlugin.HandlerJump.Providers;

public sealed class NavigationTarget
{
    public NavigationTarget(ITypeElement target, TargetKind kind, string displayLabel)
    {
        Target = target;
        Kind = kind;
        DisplayLabel = displayLabel;
    }

    public ITypeElement Target { get; }
    public TargetKind Kind { get; }
    public string DisplayLabel { get; }
}
