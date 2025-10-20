using StarEventsTicketing.Models.Reports;

namespace StarEventsTicketing.Services
{
    public interface IReportService
    {
        Task<SalesReport> GenerateSalesReportAsync(DateTime fromDate, DateTime toDate);
        Task<SystemReport> GenerateSystemReportAsync();
        Task<EventSalesReport> GenerateEventReportAsync(int eventId);
    }
}