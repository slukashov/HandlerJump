using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class MassTransitScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => ["MassTransit"];
    public IReadOnlyList<string> AssemblyNames => ["MassTransit"];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Consumer : IConsumer<{messageTypeName}>\n" +
        $"{{\n" +
        $"    public Task Consume(ConsumeContext<{messageTypeName}> context)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"}}\n";
}
