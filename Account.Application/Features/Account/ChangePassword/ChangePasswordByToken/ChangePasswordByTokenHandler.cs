using Account.Domain.Entities;
using Account.Domain.Interfaces;
using Account.Domain.Repositories;
using Account.Domain.Specifications;
using Account.Domain.ValueObjects;
using Ardalis.Result;
using Ardalis.SharedKernel;
using Microsoft.Extensions.Logging;

namespace Account.Application.Features.Account.ChangePassword.ChangePasswordByToken;

public class ChangePasswordByTokenHandler(
    ILogger<ChangePasswordByTokenHandler> logger,
    IRepository<AppUser> userRepository,
    IPreAuthTokenService preAuthTokenService,
    IProviderPasswordService providerPasswordService,
    ICryptography cryptographyService,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ChangePasswordByTokenCommand, Result<ChangePasswordByTokenResult>>
{
    public async Task<Result<ChangePasswordByTokenResult>> Handle(ChangePasswordByTokenCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(request.Email, nameof(request.Email));
        ArgumentException.ThrowIfNullOrEmpty(request.Password, nameof(request.Password));
        ArgumentException.ThrowIfNullOrEmpty(request.PendingToken, nameof(request.PendingToken));

        var normalizedEmail = Email.Create(request.Email);
        var tx = await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var user = await userRepository.FirstOrDefaultAsync(
                new UserByEmailWithAuthorizedApiKeysSpec(normalizedEmail), cancellationToken);
            if (user == null)
            {
                logger.LogWarning(
                    "For change password operation, User not found with email: {MaskedEmail}",
                    MaskedEmail.Create(normalizedEmail));
                return Result<ChangePasswordByTokenResult>.Conflict("");//for safety wee don't return user not found
            }
            
            if (!await preAuthTokenService.ValidateAndConsumePendingTokenAsync(request.PendingToken, normalizedEmail))
                return Result<ChangePasswordByTokenResult>.Conflict("Invalid token");

            var providerRes = await providerPasswordService.ChangePasswordAsync(normalizedEmail, request.Password);
            if (!providerRes.IsSuccess)
            {
                logger.LogWarning(
                    "For change password operation, failed to change password for userid : {UserId}. Error: {Error}",
                    user.Id, providerRes.Errors.FirstOrDefault());
                return Result<ChangePasswordByTokenResult>.Conflict(providerRes.Errors.FirstOrDefault());
            }

            user.ChangePassword(cryptographyService.Hash(request.Password));
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return Result<ChangePasswordByTokenResult>.Success(new ChangePasswordByTokenResult
            {
                IsPasswordChanged = true
            });
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error occurred while handling ChangePasswordCommand for email {Email}",
                MaskedEmail.Create(normalizedEmail));
            throw;
        }
    }
}