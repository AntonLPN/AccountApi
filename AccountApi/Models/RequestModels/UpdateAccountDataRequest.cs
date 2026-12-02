using System.Text.Json.Serialization;

namespace AccountApi.Models.RequestModels;

public class UpdateAccountDataRequest
{
    [JsonPropertyName("name")] public string? FirstName { get; set; }
    [JsonPropertyName("surname")] public string? LastName { get; set; }
    [JsonPropertyName("phone")] public string? Phone { get; set; }

    [JsonPropertyName("isTwoFactorEnabled")]
    public bool IsTwoFactorEnable { get; set; }
}