using System.ComponentModel.DataAnnotations;
using System.Net.Sockets;

namespace StarEventsTicketing.Models.Entities
{
    public class Ticket : BaseEntity
    {
        [Required]
        [StringLength(50)]
        public string TicketNumber { get; set; } = GenerateTicketNumber();

        public int BookingId { get; set; }
        public virtual Booking Booking { get; set; }

        public int TicketTypeId { get; set; }
        public virtual TicketType TicketType { get; set; }

        [StringLength(20)]
        public string SeatNumber { get; set; }

        [Range(0, 100000)]
        public decimal Price { get; set; }

        public bool IsScanned { get; set; } = false;
        public DateTime? ScannedDate { get; set; }

        private static string GenerateTicketNumber()
        {
            return "TKT" + DateTime.Now.ToString("yyyyMMdd") +
                   Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
        }

        public bool IsValid()
        {
            return !IsScanned &&
                   Booking.Status == BookingStatus.Confirmed &&
                   Booking.Event.EventDate > DateTime.Now;
        }

        public void MarkAsScanned(string scannedBy)
        {
            IsScanned = true;
            ScannedDate = DateTime.Now;
        }
    }
}