// Test data for MessageTypeNavigationAvailabilityTests.TestNotAvailableOnHandlerClass
// The action is NOT available on the handler class itself — HandlerClassNavigationContextAction
// already owns that case. We must not show duplicate "Go to handlers" items.
// {off}

namespace HandlerJumpTestData.MessageTypeNavigation
{
    public interface IHandler<T> { void Handle(T message); }

    public class PlaceOrderCommand { }

    // {on}
    public class PlaceOrder{caret}Handler : IHandler<PlaceOrderCommand>
    // {off}
    {
        public void Handle(PlaceOrderCommand message) { }
    }
}
