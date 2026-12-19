using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class CortexMediatorScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => ["Cortex.Mediator"];
    public IReadOnlyList<string> AssemblyNames => ["Cortex.Mediator"];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Handler : ICommandHandler<{messageTypeName}>\n" +
        $"{{\n" +
        $"    public Task ExecuteAsync({messageTypeName} command, CancellationToken cancellationToken)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"}}\n";
}
