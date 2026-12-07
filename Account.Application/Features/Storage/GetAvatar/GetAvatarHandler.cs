using Account.Domain.Entities;
using Account.Domain.Interfaces;
using Ardalis.GuardClauses;
using Ardalis.Result;
using Ardalis.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Account.Application.Features.Storage.GetAvatar;

public class GetAvatarHandler(
    ILogger<GetAvatarHandler> logger,
    IRepository<AppUser> userRepository,
    IObjectStorage objectStorage)
    : IRequestHandler<GetAvatarCommand, Ardalis.Result.Result<GetAvatarResult>>
{
    public async Task<Result<GetAvatarResult>> Handle(GetAvatarCommand request, CancellationToken cancellationToken)
    {
        Guard.Against.Null(request, nameof(request));
        Guard.Against.Default(request.UserId, nameof(request.UserId));

        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null || string.IsNullOrWhiteSpace(user.AvatarObjectKey))
        {
            return Result<GetAvatarResult>.NotFound("User not found or avatar not set");
        }

        try
        {
            var avatarResult = await objectStorage.GetAsync(
                bucketName: BucketName.AVATARS,
                objectKey: user.AvatarObjectKey,
                cancellationToken: cancellationToken);

            if (avatarResult == null)
            {
                return Result<GetAvatarResult>.NotFound("Avatar not found in storage");
            }

            return Result<GetAvatarResult>.Success(new GetAvatarResult
            {
                Content = avatarResult.Content,
                ContentType = avatarResult.ContentType,
                ContentLength = avatarResult.ContentLength,
                LastModified = avatarResult.LastModifiedUtc
            });
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error occurred while fetching avatar for user {UserId}", request.UserId);
            throw;
        }
    }
}