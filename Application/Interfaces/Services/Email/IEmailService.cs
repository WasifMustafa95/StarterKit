using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces.Services.Email
{
    public interface IEmailService
    {
        Task SendAsync(
            string toEmail,
            string toName,
            string subject,
            string htmlBody,
            string? textBody = null,
            CancellationToken cancellationToken = default);

        Task SendPasswordResetCodeAsync(
            string toEmail,
            string toName,
            string code,
            CancellationToken cancellationToken = default);
    }
}
