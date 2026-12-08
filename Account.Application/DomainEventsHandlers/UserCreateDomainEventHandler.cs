using Account.Contracts.Saga.UserRegisterSagaEvents.Events;
using Account.Contracts.Events.External;
using Account.Domain.DTOs;
using Account.Domain.Entities;
using Account.Domain.Events;
using Account.Domain.Interfaces;
using Ardalis.SharedKernel;
using MediatR;

namespace Account.Application.DomainEventsHandlers;

public class UserCreateDomainEventHandler(
    IOutboxEventPublisher publisher,
    IRepository<LoginAudit> loginAuditRepository) : INotificationHandler<UserCreatedDomainEvent>
{
    public async Task Handle(UserCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        await loginAuditRepository.AddAsync(LoginAudit.Create(new CreateLoginAuditParams
        {
            UserId = notification.UserId,
            Email = notification.Email,
            IpAddress = notification.IpAddress,
            UserAgent = notification.UserAgent,
            LoggedInAt = DateTime.UtcNow,
        }), cancellationToken);

        var correlationId = Guid.NewGuid();

        await publisher.AddOutboxEventAsync(new UserRegisterSagaStartedIntegrationEvent()
        {
            CorrelationId = correlationId,
            UserId = notification.UserId,
            Email = notification.Email,
            IsEmailConfirmed = notification.IsEmailConfirmed,
            PhoneNumber = notification.PhoneNumber,
            Name = notification.Name,
            Surname = notification.Surname,
            Language = notification.Language switch
            {
                AppUser.LanguageType.en => Contracts.Common.LanguageType.en,
                AppUser.LanguageType.ua => Contracts.Common.LanguageType.ua,
                AppUser.LanguageType.ru => Contracts.Common.LanguageType.ru,
                _ => throw new ArgumentOutOfRangeException(nameof(notification.Language))
            }
        }, cancellationToken);

        await publisher.AddOutboxEventAsync(new UserRegisteredIntegrationEvent
        {
            CorrelationId = correlationId,
            UserId = notification.UserId,
            Email = notification.Email,
            PhoneNumber = notification.PhoneNumber,
            IsEmailConfirmed = notification.IsEmailConfirmed,
            Name = notification.Name,
            Surname = notification.Surname,
            Language = notification.Language switch
            {
                AppUser.LanguageType.en => Contracts.Common.LanguageType.en,
                AppUser.LanguageType.ua => Contracts.Common.LanguageType.ua,
                AppUser.LanguageType.ru => Contracts.Common.LanguageType.ru,
                _ => throw new ArgumentOutOfRangeException(nameof(notification.Language))
            }
        }, cancellationToken);
    }
}