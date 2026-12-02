using Ardalis.Result;
using Ardalis.SharedKernel;

namespace Account.Application.Features.Account.ChangePassword;

public record ChangePasswordCommand(Guid UserId, string OldPassword, string NewPassword) : ICommand<Result>;