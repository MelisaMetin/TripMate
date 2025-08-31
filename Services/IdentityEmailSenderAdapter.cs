using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace TripMate.Services
{
    public class IdentityEmailSenderAdapter : IEmailSender
    {
        private readonly IEmailService _email;
        public IdentityEmailSenderAdapter(IEmailService email) => _email = email;

        public Task SendEmailAsync(string email, string subject, string htmlMessage)
            => _email.SendEmailAsync(email, subject, htmlMessage);
    }
}
