using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Portfolio.Models;
using Portfolio.Models.Settings;

namespace Portfolio.Services;

public class SmtpContactEmailSender : IContactEmailSender
{
    private readonly EmailSettings _settings;

    public SmtpContactEmailSender(IOptions<EmailSettings> options)
    {
        _settings = options.Value;
    }

    public bool IsEnabled => _settings.Enabled;

    public async Task SendAsync(ContactMessageModel message, string recipient, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
        {
            throw new InvalidOperationException("Contact form is disabled.");
        }

        var name = string.Join(' ', new string(message.Name.Select(c => char.IsControl(c) ? ' ' : c).ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

        using var mail = new MailMessage
        {
            From = new MailAddress(_settings.FromAddress, _settings.FromDisplayName),
            Subject = $"Wiadomość ze strony: {name}",
            Body = $"{message.Message.Trim()}\n\n--\n{name} <{message.Email}>"
        };
        mail.To.Add(recipient);
        mail.ReplyToList.Add(new MailAddress(message.Email, name));

        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_settings.User, _settings.Password)
        };

        await client.SendMailAsync(mail, cancellationToken);
    }
}
