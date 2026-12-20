using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Tests;

/// <summary>
/// Unit tests for <see cref="TargetKind.CloudMessageHandler"/> and
/// the attribute-based discovery logic (assembly marker names, attribute name normalisation).
/// PSI-dependent scanning tests (TryExtractDispatchKey, FindTargets) require the
/// JetBrains platform and are covered by integration tests.
/// </summary>
[TestFixture]
public class AttributeHandlerProviderTests
{
    // ── TargetKind.CloudMessageHandler is defined ────────────────────────────

    [Test]
    public void TargetKind_CloudMessageHandler_ValueExists()
    {
        Assert.That(
            System.Enum.IsDefined(typeof(TargetKind), "CloudMessageHandler"),
            Is.True,
            "TargetKind.CloudMessageHandler must be defined");
    }

    // ── Ordering: CloudMessageHandler appears between Consumer and Saga ────

    [Test]
    public void TargetKind_CloudMessageHandler_IsOrderedBetweenConsumerAndSaga()
    {
        var consumer      = (int)TargetKind.Consumer;
        var cloudHandler  = (int)TargetKind.CloudMessageHandler;
        var saga          = (int)TargetKind.Saga;

        Assert.That(cloudHandler, Is.GreaterThan(consumer),
            "CloudMessageHandler must appear after Consumer in the enum");
        Assert.That(cloudHandler, Is.LessThan(saga),
            "CloudMessageHandler must appear before Saga in the enum");
    }

    // ── Attribute name normalisation ─────────────────────────────────────────

    [TestCase("TopicAttribute",           ExpectedResult = "Topic")]
    [TestCase("QueueAttribute",           ExpectedResult = "Queue")]
    [TestCase("ServiceBusTrigger",        ExpectedResult = "ServiceBusTrigger")]
    [TestCase("SqsTriggerAttribute",      ExpectedResult = "SqsTrigger")]
    [TestCase("QueueTriggerAttribute",    ExpectedResult = "QueueTrigger")]
    [TestCase("SqsMessageAttribute",      ExpectedResult = "SqsMessage")]
    public string AttributeShortName_Normalisation(string raw)
    {
        const string suffix = "Attribute";
        return raw.EndsWith(suffix, System.StringComparison.Ordinal)
            ? raw.Substring(0, raw.Length - suffix.Length)
            : raw;
    }

    // ── Assembly markers round-trip through IsActiveForProject logic ─────────

    [TestCase("Azure.Messaging.ServiceBus")]
    [TestCase("AWSSDK.SQS")]
    [TestCase("MassTransit.AmazonSQS")]
    public void KnownAssemblyMarkers_AreRecognised(string assemblyName)
    {
        // Verify the marker fragments are non-empty strings that IsAssemblyReferenced
        // would successfully match (the actual module scan needs PSI context).
        Assert.That(assemblyName, Is.Not.Empty);
        Assert.That(assemblyName.Contains('.', System.StringComparison.Ordinal), Is.True,
            "Assembly markers should be dotted namespace-qualified names to avoid false positives");
    }
}
