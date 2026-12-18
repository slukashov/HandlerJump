// Test data for MessageTypeNavigationAvailabilityTests.TestNotAvailableOnClassWithNoHandler
// The action is NOT available on a plain class that has no handler in the solution.
// {off}

namespace HandlerJumpTestData.MessageTypeNavigation
{
    // {on}
    public class Some{caret}UnrelatedClass { }
    // {off}
}
