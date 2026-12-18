// Test data for MessageTypeNavigationAvailabilityTests.TestAvailableOnMessageClass
// The action IS available when the caret is on the name of a class that has a handler.
// {off}

namespace HandlerJumpTestData.MessageTypeNavigation
{
    public interface IHandler<T> { void Handle(T message); }

    // {on}
    public class Create{caret}OrderCommand { }
    // {off}

    public class CreateOrderHandler : IHandler<CreateOrderCommand>
    {
        public void Handle(CreateOrderCommand message) { }
    }
}
