using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.ViewModels;
using StarEventsTicketing.Services;
using System.Security.Claims;

namespace StarEventsTicketing.Controllers
{
    public class EventsController : Controller
    {
        private readonly IEventService _eventService;
        private readonly IBookingService _bookingService;
        private readonly ILogger<EventsController> _logger;

        public EventsController(IEventService eventService, ILogger<EventsController> logger, IBookingService bookingService)
        {
            _eventService = eventService;
            _logger = logger;
            _bookingService = bookingService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(string category = null, string location = null, DateTime? date = null)
        {
            try
            {
                var criteria = new EventSearchCriteria
                {
                    Category = category,
                    Location = location,
                    Date = date
                };

                var events = await _eventService.SearchEventsAsync(criteria);
                
                var model = new EventListViewModel
                {                   
                    SearchCriteria = criteria,
                    Categories = await GetEventCategoriesAsync()
                };

                var userId = GetCurrentUserId();
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            
                if (userRole == "Admin" || userRole == "Organizer")
                {
                    model.Events = events;
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading events");
                TempData["Error"] = "An error occurred while loading events.";
                return View(new EventListViewModel { Events = new List<Event>() });
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var eventEntity = await _eventService.GetEventByIdAsync(id);
                if (eventEntity == null)
                {
                    return NotFound();
                }

                var organizerId = GetCurrentUserId();
                var userBookings = await _bookingService.GetUserBookingsAsync(organizerId);
                var hasUserBooked = userBookings.Any(b => b.EventId == id && b.Status == BookingStatus.Confirmed);
                var ticketTypes = eventEntity.TicketTypes?.Where(x => x.IsAvailable()).ToList() ?? new List<TicketType>();        

                var userId = GetCurrentUserId();
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (userRole == "Admin" || userRole == "Organizer")
                {
                    var viewModel = new EventDetailViewModel
                    {
                        Event = eventEntity ?? new Event(),
                        IsOrganizer = eventEntity.OrganizerId == organizerId,
                        HasUserBooked = hasUserBooked,
                        AvailableSeats = eventEntity.AvailableSeats,
                        OccupancyRate = eventEntity.GetOccupancyRate(),
                        TicketTypes = ticketTypes
                    };

                    return View(viewModel);
                }
                else
                {
                    TempData["Success"] = "You have been logged out successfully.";
                    return RedirectToAction("Index", "Home");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading event details for event ID {EventId}", id);
                TempData["ErrorMessage"] = "Error loading event details.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> MyEvents()
        {
            try
            {
                var organizerId = GetCurrentUserId();
                var events = await _eventService.GetEventsByOrganizerAsync(organizerId);

                var model = new EventListViewModel
                {
                    Categories = await GetEventCategoriesAsync()
                };

                var userId = GetCurrentUserId();
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (userRole == "Admin" || userRole == "Organizer")
                {
                    model.Events = events;
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading organizer events for user {UserId}", GetCurrentUserId());
                TempData["Error"] = "An error occurred while loading your events.";
                return View(new List<Event>());
            }
        }


        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EventViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var @event = new Event
                {
                    Title = model.Title,
                    Description = model.Description,
                    Category = model.Category,
                    Venue = model.Venue,
                    Location = model.Location,
                    EventDate = model.EventDate,
                    TotalSeats = model.TotalSeats,
                    AvailableSeats = model.TotalSeats,
                    BasePrice = model.BasePrice
                };

                var organizerId = GetCurrentUserId();
                var createdEvent = await _eventService.CreateEventAsync(@event, organizerId);

                TempData["Success"] = "Event created successfully!";
                return RedirectToAction("Details", new { id = createdEvent.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating event by organizer {OrganizerId}", GetCurrentUserId());
                ModelState.AddModelError("", "An error occurred while creating the @event. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var @event = await _eventService.GetEventByIdAsync(id);

                if (@event == null)
                {
                    return NotFound();
                }

                if (@event.OrganizerId != GetCurrentUserId() && !User.IsInRole("Admin"))
                {
                    return Forbid();
                }

                var model = new EventViewModel
                {
                    Id = @event.Id,
                    Title = @event.Title,
                    Description = @event.Description,
                    Category = @event.Category,
                    Venue = @event.Venue,
                    Location = @event.Location,
                    EventDate = @event.EventDate,
                    TotalSeats = @event.TotalSeats,
                    BasePrice = @event.BasePrice
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading @event for editing {EventId}", id);
                TempData["Error"] = "An error occurred while loading the @event for editing.";
                return RedirectToAction("MyEvents");
            }
        }

        [HttpGet]
        public IActionResult Create()
        {
            var viewModel = new EventViewModel();
            return View(viewModel);
        }

        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EventViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var existingEvent = await _eventService.GetEventByIdAsync(model.Id);
                if (existingEvent == null)
                {
                    return NotFound();
                }

                if (existingEvent.OrganizerId != GetCurrentUserId() && !User.IsInRole("Admin"))
                {
                    return Forbid();
                }

                existingEvent.Title = model.Title;
                existingEvent.Description = model.Description;
                existingEvent.Category = model.Category;
                existingEvent.Venue = model.Venue;
                existingEvent.Location = model.Location;
                existingEvent.EventDate = model.EventDate;
                existingEvent.TotalSeats = model.TotalSeats;
                existingEvent.BasePrice = model.BasePrice;

                await _eventService.UpdateEventAsync(existingEvent);

                TempData["Success"] = "Event updated successfully!";
                return RedirectToAction("Details", new { id = model.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating @event {EventId}", model.Id);
                ModelState.AddModelError("", "An error occurred while updating the @event. Please try again.");
                return View(model);
            }
        }

        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            try
            {
                var @event = await _eventService.GetEventByIdAsync(id);
                if (@event == null)
                {
                    return NotFound();
                }

                if (@event.OrganizerId != GetCurrentUserId() && !User.IsInRole("Admin"))
                {
                    return Forbid();
                }

                var success = await _eventService.CancelEventAsync(id);
                if (success)
                {
                    TempData["Success"] = "Event cancelled successfully!";
                }
                else
                {
                    TempData["Error"] = "Failed to cancel @event.";
                }

                return RedirectToAction("MyEvents");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling @event {EventId}", id);
                TempData["Error"] = "An error occurred while cancelling the @event.";
                return RedirectToAction("MyEvents");
            }
        }

        [HttpGet]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> SalesReport(int id)
        {
            try
            {
                var @event = await _eventService.GetEventByIdAsync(id);
                if (@event == null)
                {
                    return NotFound();
                }

                if (@event.OrganizerId != GetCurrentUserId() && !User.IsInRole("Admin"))
                {
                    return Forbid();
                }

                var report = await _eventService.GetEventSalesReportAsync(id);
                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating sales report for @event {EventId}", id);
                TempData["Error"] = "An error occurred while generating the sales report.";
                return RedirectToAction("Details", new { id });
            }
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        }

        private async Task<List<string>> GetEventCategoriesAsync()
        {
            var events = await _eventService.GetUpcomingEventsAsync();
            return events.Select(e => e.Category).Distinct().ToList();
        }
    }
}