using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Caches;
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Psi.Util;

namespace ReSharperPlugin.HandlerJump.Analysis;

internal static class SymbolLookupHelper
{
    internal static ISymbolScope GetSolutionScope(IPsiModule module) =>
        module.GetPsiServices().Symbols.GetSymbolScope(LibrarySymbolScope.FULL, caseSensitive: true);

    internal static bool IsAssemblyReferenced(IPsiModule module, string markerFragment) =>
        module.GetPsiServices().Modules.GetModules().Any(m => m.Name.Contains(markerFragment));

    // Finds all non-abstract classes that implement `genericInterface` with `messageType`
    // as the first type argument, searching the solution-wide scope AND each project
    // module's own scope to ensure cross-project handlers are found.
    //
    // Uses BFS over the inheritor index to handle arbitrarily deep inheritance chains.
    // GetPossibleInheritors only returns DIRECT inheritors of a given short name, so a
    // handler that reaches the framework interface through 3-4 abstract base classes
    // would otherwise be missed. We expand each candidate recursively until we reach
    // concrete classes, then verify with ImplementsWithFirstTypeArg.
    internal static IEnumerable<IClass> FindImplementors(
        ISymbolScope scope,
        ITypeElement genericInterface,
        ITypeElement messageType,
        IPsiModule? sourceModule = null)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>();

        queue.Enqueue(genericInterface.ShortName);
        seen.Add(genericInterface.GetClrName().FullName);

        // Build extra per-project scopes so user-code handlers in other projects are found.
        // The global scope (LibrarySymbolScope.FULL) covers library assemblies; the
        // per-module scopes (withReferences:false) cover each project's own source files.
        var extraScopes = sourceModule != null
            ? sourceModule.GetPsiServices().Modules.GetModules()
                .Select(m => sourceModule.GetPsiServices().Symbols
                    .GetSymbolScope(m, withReferences: false, caseSensitive: true))
                .ToList()
            : [];

        while (queue.Count > 0)
        {
            var shortName = queue.Dequeue();

            var candidates = scope.GetPossibleInheritors(shortName).ToList();
            foreach (var extra in extraScopes)
                candidates.AddRange(extra.GetPossibleInheritors(shortName));

            foreach (var candidate in candidates)
            {
                if (!seen.Add(candidate.GetClrName().FullName))
                    continue;

                if (candidate is IClass cls)
                {
                    if (!cls.IsAbstract && ImplementsWithFirstTypeArg(cls, genericInterface, messageType))
                        yield return cls;

                    // Expand further: find classes that inherit from this candidate.
                    // Uses candidate's short name — may have false positives from
                    // unrelated same-named types, but ImplementsWithFirstTypeArg filters them.
                    queue.Enqueue(candidate.ShortName);
                }
            }
        }
    }

    internal static bool ImplementsWithFirstTypeArg(
        IClass cls,
        ITypeElement genericInterface,
        ITypeElement targetTypeArg)
    {
        // Pre-compute CLR names for cross-module comparison.
        // ITypeElement.Equals can return false when the same type is loaded from
        // different PSI modules (e.g. MassTransit.IConsumer<T> referenced by both
        // the dispatch project and the handler NuGet), so we fall back to CLR name.
        var ifaceClrName = genericInterface.GetClrName().FullName;
        var targetClrName = targetTypeArg.GetClrName().FullName;

        foreach (var superType in cls.GetAllSuperTypes())
        {
            var typeElem = superType.GetTypeElement();
            if (typeElem == null)
                continue;

            if (!(typeElem.Equals(genericInterface) || typeElem.GetClrName().FullName == ifaceClrName))
                continue;

            var subst = superType.GetSubstitution();
            var domain = subst.Domain;
            if (domain.Count == 0)
                continue;

            var firstArgElem = subst[domain[0]].GetTypeElement();
            if (firstArgElem == null)
                continue;

            if (firstArgElem.Equals(targetTypeArg) || firstArgElem.GetClrName().FullName == targetClrName)
                return true;
        }

        return false;
    }

    internal static bool TypeOrSuperTypeHasClrName(ITypeElement type, string clrName) =>
        type.GetClrName().FullName == clrName ||
        type.GetAllSuperTypes().Select(superType => superType.GetTypeElement()).Any(element =>
            element != null && element.GetClrName().FullName == clrName);

    internal static string FormatLabel(ITypeElement typeElement) =>
        FormatLabel(typeElement.ShortName, typeElement.Module.Name);

    /// <summary>
    /// Formats a navigation label from raw string values.
    /// Extracted for unit-test use without PSI dependencies.
    /// </summary>
    internal static string FormatLabel(string shortName, string? moduleName) =>
        $"{shortName} ({moduleName ?? "?"})";
}
