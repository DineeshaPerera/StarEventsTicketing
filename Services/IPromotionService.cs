using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Services
{
    public interface IPromotionService
    {
        Task<PromotionValidationResult> ValidatePromotionAsync(string code, decimal amount, int userId);
        Task<PromotionApplicationResult> ApplyPromotionAsync(string code, decimal amount, int userId);
        Task<LoyaltyDiscountResult> CalculateLoyaltyDiscountAsync(int userId, int pointsToRedeem, decimal amount);
        Task<Promotion> CreatePromotionAsync(Promotion promotion);
        Task<bool> DeactivatePromotionAsync(int promotionId);
    }

    public class PromotionValidationResult
    {
        public bool IsValid { get; set; }
        public string Message { get; set; }
        public Promotion Promotion { get; set; }
        public decimal DiscountAmount { get; set; }
    }

    public class PromotionApplicationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public decimal DiscountAmount { get; set; }
        public int PromotionId { get; set; }
    }

    public class LoyaltyDiscountResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public decimal DiscountAmount { get; set; }
        public int PointsRedeemed { get; set; }
    }
}