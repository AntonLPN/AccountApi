using AccountApi.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccountApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StorageController : ControllerBase
{
    [AuthorizeJWT]
    [HttpPost("upload-avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)] // 5 MB
    public async Task<IActionResult> UploadAvatar(IFormFile file, CancellationToken cancellationToken = default)
    {
        // Implementation for uploading avatar
        return Ok();
    }
}