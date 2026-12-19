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
    //
    // When matchOpenGenericApplicable is true, also matches open-generic implementors
    // (e.g. class LoggingBehavior<TRequest,TResponse> : IPipelineBehavior<TRequest,TResponse>)
    // where the first type parameter's constraints are satisfied by messageType.
    internal static IEnumerable<IClass> FindImplementors(
        ISymbolScope scope,
        ITypeElement genericInterface,
        ITypeElement messageType,
        IPsiModule? sourceModule = null,
        bool matchOpenGenericApplicable = false)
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
                    var matches = matchOpenGenericApplicable
                        ? ImplementsWithFirstTypeArgOrOpenGeneric(cls, genericInterface, messageType)
                        : ImplementsWithFirstTypeArg(cls, genericInterface, messageType);

                    if (!cls.IsAbstract && matches)
                        yield return cls;

                    // Expand further: find classes that inherit from this candidate.
                    // Uses candidate's short name — may have false positives from
                    // unrelated same-named types, but ImplementsWithFirstTypeArg filters them.
                    queue.Enqueue(candidate.ShortName);
                }
            }
        }
    }

    // Like ImplementsWithFirstTypeArg but also matches open-generic implementors whose
    // first type parameter constraints are all satisfied by messageType.
    // Used for pipeline behaviors (e.g. IPipelineBehavior<TRequest,TResponse>) where the
    // behavior class itself is generic: LoggingBehavior<TRequest,TResponse>.
    internal static bool ImplementsWithFirstTypeArgOrOpenGeneric(
        IClass cls,
        ITypeElement genericInterface,
        ITypeElement messageType)
    {
        var ifaceClrName = genericInterface.GetClrName().FullName;
        var targetClrName = messageType.GetClrName().FullName;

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

            // Closed generic: exact message type match.
            if (firstArgElem.Equals(messageType) || firstArgElem.GetClrName().FullName == targetClrName)
                return true;

            // Open generic: type parameter — include when the message type satisfies its constraints.
            if (firstArgElem is ITypeParameter typeParam &&
                TypeParameterApplicableToMessage(typeParam, messageType))
                return true;
        }
        return false;
    }

    // Returns true when every class-based constraint of typeParam is a supertype of messageType.
    // Primitive constraints (notnull, class, struct) carry no ITypeElement and are skipped.
    private static bool TypeParameterApplicableToMessage(ITypeParameter typeParam, ITypeElement messageType)
    {
        var constraints = typeParam.GetAllSuperTypes();
        if (constraints.Length == 0) return true;

        var messageBaseNames = BuildBaseNameSet(messageType);
        foreach (var constraint in constraints)
        {
            var constraintElem = constraint.GetTypeElement();
            if (constraintElem == null) continue;                   // primitive constraint
            if (constraintElem is ITypeParameter) continue;         // another type param
            var clrName = constraintElem.GetClrName().FullName;
            if (clrName is "System.Object" or "System.ValueType") continue;
            if (!messageBaseNames.Contains(BaseName(clrName)))
                return false;
        }
        return true;
    }

    private static HashSet<string> BuildBaseNameSet(ITypeElement type)
    {
        var names = new HashSet<string>(StringComparer.Ordinal) { BaseName(type.GetClrName().FullName) };
        foreach (var st in type.GetAllSuperTypes())
        {
            var elem = st.GetTypeElement();
            if (elem != null) names.Add(BaseName(elem.GetClrName().FullName));
        }
        return names;
    }

    // Strips the generic arity suffix (e.g. "MediatR.IRequest`1" → "MediatR.IRequest").
    // Internal for unit testing.
    internal static string BaseName(string clrName)
    {
        var idx = clrName.IndexOf('`');
        return idx >= 0 ? clrName.Substring(0, idx) : clrName;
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

    // Finds all non-abstract classes that implement ISaga (a marker interface with no type params)
    // and handle the given message type via IAmStartedByMessages<T> or IHandleMessages<T>.
    internal static IEnumerable<IClass> FindPlainSagaImplementors(
        ISymbolScope scope,
        ITypeElement sagaInterface,
        ITypeElement messageType,
        IPsiModule? sourceModule = null)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        queue.Enqueue(sagaInterface.ShortName);
        seen.Add(sagaInterface.GetClrName().FullName);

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

                if (candidate is IClass cls && !cls.IsAbstract && IsPlainSagaForMessage(cls, messageType))
                    yield return cls;

                queue.Enqueue(candidate.ShortName);
            }
        }
    }

    // Finds all non-abstract state machine saga classes that declare an Event<TMessage> field
    // or property where TMessage matches the dispatched message type.
    internal static IEnumerable<IClass> FindStateMachineSagaImplementors(
        ISymbolScope scope,
        ITypeElement stateMachineInterface,
        ITypeElement messageType,
        IPsiModule? sourceModule = null)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        queue.Enqueue(stateMachineInterface.ShortName);
        seen.Add(stateMachineInterface.GetClrName().FullName);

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

                if (candidate is IClass cls && !cls.IsAbstract && HasEventFieldForMessage(cls, messageType))
                    yield return cls;

                queue.Enqueue(candidate.ShortName);
            }
        }
    }

    // Checks whether the saga handles a given message via IAmStartedByMessages<T> or IHandleMessages<T>.
    private static bool IsPlainSagaForMessage(IClass cls, ITypeElement messageType)
    {
        var targetClrName = messageType.GetClrName().FullName;
        foreach (var superType in cls.GetAllSuperTypes())
        {
            var typeElem = superType.GetTypeElement();
            if (typeElem == null) continue;

            var baseName = BaseName(typeElem.GetClrName().FullName);
            if (baseName != "MassTransit.IAmStartedByMessages" &&
                baseName != "MassTransit.IHandleMessages")
                continue;

            var subst = superType.GetSubstitution();
            var domain = subst.Domain;
            if (domain.Count == 0) continue;

            var firstArgElem = subst[domain[0]].GetTypeElement();
            if (firstArgElem?.GetClrName().FullName == targetClrName)
                return true;
        }
        return false;
    }

    // Checks whether the state machine declares an Event<TMessage> field or property
    // where TMessage matches the dispatched message type.
    private static bool HasEventFieldForMessage(IClass cls, ITypeElement messageType)
    {
        var targetClrName = messageType.GetClrName().FullName;
        const string massTransitEventBaseName = "MassTransit.Event";

        foreach (var member in cls.GetMembers())
        {
            IType? memberType = member switch
            {
                IProperty prop => prop.Type,
                IField field => field.Type,
                _ => null
            };
            if (memberType is not IDeclaredType declaredType) continue;

            var typeElem = declaredType.GetTypeElement();
            if (typeElem == null) continue;

            if (BaseName(typeElem.GetClrName().FullName) != massTransitEventBaseName) continue;

            var subst = declaredType.GetSubstitution();
            var domain = subst.Domain;
            if (domain.Count == 0) continue;

            var firstArgElem = subst[domain[0]].GetTypeElement();
            if (firstArgElem?.GetClrName().FullName == targetClrName)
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
