using FluentValidation.Results;

namespace MediaFiles.Application;

public static class ErrorConversionExtensions
{
    public static Error ToErrors(this Error error) => error;

    public static Error ToErrors(this ValidationResult validationResult) => validationResult.ToError();
}
