using System.Security.Claims;
using Account.Application.Features.Account.ChangePassword;
using Account.Application.Features.Account.ChangePassword.ChangePasswordByToken;
using Account.Application.Features.Account.ConfirmEmail;
using Account.Application.Features.Account.CreateApiKey;
using Account.Application.Features.Account.DeleteApiKey;
using Account.Application.Features.Account.ForgotPassword;
using Account.Application.Features.Account.Login;
using Account.Application.Features.Account.Logout;
using Account.Application.Features.Account.OtpCodeVerification;
using Account.Application.Features.Account.ProviderLogin;
using Account.Application.Features.Account.ProvidersRegister;
using Account.Application.Features.Account.Register;
using Account.Application.Features.Account.ResendOtpCode;
using Account.Application.Features.SendOtpCode;
using Account.Domain.Enums;
using AccountApi.Authorization;
using AccountApi.Extensions;
using AccountApi.Helpers;
using AccountApi.Models.RequestModels;
using AccountApi.Models.ResponseModels;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AccountApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController(IMediator mediator) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterUserResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Register([FromBody] RegisterModelRequest model, CancellationToken ct = default)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var regCmd = new RegisterCommand(AuthProvider.LocalProvider,
            model.Email, false,
            model.Password,
            model.Name,
            model.Surname,
            model.ReferralCode,
            ipAddress,
            userAgent,
            model.PhoneNumber,
            model.Language);
        var res = await mediator.Send(regCmd, ct);
        if (res.IsSuccess)
            return Ok(res.Value);

        return this.HandleErrorResult(res);
    }

    [AllowAnonymous]
    [HttpPost("google-register")]
    [ProducesResponseType(typeof(ProviderRegisterResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GoogleRegister([FromBody] GoogleRegisterRequest model)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var regCmd = new ProviderRegisterCommand(model.Token, model.ReferralCode, AuthProvider.Google, ipAddress,
            userAgent, model.Language);
        var res = await mediator.Send(regCmd);
        if (!res.IsSuccess)
            return BadRequest(res.Errors);

        SetRefreshTokenCookie(res.Value?.Token?.RefreshToken);
        return Ok(res.Value);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginUserResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginModelRequest model,
        CancellationToken cancellationToken = default)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var loginCmd = new LoginCommand(model.Email, model.Password, ipAddress, userAgent);
        var res = await mediator.Send(loginCmd, cancellationToken);

        if (!res.IsSuccess)
            return BadRequest();

        if (!res.Value.IsMfaRequired)
            SetRefreshTokenCookie(res.Value?.Token?.RefreshToken);
        return Ok(res.Value);
    }

    [AllowAnonymous]
    [HttpPost("google-login")]
    [ProducesResponseType(typeof(ProviderLoginResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] GoogleLoginModelRequest model,
        CancellationToken cancellationToken = default)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var loginCmd = new ProviderLoginCommand(model.Token, AuthProvider.Google, ipAddress, userAgent);
        var res = await mediator.Send(loginCmd, cancellationToken);

        if (res.Status == Ardalis.Result.ResultStatus.Unauthorized)
            return Unauthorized();
        if (!res.IsSuccess)
            return BadRequest(res.Errors);

        SetRefreshTokenCookie(res.Value?.Token?.RefreshToken);
        return Ok(res.Value);
    }

    [AuthorizeJWT]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody] LogoutModelRequest model,
        CancellationToken cancellationToken = default)
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var logoutCmd = new LogoutCommand(emailClaim, model.RefreshToken, ipAddress, userAgent);
        var res = await mediator.Send(logoutCmd, cancellationToken);

        if (res.Status == Ardalis.Result.ResultStatus.Unauthorized)
            return Unauthorized();
        if (!res.IsSuccess)
            return BadRequest(res.Errors);

        return Ok();
    }


    [PreAuthOnly]
    [HttpPost("change-password-otp-code-verification")]
    [ProducesResponseType(typeof(OtpConfirmationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EnableRateLimiting(RateLimiterPolices.VerifyOtpPolicy)]
    public async Task<IActionResult> ChangePasswordOtpCodeVerification([FromBody] OtpCodeVerificationRequestModel model,
        CancellationToken cancellationToken = default)
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");

        var cmd = new OtpCodeVerificationCommand(emailClaim, model.OtpCode);
        var res = await mediator.Send(cmd, cancellationToken);
        if (!res.IsSuccess)
            return BadRequest(res.Errors);

        res.Value?.Token?.RefreshToken = null;
        return Ok(res.Value);
    }

    [PreAuthOnly]
    [HttpPost("otp-code-resend")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EnableRateLimiting(RateLimiterPolices.VerifyOtpPolicy)]
    public async Task<IActionResult> ResendOtpCode()
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");

        var res = await mediator.Send(new ResendOtpCodeCommand(emailClaim));
        return this.HandleErrorResult(res);
    }

    [AllowAnonymous]
    [HttpPost("request-otp-code")]
    [ProducesResponseType(typeof(GenerateOtpCodeResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GenerateOtpCode([FromBody] GenerateOtpCodeRequestModel model)
    {
        var res = await mediator.Send(new GenerateOtpCodeCommand(model.Email));
        return this.HandleErrorResult(res);
    }

    [PreAuthOnly]
    [HttpPost("otp-code-verification")]
    [ProducesResponseType(typeof(OtpConfirmationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EnableRateLimiting(RateLimiterPolices.VerifyOtpPolicy)]
    public async Task<IActionResult> OtpCodeVerification([FromBody] OtpCodeVerificationRequestModel model,
        CancellationToken cancellationToken = default)
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");

        var cmd = new OtpCodeVerificationCommand(emailClaim, model.OtpCode);
        var res = await mediator.Send(cmd, cancellationToken);
        if (!res.IsSuccess)
            return BadRequest(res.Errors);

        SetRefreshTokenCookie(res.Value?.Token?.RefreshToken);
        return Ok(res.Value);
    }

    [AuthorizeJWT]
    [HttpPost("auth-request-otp-code")]
    [ProducesResponseType(typeof(GenerateOtpCodeResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AuthorizeGenerateOtpCode(CancellationToken cancellationToken = default)
    {
        var email = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest("User not found");
        var res = await mediator.Send(new GenerateOtpCodeCommand(email), cancellationToken);
        if (res.IsSuccess)
            return Ok();
        return this.HandleErrorResult(res);
    }


    [AuthorizeJWT]
    [HttpPost("auth-otp-code-verification")]
    [ProducesResponseType(typeof(OtpConfirmationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EnableRateLimiting(RateLimiterPolices.VerifyOtpPolicy)]
    public async Task<IActionResult> AuthOtpCodeVerification([FromBody] OtpCodeVerificationRequestModel model,
        CancellationToken cancellationToken = default)
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");

        var cmd = new OtpCodeVerificationCommand(emailClaim, model.OtpCode);
        var res = await mediator.Send(cmd, cancellationToken);
        if (res.IsSuccess)
            return Ok("OTP code verified successfully");
        return this.HandleErrorResult(res);
    }

    [AuthorizeJWT]
    [HttpPost("confirm-email-by-otp")]
    [ProducesResponseType(typeof(OtpConfirmationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EnableRateLimiting(RateLimiterPolices.VerifyOtpPolicy)]
    public async Task<IActionResult> ConfirmEmailByOtp([FromBody] OtpCodeVerificationRequestModel model,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return NotFound("UserId in credentials not found");
        }

        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");

        var cmd = new OtpCodeVerificationCommand(emailClaim, model.OtpCode);
        var res = await mediator.Send(cmd, cancellationToken);
        if (!res.IsSuccess) return this.HandleErrorResult(res);
        var confirmEmailRes = await mediator.Send(new ConfirmEmailCommand(userId), cancellationToken);
        if (!confirmEmailRes.IsSuccess)
            return this.HandleErrorResult(confirmEmailRes);
        return Ok("OTP code verified successfully");
    }

    [AuthorizeJWT]
    [HttpPost("auth-otp-code-resend")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EnableRateLimiting(RateLimiterPolices.VerifyOtpPolicy)]
    public async Task<IActionResult> AuthorizeResendOtpCode(CancellationToken cancellationToken = default)
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");

        var res = await mediator.Send(new ResendOtpCodeCommand(emailClaim), cancellationToken);
        return this.HandleErrorResult(res);
    }


    //flow forgot-password (generate otp under the hood)-> change-password-otp-code-verification ->change-password
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ForgotPasswordResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestModel model,
        CancellationToken cancellationToken = default)
    {
        var forgotPasswordCommand = new ForgotPasswordCommand(model.Email);
        var res = await mediator.Send(forgotPasswordCommand, cancellationToken);
        if (!res.IsSuccess)
            return BadRequest(res.Errors);

        return Ok(res.Value);
    }

    [AuthorizeJWT]
    [HttpPost("change-password")]
    [ProducesResponseType(typeof(ChangePasswordByTokenResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestModel model,
        CancellationToken cancellationToken = default)
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");
        var cmd = new ChangePasswordByTokenCommand(emailClaim, model.NewPassword, model.PendingToken);
        var res = await mediator.Send(cmd, cancellationToken);
        return Ok(res.Value);
    }

    [AuthorizeJWT]
    [HttpPost("create-api-key")]
    [ProducesResponseType(typeof(CreateApiKeyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateApiKey(CancellationToken cancellationToken = default)
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");
        var cmd = new CreateApiKeyCommand(emailClaim);
        var res = await mediator.Send(cmd, cancellationToken);
        if (!res.IsSuccess)
            return BadRequest(res.Errors);

        return Ok(new CreateApiKeyResponse
        {
            ApiKey = res.Value
        });
    }

    [AuthorizeJWT]
    [HttpPost("delete-api-key")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteApiKey([FromBody] DeleteApiKeyRequest model,
        CancellationToken cancellationToken = default)
    {
        var emailClaim = User.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(emailClaim))
            return BadRequest("User not found");
        var cmd = new DeleteApiKeyCommand(emailClaim, model.ApiKey);
        var res = await mediator.Send(cmd, cancellationToken);
        if (!res.IsSuccess)
            return BadRequest(res.Errors);
        return res.Value switch
        {
            false => BadRequest("Api key not found"),
            true => Ok()
        };
    }

    private void SetRefreshTokenCookie(string? refreshToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
            return;

        Response.Cookies.Append("refreshToken", refreshToken, WebSettings.GetCookieOptions());
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue("sub"), out userId);
}