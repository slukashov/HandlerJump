using System.Collections.Generic;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Caches;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Modules;

namespace ReSharperPlugin.HandlerJump.Providers;

public interface IMessageNavigationProvider
{
    bool IsActiveForProject(IPsiModule module);
    bool TryExtractMessageType(IInvocationExpression invocation, out ITypeElement? messageType);
    IEnumerable<NavigationTarget> FindTargets(ITypeElement messageType, ISymbolScope scope);
    bool TryExtractMessageFromHandler(IClassDeclaration classDecl, out ITypeElement? messageType);
}
