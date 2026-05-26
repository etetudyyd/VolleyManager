namespace SharedKernel.Exceptions;

public class ValidationException : Exception
{
    public Error Error { get; } = null!;

    public ValidationException(Error error)
    {
        Error = error;
    }

    public ValidationException()
    {
    }

    public override string Message => Error?.GetMessage() ?? base.Message;
}