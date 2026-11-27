using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.DTOs
{
    public class EmailSettings
    {
        public MailjetSettings Mailjet { get; set; } = new();
    }

    public class MailjetSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = string.Empty;
    }

    public class SendEmailRequest
    {
        public List<EmailMessage> Messages { get; set; } = new();
    }

    public class EmailMessage
    {
        public EmailContact From { get; set; } = null!;
        public List<EmailContact> To { get; set; } = new();
        public string Subject { get; set; } = null!;
        public string TextPart { get; set; } = null!;
        public string HTMLPart { get; set; } = null!;
    }

    public class EmailContact
    {
        public string Email { get; set; } = null!;
        public string Name { get; set; } = null!;
    }
}
