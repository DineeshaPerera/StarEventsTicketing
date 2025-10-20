using Microsoft.EntityFrameworkCore;
using StarEventsTicketing.Data;
using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Repositories
{
    public class EventRepository : BaseRepository<Event>, IEventRepository
    {
        public EventRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Event>> GetUpcomingEventsAsync()
        {
            return await _dbSet
                .Where(e => e.EventDate > DateTime.Now && e.IsActive)
                .Include(e => e.Organizer)
                .Include(e => e.TicketTypes)
                .OrderBy(e => e.EventDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Event>> GetActiveEventsAsync()
        {
            return await _dbSet
                .Where(e => e.IsActive)
                .Include(e => e.Organizer)
                .Include(e => e.TicketTypes)
                .OrderBy(e => e.EventDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Event>> GetEventsByOrganizerAsync(int organizerId)
        {
            return await _dbSet
                .Where(e => e.OrganizerId == organizerId)
                .Include(e => e.TicketTypes)
                .Include(e => e.Bookings)
                .OrderByDescending(e => e.CreatedDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Event>> SearchEventsAsync(string category, DateTime? date, string location)
        {
            var query = _dbSet
                .Where(e => e.EventDate > DateTime.Now && e.IsActive)
                .Include(e => e.Organizer)
                .Include(e => e.TicketTypes)
                .AsQueryable();

            if (!string.IsNullOrEmpty(category))
                query = query.Where(e => e.Category == category);

            if (date.HasValue)
                query = query.Where(e => e.EventDate.Date == date.Value.Date);

            if (!string.IsNullOrEmpty(location))
                query = query.Where(e => e.Location.Contains(location));

            return await query.OrderBy(e => e.EventDate).ToListAsync();
        }

        public async Task<IEnumerable<Event>> GetEventsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _dbSet
                .Where(e => e.EventDate >= startDate && e.EventDate <= endDate)
                .Include(e => e.Organizer)
                .Include(e => e.Bookings)
                .ThenInclude(b => b.Customer)
                .ToListAsync();
        }

        public async Task<Event> GetEventWithDetailsAsync(int eventId)
        {
            return await _dbSet
                .Include(e => e.Organizer)
                .Include(e => e.TicketTypes)
                .Include(e => e.Bookings)
                .ThenInclude(b => b.Customer)
                .FirstOrDefaultAsync(e => e.Id == eventId);
        }

        public async Task<bool> DecreaseAvailableSeatsAsync(int eventId, int quantity)
        {
            var eventEntity = await _dbSet.FindAsync(eventId);
            if (eventEntity == null || eventEntity.AvailableSeats < quantity)
                return false;

            eventEntity.AvailableSeats -= quantity;
            eventEntity.ModifiedDate = DateTime.Now;
            return true;
        }

        public async Task<bool> IncreaseAvailableSeatsAsync(int eventId, int quantity)
        {
            var eventEntity = await _dbSet.FindAsync(eventId);
            if (eventEntity == null)
                return false;

            eventEntity.AvailableSeats = Math.Min(eventEntity.AvailableSeats + quantity, eventEntity.TotalSeats);
            eventEntity.ModifiedDate = DateTime.Now;
            return true;
        }

        public override async Task<Event> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(e => e.Organizer)
                .Include(e => e.TicketTypes)
                .FirstOrDefaultAsync(e => e.Id == id);
        }
    }
}