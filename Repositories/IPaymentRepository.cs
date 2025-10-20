using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public interface IPaymentRepository : IRepository<Payment>
    {
        Task<Payment> GetByReferenceAsync(string reference);
        Task<Payment> GetByGatewayTransactionIdAsync(string gatewayTransactionId);
        Task<IEnumerable<Payment>> GetPaymentsByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Payment>> GetPaymentsByStatusAsync(PaymentStatus status);
        Task<IEnumerable<Payment>> GetPaymentsByBookingAsync(int bookingId);
        Task<decimal> GetTotalRevenueByDateRangeAsync(DateTime startDate, DateTime endDate);
    }
}