using System.Text.Json.Serialization;

namespace Account.Application.Features.Account.ChangePassword.ChangePasswordByToken;

public class ChangePasswordByTokenResult
{
    [JsonPropertyName("isPasswordChanged")]
    public bool IsPasswordChanged { get; set; }
}