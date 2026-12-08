using Ardalis.Result;
using Ardalis.SharedKernel;

namespace Account.Application.Features.Storage.DeleteAvatar;

public record DeleteAvatarCommand(Guid UserId) : ICommand<Result>;