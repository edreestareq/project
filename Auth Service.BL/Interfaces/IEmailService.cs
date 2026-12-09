namespace Auth_Service.BL.Interfaces;

public interface IEmailService
{
    bool IsConfigured { get; }
    Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody);
}
