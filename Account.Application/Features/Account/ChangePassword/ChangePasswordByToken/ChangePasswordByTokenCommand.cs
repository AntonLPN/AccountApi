using Ardalis.Result;
using Ardalis.SharedKernel;

namespace Account.Application.Features.Account.ChangePassword.ChangePasswordByToken;

public record ChangePasswordByTokenCommand(string Email, string Password, string PendingToken)
    : ICommand<Result<ChangePasswordByTokenResult>>;