using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class NServiceBusScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => ["NServiceBus"];
    public IReadOnlyList<string> AssemblyNames => ["NServiceBus"];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Handler : IHandleMessages<{messageTypeName}>\n" +
        $"{{\n" +
        $"    public Task Handle({messageTypeName} message, IMessageHandlerContext context)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"}}\n";
}
