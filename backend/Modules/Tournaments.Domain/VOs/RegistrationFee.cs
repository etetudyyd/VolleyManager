using CSharpFunctionalExtensions;
using SharedKernel;

namespace Tournaments.Domain.VOs;

public readonly record struct RegistrationFee
{
    private RegistrationFee(decimal value)
    {
        Value = value;
    }

    public decimal Value { get; }

    public static Result<RegistrationFee, Error> Create(decimal value) =>
        value >= 0
            ? new RegistrationFee(value)
            : Error.Validation("tournament.registrationFee.invalid", "Registration fee cannot be negative.", "registrationFee");

    public static RegistrationFee FromDatabase(decimal value) => new(value);
}
