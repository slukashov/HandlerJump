// Test data for HandlerClassNavigationAvailabilityTests.TestNotAvailableInsideHandlerMethod
// The action must NOT be available when the caret is inside a method body of a handler
// class. Even though GetSelectedElement<IClassDeclaration>(true, true) would still
// return the enclosing class, GetSelectedElement<ICSharpIdentifier>() returns the
// method-name identifier ("Handle"), which is NOT the class-name identifier
// (classDecl.NameIdentifier == "MyCommandHandler"). The guard check therefore
// returns false, preventing duplicate Alt+Enter entries.
// {off}

namespace HandlerJumpTestData.HandlerClassNavigation
{
    public interface IHandler<T>
    {
        void Handle(T message);
    }

    public class MyCommand { }

    public class MyCommandHandler : IHandler<MyCommand>
    {
        public void Han{caret}dle(MyCommand message) { }
    }
}
