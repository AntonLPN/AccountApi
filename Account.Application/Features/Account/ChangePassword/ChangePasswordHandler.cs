using Account.Domain.Entities;
using Account.Domain.Interfaces;
using Account.Domain.Repositories;
using Ardalis.Result;
using Ardalis.SharedKernel;
using Microsoft.Extensions.Logging;

namespace Account.Application.Features.Account.ChangePassword;

public class ChangePasswordHandler(
    ILogger<ChangePasswordHandler> logger,
    IProviderPasswordService providerPasswordService,
    IRepository<AppUser> userRepository,
    ICryptography cryptographyService,
    IUnitOfWork unitOfWork) : ICommandHandler<ChangePasswordCommand, Result>
{
    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        // The password is stored in both the local database and the external provider.
        // The database transaction protects local changes; provider updates are compensated separately.
        var tx = await unitOfWork.BeginTransactionAsync(cancellationToken);

        // Only attempt a provider rollback if its password update completed successfully.
        var providerPasswordChanged = false;
        string? userEmail = null;
        try
        {
            var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
            if (user == null)
            {
                await tx.RollbackAsync(cancellationToken);
                return Result.NotFound("User not found");
            }

            userEmail = user.Email;

            if (!user.VerifyPassword(request.OldPassword))
            {
                await tx.RollbackAsync(cancellationToken);
                return Result.Conflict("Old password is incorrect");
            }

            // Update the provider first. If the local database save then fails, restore the old provider password below.
            var providerRes = await providerPasswordService.ChangePasswordAsync(user.Email, request.NewPassword);
            if (!providerRes.IsSuccess)
            {
                await tx.RollbackAsync(cancellationToken);
                logger.LogWarning(
                    "For change password operation, failed to change password for userid : {UserId}. Error: {Error}",
                    user.Id, providerRes.Errors.FirstOrDefault());
                return Result.Conflict(providerRes.Errors.FirstOrDefault());
            }

            providerPasswordChanged = true;
            user.ChangePassword(cryptographyService.Hash(request.NewPassword));
            await userRepository.UpdateAsync(user, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return Result.Success();
        }
        catch (Exception e)
        {
            // Roll back local changes before compensating for a successful provider update.
            try
            {
                await tx.RollbackAsync(cancellationToken);
            }
            catch (Exception rollbackException)
            {
                logger.LogError(
                    rollbackException,
                    "Failed to rollback database transaction for user {UserId}",
                    request.UserId);
            }

            if (providerPasswordChanged)
            {
                // This is a best-effort compensation, not a distributed transaction. Log failures so they can be investigated.
                var rollbackResult = await RollbackProviderPasswordChangeAsync(userEmail!, request.OldPassword);
                if (!rollbackResult.IsSuccess)
                {
                    logger.LogError(
                        "Failed to rollback password change in provider for user {UserId}. Error: {Error}",
                        request.UserId,
                        rollbackResult.Errors.FirstOrDefault());
                }
            }

            logger.LogError(e, "An error occurred while changing password");
            throw;
        }
    }
    
    private async Task<Result> RollbackProviderPasswordChangeAsync(string email, string oldPassword)
    {
        try
        {
            var rollbackResult = await providerPasswordService.RollbackPasswordChangeAsync(email, oldPassword);
            if (rollbackResult.IsSuccess) return Result.Success();
            logger.LogError(
                "Failed to rollback password change in provider for email {Email}: {Error}",
                email,
                rollbackResult.Errors.FirstOrDefault());
            return Result.Conflict(rollbackResult.Errors.FirstOrDefault());

        }
        catch (Exception e)
        {
            logger.LogError(e, "Failed to rollback password change in provider for email {Email}", email);
            return Result.Error("Failed to rollback password change in provider");
        }
    }
}