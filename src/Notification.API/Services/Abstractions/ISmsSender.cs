namespace Notification.API.Services.Abstractions;

/// <summary>
/// Abstraction for sending SMS messages.
///
/// SWAP GUIDE: Replace SimulatedSmsSender with a real implementation:
///   - Twilio: inject TwilioRestClient, call MessageResource.CreateAsync(...)
///   - AWS SNS: inject AmazonSimpleNotificationServiceClient
///   - Vonage: inject VonageClient, call SmsClient.SendAnSmsAsync(...)
///
/// Since this is an interface, the consumer (OrderPlacedConsumer) does not
/// care which provider is used.
/// </summary>
public interface ISmsSender
{
    Task SendAsync(string phoneNumber, string message);
}
