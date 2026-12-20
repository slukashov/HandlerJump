using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

internal interface IHandlerScaffoldStrategy
{
    IReadOnlyList<string> Markers { get; }
    IReadOnlyList<string> AssemblyNames { get; }
    string Build(string messageTypeName);
}
