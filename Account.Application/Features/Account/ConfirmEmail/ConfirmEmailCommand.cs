using Ardalis.Result;
using Ardalis.SharedKernel;

namespace Account.Application.Features.Account.ConfirmEmail;

public sealed record ConfirmEmailCommand(string UserId) : ICommand<Result<bool>>;
