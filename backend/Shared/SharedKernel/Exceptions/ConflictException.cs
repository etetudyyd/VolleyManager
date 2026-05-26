namespace SharedKernel.Exceptions;

public class ConflictException : Exception
{
    public Error Error { get; } = null!;

    public ConflictException(Error error)
    {
        Error = error;
    }

    public ConflictException()
    {
    }

    public override string Message => Error?.GetMessage() ?? base.Message;
}