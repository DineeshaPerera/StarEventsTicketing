using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.Entities
{
    public class Promotion : BaseEntity
    {
        private decimal _discountPercentage;

        [Required]
        [StringLength(50)]
        public string Code { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        [Range(0, 100)]
        public decimal DiscountPercentage
        {
            get => _discountPercentage;
            set => _discountPercentage = Math.Clamp(value, 0, 100);
        }

        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }

        [Range(0, 100000)]
        public int? MaxUsage { get; set; }

        [Range(0, 100000)]
        public int UsedCount { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public virtual ICollection<BookingPromotion> BookingPromotions { get; set; } = new List<BookingPromotion>();

        public bool IsValid()
        {
            return IsActive &&
                   DateTime.Now >= ValidFrom &&
                   DateTime.Now <= ValidTo &&
                   (MaxUsage == null || UsedCount < MaxUsage);
        }

        public bool CanBeApplied(decimal amount)
        {
            return IsValid() && amount > 0;
        }

        public decimal CalculateDiscount(decimal amount)
        {
            return amount * (DiscountPercentage / 100);
        }

        public void IncrementUsage()
        {
            UsedCount++;
            ModifiedDate = DateTime.Now;
        }
    }
}