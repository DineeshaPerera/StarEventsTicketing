using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.Reports;
using StarEventsTicketing.Models.ViewModels;

namespace StarEventsTicketing.Services
{
    public interface IEventService
    {
        Task<Event> GetEventByIdAsync(int id);
        Task<IEnumerable<Event>> GetUpcomingEventsAsync();
        Task<IEnumerable<Event>> SearchEventsAsync(EventSearchCriteria criteria);
        Task<IEnumerable<Event>> GetEventsByOrganizerAsync(int organizerId);
        Task<Event> CreateEventAsync(Event @event, int organizerId);
        Task<Event> UpdateEventAsync(Event @event);
        Task<bool> CancelEventAsync(int eventId);
        Task<bool> DecreaseEventSeatsAsync(int eventId, int quantity);
        Task<bool> IncreaseEventSeatsAsync(int eventId, int quantity);
        Task<EventSalesReport> GetEventSalesReportAsync(int eventId);
    }
}