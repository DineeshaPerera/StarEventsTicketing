using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public interface IEventRepository : IRepository<Event>
    {
        Task<IEnumerable<Event>> GetUpcomingEventsAsync();
        Task<IEnumerable<Event>> GetActiveEventsAsync();
        Task<IEnumerable<Event>> GetEventsByOrganizerAsync(int organizerId);
        Task<IEnumerable<Event>> SearchEventsAsync(string category, DateTime? date, string location);
        Task<IEnumerable<Event>> GetEventsByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<Event> GetEventWithDetailsAsync(int eventId);
        Task<bool> DecreaseAvailableSeatsAsync(int eventId, int quantity);
        Task<bool> IncreaseAvailableSeatsAsync(int eventId, int quantity);
    }
}