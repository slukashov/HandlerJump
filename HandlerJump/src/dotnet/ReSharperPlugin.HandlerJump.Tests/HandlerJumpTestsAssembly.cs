using System.Threading;
using JetBrains.TestFramework;
using NUnit.Framework;

[assembly: Apartment(ApartmentState.STA)]

namespace ReSharperPlugin.HandlerJump.Tests;

[SetUpFixture]
public class HandlerJumpTestsAssembly : ExtensionTestEnvironmentAssembly<HandlerJumpTestEnvironmentZone>
{
}
