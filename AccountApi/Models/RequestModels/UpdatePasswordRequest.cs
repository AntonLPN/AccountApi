using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AccountApi.Models.RequestModels;

public class UpdatePasswordRequest
{
    [Required]
    [JsonPropertyName("oldPassword")]
    public required string OldPassword { get; set; }

    [Required]
    [JsonPropertyName("newPassword")]
    public required string NewPassword { get; set; }
}