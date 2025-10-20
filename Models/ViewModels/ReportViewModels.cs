using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.ViewModels
{
    public class ReportRequestViewModel
    {
        [Required]
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } = DateTime.Now.AddDays(-30);

        [Required]
        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; } = DateTime.Now;

        [Display(Name = "Report Type")]
        public string ReportType { get; set; } = "Sales";

        [Display(Name = "Category Filter")]
        public string Category { get; set; }

        [Display(Name = "Organizer Filter")]
        public int? OrganizerId { get; set; }

        [Display(Name = "Include Comparison")]
        public bool IncludeComparison { get; set; } = true;

        [Display(Name = "Export Format")]
        public string ExportFormat { get; set; } = "PDF";

        public ValidationResult Validate()
        {
            if (StartDate > EndDate)
                return new ValidationResult("Start date cannot be after end date.");

            if (StartDate < DateTime.Now.AddYears(-1))
                return new ValidationResult("Start date cannot be more than 1 year in the past.");

            if (EndDate > DateTime.Now.AddYears(1))
                return new ValidationResult("End date cannot be more than 1 year in the future.");

            return ValidationResult.Success;
        }
    }

    public class AnalyticsViewModel
    {
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }

        public int TotalTicketsSold { get; set; }
        public decimal TotalRevenue { get; set; }
        public int NewCustomers { get; set; }
        public decimal AverageOrderValue { get; set; }

        public decimal RevenueTrend { get; set; }
        public decimal OccupancyTrend { get; set; }
        public decimal CustomerGrowth { get; set; }

        public List<CategoryPerformance> CategoryPerformance { get; set; } = new List<CategoryPerformance>();

        public List<EventPerformance> TopPerformingEvents { get; set; } = new List<EventPerformance>();
        public List<EventPerformance> LowPerformingEvents { get; set; } = new List<EventPerformance>();
        public List<CustomerSegment> CustomerSegments { get; set; } = new List<CustomerSegment>();
        public Dictionary<string, int> BookingChannels { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> BookingsByLocation { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, decimal> RevenueByLocation { get; set; } = new Dictionary<string, decimal>();
    }

    public class CategoryPerformance
    {
        public string Category { get; set; }
        public int EventsCount { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public decimal OccupancyRate { get; set; }
        public decimal AverageTicketPrice { get; set; }
        public decimal RevenueGrowth { get; set; }
    }

    public class EventPerformance
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; }
        public string Category { get; set; }
        public DateTime EventDate { get; set; }
        public int TotalCapacity { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public decimal OccupancyRate { get; set; }
        public decimal RevenuePerSeat { get; set; }
        public string PerformanceRating { get; set; }
    }

    public class CustomerSegment
    {
        public string Segment { get; set; }
        public int CustomerCount { get; set; }
        public int TotalBookings { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageSpend { get; set; }
        public decimal RetentionRate { get; set; }
    }

    public class ExportRequestViewModel
    {
        [Required]
        public string ReportType { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        public string Format { get; set; } = "Excel";

        public string Category { get; set; }
        public int? OrganizerId { get; set; }
        public bool IncludeCharts { get; set; } = true;
        public bool IncludeRawData { get; set; } = false;

        public List<string> AvailableFormats { get; set; } = new List<string> { "Excel", "PDF", "CSV", "JSON" };
        public List<string> AvailableReportTypes { get; set; } = new List<string>
        {
            "Sales", "Events", "Customers", "Bookings", "Financial", "Comprehensive"
        };
    }
}