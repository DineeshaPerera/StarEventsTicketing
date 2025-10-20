using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.Reports;
using StarEventsTicketing.Models.ViewModels;
using StarEventsTicketing.Repositories;

namespace StarEventsTicketing.Services
{
    public class EventService : IEventService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly ILogger<EventService> _logger;

        public EventService(
           IEventRepository eventRepository,
            IBookingRepository bookingRepository,
            ILogger<EventService> logger)
        {
            _eventRepository = eventRepository;
            _bookingRepository = bookingRepository;
            _logger = logger;
        }

        public async Task<Event> GetEventByIdAsync(int id)
        {
            return await _eventRepository.GetEventWithDetailsAsync(id);
        }

        public async Task<IEnumerable<Event>> GetUpcomingEventsAsync()
        {
            return await _eventRepository.GetUpcomingEventsAsync();
        }

        public async Task<IEnumerable<Event>> SearchEventsAsync(EventSearchCriteria criteria)
        {
            return await _eventRepository.SearchEventsAsync(criteria.Category, criteria.Date, criteria.Location);
        }

        public async Task<IEnumerable<Event>> GetEventsByOrganizerAsync(int organizerId)
        {
            return await _eventRepository.GetEventsByOrganizerAsync(organizerId);
        }

        public async Task<Event> CreateEventAsync(Event eventEntity, int organizerId)
        {
            try
            {
                eventEntity.OrganizerId = organizerId;
                eventEntity.CreatedDate = DateTime.Now;
                eventEntity.IsActive = true;

                await _eventRepository.AddAsync(eventEntity);
                await _eventRepository.SaveChangesAsync();

                _logger.LogInformation("Event created: {EventId} by organizer {OrganizerId}", eventEntity.Id, organizerId);
                return eventEntity;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating @event by organizer {OrganizerId}", organizerId);
                throw;
            }
        }

        public async Task<Event> UpdateEventAsync(Event eventEntity)
        {
            try
            {
                eventEntity.ModifiedDate = DateTime.Now;
                _eventRepository.Update(eventEntity);
                await _eventRepository.SaveChangesAsync();

                _logger.LogInformation("Event updated: {EventId}", eventEntity.Id);
                return eventEntity;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating @event {EventId}", eventEntity.Id);
                throw;
            }
        }

        public async Task<bool> CancelEventAsync(int eventId)
        {
            try
            {
                var eventEntity = await _eventRepository.GetByIdAsync(eventId);
                if (eventEntity == null)
                    return false;

                eventEntity.IsActive = false;
                eventEntity.ModifiedDate = DateTime.Now;

                await _eventRepository.SaveChangesAsync();

                _logger.LogInformation("Event cancelled: {EventId}", eventId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling @event {EventId}", eventId);
                return false;
            }
        }

        public async Task<bool> DecreaseEventSeatsAsync(int eventId, int quantity)
        {
            return await _eventRepository.DecreaseAvailableSeatsAsync(eventId, quantity);
        }

        public async Task<bool> IncreaseEventSeatsAsync(int eventId, int quantity)
        {
            return await _eventRepository.IncreaseAvailableSeatsAsync(eventId, quantity);
        }

        public async Task<EventSalesReport> GetEventSalesReportAsync(int eventId)
        {
            var eventEntity = await _eventRepository.GetEventWithDetailsAsync(eventId);
            if (eventEntity == null)
                throw new ArgumentException($"Event with ID {eventId} not found");

            var bookings = await _bookingRepository.GetBookingsByEventAsync(eventId);
            var confirmedBookings = bookings.Where(b => b.Status == BookingStatus.Confirmed).ToList();

            var report = new EventSalesReport
            {
                EventId = eventId,
                EventTitle = eventEntity.Title,
                Category = eventEntity.Category,
                OrganizerName = eventEntity.Organizer?.GetFullName(),
                EventDate = eventEntity.EventDate,
                Venue = eventEntity.Venue,
                TotalSeats = eventEntity.TotalSeats,
                AvailableSeats = eventEntity.AvailableSeats,
                TotalBookings = confirmedBookings.Count,
                TotalTicketsSold = confirmedBookings.Sum(b => b.Quantity),
                TotalRevenue = confirmedBookings.Sum(b => b.FinalAmount),
                TotalDiscountAmount = confirmedBookings.Sum(b => b.DiscountAmount),
                AverageTicketPrice = confirmedBookings.Any() ?
                    confirmedBookings.Average(b => b.FinalAmount / b.Quantity) : 0
            };

            var dailySales = confirmedBookings
                .GroupBy(b => b.CreatedDate.Date)
                .Select(g => new DailySalesData
                {
                    Date = g.Key,
                    TicketsSold = g.Sum(b => b.Quantity),
                    Revenue = g.Sum(b => b.FinalAmount),
                    BookingsCount = g.Count()
                })
                .OrderBy(d => d.Date)
                .ToList();

            foreach (var dailySale in dailySales)
            {
                report.AddDailySales(dailySale.Date, dailySale.TicketsSold, dailySale.Revenue);
            }

            return report;
        }
    }
}