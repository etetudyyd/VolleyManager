namespace SharedKernel.Exceptions;

public class FailureException : Exception
{
    public Error Error { get; } = null!;

    public FailureException(Error error)
    {
        Error = error;
    }

    public FailureException()
    {
    }

    public override string Message => Error?.GetMessage() ?? base.Message;
}