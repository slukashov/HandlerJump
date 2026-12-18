using System.Collections.Generic;

namespace ReSharperPlugin.HandlerJump.NoHandler;

sealed class ParamoreBrighterScaffoldStrategy : IHandlerScaffoldStrategy
{
    public IReadOnlyList<string> Markers       => ["Paramore.Brighter"];
    public IReadOnlyList<string> AssemblyNames => ["Paramore.Brighter"];

    public string Build(string messageTypeName) =>
        $"public sealed class {messageTypeName}Handler : IHandleRequestsAsync<{messageTypeName}>\n" +
        $"{{\n" +
        $"    public override async Task HandleAsync({messageTypeName} command,\n" +
        $"        RequestContext context, CancellationToken cancellationToken = default)\n" +
        $"        => throw new NotImplementedException();\n" +
        $"\n" +
        $"    public IHandleRequestsAsync<{messageTypeName}> Successor {{ get; set; }} = null!;\n" +
        $"}}\n";
}
