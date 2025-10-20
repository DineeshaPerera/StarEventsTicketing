using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StarEventsTicketing.Models.ViewModels;
using StarEventsTicketing.Services;
using System;
using System.Security.Claims;

namespace StarEventsTicketing.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly IBookingService _bookingService;
        private readonly IEventService _eventService;
        private readonly IPaymentService _paymentService;
        private readonly ILogger<BookingsController> _logger;

        public BookingsController(
            IBookingService bookingService,
            IEventService eventService,
            IPaymentService paymentService,
            ILogger<BookingsController> logger)
        {
            _bookingService = bookingService;
            _eventService = eventService;
            _paymentService = paymentService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int eventId, int quantity = 1)
        {
            try
            {
                var eventItem = await _eventService.GetEventByIdAsync(eventId);
                if (eventItem == null)
                {
                    return NotFound();
                }

                if (!eventItem.IsAvailable() || !eventItem.HasAvailableSeats(quantity))
                {
                    TempData["Error"] = "Sorry, this @event is no longer available or doesn't have enough seats.";
                    return RedirectToAction("Details", "Events", new { id = eventId });
                }

                var model = new BookingRequest
                {
                    EventId = eventId,
                    UserId = GetCurrentUserId(),
                    Quantity = quantity,
                    EventTitle = eventItem.Title,
                    EventDate = eventItem.EventDate,
                    Venue = eventItem.Venue,
                    BasePrice = eventItem.BasePrice,
                    TotalAmount = eventItem.BasePrice * quantity
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading booking page for @event {EventId}", eventId);
                TempData["Error"] = "An error occurred while loading the booking page.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookingRequest request)
        {
            if (!ModelState.IsValid)
            {
                var eventItem = await _eventService.GetEventByIdAsync(request.EventId);
                if (eventItem != null)
                {
                    request.EventTitle = eventItem.Title;
                    request.EventDate = eventItem.EventDate;
                    request.Venue = eventItem.Venue;
                    request.BasePrice = eventItem.BasePrice;
                }
                return View(request);
            }

            try
            {
                request.UserId = GetCurrentUserId();
                var result = await _bookingService.CreateBookingAsync(request);

                if (result.Success)
                {
                    TempData["Success"] = result.Message;
                    return RedirectToAction("Payment", new { bookingId = result.BookingId });
                }
                else
                {
                    TempData["Error"] = result.Message;
                    return RedirectToAction("Details", "Events", new { id = request.EventId });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating booking for @event {EventId}", request.EventId);
                TempData["Error"] = "An error occurred while creating your booking. Please try again.";
                return RedirectToAction("Details", "Events", new { id = request.EventId });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Payment(int bookingId)
        {
            try
            {
                var booking = await _bookingService.GetBookingByReferenceAsync(bookingId.ToString());
                if (booking == null || booking.CustomerId != GetCurrentUserId())
                {
                    return NotFound();
                }

                if (booking.Status != Models.Entities.BookingStatus.Pending)
                {
                    TempData["Error"] = "This booking is no longer pending payment.";
                    return RedirectToAction("MyBookings");
                }

                var model = new PaymentRequest
                {
                    BookingReference = booking.BookingReference,
                    Amount = booking.FinalAmount,
                    Currency = "LKR",
                    CustomerEmail = User.FindFirst(ClaimTypes.Email)?.Value,
                    CustomerName = User.FindFirst(ClaimTypes.Name)?.Value
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment page for booking {BookingId}", bookingId);
                TempData["Error"] = "An error occurred while loading the payment page.";
                return RedirectToAction("MyBookings");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(PaymentRequest request)
        {
            if (!ModelState.IsValid)
            {
                return View("Payment", request);
            }

            try
            {
                request.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                request.UserAgent = HttpContext.Request.Headers["User-Agent"].ToString();

                var result = await _paymentService.ProcessPaymentAsync(request);

                if (result.Success)
                {
                    TempData["Success"] = "Payment processed successfully!";
                    return RedirectToAction("Confirmation", new { bookingReference = request.BookingReference });
                }
                else
                {
                    TempData["Error"] = result.ErrorMessage;
                    return View("Payment", request);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing payment for booking {BookingReference}", request.BookingReference);
                TempData["Error"] = "An error occurred while processing your payment. Please try again.";
                return View("Payment", request);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Confirmation(string bookingReference)
        {
            try
            {
                var booking = await _bookingService.GetBookingByReferenceAsync(bookingReference);
                if (booking == null || booking.CustomerId != GetCurrentUserId())
                {
                    return NotFound();
                }

                return View(booking);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading confirmation for booking {BookingReference}", bookingReference);
                TempData["Error"] = "An error occurred while loading your booking confirmation.";
                return RedirectToAction("MyBookings");
            }
        }

        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            try
            {
                var userId = GetCurrentUserId();
                var bookings = await _bookingService.GetUserBookingsAsync(userId);
                return View(bookings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading bookings for user {UserId}", GetCurrentUserId());
                TempData["Error"] = "An error occurred while loading your bookings.";
                return View(new List<Models.Entities.Booking>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(string reference)
        {
            try
            {
                var booking = await _bookingService.GetBookingByReferenceAsync(reference);
                if (booking == null || booking.CustomerId != GetCurrentUserId())
                {
                    return NotFound();
                }

                return View(booking);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading booking details for {Reference}", reference);
                TempData["Error"] = "An error occurred while loading booking details.";
                return RedirectToAction("MyBookings");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string reason)
        {
            try
            {
                var result = await _bookingService.CancelBookingAsync(id, reason);

                if (result.Success)
                {
                    TempData["Success"] = result.Message;
                }
                else
                {
                    TempData["Error"] = result.Message;
                }

                return RedirectToAction("MyBookings");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling booking {BookingId}", id);
                TempData["Error"] = "An error occurred while cancelling your booking.";
                return RedirectToAction("MyBookings");
            }
        }

        [HttpGet]
        public async Task<IActionResult> DownloadTicket(int bookingId)
        {
            try
            {
                var booking = await _bookingService.GetBookingByReferenceAsync(bookingId.ToString());
                if (booking == null || booking.CustomerId != GetCurrentUserId())
                {
                    return NotFound();
                }

                if (booking.Status != Models.Entities.BookingStatus.Confirmed)
                {
                    TempData["Error"] = "Tickets are only available for confirmed bookings.";
                    return RedirectToAction("Details", new { reference = booking.BookingReference });
                }

                var qrCode = await _bookingService.GenerateQRCodeAsync(bookingId);
                ViewBag.QRCode = qrCode;
                return View("Ticket", booking);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading ticket for booking {BookingId}", bookingId);
                TempData["Error"] = "An error occurred while generating your ticket.";
                return RedirectToAction("MyBookings");
            }
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        }
    }
}