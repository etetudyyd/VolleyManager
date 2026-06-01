using Auth.Application.Abstractions;
using Auth.Contracts.Events;
using Auth.Contracts.Requests;
using Auth.Contracts.Responses;
using Core.Abstractions;
using Core.Events;
using CSharpFunctionalExtensions;
using FluentValidation;
using SharedKernel;

namespace Auth.Application.Features.UseCases;

public sealed record RegisterUserCommand(
    string Email,
    string Password,
    string FirstName,
    string LastName) : ICommand;

public static class RegisterUserCommandMapper
{
    public static RegisterUserCommand FromRequest(RegisterUserRequest request) =>
        new(request.Email, request.Password, request.FirstName, request.LastName);
}

public sealed class RegisterUserHandler : ICommandHandler<AuthResponse, RegisterUserCommand>
{
    private readonly IValidator<RegisterUserCommand> _validator;
    private readonly IUserRegistrationService _registrationService;
    private readonly IIntegrationEventPublisher _eventPublisher;

    public RegisterUserHandler(
        IValidator<RegisterUserCommand> validator,
        IUserRegistrationService registrationService,
        IIntegrationEventPublisher eventPublisher)
    {
        _validator = validator;
        _registrationService = registrationService;
        _eventPublisher = eventPublisher;
    }

    public async Task<Result<AuthResponse, Error>> Handle(
        RegisterUserCommand command,
        CancellationToken cancellationToken = default)
    {
        FluentValidation.Results.ValidationResult validationResult =
            await _validator.ValidateAsync(command, cancellationToken);

        if (!validationResult.IsValid)
        {
            return Error.Validation(validationResult.Errors.Select(error =>
                new ErrorMessage(error.ErrorCode, error.ErrorMessage, error.PropertyName)));
        }

        Result<AuthResponse, Error> registerResult = await _registrationService.RegisterAsync(
            command.Email,
            command.Password,
            command.FirstName,
            command.LastName,
            cancellationToken);

        if (registerResult.IsFailure)
        {
            return registerResult.Error;
        }

        UserResponse user = registerResult.Value.User;
        UnitResult<Error> publishResult = await _eventPublisher.PublishAsync(
            new UserRegisteredEvent(user.Id, user.Email, user.FirstName, user.LastName),
            cancellationToken);

        if (publishResult.IsFailure)
        {
            return publishResult.Error;
        }

        return registerResult;
    }
}

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(AuthValidationConstants.EMAIL_MAX_LENGTH);

        RuleFor(command => command.Password)
            .NotEmpty()
            .MinimumLength(AuthValidationConstants.PASSWORD_MIN_LENGTH)
            .MaximumLength(AuthValidationConstants.PASSWORD_MAX_LENGTH);

        RuleFor(command => command.FirstName)
            .NotEmpty()
            .MaximumLength(AuthValidationConstants.NAME_MAX_LENGTH);

        RuleFor(command => command.LastName)
            .NotEmpty()
            .MaximumLength(AuthValidationConstants.NAME_MAX_LENGTH);
    }
}
