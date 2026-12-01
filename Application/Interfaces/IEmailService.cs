using System.Threading.Tasks;

namespace AspnetStarterApp.Application.Interfaces
{
    public interface IEmailService
    {
        bool IsConfigured { get; }
        Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody);
    }
}
