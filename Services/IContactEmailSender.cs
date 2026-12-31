using Portfolio.Models;

namespace Portfolio.Services;

public interface IContactEmailSender
{
    bool IsEnabled { get; }
    Task SendAsync(ContactMessageModel message, string recipient, CancellationToken cancellationToken = default);
}
