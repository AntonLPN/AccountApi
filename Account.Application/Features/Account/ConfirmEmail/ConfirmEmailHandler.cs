using Account.Domain.Entities;
using Account.Domain.Repositories;
using Ardalis.GuardClauses;
using Ardalis.Result;
using Ardalis.SharedKernel;
using Microsoft.Extensions.Logging;

namespace Account.Application.Features.Account.ConfirmEmail;

public class ConfirmEmailHandler(
    ILogger<ConfirmEmailHandler> logger,
    IRepository<AppUser> userRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ConfirmEmailCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        Guard.Against.Null(request, nameof(request));
        Guard.Against.NullOrEmpty(request.UserId, nameof(request.UserId));
        try
        {
            var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
            if (user is null)
                return Result<bool>.NotFound("User not found");

            if (user.EmailConfirmed)
                return Result<bool>.Success(true);

            user.EmailConfirmed = true;
            await userRepository.UpdateAsync(user, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Email confirmed for user {UserId}", request.UserId);
            return Result<bool>.Success(true);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error confirming email for user {UserId}", request.UserId);
            throw;
        }
    }
}