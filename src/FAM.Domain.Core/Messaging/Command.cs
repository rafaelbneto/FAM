using FluentValidation.Results;
using MediatR;

namespace FAM.Domain.Core.Messaging;

public abstract class Command : IRequest<ValidationResult>
{
}
