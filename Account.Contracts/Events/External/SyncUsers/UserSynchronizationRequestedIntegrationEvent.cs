namespace Account.Contracts.Events.External.SyncUsers;

public class UserSynchronizationRequestedIntegrationEvent
{
    public Guid CorrelationId { get; set; }
    public Guid UserId { get; set; }

    public UserSynchronizationRequestedIntegrationEvent(Guid userId, Guid correlationId)
    {
        this.UserId = userId;
        this.CorrelationId = correlationId;
    }
}