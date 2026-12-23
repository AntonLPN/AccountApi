using System.Web;
using Account.Domain.Interfaces;
using Account.Domain.Models;
using Account.Infrastructure.Configuration;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Polly;

namespace Account.Infrastructure.Services.Email;

public class EmailService(
    IConfiguration configuration,
    ILogger<EmailService> logger,
    IOptions<AppUrlOptions> appUrlOptions) : IEmail
{
    private readonly EmailConfig _emailConfig =
        configuration.GetSection("Messaging:Email").Get<EmailConfig>()
        ?? throw new InvalidOperationException("Email configuration is missing.");

    private readonly IAsyncPolicy<bool> _emailRetryPolicy = PollyPolicies.GetEmailRetryWithCircuitBreaker();

    private void ValidateConfiguration()
    {
        ArgumentException.ThrowIfNullOrEmpty(_emailConfig.HostName, nameof(_emailConfig.HostName));
        ArgumentException.ThrowIfNullOrEmpty(_emailConfig.Email, nameof(_emailConfig.Email));
#if Release
        ArgumentException.ThrowIfNullOrEmpty(_emailConfig.Password, nameof(_emailConfig.Password));
#endif
    }

    private Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody,
        CancellationToken cancellationToken = default)
    {
        ValidateConfiguration();
        var bodyBuilder = new BodyBuilder()
        {
            HtmlBody = htmlBody
        };
        MimeMessage msg = new MimeMessage();
        msg.From.Add(new MailboxAddress(_emailConfig.OwnerName, _emailConfig.Email!));
        msg.To.Add(new MailboxAddress(toEmail, toEmail));
        msg.Subject = subject;
        msg.Body = bodyBuilder.ToMessageBody();
        return _emailRetryPolicy.ExecuteAsync(async ct =>
        {
            try
            {
                return await SendMessageSmtp(msg, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                logger.LogError(e, "An error occurred while sending email to {ToEmail}", toEmail);
                throw; // Polly перехватит исключение и сделает повтор
            }
        }, cancellationToken);
    }

    public async Task<bool> SendWelcomeEmail(string toEmail, CancellationToken cancellationToken = default)
    {
        var htmlTemplate = GetEmailTemplateAsync("WelcomeTemplate.html");
        ArgumentException.ThrowIfNullOrEmpty(htmlTemplate);
        return await SendEmailAsync(
            toEmail,
            "Welcome to " + _emailConfig.OwnerName,
            htmlTemplate,
            cancellationToken);
    }

    public async Task<bool> SendNewDeviceLoginEmail(SuspiciousDevice suspiciousDevice,
        CancellationToken cancellationToken = default)
    {
        var htmlTemplate = GetEmailTemplateAsync("SuspiciousLoginTemplate.html");
        ArgumentException.ThrowIfNullOrEmpty(htmlTemplate);
        var body = htmlTemplate
            .Replace("{{DEVICE_NAME}}", suspiciousDevice.DeviceName)
            .Replace("{{IP_ADDRESS}}", suspiciousDevice.IpAddress)
            .Replace("{{DATE_TIME}}", suspiciousDevice.LoginTime.ToString("dd.MM.yyyy, HH:mm 'UTC'"))
            .Replace("{{USER_AGENT}}", suspiciousDevice.UserAgent);
        return await SendEmailAsync(
            suspiciousDevice.ToEmail,
            "New Device Login — " + _emailConfig.OwnerName,
            body,
            cancellationToken);
    }

    public async Task<bool> SendLogoutNotificationEmail(LogoutNotification logoutNotification,
        CancellationToken cancellationToken = default)
    {
        var htmlTemplate = GetEmailTemplateAsync("LogoutTemplate.html");
        ArgumentException.ThrowIfNullOrEmpty(htmlTemplate);
        var body = htmlTemplate
            .Replace("{{IP_ADDRESS}}", logoutNotification.IpAddress)
            .Replace("{{DATE_TIME}}", logoutNotification.LogoutTime.ToString("dd.MM.yyyy, HH:mm 'UTC'"))
            .Replace("{{USER_AGENT}}", logoutNotification.UserAgent);
        return await SendEmailAsync(
            logoutNotification.ToEmail,
            "You have been logged out — " + _emailConfig.OwnerName,
            body,
            cancellationToken);
    }

    public async Task<bool> SendOtpCodeAsync(string toEmail, string otpCode,
        CancellationToken cancellationToken = default)
    {
        var htmlTemplate = GetEmailTemplateAsync("OtpCodeTemplate.html");
        ArgumentException.ThrowIfNullOrEmpty(htmlTemplate);
        var body = htmlTemplate.Replace("{{CODE}}", otpCode);
        return await SendEmailAsync(
            toEmail,
            "Your OTP Code — " + _emailConfig.OwnerName,
            body,
            cancellationToken);
    }

    public async Task<bool> SendPasswordChangedEmailAsync(string toEmail, CancellationToken cancellationToken = default)
    {
        var htmlTemplate = GetEmailTemplateAsync("PasswordChangedTemplate.html");
        ArgumentException.ThrowIfNullOrEmpty(htmlTemplate);

        return await SendEmailAsync(
            toEmail,
            "Password Changed — " + _emailConfig.OwnerName,
            htmlTemplate,
            cancellationToken);
    }

    public async Task<bool> SendVerificationEmailAsync(string toEmail, string token,
        CancellationToken cancellationToken = default)
    {
        var options = appUrlOptions.Value;
        var builder = new UriBuilder(new Uri(new Uri(options.PublicBaseUrl), options.VerifyEmailPath));
        var query = HttpUtility.ParseQueryString(builder.Query);
        query["token"] = token;
        builder.Query = query.ToString();
        var verificationUrl = builder.Uri.ToString();

        var htmlTemplate = GetEmailTemplateAsync("EmailConfirmation.html");
        ArgumentException.ThrowIfNullOrEmpty(htmlTemplate);
        var body = htmlTemplate.Replace("{{LINK}}", verificationUrl);

        return await SendEmailAsync(
            toEmail,
            "Confirm your email address - " + _emailConfig.OwnerName,
            body, cancellationToken);
    }

    private async Task<bool> SendMessageSmtp(MimeMessage message, CancellationToken cancellationToken = default)
    {
        var socketOptions = _emailConfig.Port == 25
            ? MailKit.Security.SecureSocketOptions.None
            : MailKit.Security.SecureSocketOptions.Auto;
        using var client = new SmtpClient();
        await client.ConnectAsync(_emailConfig.HostName!, _emailConfig.Port, socketOptions, cancellationToken);
        if (!string.IsNullOrWhiteSpace(_emailConfig.Password))
        {
            await client.AuthenticateAsync(_emailConfig.Email!, _emailConfig.Password!, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(false, cancellationToken);
        return true;
    }

    private static string GetEmailTemplateAsync(string templateName)
    {
        var assembly = typeof(EmailService).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .SingleOrDefault(n => n.EndsWith(templateName, StringComparison.OrdinalIgnoreCase));

        if (resourceName == null)
        {
            var available = string.Join(", ", assembly.GetManifestResourceNames());
            throw new InvalidOperationException($"Email template resource not found. Available resources: {available}");
        }

        using var stream = assembly.GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException($"Email template resource not found: {resourceName}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
