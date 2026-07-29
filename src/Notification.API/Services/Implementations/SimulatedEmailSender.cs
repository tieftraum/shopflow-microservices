using Notification.API.Services.Abstractions;

namespace Notification.API.Services.Implementations;

/// <summary>
/// Simulated email sender that logs to console instead of sending a real email.
/// In production, replace this with a SendGrid, Mailgun, or SMTP implementation.
/// </summary>
public class SimulatedEmailSender(ILogger<SimulatedEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string toEmail, string toName, string subject, string body)
    {
        logger.LogInformation(
            "[EMAIL SIMULATED]\n" +
            "   To:      {ToName} <{ToEmail}>\n" +
            "   Subject: {Subject}\n" +
            "   Body:    {Body}",
            toName, toEmail, subject, body);

        return Task.CompletedTask;
    }
}
