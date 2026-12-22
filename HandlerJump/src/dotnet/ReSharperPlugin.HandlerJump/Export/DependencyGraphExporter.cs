using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ReSharperPlugin.HandlerJump.Export;

/// <summary>Directed edge in the message / handler dependency graph.</summary>
public sealed record GraphEdge(string MessageName, string TargetName, string Kind);

public static class DependencyGraphExporter
{
    // Temp files written after each Alt+Enter single-flow preview — used by the
    // tool window export button (copy / save Mermaid or PlantUML).
    public static readonly string TempMmdPath = Path.Combine(Path.GetTempPath(), "handlerjump-graph.mmd");
    public static readonly string TempPumlPath = Path.Combine(Path.GetTempPath(), "handlerjump-graph.puml");
    public static readonly string TempEdgesPath = Path.Combine(Path.GetTempPath(), "handlerjump-graph-edges.txt");

    // Renders a flowchart where pipeline behaviors appear as intermediate nodes
    // between the message and its terminal handlers/consumers/sagas, showing the
    // actual execution sequence: message → pipelines → handler.
    public static string RenderMermaid(IReadOnlyList<GraphEdge> edges)
    {
        var sb = new StringBuilder();
        sb.AppendLine("flowchart LR");

        if (edges.Count == 0)
        {
            sb.AppendLine("  %% No dispatch calls found");
            return sb.ToString();
        }

        sb.AppendLine("  classDef handler   fill:#90EE90,stroke:#228B22,color:#000");
        sb.AppendLine("  classDef pipeline  fill:#FFD700,stroke:#B8860B,color:#000");
        sb.AppendLine("  classDef consumer  fill:#87CEEB,stroke:#4169E1,color:#000");
        sb.AppendLine("  classDef saga      fill:#DDA0DD,stroke:#8B008B,color:#000");
        sb.AppendLine("  classDef validator fill:#FFA07A,stroke:#8B0000,color:#000");
        sb.AppendLine();

        foreach (var msgGroup in edges.GroupBy(edge => edge.MessageName).OrderBy(grouping => grouping.Key, StringComparer.Ordinal))
        {
            var msg = Sanitize(msgGroup.Key);
            var pipelines = msgGroup.Where(edge => edge.Kind == "PipelineBehavior").ToList();
            var validators = msgGroup.Where(edge => edge.Kind == "Validator").ToList();
            // Handlers, consumers, sagas — terminal destinations reached after all pipelines.
            var terminals = msgGroup.Where(edge => edge.Kind != "PipelineBehavior" && edge.Kind != "Validator").ToList();

            sb.AppendLine($"  %% {msgGroup.Key}");

            // Main execution chain: message → pipelines (in chain) → terminal handlers
            if (pipelines.Count > 0)
            {
                foreach (var edge in pipelines.OrderBy(edge => edge.TargetName, StringComparer.Ordinal))
                    sb.AppendLine($"  {msg} --> {Sanitize(edge.TargetName)}:::pipeline");
                foreach (var edge in pipelines.OrderBy(edge => edge.TargetName, StringComparer.Ordinal))
                    foreach (var graphEdge in terminals.OrderBy(graphEdge => graphEdge.TargetName, StringComparer.Ordinal))
                        sb.AppendLine($"  {Sanitize(edge.TargetName)} --> {Sanitize(graphEdge.TargetName)}:::{KindClass(graphEdge.Kind)}");
            }
            else
            {
                foreach (var edge in terminals.OrderBy(graphEdge => graphEdge.TargetName, StringComparer.Ordinal))
                    sb.AppendLine($"  {msg} --> {Sanitize(edge.TargetName)}:::{KindClass(edge.Kind)}");
            }

            // Validators are called by a ValidationBehavior, not after the handler.
            // Use a dashed edge to show association without implying sequential order.
            foreach (var edge in validators.OrderBy(graphEdge => graphEdge.TargetName, StringComparer.Ordinal))
                sb.AppendLine($"  {msg} -.-> {Sanitize(edge.TargetName)}:::validator");

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string KindClass(string kind) => kind switch
    {
        "Handler" => "handler",
        "PipelineBehavior" => "pipeline",
        "Consumer" => "consumer",
        "Saga" => "saga",
        "Validator" => "validator",
        _ => "handler",
    };

    public static string SerializeEdges(IReadOnlyList<GraphEdge> edges)
    {
        var sb = new StringBuilder();
        foreach (var edge in edges)
            sb.AppendLine($"{edge.MessageName}|{edge.TargetName}|{edge.Kind}");
        return sb.ToString();
    }

    public static string RenderPlantUml(IReadOnlyList<GraphEdge> edges)
    {
        var sb = new StringBuilder();
        sb.AppendLine("@startuml");
        sb.AppendLine("left to right direction");
        sb.AppendLine();

        if (edges.Count == 0)
        {
            sb.AppendLine("note \"No dispatch calls found\" as N");
        }
        else
        {
            foreach (var edge in edges.OrderBy(edge => edge.Kind, StringComparer.Ordinal)
                         .ThenBy(edge => edge.MessageName, StringComparer.Ordinal)
                         .ThenBy(edge => edge.TargetName, StringComparer.Ordinal))
                sb.AppendLine($"[{edge.MessageName}] --> [{edge.TargetName}] : {edge.Kind}");
        }

        sb.AppendLine("@enduml");
        return sb.ToString();
    }

    // Mermaid node IDs must not contain < > , spaces or backticks.
    private static string Sanitize(string name)
        => name.Replace('<', '_').Replace('>', '_').Replace(',', '_').Replace(' ', '_').Replace('`', '_');
}
