using System.Security.Claims;
using Account.Application.Features.Storage.AddAvatar;
using Account.Application.Features.Storage.DeleteAvatar;
using Account.Application.Features.Storage.GetAvatar;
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
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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

    [AuthorizeJWT]
    [HttpGet("get-avatar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvatar(CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var command = new GetAvatarCommand(userId);
        var res = await mediator.Send(command, cancellationToken);
        if (res.IsSuccess)
        {
            var avatarResult = res.Value;
            return File(avatarResult.Content, avatarResult.ContentType, enableRangeProcessing: false);
            // false (как для аватара): картинка профиля весит единицы или десятки килобайт 
            //     — докачивать её по кускам или перематывать не нужно, она скачивается целиком за один запрос.
            // true (актуально для тяжёлых файлов / медиа / больших архивов / в перспективе больших файлов)
        }

        return this.HandleErrorResult(res);
    }

    [AuthorizeJWT]
    [HttpDelete("delete-avatar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        var res = await mediator.Send(new DeleteAvatarCommand(userId), cancellationToken);
        if (res.IsSuccess)
        {
            return Ok();
        }

        return this.HandleErrorResult(res);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue("sub"), out userId);
}