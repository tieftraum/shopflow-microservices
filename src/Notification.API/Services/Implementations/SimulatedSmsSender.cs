using Notification.API.Services.Abstractions;

namespace Notification.API.Services.Implementations;

/// <summary>
/// Simulated SMS sender that logs to console instead of sending a real SMS.
/// In production, replace this with a Twilio or AWS SNS implementation.
/// </summary>
public class SimulatedSmsSender(ILogger<SimulatedSmsSender> logger) : ISmsSender
{
    public Task SendAsync(string phoneNumber, string message)
    {
        logger.LogInformation(
            "[SMS SIMULATED]\n" +
            "   To:      {PhoneNumber}\n" +
            "   Message: {Message}",
            phoneNumber, message);

        return Task.CompletedTask;
    }
}
