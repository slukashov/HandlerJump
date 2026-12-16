// Test data for DispatchCallNavigationAvailabilityTests.TestNotAvailableOnStringLiteral
// The action must NOT be available when the caret is inside a string literal —
// GetSelectedElement<IInvocationExpression> returns null at that position.
// {off}

namespace HandlerJumpTestData.DispatchCallNavigation
{
    public class Program
    {
        public void Execute()
        {
            var msg = "not a {caret}dispatch call";
        }
    }
}
