using Ardalis.Result;
using MediatR;

namespace Account.Application.Features.Storage.GetAvatar;

public record GetAvatarCommand(Guid UserId) : IRequest<Result<GetAvatarResult>>;