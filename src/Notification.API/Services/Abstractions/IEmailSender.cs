namespace Notification.API.Services.Abstractions;

/// <summary>
/// Abstraction for sending emails.
///
/// SWAP GUIDE: Replace SimulatedEmailSender with a real implementation:
///   - SendGrid: inject SendGridClient, call client.SendEmailAsync(msg)
///   - MailKit: inject SmtpClient, call client.SendAsync(message)
///   - AWS SES: inject AmazonSimpleEmailServiceClient
///
/// Since this is an interface, swapping providers requires no changes
/// to the consumer (OrderPlacedConsumer) or any other code.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(string toEmail, string toName, string subject, string body);
}
