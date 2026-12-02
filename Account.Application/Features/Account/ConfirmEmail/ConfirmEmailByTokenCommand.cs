using Ardalis.Result;
using Ardalis.SharedKernel;

namespace Account.Application.Features.Account.ConfirmEmail;

public record ConfirmEmailByTokenCommand(string Token) : ICommand<Result<bool>>;