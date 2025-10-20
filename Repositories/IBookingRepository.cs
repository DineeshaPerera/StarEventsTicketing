using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public interface IBookingRepository : IRepository<Booking>
    {
        Task<Booking> GetByReferenceAsync(string reference);
        Task<IEnumerable<Booking>> GetBookingsByUserAsync(int userId);
        Task<IEnumerable<Booking>> GetBookingsByEventAsync(int eventId);
        Task<IEnumerable<Booking>> GetBookingsByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Booking>> GetPendingBookingsAsync();
        Task<bool> CancelBookingAsync(int bookingId);
        Task<int> GetBookingCountByEventAsync(int eventId);
        Task<decimal> GetTotalRevenueByEventAsync(int eventId);
    }
}