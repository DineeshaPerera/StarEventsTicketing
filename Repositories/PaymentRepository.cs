using Microsoft.EntityFrameworkCore;
using StarEventsTicketing.Data;
using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public class PaymentRepository : BaseRepository<Payment>, IPaymentRepository
    {
        public PaymentRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Payment> GetByReferenceAsync(string reference)
        {
            return await _dbSet
                .Include(p => p.Booking)
                .ThenInclude(b => b.Event)
                .Include(p => p.Booking)
                .ThenInclude(b => b.Customer)
                .FirstOrDefaultAsync(p => p.PaymentReference == reference);
        }

        public async Task<Payment> GetByGatewayTransactionIdAsync(string gatewayTransactionId)
        {
            return await _dbSet
                .Include(p => p.Booking)
                .FirstOrDefaultAsync(p => p.GatewayTransactionId == gatewayTransactionId);
        }

        public async Task<IEnumerable<Payment>> GetPaymentsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _dbSet
                .Where(p => p.CreatedDate >= startDate && p.CreatedDate <= endDate)
                .Include(p => p.Booking)
                .ThenInclude(b => b.Event)
                .Include(p => p.Booking)
                .ThenInclude(b => b.Customer)
                .OrderByDescending(p => p.CreatedDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Payment>> GetPaymentsByStatusAsync(PaymentStatus status)
        {
            return await _dbSet
                .Where(p => p.PaymentStatus == status)
                .Include(p => p.Booking)
                .ThenInclude(b => b.Event)
                .OrderByDescending(p => p.CreatedDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Payment>> GetPaymentsByBookingAsync(int bookingId)
        {
            return await _dbSet
                .Where(p => p.BookingId == bookingId)
                .OrderByDescending(p => p.CreatedDate)
                .ToListAsync();
        }

        public async Task<decimal> GetTotalRevenueByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _dbSet
                .Where(p => p.PaymentStatus == PaymentStatus.Completed &&
                           p.CreatedDate >= startDate && p.CreatedDate <= endDate)
                .SumAsync(p => p.Amount);
        }

        public override async Task<Payment> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(p => p.Booking)
                .ThenInclude(b => b.Event)
                .Include(p => p.Booking)
                .ThenInclude(b => b.Customer)
                .FirstOrDefaultAsync(p => p.Id == id);
        }
    }
}