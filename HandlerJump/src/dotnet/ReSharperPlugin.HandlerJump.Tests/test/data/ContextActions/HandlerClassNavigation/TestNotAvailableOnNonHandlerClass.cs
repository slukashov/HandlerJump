// Test data for HandlerClassNavigationAvailabilityTests.TestNotAvailableOnNonHandlerClass
// The action must NOT be available when the caret is on the class-name identifier of a
// class that does not implement any I*Handler interface.
// FindReverseTargets → TryGetMessageTypeFromHandler fails → returns empty list
// → _targets.Count == 0 → IsAvailable returns false.
// {off}

namespace HandlerJumpTestData.HandlerClassNavigation
{
    public class Regular{caret}Class
    {
        public void SomeMethod() { }
    }
}
