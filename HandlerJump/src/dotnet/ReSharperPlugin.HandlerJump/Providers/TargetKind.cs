namespace ReSharperPlugin.HandlerJump.Providers;

public enum TargetKind
{
    MessageType,
    Handler,
    Consumer,
    CloudMessageHandler,
    Saga,
    PipelineBehavior,
    Validator,
    Test
}
