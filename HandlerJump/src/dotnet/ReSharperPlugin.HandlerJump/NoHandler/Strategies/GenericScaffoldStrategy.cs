using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class GenericScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => [];
    public IReadOnlyList<string> AssemblyNames => [];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Handler\n" +
        $"{{\n" +
        $"    public Task Handle({messageTypeName} message, CancellationToken cancellationToken)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"}}\n";
}
