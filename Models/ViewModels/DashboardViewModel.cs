using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Models.ViewModels
{
    public class DashboardViewModel
    {
        public string UserRole { get; set; }
        public IEnumerable<Event> UpcomingEvents { get; set; } = new List<Event>();
        public IEnumerable<Booking> RecentBookings { get; set; } = new List<Booking>();
        public IEnumerable<Event> MyEvents { get; set; } = new List<Event>();

        public int TotalUpcomingEvents => UpcomingEvents.Count();
        public int TotalMyEvents => MyEvents.Count();
        public int TotalBookings => RecentBookings.Count();
        public int PendingBookings => RecentBookings.Count(b => b.Status == BookingStatus.Pending);
        public int ConfirmedBookings => RecentBookings.Count(b => b.Status == BookingStatus.Confirmed);

        public bool IsAdmin => UserRole == "Admin";
        public bool IsOrganizer => UserRole == "Organizer" || UserRole == "Admin";
        public bool IsCustomer => UserRole == "Customer";
    }
}