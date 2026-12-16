using JetBrains.Application.BuildScript.Application.Zones;
using JetBrains.ReSharper.Feature.Services;
using JetBrains.ReSharper.Psi.CSharp;

namespace ReSharperPlugin.HandlerJump;

[ZoneDefinition]
public interface IHandlerJumpZone : IZone,
    IRequire<ICodeEditingZone>,
    IRequire<ILanguageCSharpZone>
{
}
