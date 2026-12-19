using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class RebusScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => ["Rebus"];
    public IReadOnlyList<string> AssemblyNames => ["Rebus"];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Handler : IHandleMessages<{messageTypeName}>\n" +
        $"{{\n" +
        $"    public Task Handle({messageTypeName} message)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"}}\n";
}
