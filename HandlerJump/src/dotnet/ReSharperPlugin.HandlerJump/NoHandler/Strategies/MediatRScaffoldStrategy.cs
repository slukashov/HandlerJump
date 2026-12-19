using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class MediatRScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => ["MediatR", "ConduitR"];
    public IReadOnlyList<string> AssemblyNames => ["MediatR", "ConduitR"];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Handler : IRequestHandler<{messageTypeName}>\n" +
        $"{{\n" +
        $"    public Task Handle({messageTypeName} request, CancellationToken cancellationToken)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"}}\n";
}
