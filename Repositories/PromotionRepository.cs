using Microsoft.EntityFrameworkCore;
using StarEventsTicketing.Data;
using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public class PromotionRepository : BaseRepository<Promotion>, IPromotionRepository
    {
        public PromotionRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Promotion> GetByCodeAsync(string code)
        {
            return await _dbSet
                .FirstOrDefaultAsync(p => p.Code == code);
        }

        public async Task<IEnumerable<Promotion>> GetActivePromotionsAsync()
        {
            var now = DateTime.Now;
            return await _dbSet
                .Where(p => p.IsActive && p.ValidFrom <= now && p.ValidTo >= now)
                .OrderBy(p => p.ValidTo)
                .ToListAsync();
        }

        public async Task<IEnumerable<Promotion>> GetExpiredPromotionsAsync()
        {
            var now = DateTime.Now;
            return await _dbSet
                .Where(p => p.ValidTo < now)
                .OrderByDescending(p => p.ValidTo)
                .ToListAsync();
        }

        public async Task<bool> IsCodeUniqueAsync(string code, int? excludeId = null)
        {
            var query = _dbSet.Where(p => p.Code == code);

            if (excludeId.HasValue)
                query = query.Where(p => p.Id != excludeId.Value);

            return !await query.AnyAsync();
        }

        public async Task<int> GetUsageCountAsync(int promotionId)
        {
            return await _context.BookingPromotions
                .Where(bp => bp.PromotionId == promotionId)
                .CountAsync();
        }

        public override async Task<Promotion> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(p => p.BookingPromotions)
                .ThenInclude(bp => bp.Booking)
                .FirstOrDefaultAsync(p => p.Id == id);
        }
    }
}