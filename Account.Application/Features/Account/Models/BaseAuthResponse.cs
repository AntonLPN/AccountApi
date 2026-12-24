using System.Text.Json.Serialization;
using Account.Domain.Models;

namespace Account.Application.Features.Account.Models;

public class BaseAuthResponse
{
    [JsonPropertyName("token")] public TokenResponse? Token { get; init; }
}