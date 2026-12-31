namespace ReSharperPlugin.HandlerJump.NoValidator;

internal static class ValidatorScaffoldBuilder
{
    internal static string Build(string messageTypeName) =>
        $"public class {messageTypeName}Validator : AbstractValidator<{messageTypeName}>\n" +
        "{\n" +
        $"    public {messageTypeName}Validator()\n" +
        "    {\n" +
        "    }\n" +
        "}\n";
}
