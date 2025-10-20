using Microsoft.EntityFrameworkCore;
using StarEventsTicketing.Data;
using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public class BookingRepository : BaseRepository<Booking>, IBookingRepository
    {
        public BookingRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Booking> GetByReferenceAsync(string reference)
        {
            return await _dbSet
                .Include(b => b.Customer)
                .Include(b => b.Event)
                .ThenInclude(e => e.Organizer)
                .Include(b => b.Tickets)
                .Include(b => b.BookingPromotions)
                .ThenInclude(bp => bp.Promotion)
                .FirstOrDefaultAsync(b => b.BookingReference == reference);
        }

        public async Task<IEnumerable<Booking>> GetBookingsByUserAsync(int userId)
        {
            return await _dbSet
                .Where(b => b.CustomerId == userId)
                .Include(b => b.Event)
                .ThenInclude(e => e.Organizer)
                .Include(b => b.Tickets)
                .OrderByDescending(b => b.CreatedDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Booking>> GetBookingsByEventAsync(int eventId)
        {
            return await _dbSet
                .Where(b => b.EventId == eventId)
                .Include(b => b.Customer)
                .Include(b => b.Tickets)
                .OrderByDescending(b => b.CreatedDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Booking>> GetBookingsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _dbSet
                .Where(b => b.CreatedDate >= startDate && b.CreatedDate <= endDate)
                .Include(b => b.Customer)
                .Include(b => b.Event)
                .ThenInclude(e => e.Organizer)
                .OrderByDescending(b => b.CreatedDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Booking>> GetPendingBookingsAsync()
        {
            return await _dbSet
                .Where(b => b.Status == BookingStatus.Pending && b.CreatedDate < DateTime.Now.AddMinutes(-30))
                .Include(b => b.Event)
                .Include(b => b.Customer)
                .ToListAsync();
        }

        public async Task<bool> CancelBookingAsync(int bookingId)
        {
            var booking = await _dbSet.FindAsync(bookingId);
            if (booking == null || !booking.CanBeCancelled())
                return false;

            booking.Status = BookingStatus.Cancelled;
            booking.ModifiedDate = DateTime.Now;
            return true;
        }

        public async Task<int> GetBookingCountByEventAsync(int eventId)
        {
            return await _dbSet
                .CountAsync(b => b.EventId == eventId && b.Status == BookingStatus.Confirmed);
        }

        public async Task<decimal> GetTotalRevenueByEventAsync(int eventId)
        {
            return await _dbSet
                .Where(b => b.EventId == eventId && b.Status == BookingStatus.Confirmed)
                .SumAsync(b => b.FinalAmount);
        }

        public override async Task<Booking> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(b => b.Customer)
                .Include(b => b.Event)
                .ThenInclude(e => e.Organizer)
                .Include(b => b.Tickets)
                .Include(b => b.BookingPromotions)
                .ThenInclude(bp => bp.Promotion)
                .FirstOrDefaultAsync(b => b.Id == id);
        }
    }
}