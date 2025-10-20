using StarEventsTicketing.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StarEventsTicketing.Models.Reports
{
    public class SalesReport : BaseReport
    {
        private decimal _totalRevenue;
        private int _totalTicketsSold;
        private decimal _averageTicketPrice;
        public string ReportId { get; private set; } = Guid.NewGuid().ToString();
        public string ReportTitle { get; set; } = "Sales Report";
        public ReportType Type { get; set; } = ReportType.Sales;
        public DateTime GeneratedDate { get; private set; } = DateTime.Now;
        public TimeSpan GenerationTime { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string PeriodDescription => $"{StartDate:yyyy-MM-dd} to {EndDate:yyyy-MM-dd}";
        public decimal TotalRevenue
        {
            get => _totalRevenue;
            set => _totalRevenue = value >= 0 ? value : 0;
        }

        public int TotalTicketsSold
        {
            get => _totalTicketsSold;
            set => _totalTicketsSold = value >= 0 ? value : 0;
        }

        public int TotalBookings { get; set; }
        public int TotalEvents { get; set; }
        public int TotalCustomers { get; set; }

        public decimal AverageTicketPrice
        {
            get => _averageTicketPrice;
            set => _averageTicketPrice = value >= 0 ? value : 0;
        }
        public decimal AverageBookingValue => TotalBookings > 0 ? TotalRevenue / TotalBookings : 0;
        public decimal TotalDiscounts { get; set; }
        public decimal TotalTaxes { get; set; }
        public decimal NetRevenue => TotalRevenue - TotalDiscounts;
        public decimal RevenuePerTicket => TotalTicketsSold > 0 ? TotalRevenue / TotalTicketsSold : 0;

        public decimal PreviousPeriodRevenue { get; set; }
        public decimal RevenueGrowth => PreviousPeriodRevenue > 0 ?
            ((TotalRevenue - PreviousPeriodRevenue) / PreviousPeriodRevenue) * 100 : 0;

        public int PreviousPeriodTickets { get; set; }
        public decimal TicketGrowth => PreviousPeriodTickets > 0 ?
            ((decimal)(TotalTicketsSold - PreviousPeriodTickets) / PreviousPeriodTickets) * 100 : 0;

        public List<CategorySales> CategoryBreakdown { get; set; } = new List<CategorySales>();

        public List<DailySales> DailySales { get; set; } = new List<DailySales>();

        public List<EventSales> TopPerformingEvents { get; set; } = new List<EventSales>();
        public List<EventSales> LowPerformingEvents { get; set; } = new List<EventSales>();

        public List<CustomerSegment> CustomerSegments { get; set; } = new List<CustomerSegment>();

        public decimal AverageEventRevenue => TotalEvents > 0 ? TotalRevenue / TotalEvents : 0;
        public decimal OccupancyRate => GetOverallOccupancyRate();
        public decimal RevenuePerCustomer => TotalCustomers > 0 ? TotalRevenue / TotalCustomers : 0;

        public string GeneratedBy { get; set; } = "System";
        public ReportStatus Status { get; set; } = ReportStatus.Completed;
        public Dictionary<string, object> ReportParameters { get; set; } = new Dictionary<string, object>();

        public SalesReport()
        {
            ReportType = ReportType.Sales;
        }

        public SalesReport(DateTime startDate, DateTime endDate, string title = "Sales Report") : this()
        {
            StartDate = startDate;
            EndDate = endDate;
            ReportTitle = title;
        }

        public void AddDailySales(DateTime date, int ticketsSold, decimal revenue, int bookings)
        {
            DailySales.Add(new DailySales
            {
                Date = date,
                TicketsSold = ticketsSold,
                Revenue = revenue,
                BookingsCount = bookings
            });
        }

        public void AddCategorySales(string category, int ticketsSold, decimal revenue)
        {
            var existing = CategoryBreakdown.FirstOrDefault(c => c.Category == category);
            if (existing != null)
            {
                existing.TicketsSold += ticketsSold;
                existing.Revenue += revenue;
            }
            else
            {
                CategoryBreakdown.Add(new CategorySales
                {
                    Category = category,
                    TicketsSold = ticketsSold,
                    Revenue = revenue
                });
            }
        }

        public void AddEventSales(EventSales eventSales)
        {
            TopPerformingEvents.Add(eventSales);
        }

        private decimal GetOverallOccupancyRate()
        {
            if (TopPerformingEvents.Count == 0) return 0;

            var totalCapacity = TopPerformingEvents.Sum(e => e.TotalCapacity);
            var totalSold = TopPerformingEvents.Sum(e => e.TicketsSold);

            return totalCapacity > 0 ? (totalSold / (decimal)totalCapacity) * 100 : 0;
        }

        public decimal GetRevenueForCategory(string category)
        {
            return CategoryBreakdown
                .Where(c => c.Category == category)
                .Sum(c => c.Revenue);
        }

        public int GetTicketsSoldForCategory(string category)
        {
            return CategoryBreakdown
                .Where(c => c.Category == category)
                .Sum(c => c.TicketsSold);
        }

        public decimal GetRevenueForDate(DateTime date)
        {
            return DailySales
                .Where(d => d.Date.Date == date.Date)
                .Sum(d => d.Revenue);
        }

        public override bool ValidateData()
        {
            if (StartDate > EndDate)
                throw new InvalidOperationException("Start date cannot be after end date");

            if (TotalRevenue < 0)
                throw new InvalidOperationException("Total revenue cannot be negative");

            if (TotalTicketsSold < 0)
                throw new InvalidOperationException("Total tickets sold cannot be negative");

            if (StartDate > DateTime.Now)
                throw new InvalidOperationException("Start date cannot be in the future");

            return true;
        }

        public bool IsValidReport()
        {
            return StartDate <= EndDate &&
                   GeneratedDate <= DateTime.Now &&
                   !string.IsNullOrEmpty(ReportTitle);
        }

        public override string GetReportSummary()
        {
            return $@"
                Sales Report Summary ({PeriodDescription})
                Total Revenue: {TotalRevenue:C2}
                Total Tickets Sold: {TotalTicketsSold:N0}
                Total Bookings: {TotalBookings:N0}
                Average Ticket Price: {AverageTicketPrice:C2}
                Revenue Growth: {RevenueGrowth:F2}%
                Generated: {GeneratedDate:yyyy-MM-dd HH:mm}
                ";
        }

        public Dictionary<string, decimal> GetTopCategories(int topN = 5)
        {
            return CategoryBreakdown
                .OrderByDescending(c => c.Revenue)
                .Take(topN)
                .ToDictionary(c => c.Category, c => c.Revenue);
        }

        public PerformanceRating GetOverallPerformance()
        {
            var avgOccupancy = OccupancyRate;
            return avgOccupancy switch
            {
                >= 80 => PerformanceRating.Excellent,
                >= 65 => PerformanceRating.Good,
                >= 50 => PerformanceRating.Average,
                >= 30 => PerformanceRating.Poor,
                _ => PerformanceRating.VeryPoor
            };
        }

        public List<string> GetKeyInsights()
        {
            var insights = new List<string>();

            if (RevenueGrowth > 20)
                insights.Add("Strong revenue growth observed");
            else if (RevenueGrowth < 0)
                insights.Add("Revenue decline detected - needs attention");

            if (OccupancyRate < 50)
                insights.Add("Low overall occupancy rate - consider promotional activities");

            var topCategory = CategoryBreakdown.OrderByDescending(c => c.Revenue).FirstOrDefault();
            if (topCategory != null)
                insights.Add($"Top performing category: {topCategory.Category}");

            return insights;
        }
    }

    public class CategorySales
    {
        public string Category { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public int BookingsCount { get; set; }
        public decimal PercentageOfTotalRevenue { get; set; }
        public decimal PercentageOfTotalTickets { get; set; }

        public decimal AverageTicketPrice => TicketsSold > 0 ? Revenue / TicketsSold : 0;
        public decimal AverageBookingValue => BookingsCount > 0 ? Revenue / BookingsCount : 0;
    }

    public class DailySales
    {
        public DateTime Date { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public int BookingsCount { get; set; }
        public decimal AverageTicketPrice => TicketsSold > 0 ? Revenue / TicketsSold : 0;
        public string DayOfWeek => Date.DayOfWeek.ToString();

        public decimal PreviousYearRevenue { get; set; }
        public decimal RevenueGrowth => PreviousYearRevenue > 0 ?
            ((Revenue - PreviousYearRevenue) / PreviousYearRevenue) * 100 : 0;
    }

    public class EventSales
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; }
        public string Category { get; set; }
        public string Organizer { get; set; }
        public DateTime EventDate { get; set; }
        public string Venue { get; set; }
        public string Location { get; set; }

        public int TotalCapacity { get; set; }
        public int TicketsSold { get; set; }
        public int AvailableSeats => TotalCapacity - TicketsSold;
        public decimal OccupancyRate => TotalCapacity > 0 ? (TicketsSold / (decimal)TotalCapacity) * 100 : 0;

        public decimal Revenue { get; set; }
        public decimal AverageTicketPrice => TicketsSold > 0 ? Revenue / TicketsSold : 0;
        public decimal RevenuePerSeat => TotalCapacity > 0 ? Revenue / TotalCapacity : 0;

        public int BookingsCount { get; set; }
        public decimal AverageBookingValue => BookingsCount > 0 ? Revenue / BookingsCount : 0;

        public PerformanceRating PerformanceRating => GetPerformanceRating();

        private PerformanceRating GetPerformanceRating()
        {
            return OccupancyRate switch
            {
                >= 90 => PerformanceRating.Excellent,
                >= 75 => PerformanceRating.Good,
                >= 50 => PerformanceRating.Average,
                >= 25 => PerformanceRating.Poor,
                _ => PerformanceRating.VeryPoor
            };
        }
    }
}