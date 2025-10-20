using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.Reports;
using StarEventsTicketing.Repositories;

namespace StarEventsTicketing.Services
{
    public class ReportService : IReportService
    {
        private readonly IBookingRepository _bookingRepository;
        private readonly IEventRepository _eventRepository;
        private readonly IPaymentRepository _paymentRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<ReportService> _logger;
        private readonly IEventService _eventService;

        public ReportService(
            IBookingRepository bookingRepository,
            IEventRepository eventRepository,
            IPaymentRepository paymentRepository,
            IUserRepository userRepository,
            IEventService eventService,
            ILogger<ReportService> logger)
        {
            _bookingRepository = bookingRepository;
            _eventRepository = eventRepository;
            _paymentRepository = paymentRepository;
            _userRepository = userRepository;
            _eventService = eventService;
            _logger = logger;
        }

        public async Task<SalesReport> GenerateSalesReportAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var report = new SalesReport(fromDate, toDate, $"Sales Report {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}")
                {
                    GeneratedBy = "System",
                    Status = ReportStatus.Completed
                };

                var bookings = await _bookingRepository.GetBookingsByDateRangeAsync(fromDate, toDate);
                var @events = await _eventRepository.GetEventsByDateRangeAsync(fromDate, toDate);
                var payments = await _paymentRepository.GetPaymentsByDateRangeAsync(fromDate, toDate);
                var customers = await _userRepository.GetActiveCustomersAsync();

                var confirmedBookings = bookings.Where(b => b.Status == BookingStatus.Confirmed).ToList();
                var completedPayments = payments.Where(p => p.PaymentStatus == Models.Entities.PaymentStatus.Completed).ToList();

                report.TotalRevenue = confirmedBookings.Sum(b => b.FinalAmount);
                report.TotalTicketsSold = confirmedBookings.Sum(b => b.Quantity);
                report.TotalBookings = confirmedBookings.Count;
                report.TotalEvents = events.Count(e => e.IsActive);
                report.TotalCustomers = customers.Count(c => c.CreatedDate >= fromDate && c.CreatedDate <= toDate);

                report.AverageTicketPrice = report.TotalTicketsSold > 0 ?
                    report.TotalRevenue / report.TotalTicketsSold : 0;

                report.TotalDiscounts = confirmedBookings.Sum(b => b.DiscountAmount);

                await GenerateCategoryBreakdown(report, confirmedBookings, @events.ToList());
                await GenerateDailySalesBreakdown(report, confirmedBookings);
                await GenerateEventPerformanceBreakdown(report, @events.ToList(), confirmedBookings);
                await CalculateComparisonMetrics(report, fromDate, toDate);

                report.ValidateData();
                _logger.LogInformation("Sales report generated for period {FromDate} to {ToDate}", fromDate, toDate);

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating sales report for period {FromDate} to {ToDate}", fromDate, toDate);
                throw;
            }
        }

        public async Task<SystemReport> GenerateSystemReportAsync()
        {
            try
            {
                var report = new SystemReport
                {
                    GeneratedDate = DateTime.Now,
                    ReportTitle = "System Overview Report"
                };

                report.TotalUsers = await _userRepository.GetAllAsync().ContinueWith(t => t.Result.Count());
                report.TotalCustomers = await _userRepository.GetUserCountByRoleAsync(UserRole.Customer);
                report.TotalOrganizers = await _userRepository.GetUserCountByRoleAsync(UserRole.Organizer);
                report.TotalAdmins = await _userRepository.GetUserCountByRoleAsync(UserRole.Admin);

                var events = await _eventRepository.GetAllAsync();
                report.TotalEvents = events.Count();
                report.ActiveEvents = events.Count(e => e.IsActive);
                report.UpcomingEvents = events.Count(e => e.EventDate > DateTime.Now && e.IsActive);
                report.PastEvents = events.Count(e => e.EventDate <= DateTime.Now);

                var bookings = await _bookingRepository.GetAllAsync();
                report.TotalBookings = bookings.Count();
                report.ConfirmedBookings = bookings.Count(b => b.Status == BookingStatus.Confirmed);
                report.PendingBookings = bookings.Count(b => b.Status == BookingStatus.Pending);
                report.CancelledBookings = bookings.Count(b => b.Status == BookingStatus.Cancelled);

                var confirmedBookings = bookings.Where(b => b.Status == BookingStatus.Confirmed);
                report.TotalRevenue = confirmedBookings.Sum(b => b.FinalAmount);
                report.TotalTicketsSold = confirmedBookings.Sum(b => b.Quantity);

                report.RecentBookings = await _bookingRepository.GetBookingsByDateRangeAsync(
                    DateTime.Now.AddDays(-7), DateTime.Now);
                report.RecentEvents = await _eventRepository.GetEventsByDateRangeAsync(
                    DateTime.Now.AddDays(-30), DateTime.Now.AddDays(30));

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating system report");
                throw;
            }
        }

        public async Task<EventSalesReport> GenerateEventReportAsync(int eventId)
        {
            return await _eventService.GetEventSalesReportAsync(eventId);
        }

        private async Task GenerateCategoryBreakdown(SalesReport report, List<Booking> bookings, List<Event> events)
        {
            var categoryGroups = bookings
                .Join(events,
                    booking => booking.EventId,
                    @event => @event.Id,
                    (booking, @event) => new { booking, @event })
                .GroupBy(x => x.@event.Category)
                .Select(g => new CategorySales
                {
                    Category = g.Key,
                    TicketsSold = g.Sum(x => x.booking.Quantity),
                    Revenue = g.Sum(x => x.booking.FinalAmount),
                    BookingsCount = g.Count()
    })
                .ToList();

            foreach (var category in categoryGroups)
            {
                report.CategoryBreakdown.Add(category);
            }
        }

        private async Task GenerateDailySalesBreakdown(SalesReport report, List<Booking> bookings)
{
    var dailyGroups = bookings
        .GroupBy(b => b.CreatedDate.Date)
        .Select(g => new DailySales
        {
            Date = g.Key,
            TicketsSold = g.Sum(b => b.Quantity),
            Revenue = g.Sum(b => b.FinalAmount),
            BookingsCount = g.Count()
        })
        .OrderBy(d => d.Date)
        .ToList();

    foreach (var daily in dailyGroups)
    {
        report.DailySales.Add(daily);
    }
}

