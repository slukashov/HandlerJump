// Test data for DispatchCallNavigationAvailabilityTests.TestMediatRSendAvailable
// The action is expected to be available ({on}) when the caret is on a heuristic
// dispatch call (Send) whose first argument resolves to a type that has a handler.
//
// CustomCqrsFallbackProvider recognises "Send" (a heuristic dispatch method name)
// and finds MyCommandHandler because it implements IHandler<MyCommand>
// (IHandler matches the I*Handler name heuristic).
// {off}

namespace HandlerJumpTestData.DispatchCallNavigation
{
    public interface IHandler<T>
    {
        void Handle(T message);
    }

    public class MyCommand { }

    public class MyCommandHandler : IHandler<MyCommand>
    {
        public void Handle(MyCommand message) { }
    }

    public class Bus
    {
        public void Send(object message) { }
    }

    public class Program
    {
        public void Execute(Bus bus)
        {
// {on}
            bus.Send{caret}(new MyCommand());
// {off}
        }
    }
}
