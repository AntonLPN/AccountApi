using System.Text.Json.Serialization;

namespace Account.Application.Features.Storage.GetAvatar;

public class GetAvatarResult

{
    [JsonPropertyName("content")] public required Stream Content { get; set; }
    [JsonPropertyName("contentType")] public required string ContentType { get; set; }
    [JsonPropertyName("contentLength")] public long ContentLength { get; set; }
    [JsonPropertyName("lastModified")] public DateTimeOffset? LastModified { get; set; }
}