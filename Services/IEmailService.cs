namespace StarEventsTicketing.Services
{
    public interface IEmailService
    {
        Task<bool> SendBookingConfirmationAsync(string toEmail, string bookingReference, string eventName, DateTime eventDate, decimal amount);
        Task<bool> SendPaymentReceiptAsync(string toEmail, string paymentReference, decimal amount, DateTime paymentDate);
        Task<bool> SendEventReminderAsync(string toEmail, string eventName, DateTime eventDate, string venue);
        Task<bool> SendSystemNotificationAsync(string toEmail, string subject, string message);
    }
}