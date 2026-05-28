using Core.Abstractions;

namespace Players.Application.Features.DeletePlayer;

public sealed record DeletePlayerCommand(Guid Id) : ICommand;
