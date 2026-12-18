using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class WolverineScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => ["Wolverine"];
    public IReadOnlyList<string> AssemblyNames => ["Wolverine"];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Handler\n" +
        $"{{\n" +
        $"    public static Task Handle({messageTypeName} message, CancellationToken cancellationToken)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"}}\n";
}
