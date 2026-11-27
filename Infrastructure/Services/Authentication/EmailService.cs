using Application.DTOs;
using Application.Interfaces.Services.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Runtime;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Infrastructure.Services.Authentication
{
    public sealed class EmailService(HttpClient httpClient, 
                                     IOptions<EmailSettings> options,
                                     ILogger<EmailService> logger) : IEmailService
    {
        private readonly MailjetSettings _settings = options.Value.Mailjet;

        public async Task SendAsync(string toEmail,
                                    string toName,
                                    string subject,
                                    string htmlBody,
                                    string? textBody = null,
                                    CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(toEmail);
            ArgumentException.ThrowIfNullOrWhiteSpace(subject);
            ArgumentException.ThrowIfNullOrWhiteSpace(htmlBody);

            var request = new SendEmailRequest
            {
                Messages =
                [
                    new EmailMessage
                {
                    From = new EmailContact
                    {
                        Email = _settings.FromEmail,
                        Name = _settings.FromName
                    },
                    To =
                    [
                        new EmailContact
                        {
                            Email = toEmail.Trim(),
                            Name = string.IsNullOrWhiteSpace(toName)
                                ? toEmail.Trim()
                                : toName.Trim()
                        }
                    ],
                    Subject = subject,
                    TextPart = textBody ?? StripHtml(htmlBody),
                    HTMLPart = htmlBody
                }
                ]
            };

            using var response =
                await httpClient.PostAsJsonAsync(
                    "/v3.1/send",
                    request,
                    cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return;
            }

            logger.LogError(
                "Mailjet failed to send email. Status code: {StatusCode}.",
                (int)response.StatusCode);

            throw new InvalidOperationException(
                "The email could not be sent.");
        }

        public Task SendPasswordResetCodeAsync(
            string toEmail,
            string toName,
            string code,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(code);

            var encodedName = WebUtility.HtmlEncode(
                string.IsNullOrWhiteSpace(toName)
                    ? "there"
                    : toName.Trim());

            var encodedCode =
                WebUtility.HtmlEncode(code.Trim());

            var encodedApplicationName =
                WebUtility.HtmlEncode(
                    GetApplicationName());

            var htmlBody = $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="UTF-8">
                <meta name="viewport"
                      content="width=device-width, initial-scale=1.0">
                <title>Password reset</title>
            </head>
            <body style="margin:0;padding:0;background-color:#f7f7fb;">
                <table role="presentation"
                       width="100%"
                       cellspacing="0"
                       cellpadding="0"
                       style="background-color:#f7f7fb;padding:32px 16px;">
                    <tr>
                        <td align="center">
                            <table role="presentation"
                                   width="100%"
                                   cellspacing="0"
                                   cellpadding="0"
                                   style="max-width:560px;background:#ffffff;border:1px solid #e8e8ef;border-radius:16px;">
                                <tr>
                                    <td style="padding:32px;font-family:Arial,sans-serif;color:#1f2937;">
                                        <p style="margin:0 0 8px;font-size:14px;color:#6c4dff;font-weight:700;">
                                            {encodedApplicationName}
                                        </p>

                                        <h1 style="margin:0 0 20px;font-size:24px;line-height:1.3;">
                                            Reset your password
                                        </h1>

                                        <p style="margin:0 0 16px;font-size:16px;line-height:1.6;">
                                            Hello {encodedName},
                                        </p>

                                        <p style="margin:0 0 24px;font-size:16px;line-height:1.6;">
                                            Use the following verification code to reset your password:
                                        </p>

                                        <div style="margin:0 0 24px;padding:18px;text-align:center;background:#f4f1ff;border-radius:12px;">
                                            <span style="font-family:monospace;font-size:32px;font-weight:700;letter-spacing:8px;color:#6c4dff;">
                                                {encodedCode}
                                            </span>
                                        </div>

                                        <p style="margin:0 0 12px;font-size:14px;line-height:1.6;color:#6b7280;">
                                            This code expires in 10 minutes.
                                        </p>

                                        <p style="margin:0;font-size:14px;line-height:1.6;color:#6b7280;">
                                            If you did not request a password reset, you can safely ignore this email.
                                        </p>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;

            var textBody = $"""
            Hello {toName},

            Your {GetApplicationName()} password reset code is: {code}

            This code expires in 10 minutes.

            If you did not request a password reset, you can safely ignore this email.
            """;

            return SendAsync(
                toEmail,
                toName,
                $"{GetApplicationName()} password reset code",
                htmlBody,
                textBody,
                cancellationToken);
        }

        private string GetApplicationName()
        {
            return string.IsNullOrWhiteSpace(_settings.FromName)
                ? "StarterKit"
                : _settings.FromName.Trim();
        }

        private static string StripHtml(string html)
        {
            var withoutTags = Regex.Replace(
                html,
                "<[^>]+>",
                " ");

            return WebUtility.HtmlDecode(
                Regex.Replace(
                    withoutTags,
                    @"\s+",
                    " "))
                .Trim();
        }
    }
}
