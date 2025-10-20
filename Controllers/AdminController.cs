using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StarEventsTicketing.Services; 
using StarEventsTicketing.Repositories; 
using StarEventsTicketing.Models.Entities;
using System.Security.Claims;

namespace StarEventsTicketing.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IUserRepository _userRepository;
        private readonly IEventService _eventService;
        private readonly IBookingService _bookingService;
        private readonly IPromotionService _promotionService;
        private readonly IReportService _reportService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            IUserRepository userRepository,
            IEventService eventService,
            IBookingService bookingService,
            IPromotionService promotionService,
            IReportService reportService,
            ILogger<AdminController> logger)
        {
            _userRepository = userRepository;
            _eventService = eventService;
            _bookingService = bookingService;
            _promotionService = promotionService;
            _reportService = reportService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var systemReport = await _reportService.GenerateSystemReportAsync();
                return View(systemReport);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard");
                TempData["Error"] = "An error occurred while loading the dashboard.";
                return View();
            }
        }

        [HttpGet]
        public async Task<IActionResult> Users(string role = null)
        {
            try
            {
                IEnumerable<User> users;

                if (!string.IsNullOrEmpty(role) && Enum.TryParse<UserRole>(role, out var userRole))
                {
                    users = await _userRepository.GetUsersByRoleAsync(userRole);
                }
                else
                {
                    users = await _userRepository.GetAllAsync();
                }

                ViewBag.SelectedRole = role;
                return View(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users list");
                TempData["Error"] = "An error occurred while loading users.";
                return View(new List<User>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserRole(int userId, string role)
        {
            try
            {
                if (!Enum.TryParse<UserRole>(role, out var userRole))
                {
                    TempData["Error"] = "Invalid role specified.";
                    return RedirectToAction("Users");
                }

                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    TempData["Error"] = "User not found.";
                    return RedirectToAction("Users");
                }

                if (user.Id == GetCurrentUserId())
                {
                    TempData["Error"] = "You cannot change your own role.";
                    return RedirectToAction("Users");
                }

                user.Role = userRole;
                user.ModifiedDate = DateTime.Now;

                _userRepository.Update(user);
                await _userRepository.SaveChangesAsync();

                TempData["Success"] = $"User role updated to {role} successfully!";
                return RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user role for {UserId}", userId);
                TempData["Error"] = "An error occurred while updating the user role.";
                return RedirectToAction("Users");
            }
        }

        [HttpGet]
        public async Task<IActionResult> AllEvents()
        {
            try
            {
                var events = await _eventService.GetUpcomingEventsAsync();
                return View(events);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading all events for admin");
                TempData["Error"] = "An error occurred while loading events.";
                return View(new List<Event>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEventStatus(int eventId)
        {
            try
            {
                var eventItem = await _eventService.GetEventByIdAsync(eventId);
                if (eventItem == null)
                {
                    TempData["Error"] = "Event not found.";
                    return RedirectToAction("AllEvents");
                }

                eventItem.IsActive = !eventItem.IsActive;
                eventItem.ModifiedDate = DateTime.Now;

                await _eventService.UpdateEventAsync(eventItem);

                var status = eventItem.IsActive ? "activated" : "deactivated";
                TempData["Success"] = $"Event {status} successfully!";
                return RedirectToAction("AllEvents");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling @event status for {EventId}", eventId);
                TempData["Error"] = "An error occurred while updating the @event status.";
                return RedirectToAction("AllEvents");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Promotions()
        {
            try
            {
                //var promotions = await _promotionService.GetActivePromotionsAsync();
                return View(new List<Promotion>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading promotions for admin");
                TempData["Error"] = "An error occurred while loading promotions.";
                return View(new List<Promotion>());
            }
        }

        [HttpGet]
        public IActionResult CreatePromotion()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePromotion(Promotion model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var promotion = await _promotionService.CreatePromotionAsync(model);
                TempData["Success"] = "Promotion created successfully!";
                return RedirectToAction("Promotions");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating promotion");
                ModelState.AddModelError("", "An error occurred while creating the promotion. Please try again.");
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivatePromotion(int promotionId)
        {
            try
            {
                var success = await _promotionService.DeactivatePromotionAsync(promotionId);
                if (success)
                {
                    TempData["Success"] = "Promotion deactivated successfully!";
                }
                else
                {
                    TempData["Error"] = "Failed to deactivate promotion.";
                }

                return RedirectToAction("Promotions");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating promotion {PromotionId}", promotionId);
                TempData["Error"] = "An error occurred while deactivating the promotion.";
                return RedirectToAction("Promotions");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessExpiredBookings()
        {
            try
            {
                var result = await _bookingService.ProcessExpiredBookingsAsync();

                if (result.Success)
                {
                    TempData["Success"] = result.Message;
                }
                else
                {
                    TempData["Error"] = result.Message;
                }

                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing expired bookings");
                TempData["Error"] = "An error occurred while processing expired bookings.";
                return RedirectToAction("Dashboard");
            }
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        }
    }
}