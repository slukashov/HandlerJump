using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using JetBrains.Diagnostics;

namespace ReSharperPlugin.HandlerJump.Providers;

internal static class FrameworkDescriptors
{
    private static readonly ILog Log = JetBrains.Diagnostics.Log.GetLog(typeof(FrameworkDescriptors));
    internal sealed class DispatchDescriptor
    {
        public DispatchDescriptor(string interfaceName, string methodName, string assemblyMarker, bool isNotification = false)
        {
            InterfaceName = interfaceName;
            MethodName = methodName;
            AssemblyMarker = assemblyMarker;
            IsNotification = isNotification;
        }

        public string InterfaceName { get; }
        public string MethodName { get; }
        public string AssemblyMarker { get; }
        public bool IsNotification { get; }
    }

    internal sealed class HandlerDescriptor
    {
        public HandlerDescriptor(string clrName, TargetKind kind)
        {
            ClrName = clrName;
            Kind = kind;
        }

        public string ClrName { get; }
        public TargetKind Kind { get; }
    }

    internal static readonly IReadOnlyList<(DispatchDescriptor Dispatch, HandlerDescriptor[] Handlers)> Mappings;
    internal static readonly IReadOnlyList<string> HeuristicDispatchMethodNames;

    static FrameworkDescriptors()
    {
        try
        {
            var xml = LoadEmbeddedXml();
            Mappings = ParseMappings(xml);
            HeuristicDispatchMethodNames = ParseHeuristicMethods(xml);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "HandlerJump: failed to load frameworks.xml — no gutter icons will appear");
            Mappings = Array.Empty<(DispatchDescriptor, HandlerDescriptor[])>();
            HeuristicDispatchMethodNames = Array.Empty<string>();
        }
    }

    private static XDocument LoadEmbeddedXml()
    {
        var assembly = typeof(FrameworkDescriptors).Assembly;
        const string resourceName = "ReSharperPlugin.HandlerJump.frameworks.xml";
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found in {assembly.FullName}.");
        return XDocument.Load(stream);
    }

    internal static List<(DispatchDescriptor, HandlerDescriptor[])> ParseMappings(XDocument xml)
    {
        var result = new List<(DispatchDescriptor, HandlerDescriptor[])>();

        foreach (var framework in xml.Root!.Elements("Framework"))
        {
            var assembly = (string)framework.Attribute("assembly")!;

            foreach (var mapping in framework.Elements("Mapping"))
            {
                var dispatch = new DispatchDescriptor(
                    interfaceName: (string)mapping.Attribute("dispatch")!,
                    methodName: (string)mapping.Attribute("method")!,
                    assemblyMarker: assembly,
                    isNotification: (bool?)mapping.Attribute("notification") == true);

                var handlers = new List<HandlerDescriptor>();
                foreach (var handler in mapping.Elements("Handler"))
                {
                    var kind = (TargetKind)Enum.Parse(typeof(TargetKind), (string)handler.Attribute("kind")!);
                    handlers.Add(new HandlerDescriptor((string)handler.Attribute("clrName")!, kind));
                }

                result.Add((dispatch, handlers.ToArray()));
            }
        }

        return result;
    }

    internal static List<string> ParseHeuristicMethods(XDocument xml)
    {
        var section = xml.Root!.Element("HeuristicDispatchMethods");
        if (section == null)
            return [];

        return section.Elements("Method").Select(method => (string)method.Attribute("name")!).ToList();
    }
}
