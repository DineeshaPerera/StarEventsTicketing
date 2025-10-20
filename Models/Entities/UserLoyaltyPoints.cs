using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.Entities
{
    public class UserLoyaltyPoints : BaseEntity
    {
        public int UserId { get; set; }
        public virtual User User { get; set; }

        public int Points { get; set; }

        [Required]
        [StringLength(20)]
        public PointsType PointsType { get; set; }

        public int? ReferenceId { get; set; }

        [StringLength(200)]
        public string Description { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public bool IsExpired()
        {
            return ExpiryDate.HasValue && ExpiryDate.Value < DateTime.Now;
        }

        public bool IsActive()
        {
            return !IsExpired() && Points != 0;
        }
    }

    public enum PointsType
    {
        Earned,
        Redeemed,
        Expired,
        Adjusted
    }
}