using System.ComponentModel.DataAnnotations;
using System.Net.Sockets;

namespace StarEventsTicketing.Models.Entities
{
    public class Booking : BaseEntity
    {
        [Required]
        [StringLength(50)]
        public string BookingReference { get; set; } = GenerateBookingReference();

        public int CustomerId { get; set; }
        public virtual User Customer { get; set; }

        public int EventId { get; set; }
        public virtual Event Event { get; set; }

        [Range(1, 50)]
        public int Quantity { get; set; }

        [Range(0, 1000000)]
        public decimal TotalAmount { get; set; }

        [Range(0, 1000000)]
        public decimal DiscountAmount { get; set; } = 0;

        [Range(0, 1000000)]
        public decimal FinalAmount { get; set; }

        public string QRCodeData { get; set; }
        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        [StringLength(100)]
        public string PaymentReference { get; set; }

        public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
        public virtual ICollection<BookingPromotion> BookingPromotions { get; set; } = new List<BookingPromotion>();

        private static string GenerateBookingReference()
        {
            return "BK" + DateTime.Now.ToString("yyyyMMddHHmmss") +
                   Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
        }

        public bool CanBeCancelled()
        {
            return Status == BookingStatus.Pending ||
                   (Status == BookingStatus.Confirmed && Event.EventDate > DateTime.Now.AddHours(24));
        }

        public bool IsExpired()
        {
            return Status == BookingStatus.Pending && CreatedDate < DateTime.Now.AddMinutes(-30);
        }
    }

    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Cancelled,
        Refunded,
        Expired
    }
}