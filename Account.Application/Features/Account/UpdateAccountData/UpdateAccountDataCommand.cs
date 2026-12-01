using Ardalis.Result;
using Ardalis.SharedKernel;

namespace Account.Application.Features.Account.UpdateAccountData;

public record UpdateAccountDataCommand(string UserId, string? FirstName, string? LastName, bool IsTwoFactorEnable)
    : ICommand<Result>;