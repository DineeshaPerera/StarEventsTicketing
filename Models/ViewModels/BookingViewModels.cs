using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.ViewModels
{
    public class BookingRequest
    {
        [Required]
        public int EventId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [Range(1, 50, ErrorMessage = "Quantity must be between 1 and 50.")]
        public int Quantity { get; set; } = 1;

        [Display(Name = "Promotion Code")]
        [StringLength(50, ErrorMessage = "Promotion code cannot be longer than 50 characters.")]
        public string PromotionCode { get; set; }

        [Display(Name = "Use Loyalty Points")]
        public bool UseLoyaltyPoints { get; set; }

        [Display(Name = "Points to Redeem")]
        [Range(0, 10000, ErrorMessage = "Points to redeem must be between 0 and 10,000.")]
        public int LoyaltyPointsToRedeem { get; set; }

        [Display(Name = "Special Requirements")]
        [StringLength(500, ErrorMessage = "Special requirements cannot be longer than 500 characters.")]
        public string SpecialRequirements { get; set; }

        [Display(Name = "Seat Preference")]
        public string SeatPreference { get; set; }

        [Required]
        [Display(Name = "I accept the terms and conditions")]
        public bool AcceptTerms { get; set; }
        public string EventTitle { get; set; }
        public DateTime EventDate { get; set; }
        public string Venue { get; set; }
        public decimal BasePrice { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount => TotalAmount - DiscountAmount;

        public int SelectedTicketTypeId { get; set; }
        public List<BookingSeatRequest> SelectedSeats { get; set; } = new List<BookingSeatRequest>();

        public ValidationResult Validate()
        {
            if (EventId <= 0)
                return new ValidationResult("Invalid @event selection.");

            if (UserId <= 0)
                return new ValidationResult("Invalid user.");

            if (Quantity <= 0)
                return new ValidationResult("Quantity must be at least 1.");

            if (!AcceptTerms)
                return new ValidationResult("You must accept the terms and conditions.");

            if (UseLoyaltyPoints && LoyaltyPointsToRedeem <= 0)
                return new ValidationResult("Please specify the number of loyalty points to redeem.");

            return ValidationResult.Success;
        }
    }

    public class BookingSeatRequest
    {
        public string SeatNumber { get; set; }
        public string Section { get; set; }
        public string Row { get; set; }
        public int TicketTypeId { get; set; }
        public decimal Price { get; set; }
    }

    public class BookingConfirmationViewModel
    {
        public string BookingReference { get; set; }
        public string EventTitle { get; set; }
        public DateTime EventDate { get; set; }
        public string Venue { get; set; }
        public int Quantity { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public string QRCodeData { get; set; }
        public List<string> TicketNumbers { get; set; } = new List<string>();
        public DateTime BookingDate { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
    }

    public class BookingListViewModel
    {
        public IEnumerable<Entities.Booking> Bookings { get; set; } = new List<Entities.Booking>();
        public string FilterStatus { get; set; } 
        public string SortBy { get; set; }
        public bool SortDescending { get; set; }
    }

    public class BookingDetailViewModel
    {
        public Entities.Booking Booking { get; set; }
        public bool CanBeCancelled { get; set; }
        public bool CanDownloadTicket { get; set; }
        public string QRCodeData { get; set; }
        public List<Entities.Ticket> Tickets { get; set; } = new List<Entities.Ticket>();
        public TimeSpan TimeUntilEvent => Booking.Event.EventDate - DateTime.Now;
        public bool IsUpcoming => TimeUntilEvent > TimeSpan.Zero;
    }

    public class BookingCancellationRequest
    {
        [Required]
        public int BookingId { get; set; }

        [Required]
        [StringLength(500, ErrorMessage = "Reason cannot be longer than 500 characters.")]
        [Display(Name = "Cancellation Reason")]
        public string Reason { get; set; }

        [Display(Name = "Request Refund")]
        public bool RequestRefund { get; set; } = true;

        public string BookingReference { get; set; }
        public string EventTitle { get; set; }
        public decimal Amount { get; set; }
    }
}