// Test data for HandlerClassNavigationAvailabilityTests.TestAvailableOnHandlerClassName
// The action IS available when the caret sits on the class-name identifier of a handler
// class (one implementing an I*Handler interface).
//
// HandlerClassNavigationContextAction checks:
//   GetSelectedElement<ICSharpIdentifier>() == classDecl.NameIdentifier
// When the caret is on "MyCommandHandler" (the class name token), the selected
// identifier IS the class name identifier → check passes.
// FindReverseTargets succeeds because CustomCqrsFallbackProvider recognises
// IHandler<T> (matches I*Handler heuristic) and extracts MyCommand as the message type.
// {off}

namespace HandlerJumpTestData.HandlerClassNavigation
{
    public interface IHandler<T>
    {
        void Handle(T message);
    }

    public class MyCommand { }

// {on}
    public class MyCommand{caret}Handler : IHandler<MyCommand>
// {off}
    {
        public void Handle(MyCommand message) { }
    }
}
