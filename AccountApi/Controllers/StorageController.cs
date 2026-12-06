using System.Security.Claims;
using Account.Application.Features.Storage.AddAvatar;
using AccountApi.Authorization;
using AccountApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AccountApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StorageController(IMediator mediator) : ControllerBase
{
    [AuthorizeJWT]
    [HttpPost("upload-avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)] // 5 MB
    public async Task<IActionResult> UploadAvatar(IFormFile? file, CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded.");

        if (!TryGetUserId(out var userId))
            return Unauthorized();
        await using var stream = file.OpenReadStream();
        var command = new AddAvatarCommand(userId, stream, file.ContentType, file.Length);
        var res = await mediator.Send(command, cancellationToken);
        if (res.IsSuccess)
            return Ok();
        return this.HandleErrorResult(res);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue("sub"), out userId);
}