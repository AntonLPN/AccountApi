using Account.Domain.Entities;
using Account.Domain.Interfaces;
using Account.Domain.Repositories;
using Ardalis.GuardClauses;
using Ardalis.Result;
using Ardalis.SharedKernel;
using Microsoft.Extensions.Logging;

namespace Account.Application.Features.Storage.DeleteAvatar;

public class DeleteAvatarHandler(
    ILogger<DeleteAvatarHandler> logger,
    IObjectStorage objectStorage,
    IRepository<AppUser> userRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteAvatarCommand, Result>
{
    public async Task<Result> Handle(DeleteAvatarCommand request, CancellationToken cancellationToken)
    {
        Guard.Against.Null(request);
        Guard.Against.NullOrEmpty(request.UserId, nameof(request.UserId));

        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            logger.LogWarning("User with id {UserId} not found", request.UserId);
            return Result.NotFound("User not found");
        }

        try
        {
            if (user.AvatarObjectKey != null)
            {
                var avatarResult = await objectStorage.GetAsync(
                    bucketName: BucketName.AVATARS,
                    objectKey: user.AvatarObjectKey,
                    cancellationToken: cancellationToken);

                if (avatarResult == null)
                {
                    return Result.NotFound("Avatar not found in storage");
                }

                await objectStorage.DeleteAsync(
                    bucketName: BucketName.AVATARS,
                    objectKey: user.AvatarObjectKey,
                    cancellationToken: cancellationToken);
                user.ClearAvatar();
                await userRepository.UpdateAsync(user, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return Result.Success();
            }

            return Result.NotFound("User does not have an avatar to delete");
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error occurred while deleting avatar for user {UserId}", request.UserId);
            throw;
        }
    }
}