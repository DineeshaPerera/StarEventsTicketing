using StarEventsTicketing.Models.Reports;
using StarEventsTicketing.Models.ViewModels;
using System.Threading.Tasks;

namespace StarEventsTicketing.Services
{
    public interface IPaymentGateway
    {
        string GatewayName { get; }
        bool IsAvailable { get; }

        Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request);
        Task<PaymentResult> VerifyPaymentAsync(string transactionId);
        Task<RefundResult> ProcessRefundAsync(string originalTransactionId, decimal amount, string reason);
        Task<bool> ValidateCredentialsAsync();
    }

    public class PaymentGatewayResult
    {
        public bool Success { get; set; }
        public string TransactionId { get; set; }
        public string GatewayReference { get; set; }
        public string ResponseCode { get; set; }
        public string ResponseMessage { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public DateTime? SettlementDate { get; set; }
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class RefundGatewayResult
    {
        public bool Success { get; set; }
        public string RefundTransactionId { get; set; }
        public string Message { get; set; }
    }
}