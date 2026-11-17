using FAM.Domain.Core.Mediator;
using FAM.Domain.Core.Messaging;
using FluentValidation.Results;
using MediatR;

namespace FAM.Infra.CrossCutting.Bus;

public sealed class InMemoryBus(ISender sender) : IMediatorHandler
{
    public Task<ValidationResult> SendCommandAsync(Command command, CancellationToken cancellationToken = default) =>
        sender.Send(command, cancellationToken);
}
