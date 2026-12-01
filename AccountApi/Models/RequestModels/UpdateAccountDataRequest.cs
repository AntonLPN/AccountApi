namespace AccountApi.Models.RequestModels;

public class UpdateAccountDataRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public bool IsTwoFactorEnable { get; set; }
}