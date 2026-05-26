namespace SharedKernel.Exceptions;

public class TransientException : Exception
{
    public Error Error { get; } = null!;

    public TransientException(Error error)
    {
        Error = error;
    }

    public TransientException()
    {
    }

    public override string Message => Error?.GetMessage() ?? base.Message;
}