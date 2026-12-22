using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using JetBrains.Application.Parts;
using JetBrains.Lifetimes;
using JetBrains.ProjectModel;

namespace ReSharperPlugin.HandlerJump.Export;

/// <summary>
/// Background watcher that handles in-memory Alt+Enter preview requests from
/// <see cref="ShowFlowContextAction"/>. Edges are pre-computed by the caller on the
/// EDT under a brief targeted read lock and passed in — this thread only does file I/O.
/// </summary>
[SolutionComponent(Instantiation.ContainerAsyncAnyThreadSafe)]
public sealed class DependencyGraphExportWatcher : IDisposable
{
    // Shared with GraphAutoOpenService.kt (Alt+Enter — only the done/building flags are file-based)
    private static readonly string _altEnterBuildingPath = Path.Combine(Path.GetTempPath(), "handlerjump-altenter-building.flag");
    private static readonly string _altEnterDonePath = Path.Combine(Path.GetTempPath(), "handlerjump-altenter-done.flag");

    // In-memory queue for Alt+Enter preview requests (C# action → C# watcher, no file I/O).
    // Carries pre-computed edges so the background thread only does file I/O, never BuildGraph.
    // Only the latest request matters; older ones are discarded.
    private readonly ConcurrentQueue<(string MessageName, IReadOnlyList<GraphEdge> Edges)> _previewQueue = new();

    private volatile bool _running = true;

    public DependencyGraphExportWatcher(Lifetime lifetime)
    {
        var thread = new Thread(WatchLoop)
        {
            IsBackground = true,
            Name = "HandlerJump.GraphExportWatcher"
        };
        thread.Start();

        lifetime.OnTermination(Dispose);
    }

    // Called by ShowFlowContextAction.PreviewFlowAction.Execute() — in-process, no file I/O.
    // Edges are pre-computed by the caller under a brief targeted read lock (inheritor index
    // lookup), so the background thread never needs PSI access.
    public void EnqueuePreview(string messageName, IReadOnlyList<GraphEdge> edges)
    {
        // Only the latest request matters; discard any pending ones.
        while (_previewQueue.TryDequeue(out _))
        { }
        _previewQueue.Enqueue((messageName, edges));
    }

    private void WatchLoop()
    {
        while (_running)
        {
            if (_previewQueue.TryDequeue(out var preview))
                ProcessPreview(preview.MessageName, preview.Edges);

            Thread.Sleep(250);
        }
    }

    // Edges pre-computed by the caller — this method only does file I/O, no PSI access.
    private void ProcessPreview(string messageName, IReadOnlyList<GraphEdge> edges)
    {
        try
        {
            File.WriteAllText(_altEnterBuildingPath, messageName);
        }
        catch
        {
            // ignored
        }

        string status;
        try
        {
            File.WriteAllText(DependencyGraphExporter.TempMmdPath, DependencyGraphExporter.RenderMermaid(edges));
            File.WriteAllText(DependencyGraphExporter.TempPumlPath, DependencyGraphExporter.RenderPlantUml(edges));
            File.WriteAllText(DependencyGraphExporter.TempEdgesPath, DependencyGraphExporter.SerializeEdges(edges));

            status = "ok\n" + DependencyGraphExporter.SerializeEdges(edges);
        }
        catch (Exception ex)
        {
            status = "error:" + ex.Message;
        }

        try
        { File.Delete(_altEnterBuildingPath); }
        catch
        {
            // ignored
        }

        WriteAtomically(_altEnterDonePath, status);
    }

    // Atomic write: temp → rename so Kotlin never sees a partially-written file.
    private static void WriteAtomically(string path, string content)
    {
        try
        {
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, content);
            if (File.Exists(path))
                File.Delete(path);
            File.Move(tmp, path);
        }
        catch { /* ignore */ }
    }

    public void Dispose() => _running = false;
}
