using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.Reports;
using StarEventsTicketing.Models.ViewModels;

namespace StarEventsTicketing.Services
{
    public interface IPaymentService
    {
        Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request);
        Task<PaymentResult> VerifyPaymentAsync(string transactionId);
        Task<RefundResult> ProcessRefundAsync(string originalTransactionId, decimal amount, string reason);
        Task<PaymentVerificationResult> VerifyPaymentStatusAsync(string bookingReference);
        Task<IEnumerable<Payment>> GetPaymentsByUserAsync(int userId);
    }
}