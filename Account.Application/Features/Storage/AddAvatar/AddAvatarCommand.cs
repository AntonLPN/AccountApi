using Ardalis.Result;
using Ardalis.SharedKernel;
using MediatR;

namespace Account.Application.Features.Storage.AddAvatar;

public record AddAvatarCommand(Guid UserId, Stream Content, string ContentType, long ContentLength)
    : IRequest<Result>;