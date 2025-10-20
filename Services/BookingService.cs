using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.Reports;
using StarEventsTicketing.Models.ViewModels;
using StarEventsTicketing.Repositories;
using StarEventsTicketing.Services;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Services
{
    public class BookingService : IBookingService
    {
        private readonly IBookingRepository _bookingRepository;
        private readonly IEventRepository _eventRepository;
        private readonly IPromotionService _promotionService;
        private readonly IQRService _qrService;
        private readonly ILogger<BookingService> _logger;

        public BookingService(
            IBookingRepository bookingRepository,
            IEventRepository eventRepository,
            IPromotionService promotionService,
            IQRService qrService,
            ILogger<BookingService> logger)
        {
            _bookingRepository = bookingRepository;
            _eventRepository = eventRepository;
            _promotionService = promotionService;
            _qrService = qrService;
            _logger = logger;
        }

        public async Task<BookingResult> CreateBookingAsync(BookingRequest request)
        {
            try
            {
                var validationResult = request.Validate();
                if (validationResult != ValidationResult.Success)
                {
                    return BookingResult.Failure(validationResult.ErrorMessage, "VALIDATION_ERROR");
                }

                var @event = await _eventRepository.GetByIdAsync(request.EventId);
                if (@event == null || !@event.IsActive)
                {
                    return BookingResult.Failure("Event not found or inactive", "EVENT_NOT_FOUND");
                }

                if (!@event.HasAvailableSeats(request.Quantity))
                {
                    return BookingResult.Failure(
                        $"Only {@event.AvailableSeats} seats available, but {request.Quantity} requested",
                        "INSUFFICIENT_SEATS");
                }

                var baseAmount = @event.BasePrice * request.Quantity;
                var finalAmount = await CalculateFinalAmountAsync(baseAmount, request.PromotionCode, request.UserId);

                var booking = new Booking
                {
                    CustomerId = request.UserId,
                    EventId = request.EventId,
                    Quantity = request.Quantity,
                    TotalAmount = baseAmount,
                    DiscountAmount = baseAmount - finalAmount,
                    FinalAmount = finalAmount,
                    Status = BookingStatus.Pending,
                    CreatedDate = DateTime.Now
                };

                booking.QRCodeData = await _qrService.GenerateQRCodeAsync(booking.BookingReference);

                if (!string.IsNullOrEmpty(request.PromotionCode))
                {
                    var promotionResult = await _promotionService.ApplyPromotionAsync(request.PromotionCode, baseAmount, request.UserId);
                    if (promotionResult.Success)
                    {

                    }
                }

                await _bookingRepository.AddAsync(booking);
                await _bookingRepository.SaveChangesAsync();

                await _eventRepository.DecreaseAvailableSeatsAsync(request.EventId, request.Quantity);

                _logger.LogInformation("Booking created: {BookingReference} for @event {EventId}", booking.BookingReference, request.EventId);

                return BookingResult.SuccessResult(booking, "Booking created successfully")
                    .WithNotification($"Booking reference: {booking.BookingReference}")
                    .WithAdditionalData("EventTitle", @event.Title)
                    .WithAdditionalData("EventDate", @event.EventDate);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating booking for @event {EventId}", request.EventId);
                return BookingResult.Failure("An error occurred while creating booking", "SYSTEM_ERROR", ex);
            }
        }

        public async Task<BookingResult> ConfirmBookingAsync(int bookingId, string paymentReference)
        {
            try
            {
                var booking = await _bookingRepository.GetByIdAsync(bookingId);
                if (booking == null)
                {
                    return BookingResult.Failure("Booking not found", "BOOKING_NOT_FOUND");
                }

                booking.Status = BookingStatus.Confirmed;
                booking.PaymentReference = paymentReference;
                booking.ModifiedDate = DateTime.Now;

                await _bookingRepository.SaveChangesAsync();

                _logger.LogInformation("Booking confirmed: {BookingReference}", booking.BookingReference);

                return BookingResult.SuccessResult(booking, "Booking confirmed successfully")
                    .WithPaymentReference(paymentReference)
                    .WithNotification("Your booking has been confirmed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming booking {BookingId}", bookingId);
                return BookingResult.Failure("Error confirming booking", "CONFIRMATION_ERROR", ex);
            }
        }

        public async Task<BookingResult> CancelBookingAsync(int bookingId, string reason)
        {
            try
            {
                var booking = await _bookingRepository.GetByIdAsync(bookingId);
                if (booking == null)
                {
                    return BookingResult.Failure("Booking not found", "BOOKING_NOT_FOUND");
                }

                if (!booking.CanBeCancelled())
                {
                    return BookingResult.Failure("Booking cannot be cancelled", "CANCELLATION_NOT_ALLOWED");
                }

                booking.Status = BookingStatus.Cancelled;
                booking.ModifiedDate = DateTime.Now;

                await _eventRepository.IncreaseAvailableSeatsAsync(booking.EventId, booking.Quantity);

                await _bookingRepository.SaveChangesAsync();

                _logger.LogInformation("Booking cancelled: {BookingReference}, Reason: {Reason}", booking.BookingReference, reason);

                return BookingResult.SuccessResult(booking, "Booking cancelled successfully")
                    .WithNotification($"Booking cancelled: {reason}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling booking {BookingId}", bookingId);
                return BookingResult.Failure("Error cancelling booking", "CANCELLATION_ERROR", ex);
            }
        }

        public async Task<Booking> GetBookingByReferenceAsync(string reference)
        {
            return await _bookingRepository.GetByReferenceAsync(reference);
        }

        public async Task<IEnumerable<Booking>> GetUserBookingsAsync(int userId)
        {
            return await _bookingRepository.GetBookingsByUserAsync(userId);
        }

        public async Task<BookingResult> ProcessExpiredBookingsAsync()
        {
            try
            {
                var expiredBookings = await _bookingRepository.GetPendingBookingsAsync();
                int processedCount = 0;

                foreach (var booking in expiredBookings)
                {
                    if (booking.IsExpired())
                    {
                        booking.Status = BookingStatus.Expired;
                        await _eventRepository.IncreaseAvailableSeatsAsync(booking.EventId, booking.Quantity);
                        processedCount++;
                    }
                }

                if (processedCount > 0)
                {
                    await _bookingRepository.SaveChangesAsync();
                }

                _logger.LogInformation("Processed {Count} expired bookings", processedCount);

                return BookingResult.SuccessResult(null, $"Processed {processedCount} expired bookings");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing expired bookings");
                return BookingResult.Failure("Error processing expired bookings", "PROCESSING_ERROR", ex);
            }
        }

        public async Task<string> GenerateQRCodeAsync(int bookingId)
        {
            var booking = await _bookingRepository.GetByIdAsync(bookingId);
            if (booking == null)
                throw new ArgumentException("Booking not found");

            return await _qrService.GenerateQRCodeAsync(booking.BookingReference);
        }

        public async Task<decimal> CalculateFinalAmountAsync(decimal baseAmount, string promotionCode, int userId)
        {
            decimal finalAmount = baseAmount;

            if (!string.IsNullOrEmpty(promotionCode))
            {
                var promotionResult = await _promotionService.ApplyPromotionAsync(promotionCode, baseAmount, userId);
                if (promotionResult.Success)
                {
                    finalAmount -= promotionResult.DiscountAmount;
                }
            }

            return Math.Max(finalAmount, 0);
        }
    }
}