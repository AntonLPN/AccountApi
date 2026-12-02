using Account.Domain.Entities;
using Ardalis.GuardClauses;
using Ardalis.Result;
using Ardalis.SharedKernel;
using Microsoft.Extensions.Logging;

namespace Account.Application.Features.Account.UpdateAccountData;

public class UpdateAccountDataHandler(ILogger<UpdateAccountDataHandler> logger, IRepository<AppUser> repository)
    : ICommandHandler<UpdateAccountDataCommand, Result>
{
    public async Task<Result> Handle(UpdateAccountDataCommand request, CancellationToken cancellationToken)
    {
        Guard.Against.NullOrEmpty(request.UserId, nameof(request.UserId));
        try
        {
            var user = await repository.GetByIdAsync(request.UserId, cancellationToken);

            if (user == null)
            {
                return Result.NotFound("User not found");
            }

            // Update user properties based on the request
            user.Name = request.FirstName ?? user.Name;
            user.Surname = request.LastName ?? user.Surname;
            user.PhoneNumber = request.Phone ?? user.PhoneNumber;
            user.IsTwoFactorEnabled = request.IsTwoFactorEnable;
            await repository.UpdateAsync(user, cancellationToken);

            return Result.Success();
        }
        catch (Exception e)
        {
            logger.LogError(e, "An error occurred while updating account data for user {UserId}", request.UserId);
            throw;
        }
    }
}