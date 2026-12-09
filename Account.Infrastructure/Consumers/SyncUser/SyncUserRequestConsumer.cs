using Account.Contracts.Events.External.SyncUsers;
using Account.Domain.Entities;
using Account.Domain.Interfaces;
using Account.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Account.Infrastructure.Consumers.SyncUser;

public class SyncUserRequestConsumer(
    ILogger<SyncUserRequestConsumer> logger,
    AppDbContext dbContext,
    IOutboxEventPublisher publisher)
    : IConsumer<UserSynchronizationRequestedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<UserSynchronizationRequestedIntegrationEvent> context)
    {
        var user = await dbContext.AppUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == context.Message.UserId, context.CancellationToken);
        if (user is null)
        {
            logger.LogWarning(
                "Received user synchronization response for user {UserId}, but the user does not exist in the local database.",
                context.Message.UserId);
            return;
        }

        await publisher.AddOutboxEventAsync(new UserSynchronizationRespondIntegrationEvent()
        {
            CorrelationId = context.Message.CorrelationId,
            UserId = context.Message.UserId,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Name = user.Name,
            Surname = user.Surname,
            IsEmailConfirmed = user.EmailConfirmed,
            Language = user.Language switch
            {
                AppUser.LanguageType.en => Contracts.Common.LanguageType.en,
                AppUser.LanguageType.ua => Contracts.Common.LanguageType.ua,
                AppUser.LanguageType.ru => Contracts.Common.LanguageType.ru,
                _ => Contracts.Common.LanguageType.en
            }
        }, context.CancellationToken);
        
    }
}