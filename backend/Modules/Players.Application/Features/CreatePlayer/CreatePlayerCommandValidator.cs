using FluentValidation;

namespace Players.Application.Features.CreatePlayer;

public sealed class CreatePlayerCommandValidator : AbstractValidator<CreatePlayerCommand>
{
    public CreatePlayerCommandValidator()
    {
        RuleFor(command => command.FirstName).NotEmpty().MaximumLength(120);
        RuleFor(command => command.LastName).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Position).MaximumLength(64);
    }
}
