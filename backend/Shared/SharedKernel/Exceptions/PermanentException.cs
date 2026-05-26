namespace SharedKernel.Exceptions;

public class PermanentException : Exception
{
    public Error Error { get; } = null!;

    public PermanentException(Error error)
    {
        Error = error;
    }

    public PermanentException()
    {
    }

    public override string Message => Error?.GetMessage() ?? base.Message;
}