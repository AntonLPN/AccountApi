using Account.Contracts.Common;

namespace Account.Contracts.Events.External.SyncUsers;

public class UserSynchronizationRespondIntegrationEvent
{
    public Guid CorrelationId { get; set; }
    public Guid? UserId { get; init; }
    public string Email { get; init; } = "";
    public string? PhoneNumber { get; set; }
    public bool IsEmailConfirmed { get; set; }
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public LanguageType Language { get; set; }
}