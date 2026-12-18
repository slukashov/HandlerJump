using JetBrains.Application.BuildScript.Application.Zones;
using JetBrains.ReSharper.TestFramework;
using JetBrains.TestFramework.Application.Zones;

namespace ReSharperPlugin.HandlerJump.Tests;

[ZoneDefinition]
public class HandlerJumpTestEnvironmentZone : ITestsEnvZone, IRequire<PsiFeatureTestZone>,
    IRequire<IHandlerJumpZone>
{
}
