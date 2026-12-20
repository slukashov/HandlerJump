using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ReSharperPlugin.HandlerJump.Export;
using ReSharperPlugin.HandlerJump.Providers;

namespace ReSharperPlugin.HandlerJump.Tests;

[TestFixture]
public sealed class DependencyGraphExporterTests
{
    // ── RenderMermaid ─────────────────────────────────────────────────────────

    [Test]
    public void RenderMermaid_EmptyEdges_ReturnsCommentedGraph()
    {
        var result = DependencyGraphExporter.RenderMermaid(new List<GraphEdge>());
        Assert.That(result, Does.Contain("flowchart LR"));
        Assert.That(result, Does.Contain("No dispatch calls found"));
    }

    [Test]
    public void RenderMermaid_SingleEdge_ContainsMessageAndTarget()
    {
        var edges = new List<GraphEdge> { new("OrderPlaced", "OrderHandler", TargetKind.Handler.ToString()) };
        var result = DependencyGraphExporter.RenderMermaid(edges);
        Assert.That(result, Does.Contain("OrderPlaced"));
        Assert.That(result, Does.Contain("OrderHandler"));
        Assert.That(result, Does.Contain("-->"));
        Assert.That(result, Does.Contain("Handler"));
    }

    [Test]
    public void RenderMermaid_MultipleKinds_GroupedWithComments()
    {
        var edges = new List<GraphEdge>
        {
            new("Msg", "HandlerA", TargetKind.Handler.ToString()),
            new("Msg", "ValidatorA", TargetKind.Validator.ToString())
        };
        var result = DependencyGraphExporter.RenderMermaid(edges);
        // Both targets appear; the message comment groups them.
        Assert.That(result, Does.Contain("%% Msg"));
        Assert.That(result, Does.Contain("HandlerA"));
        Assert.That(result, Does.Contain("ValidatorA"));
    }

    [Test]
    public void RenderMermaid_NamesWithSpecialChars_AreSanitized()
    {
        var edges = new List<GraphEdge> { new("Msg<T>", "Handler`1", TargetKind.Handler.ToString()) };
        var result = DependencyGraphExporter.RenderMermaid(edges);
        Assert.That(result, Does.Contain("Msg_T_"), "< and > should be replaced with _");
        Assert.That(result, Does.Contain("Handler_1"), "backtick should be replaced with _");
        Assert.That(result, Does.Not.Contain("`"));
        // The comment line contains the original name; node references must be sanitized.
        var lines = result.Split('\n');
        Assert.That(lines.Where(l => !l.TrimStart().StartsWith("%", StringComparison.Ordinal)).Any(l => l.Contains("Msg<T>", StringComparison.Ordinal)), Is.False,
            "Node references outside comments must not contain raw angle brackets");
    }

    // ── RenderPlantUml ────────────────────────────────────────────────────────

    [Test]
    public void RenderPlantUml_EmptyEdges_ReturnsNoteBlock()
    {
        var result = DependencyGraphExporter.RenderPlantUml(new List<GraphEdge>());
        Assert.That(result, Does.Contain("@startuml"));
        Assert.That(result, Does.Contain("No dispatch calls found"));
        Assert.That(result, Does.Contain("@enduml"));
    }

    [Test]
    public void RenderPlantUml_SingleEdge_ContainsArrowAndKind()
    {
        var edges = new List<GraphEdge> { new("CreateOrder", "OrderConsumer", TargetKind.Consumer.ToString()) };
        var result = DependencyGraphExporter.RenderPlantUml(edges);
        Assert.That(result, Does.Contain("[CreateOrder] --> [OrderConsumer] : Consumer"));
    }

    [Test]
    public void RenderPlantUml_MultipleEdges_AreOrderedByKindThenName()
    {
        var edges = new List<GraphEdge>
        {
            new("Msg", "BehaviorB", TargetKind.PipelineBehavior.ToString()),
            new("Msg", "HandlerA", TargetKind.Handler.ToString())
        };
        var result = DependencyGraphExporter.RenderPlantUml(edges);
        var handlerIdx = result.IndexOf("HandlerA", StringComparison.Ordinal);
        var behaviorIdx = result.IndexOf("BehaviorB", StringComparison.Ordinal);
        Assert.That(handlerIdx, Is.LessThan(behaviorIdx),
            "Handler (lower TargetKind ordinal) should appear before PipelineBehavior");
    }

    // ── GraphEdge record ──────────────────────────────────────────────────────

    [Test]
    public void GraphEdge_EqualityBasedOnValues()
    {
        var e1 = new GraphEdge("A", "B", TargetKind.Handler.ToString());
        var e2 = new GraphEdge("A", "B", TargetKind.Handler.ToString());
        Assert.That(e1, Is.EqualTo(e2));
    }
}
