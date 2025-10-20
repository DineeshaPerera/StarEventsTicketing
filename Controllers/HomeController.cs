using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.ViewModels;
using StarEventsTicketing.Services;
using System.Security.Claims;

namespace StarEventsTicketing.Controllers
{
    public class HomeController : Controller
    {
        private readonly IEventService _eventService;
        private readonly IBookingService _bookingService;
        private readonly IReportService _reportService;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            IEventService eventService,
            IBookingService bookingService,
            IReportService reportService,
            ILogger<HomeController> logger)
        {
            _eventService = eventService;
            _bookingService = bookingService;
            _reportService = reportService;
            _logger = logger;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            try
            {
                var upcomingEvents = await _eventService.GetUpcomingEventsAsync();
                return View(upcomingEvents);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading home page");
                TempData["Error"] = "An error occurred while loading events.";
                return View(new List<Event>());
            }
        }

        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var userId = GetCurrentUserId();
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                var dashboardModel = new DashboardViewModel
                {
                    UserRole = userRole,
                    UpcomingEvents = await _eventService.GetUpcomingEventsAsync(),
                    RecentBookings = await _bookingService.GetUserBookingsAsync(userId)
                };

                if (userRole == "Admin" || userRole == "Organizer")
                {
                    dashboardModel.MyEvents = await _eventService.GetEventsByOrganizerAsync(userId);
                }

                return View(dashboardModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard for user: {UserId}", GetCurrentUserId());
                TempData["Error"] = "An error occurred while loading your dashboard.";
                return View(new DashboardViewModel());
            }
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        }
    }
}