private async Task GenerateEventPerformanceBreakdown(SalesReport report, List<Event> events, List<Booking> bookings)
{
    var eventPerformance = events
        .Select(e => new EventSales
        {
            EventId = e.Id,
            EventTitle = e.Title,
            Category = e.Category,
            Organizer = e.Organizer?.GetFullName(),
            EventDate = e.EventDate,
            Venue = e.Venue,
            Location = e.Location,
            TotalCapacity = e.TotalSeats,
            TicketsSold = bookings.Where(b => b.EventId == e.Id).Sum(b => b.Quantity),
            Revenue = bookings.Where(b => b.EventId == e.Id).Sum(b => b.FinalAmount),
            BookingsCount = bookings.Count(b => b.EventId == e.Id)
        })
        .OrderByDescending(e => e.Revenue)
        .ToList();

    report.TopPerformingEvents = eventPerformance.Take(10).ToList();
    report.LowPerformingEvents = eventPerformance.TakeLast(10).ToList();
}


private async Task CalculateComparisonMetrics(SalesReport report, DateTime startDate, DateTime endDate)
{
    var previousPeriodStart = startDate.AddMonths(-1);
    var previousPeriodEnd = endDate.AddMonths(-1);

    var previousBookings = await _bookingRepository.GetBookingsByDateRangeAsync(previousPeriodStart, previousPeriodEnd);
    var previousConfirmedBookings = previousBookings.Where(b => b.Status == BookingStatus.Confirmed).ToList();

    report.PreviousPeriodRevenue = previousConfirmedBookings.Sum(b => b.FinalAmount);
    report.PreviousPeriodTickets = previousConfirmedBookings.Sum(b => b.Quantity);
}


private async Task<byte[]> ExportToJsonAsync(SalesReport report)
{
    var jsonContent = System.Text.Json.JsonSerializer.Serialize(report, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    await Task.Delay(100); // Simulate processing
    return System.Text.Encoding.UTF8.GetBytes(jsonContent);
}
    }

    public class SystemReport
    {
        public string ReportTitle { get; set; } = "System Overview Report";
        public DateTime GeneratedDate { get; set; } = DateTime.Now;
        public int TotalUsers { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalOrganizers { get; set; }
        public int TotalAdmins { get; set; }
        public int TotalEvents { get; set; }
        public int ActiveEvents { get; set; }
        public int UpcomingEvents { get; set; }
        public int PastEvents { get; set; }
        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int PendingBookings { get; set; }
        public int CancelledBookings { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalTicketsSold { get; set; }
        public decimal AverageTicketPrice => TotalTicketsSold > 0 ? TotalRevenue / TotalTicketsSold : 0;
        public IEnumerable<Booking> RecentBookings { get; set; } = new List<Booking>();
        public IEnumerable<Event> RecentEvents { get; set; } = new List<Event>();

        public Dictionary<string, object> ToDictionary()
        {
            return new Dictionary<string, object>
            {
                ["ReportTitle"] = ReportTitle,
                ["GeneratedDate"] = GeneratedDate,
                ["TotalUsers"] = TotalUsers,
                ["TotalCustomers"] = TotalCustomers,
                ["TotalOrganizers"] = TotalOrganizers,
                ["TotalAdmins"] = TotalAdmins,
                ["TotalEvents"] = TotalEvents,
                ["ActiveEvents"] = ActiveEvents,
                ["UpcomingEvents"] = UpcomingEvents,
                ["PastEvents"] = PastEvents,
                ["TotalBookings"] = TotalBookings,
                ["ConfirmedBookings"] = ConfirmedBookings,
                ["PendingBookings"] = PendingBookings,
                ["CancelledBookings"] = CancelledBookings,
                ["TotalRevenue"] = TotalRevenue,
                ["TotalTicketsSold"] = TotalTicketsSold,
                ["AverageTicketPrice"] = AverageTicketPrice
            };
        }
    }
}