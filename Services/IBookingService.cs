using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.Reports;
using StarEventsTicketing.Models.ViewModels;

namespace StarEventsTicketing.Services
{
    public interface IBookingService
    {
        Task<BookingResult> CreateBookingAsync(BookingRequest request);
        Task<BookingResult> ConfirmBookingAsync(int bookingId, string paymentReference);
        Task<BookingResult> CancelBookingAsync(int bookingId, string reason);
        Task<Booking> GetBookingByReferenceAsync(string reference);
        Task<IEnumerable<Booking>> GetUserBookingsAsync(int userId);
        Task<BookingResult> ProcessExpiredBookingsAsync();
        Task<string> GenerateQRCodeAsync(int bookingId);
        Task<decimal> CalculateFinalAmountAsync(decimal baseAmount, string promotionCode, int userId);
    }
}