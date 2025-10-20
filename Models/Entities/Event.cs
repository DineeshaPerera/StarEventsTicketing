using System.ComponentModel.DataAnnotations;
using System.Net.Sockets;

namespace StarEventsTicketing.Models.Entities
{
    public class Event : BaseEntity
    {
        private decimal _basePrice;

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        public string Description { get; set; }

        [Required]
        [StringLength(50)]
        public string Category { get; set; }

        [Required]
        [StringLength(100)]
        public string Venue { get; set; }

        [Required]
        [StringLength(200)]
        public string Location { get; set; }

        [Required]
        public DateTime EventDate { get; set; }

        [Range(1, 100000)]
        public int TotalSeats { get; set; }

        [Range(0, 100000)]
        public int AvailableSeats { get; set; }

        [Range(0, 1000000)]
        public decimal BasePrice
        {
            get => _basePrice;
            set => _basePrice = value >= 0 ? value : 0;
        }

        public int OrganizerId { get; set; }
        public virtual User Organizer { get; set; }
        public bool IsActive { get; set; } = true;

        public virtual ICollection<TicketType> TicketTypes { get; set; } = new List<TicketType>();
        public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

        public bool IsAvailable()
        {
            return IsActive && AvailableSeats > 0 && EventDate > DateTime.Now;
        }

        public decimal GetOccupancyRate()
        {
            return TotalSeats > 0 ? ((TotalSeats - AvailableSeats) / (decimal)TotalSeats) * 100 : 0;
        }

        public bool HasAvailableSeats(int requestedSeats)
        {
            return AvailableSeats >= requestedSeats;
        }
    }
}