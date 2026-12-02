using Ardalis.Result;
using Ardalis.SharedKernel;

namespace Account.Application.Features.Account.ConfirmEmail;

public sealed record ConfirmEmailCommand(Guid UserId) : ICommand<Result<bool>>;
