using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Parts;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Caches;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Psi.Resolve;
using ReSharperPlugin.HandlerJump.Analysis;

namespace ReSharperPlugin.HandlerJump.Providers;

/// <summary>
/// Discovers cloud-messaging handlers annotated with [Topic("...")] or [Queue("...")]
/// (and common framework-specific aliases such as [ServiceBusTrigger], [SqsTrigger]).
/// Activates only when Azure.Messaging.ServiceBus, AWSSDK.SQS, or MassTransit.AmazonSQS
/// is referenced by the project, so non-cloud projects pay zero overhead.
/// </summary>
[SolutionComponent(Instantiation.DemandAnyThreadSafe)]
public sealed class AttributeHandlerProvider
{
    private static readonly string[] AssemblyMarkers =
    {
        "Azure.Messaging.ServiceBus",
        "AWSSDK.SQS",
        "MassTransit.AmazonSQS"
    };

    // Handler class name suffixes used to narrow the solution-wide scan.
    private static readonly string[] HandlerSuffixes =
    {
        "Handler", "Consumer", "Processor", "Worker",
        "Subscriber", "Listener", "Function", "Receiver"
    };

    // Normalized attribute short names (without the "Attribute" suffix) that carry a topic/queue value.
    private static readonly HashSet<string> TopicOrQueueAttributeNames = new(StringComparer.Ordinal)
    {
        "Topic",
        "Queue",
        "ServiceBusTrigger",
        "ServiceBusConsumer",
        "SqsTrigger",
        "SqsMessage",
        "QueueTrigger"
    };

    // Dispatch method names whose first string argument is treated as the topic/queue key.
    private static readonly HashSet<string> DispatchMethodNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Send", "SendAsync",
        "Publish", "PublishAsync",
        "Enqueue", "EnqueueAsync",
        "SendMessage", "SendMessageAsync",
        "QueueMessage", "QueueMessageAsync",
        "Dispatch", "DispatchAsync"
    };

    private readonly ConcurrentDictionary<IPsiModule, bool> _activeCache = new();

    public bool IsActiveForProject(IPsiModule module)
        => _activeCache.GetOrAdd(module, m =>
            AssemblyMarkers.Any(marker => SymbolLookupHelper.IsAssemblyReferenced(m, marker)));

    // Extracts the topic/queue string key from a dispatch call invocation.
    // Accepts string literals and nameof() expressions (PSI folds both to a constant string value).
    public bool TryExtractDispatchKey(IInvocationExpression invocation, out string? key)
    {
        key = null;

        if (invocation.InvokedExpression is not IReferenceExpression refExpr)
            return false;

        var resolved = refExpr.Reference.Resolve();
        if (resolved.ResolveErrorType != ResolveErrorType.OK &&
            resolved.ResolveErrorType != ResolveErrorType.MULTIPLE_CANDIDATES)
            return false;

        if (resolved.DeclaredElement is not IMethod method)
            return false;

        if (!DispatchMethodNames.Contains(method.ShortName))
            return false;

        // Look for a non-empty string-constant argument (any position).
        // Using 'is { } expr' guards against null before accessing the ConstantValue struct.
        foreach (var arg in invocation.Arguments)
        {
            if (arg.Value is { } expr && expr.ConstantValue.Value is string strValue && strValue.Length > 0)
            {
                key = strValue;
                return true;
            }
        }

        return false;
    }

    // Finds all non-abstract classes in the solution-wide scope that handle the given key.
    // Checks class-level attributes, method-level attributes, and method parameter attributes
    // (the last pattern is used by Azure Functions trigger-style bindings).
    public IEnumerable<NavigationTarget> FindTargets(string key, ISymbolScope scope)
    {
        foreach (var shortName in scope.GetAllShortNames())
        {
            if (!HandlerSuffixes.Any(suffix => shortName.EndsWith(suffix, StringComparison.Ordinal)))
                continue;

            foreach (var element in scope.GetElementsByShortName(shortName))
            {
                if (element is not IClass cls || cls.IsAbstract)
                    continue;

                if (IsCloudMessageHandlerForKey(cls, key))
                    yield return new NavigationTarget(cls, TargetKind.CloudMessageHandler,
                        SymbolLookupHelper.FormatLabel(cls));
            }
        }
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static bool IsCloudMessageHandlerForKey(IClass cls, string key)
    {
        if (HasMatchingAttribute(cls, key))
            return true;

        foreach (var member in cls.GetMembers())
        {
            if (member is not IMethod method)
                continue;

            if (HasMatchingAttribute(method, key))
                return true;

            foreach (var param in method.Parameters)
            {
                if (HasMatchingAttribute(param, key))
                    return true;
            }
        }

        return false;
    }

    private static bool HasMatchingAttribute(IAttributesOwner owner, string key)
    {
        foreach (var attr in owner.GetAttributeInstances(inherit: false))
        {
            var shortName = attr.GetAttributeType().GetClrName().ShortName;
            var normalized = shortName.EndsWith("Attribute", StringComparison.Ordinal)
                ? shortName.Substring(0, shortName.Length - "Attribute".Length)
                : shortName;

            if (!TopicOrQueueAttributeNames.Contains(normalized))
                continue;

            var firstParam = attr.PositionParameter(0);
            if (firstParam.IsConstant &&
                firstParam.ConstantValue.Value is string attrValue &&
                string.Equals(attrValue, key, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}
