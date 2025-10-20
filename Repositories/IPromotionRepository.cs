using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public interface IPromotionRepository : IRepository<Promotion>
    {
        Task<Promotion> GetByCodeAsync(string code);
        Task<IEnumerable<Promotion>> GetActivePromotionsAsync();
        Task<IEnumerable<Promotion>> GetExpiredPromotionsAsync();
        Task<bool> IsCodeUniqueAsync(string code, int? excludeId = null);
        Task<int> GetUsageCountAsync(int promotionId);
    }
}