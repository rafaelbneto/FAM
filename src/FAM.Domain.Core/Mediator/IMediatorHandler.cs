using FAM.Domain.Core.Messaging;
using FluentValidation.Results;

namespace FAM.Domain.Core.Mediator;

public interface IMediatorHandler
{
    Task<ValidationResult> SendCommandAsync(Command command, CancellationToken cancellationToken = default);
}
