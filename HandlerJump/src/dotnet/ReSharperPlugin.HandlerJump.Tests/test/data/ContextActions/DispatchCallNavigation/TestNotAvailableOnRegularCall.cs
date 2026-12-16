// Test data for DispatchCallNavigationAvailabilityTests.TestNotAvailableOnRegularCall
// The action must NOT be available when the caret is on a regular method call whose
// method name ("WriteLine") is not in the HeuristicDispatchMethodNames list.
// {off}

namespace HandlerJumpTestData.DispatchCallNavigation
{
    public class Program
    {
        public void Execute()
        {
            System.Console.Write{caret}Line("hello");
        }
    }
}
