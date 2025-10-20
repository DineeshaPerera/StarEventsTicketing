using StarEventsTicketing.Services;
using System.Net;
using System.Net.Mail;

namespace StarEventsTicketing.Utilities
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendBookingConfirmationAsync(string toEmail, string bookingReference, string eventName, DateTime eventDate, decimal amount)
        {
            try
            {
                var subject = $"Booking Confirmation - {eventName}";
                var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; }}
        .header {{ color: #2c3e50; }}
        .details {{ background-color: #f8f9fa; padding: 15px; border-radius: 5px; }}
        .footer {{ color: #7f8c8d; font-size: 12px; }}
    </style>
</head>
<body>
    <h2 class='header'>Booking Confirmation</h2>
    <p>Thank you for your booking! Here are your booking details:</p>
    
    <div class='details'>
        <p><strong>Event:</strong> {eventName}</p>
        <p><strong>Date:</strong> {eventDate:dddd, MMMM dd, yyyy 'at' hh:mm tt}</p>
        <p><strong>Booking Reference:</strong> {bookingReference}</p>
        <p><strong>Amount Paid:</strong> {amount:C2}</p>
    </div>
    
    <p>Please present your QR code at the venue for entry.</p>
    
    <div class='footer'>
        <p>If you have any questions, please contact our support team.</p>
        <p>StarEvents Team</p>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending booking confirmation to {Email}", toEmail);
                return false;
            }
        }

        public async Task<bool> SendPaymentReceiptAsync(string toEmail, string paymentReference, decimal amount, DateTime paymentDate)
        {
            try
            {
                var subject = $"Payment Receipt - {paymentReference}";
                var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; }}
        .header {{ color: #27ae60; }}
        .details {{ background-color: #f8f9fa; padding: 15px; border-radius: 5px; }}
        .footer {{ color: #7f8c8d; font-size: 12px; }}
    </style>
</head>
<body>
    <h2 class='header'>Payment Receipt</h2>
    <p>Thank you for your payment. Here is your receipt:</p>
    
    <div class='details'>
        <p><strong>Payment Reference:</strong> {paymentReference}</p>
        <p><strong>Amount:</strong> {amount:C2}</p>
        <p><strong>Date:</strong> {paymentDate:dddd, MMMM dd, yyyy 'at' hh:mm tt}</p>
        <p><strong>Status:</strong> Completed</p>
    </div>
    
    <p>This receipt confirms your payment has been processed successfully.</p>
    
    <div class='footer'>
        <p>If you have any questions about this payment, please contact our support team.</p>
        <p>StarEvents Team</p>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending payment receipt to {Email}", toEmail);
                return false;
            }
        }

        public async Task<bool> SendEventReminderAsync(string toEmail, string eventName, DateTime eventDate, string venue)
        {
            try
            {
                var subject = $"Event Reminder - {eventName}";
                var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; }}
        .header {{ color: #e67e22; }}
        .details {{ background-color: #fff3cd; padding: 15px; border-radius: 5px; }}
        .footer {{ color: #7f8c8d; font-size: 12px; }}
    </style>
</head>
<body>
    <h2 class='header'>Event Reminder</h2>
    <p>This is a friendly reminder about your upcoming @event:</p>
    
    <div class='details'>
        <p><strong>Event:</strong> {eventName}</p>
        <p><strong>Date:</strong> {eventDate:dddd, MMMM dd, yyyy 'at' hh:mm tt}</p>
        <p><strong>Venue:</strong> {venue}</p>
    </div>
    
    <p>Don't forget to bring your ticket QR code for entry!</p>
    
    <div class='footer'>
        <p>We look forward to seeing you at the @event!</p>
        <p>StarEvents Team</p>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending @event reminder to {Email}", toEmail);
                return false;
            }
        }

        public async Task<bool> SendSystemNotificationAsync(string toEmail, string subject, string message)
        {
            try
            {
                var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; }}
        .notification {{ background-color: #d4edda; padding: 15px; border-radius: 5px; }}
        .footer {{ color: #7f8c8d; font-size: 12px; }}
    </style>
</head>
<body>
    <h2>System Notification</h2>
    <div class='notification'>
        {message}
    </div>
    <div class='footer'>
        <p>This is an automated message from StarEvents System.</p>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending system notification to {Email}", toEmail);
                return false;
            }
        }

        private async Task<bool> SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                var smtpServer = _configuration["EmailSettings:SmtpServer"];
                var port = int.Parse(_configuration["EmailSettings:Port"] ?? "587");
                var username = _configuration["EmailSettings:Username"];
                var password = _configuration["EmailSettings:Password"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? "noreply@starevents.com";

                using var client = new SmtpClient(smtpServer, port)
                {
                    Credentials = new NetworkCredential(username, password),
                    EnableSsl = true
                };

                using var message = new MailMessage
                {
                    From = new MailAddress(fromEmail, "StarEvents"),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };

                message.To.Add(toEmail);

                await client.SendMailAsync(message);
                _logger.LogInformation("Email sent successfully to {Email}", toEmail);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email}", toEmail);
                return false;
            }
        }
    }
}