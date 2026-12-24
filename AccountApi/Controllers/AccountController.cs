using System.Security.Claims;
using Account.Application.Features.Account.AccountInfo;
using Account.Application.Features.Account.ChangePassword;
using Account.Application.Features.Account.ConfirmEmail;
using Account.Application.Features.Account.UpdateAccountData;
using AccountApi.Authorization;
using AccountApi.Extensions;
using AccountApi.Models.RequestModels;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccountApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AccountController(IMediator mediator) : ControllerBase
{
    
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpGet("verify-email")]
    public async Task<IActionResult> ConfirmEmail([FromQuery] string token)
    {
        var cmd = new ConfirmEmailByTokenCommand(token);
        var res = await mediator.Send(cmd);
        if (!res.IsSuccess)
            return BadRequest(res.Errors);
        return Redirect(res.IsSuccess ? "/email-verified.html" : "/email-verification-failed.html");
    }
    
    [AuthorizeJWT]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPatch("update-account-data")]
    public async Task<IActionResult> UpdateAccountData([FromBody] UpdateAccountDataRequest model)
    {
        if (!TryGetUserId(out var userId))
        {
            return NotFound("UserId in credentials not found");
        }

        var res = await mediator.Send(new UpdateAccountDataCommand(
            userId,
            model.FirstName,
            model.LastName,
            model.Phone,
            model.IsTwoFactorEnable
        ));
        if (res.IsSuccess)
        {
            return Ok();
        }

        return this.HandleErrorResult(res);
    }

    [AuthorizeJWT]
    [ProducesResponseType<AccountInfoResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [HttpGet("get-account-info")]
    public async Task<IActionResult> GetAccountInfo()
    {
        var email = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(email))
            return NotFound("Email in credentials not found");

        var resInfo = await mediator.Send(new AccountInfoCommand(email));
        if (!resInfo.IsSuccess)
            return BadRequest(resInfo.Errors);

        return Ok(resInfo.Value);
    }

    
    [AuthorizeJWT]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPatch("update-password")]
    public async Task<IActionResult> UpdatePassword([FromBody] UpdatePasswordRequest model)
    {
        if (!TryGetUserId(out var userId))
        {
            return NotFound("UserId in credentials not found");
        }

        var res = await mediator.Send(new ChangePasswordCommand(userId, model.OldPassword, model.NewPassword));
        if (res.IsSuccess)
        {
            return Ok();
        }

        return this.HandleErrorResult(res);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue("sub"), out userId);
}