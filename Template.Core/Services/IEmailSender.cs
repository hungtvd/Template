namespace Template.Core.Services;

public interface IEmailSender
{
    /// <summary>
    /// Send email message synchronously or asynchronously. Throws on fatal error.
    /// </summary>
    Task SendAsync(string to, string subject, string body, IEnumerable<string>? attachments = null, string? cc = null, string? bcc = null);
}
