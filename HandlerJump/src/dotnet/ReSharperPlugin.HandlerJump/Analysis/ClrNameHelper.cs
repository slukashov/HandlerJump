namespace ReSharperPlugin.HandlerJump.Analysis;

/// <summary>
/// Pure CLR-name utilities shared between providers and tests.
/// </summary>
internal static class ClrNameHelper
{
    /// <summary>
    /// Returns true when <paramref name="actual"/> and <paramref name="descriptor"/> refer to the
    /// same open-generic type, ignoring arity differences in the backtick suffix
    /// (e.g., <c>MediatR.IRequestHandler`1</c> matches <c>MediatR.IRequestHandler`2</c>).
    /// </summary>
    internal static bool ClrNamesMatch(string actual, string descriptor)
    {
        if (actual == descriptor)
            return true;

        // Strip arity suffix for a loose arity-agnostic match.
        // Using IndexOf + Substring for net472 compatibility (no Contains(char) / range indexers).
        var arityActual = actual.LastIndexOf('`');
        var arityDesc = descriptor.LastIndexOf('`');
        var baseActual = arityActual >= 0 ? actual.Substring(0, arityActual) : actual;
        var baseDesc = arityDesc >= 0 ? descriptor.Substring(0, arityDesc) : descriptor;
        return baseActual == baseDesc;
    }
}
