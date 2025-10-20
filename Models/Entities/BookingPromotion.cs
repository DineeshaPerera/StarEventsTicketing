namespace StarEventsTicketing.Models.Entities
{
    public class BookingPromotion : BaseEntity
    {
        public int BookingId { get; set; }
        public virtual Booking Booking { get; set; }

        public int PromotionId { get; set; }
        public virtual Promotion Promotion { get; set; }

        public decimal DiscountApplied { get; set; }
    }
}