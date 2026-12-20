using Microsoft.Extensions.Logging;
using SaiMoryaCaterers.Application.Common.Interfaces;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;

    public EmailService(ILogger<EmailService> logger)
    {
        _logger = logger;
    }

    public Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        // SMTP / transactional email integration can be plugged in via configuration in production.
        _logger.LogInformation("Queued email to {Recipient} with subject {Subject}", toEmail, subject);
        return Task.CompletedTask;
    }
}
