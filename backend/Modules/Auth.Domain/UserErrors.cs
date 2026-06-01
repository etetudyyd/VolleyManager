using SharedKernel;

namespace Auth.Domain;

public static class UserErrors
{
    public static Error EmailAlreadyExists =>
        Error.Conflict("auth.email.conflict", "User with this email already exists.", "email");

    public static Error InvalidCredentials =>
        Error.Authentication("auth.credentials.invalid", "Email or password is invalid.");

    public static Error InvalidCredentialsWithRemainingAttempts(int remainingAttempts) =>
        Error.Authentication(
            new ErrorMessage("auth.credentials.invalid", "Email or password is invalid."),
            new ErrorMessage(
                "auth.login.remainingAttempts",
                $"Remaining login attempts: {remainingAttempts}.",
                "remainingAttempts"));

    public static Error LockedOut(DateTimeOffset? lockoutEndsAt) =>
        Error.Authentication(
            new ErrorMessage("auth.credentials.invalid", "Email or password is invalid."),
            new ErrorMessage(
                "auth.login.lockedOut",
                lockoutEndsAt is null
                    ? "Account is temporarily locked."
                    : $"Account is temporarily locked until {lockoutEndsAt:O}.",
                "lockoutEndsAt"));

    public static Error NotFound(Guid id) =>
        Error.NotFound("auth.user.notFound", $"User '{id}' was not found.", "id");

    public static Error RegistrationFailed(IEnumerable<ErrorMessage> messages) =>
        Error.Validation(messages);
}
