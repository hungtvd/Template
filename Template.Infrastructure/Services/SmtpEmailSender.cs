using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Template.Core.Services;

namespace Template.Infrastructure.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    public SmtpEmailSender(IConfiguration config) => _config = config;

    public async Task SendAsync(string to, string subject, string body, IEnumerable<string>? attachments = null, string? cc = null, string? bcc = null)
    {
        var section = _config.GetSection("Smtp");
        var host = section.GetValue<string>("Host");
        var port = section.GetValue<int>("Port");
        var user = section.GetValue<string>("User");
        var pass = section.GetValue<string>("Pass");
        var from = section.GetValue<string>("From");
        var enableSsl = section.GetValue<bool>("EnableSsl");

        using var message = new MailMessage();
        message.From = new MailAddress(from);
        message.To.Add(to);
        if (!string.IsNullOrWhiteSpace(cc)) message.CC.Add(cc);
        if (!string.IsNullOrWhiteSpace(bcc)) message.Bcc.Add(bcc);
        message.Subject = subject;
        message.Body = body;
        message.IsBodyHtml = true;

        if (attachments != null)
        {
            foreach (var path in attachments)
            {
                if (File.Exists(path))
                {
                    message.Attachments.Add(new Attachment(path));
                }
            }
        }

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            Credentials = new NetworkCredential(user, pass)
        };

        // SmtpClient does not have SendMailAsync in older frameworks; .NET provides Task-based wrapper
        await client.SendMailAsync(message);
    }
}
