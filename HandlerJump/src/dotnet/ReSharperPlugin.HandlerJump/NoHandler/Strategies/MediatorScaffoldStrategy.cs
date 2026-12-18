using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class MediatorScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => ["Mediator"];
    public IReadOnlyList<string> AssemblyNames => ["Mediator"];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Handler : ICommandHandler<{messageTypeName}>\n" +
        $"{{\n" +
        $"    public ValueTask<Unit> Handle({messageTypeName} command, CancellationToken cancellationToken)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"}}\n";
}
