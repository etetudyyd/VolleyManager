namespace SharedKernel.Exceptions;

public class NotFoundException : Exception
{
    public Error Error { get; } = null!;

    public NotFoundException(Error error)
    {
        Error = error;
    }

    public NotFoundException()
    {
    }

    public override string Message => Error?.GetMessage() ?? base.Message;
}