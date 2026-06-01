namespace Auth.Infrastructure.Security;

public static class AuthCookieConstants
{
    public const int PASSWORD_REQUIRED_LENGTH = 8;
    public const int MAX_FAILED_ACCESS_ATTEMPTS = 5;
    public const int LOCKOUT_DURATION_MINUTES = 15;
    public const int COOKIE_EXPIRATION_DAYS = 7;
}
