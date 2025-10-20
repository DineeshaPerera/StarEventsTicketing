using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.Entities
{
    public class Payment : BaseEntity
    {
        [Required]
        [StringLength(100)]
        public string PaymentReference { get; set; } = GeneratePaymentReference();

        public int BookingId { get; set; }
        public virtual Booking Booking { get; set; }

        [Range(0.01, 1000000)]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(50)]
        public string PaymentMethod { get; set; } = "CreditCard";

        [Required]
        [StringLength(20)]
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        [StringLength(100)]
        public string GatewayTransactionId { get; set; }

        [StringLength(500)]
        public string GatewayResponse { get; set; }

        public string CustomerEmail { get; set; }

        [StringLength(50)]
        public string Currency { get; set; } = "LKR";

        public DateTime? PaidDate { get; set; }

        private static string GeneratePaymentReference()
        {
            return "PAY" + DateTime.Now.ToString("yyyyMMddHHmmss") +
                   Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
        }

        public bool IsSuccessful()
        {
            return PaymentStatus == PaymentStatus.Completed;
        }

        public bool CanBeRefunded()
        {
            return IsSuccessful() &&
                   PaidDate.HasValue &&
                   PaidDate.Value > DateTime.Now.AddDays(-30);
        }

        public void MarkAsCompleted(string gatewayTransactionId, string gatewayResponse)
        {
            PaymentStatus = PaymentStatus.Completed;
            GatewayTransactionId = gatewayTransactionId;
            GatewayResponse = gatewayResponse;
            PaidDate = DateTime.Now;
            ModifiedDate = DateTime.Now;
        }

        public void MarkAsFailed(string gatewayResponse)
        {
            PaymentStatus = PaymentStatus.Failed;
            GatewayResponse = gatewayResponse;
            ModifiedDate = DateTime.Now;
        }
    }

    public enum PaymentStatus
    {
        Pending,
        Completed,
        Failed,
        Refunded,
        PartiallyRefunded,
        Cancelled
    }
}