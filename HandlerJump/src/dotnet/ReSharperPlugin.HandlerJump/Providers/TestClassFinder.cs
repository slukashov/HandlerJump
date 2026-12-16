using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Caches;

namespace ReSharperPlugin.HandlerJump.Providers;

/// <summary>
/// Finds test classes for a message type and its resolved handlers using naming conventions.
/// Uses direct short-name lookups (O(1) per candidate) rather than a full-scope scan.
/// </summary>
internal static class TestClassFinder
{
    // Common test class name suffixes in C# projects.
    private static readonly string[] _suffixes = { "Tests", "Test", "Spec" };

    internal static IEnumerable<NavigationTarget> FindTests(
        ITypeElement messageType,
        IReadOnlyList<NavigationTarget> handlers,
        ISymbolScope scope)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var messageName = messageType.ShortName;

        // Candidate names derived from the message type name.
        //   MyCommand        → MyCommandTests, MyCommandTest, MyCommandSpec
        //   MyCommand        → MyCommandHandlerTests, MyCommandHandlerTest, ...
        var candidates = new List<string>(16);
        foreach (var suffix in _suffixes)
        {
            candidates.Add(messageName + suffix);
            candidates.Add(messageName + "Handler" + suffix);
        }

        // Candidate names derived from each discovered handler class name.
        //   MyCommandHandler → MyCommandHandlerTests, MyCommandHandlerTest, ...
        foreach (var handler in handlers)
        {
            candidates.AddRange(_suffixes.Select(suffix => handler.Target.ShortName + suffix));
        }

        foreach (var element in candidates.SelectMany(scope.GetElementsByShortName))
        {
            if (element is not IClass cls || cls.IsAbstract)
                continue;
            if (!seen.Add(cls.GetClrName().FullName))
                continue;
            yield return new NavigationTarget(cls, TargetKind.Test, $"{cls.ShortName} [test]");
        }
    }
}
