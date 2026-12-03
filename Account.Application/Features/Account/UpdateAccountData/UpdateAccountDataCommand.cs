using Ardalis.Result;
using Ardalis.SharedKernel;

namespace Account.Application.Features.Account.UpdateAccountData;

public record UpdateAccountDataCommand(
    Guid UserId,
    string? FirstName,
    string? LastName,
    string? Phone,
    bool IsTwoFactorEnabled)
    : ICommand<Result>;