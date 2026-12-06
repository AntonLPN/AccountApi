using System.Data.Common;
using Account.Domain.Entities;
using Account.Domain.Interfaces;
using Account.Domain.Repositories;
using Ardalis.GuardClauses;
using Ardalis.Result;
using Ardalis.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Account.Application.Features.Storage.AddAvatar;

public class AddAvatarHandler(
    ILogger<AddAvatarHandler> logger,
    IRepository<AppUser> userRepository,
    IObjectStorage objectStorage,
    IUnitOfWork unitOfWork) : IRequestHandler<AddAvatarCommand, Result>
{
    private const long MAX_AVATAR_SIZE_IN_BYTES = 5 * 1024 * 1024; // 5 MB

    private static readonly Dictionary<string, string> AllowedExtensionsByMime = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

    public async Task<Result> Handle(AddAvatarCommand request, CancellationToken cancellationToken)
    {
        Guard.Against.Null(request);
        Guard.Against.Default(request.UserId, nameof(request.UserId));
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
            return Result.NotFound("User not found");
        if (request.ContentLength > MAX_AVATAR_SIZE_IN_BYTES)
        {
            return Result.Conflict("Avatar file is too large");
        }

        if (!AllowedExtensionsByMime.TryGetValue(request.ContentType, out var extension))
        {
            return Result.Conflict("Unsupported avatar file type");
        }

        var oldObjectKey = user.AvatarObjectKey;
        var newObjectKey = $"{BucketName.AVATARS}/{request.UserId:D}/{Guid.NewGuid():N}{extension}";
        try
        {
            await objectStorage.UploadAsync(
                BucketName.AVATARS,
                newObjectKey,
                request.Content,
                request.ContentLength,
                request.ContentType,
                cancellationToken);

            user.SetAvatar(newObjectKey);
            await userRepository.UpdateAsync(user, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(oldObjectKey) &&
                !string.Equals(oldObjectKey, newObjectKey, StringComparison.Ordinal))
            {
                await objectStorage.DeleteAsync(
                    BucketName.AVATARS,
                    oldObjectKey,
                    cancellationToken);
            }
        }
        catch (DbException dbEx)
        {
            await CompensateUploadedObjectAsync(BucketName.AVATARS, newObjectKey);
            logger.LogError(dbEx, "Database error occurred while adding avatar");
            throw;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error occurred while adding avatar");
            throw;
        }

        if (!string.IsNullOrWhiteSpace(oldObjectKey) &&
            !string.Equals(oldObjectKey, newObjectKey, StringComparison.Ordinal))
        {
            await DeleteOldAvatarSafelyAsync(BucketName.AVATARS, oldObjectKey, request.UserId);
        }

        return Result.Success();
    }

    private async Task CompensateUploadedObjectAsync(string bucketName, string objectKey)
    {
        try
        {
            await objectStorage.DeleteAsync(bucketName, objectKey, CancellationToken.None);
        }
        catch (Exception compensationEx)
        {
            logger.LogError(
                compensationEx,
                "Failed to compensate (delete) uploaded object {ObjectKey} in bucket {Bucket}",
                objectKey,
                bucketName);
        }
    }

    private async Task DeleteOldAvatarSafelyAsync(string bucketName, string oldObjectKey, Guid userId)
    {
        try
        {
            await objectStorage.DeleteAsync(bucketName, oldObjectKey, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Avatar updated for user {UserId}, but failed to delete old object {OldObjectKey}",
                userId,
                oldObjectKey);
        }
    }
}