using System;
using System.Collections.Generic;
using System.Linq;

namespace StarEventsTicketing.Models.Reports
{
    public class EventSalesReport : BaseReport
    {
        private int _eventId;
        private string _eventTitle;
        private decimal _totalRevenue;
        private int _totalTicketsSold;
        private decimal _averageTicketPrice;
        public int EventId
        {
            get => _eventId;
            set => _eventId = value > 0 ? value : throw new ArgumentException("Event ID must be positive");
        }

        public string EventTitle
        {
            get => _eventTitle;
            set => _eventTitle = !string.IsNullOrWhiteSpace(value) ? value : "Unknown Event";
        }

        public string Category { get; set; }
        public string OrganizerName { get; set; }
        public DateTime EventDate { get; set; }
        public string Venue { get; set; }

        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
        public int SoldSeats => TotalSeats - AvailableSeats;
        public decimal OccupancyRate => TotalSeats > 0 ? (SoldSeats / (decimal)TotalSeats) * 100 : 0;

        public int TotalBookings { get; set; }

        public int TotalTicketsSold
        {
            get => _totalTicketsSold;
            set => _totalTicketsSold = value >= 0 ? value : 0;
        }

        public decimal TotalRevenue
        {
            get => _totalRevenue;
            set => _totalRevenue = value >= 0 ? value : 0;
        }

        public decimal TotalDiscountAmount { get; set; }
        public decimal NetRevenue => TotalRevenue - TotalDiscountAmount;

        public decimal AverageTicketPrice
        {
            get => _averageTicketPrice;
            set => _averageTicketPrice = value >= 0 ? value : 0;
        }

        public decimal RevenuePerSeat => SoldSeats > 0 ? TotalRevenue / SoldSeats : 0;

        public DateTime ReportGeneratedDate { get; private set; } = DateTime.Now;
        public TimeSpan ReportPeriod { get; set; }
        public decimal RevenueComparedToPrevious { get; set; }
        public decimal PercentageChange => PreviousPeriodRevenue > 0 ?
            ((TotalRevenue - PreviousPeriodRevenue) / PreviousPeriodRevenue) * 100 : 0;
        public decimal PreviousPeriodRevenue { get; set; }
        public List<DailySalesData> DailySales { get; set; } = new List<DailySalesData>();
        public List<TicketTypeSales> TicketTypeBreakdown { get; set; } = new List<TicketTypeSales>();
        public List<BookingChannelData> BookingChannels { get; set; } = new List<BookingChannelData>();
        public string OccupancyRateFormatted => $"{OccupancyRate:F2}%";
        public string TotalRevenueFormatted => TotalRevenue.ToString("C2");
        public string AverageTicketPriceFormatted => AverageTicketPrice.ToString("C2");
        public string RevenuePerSeatFormatted => RevenuePerSeat.ToString("C2");

        public EventSalesReport()
        {
            ReportType = ReportType.Event;
        }

        public EventSalesReport(int eventId, string eventTitle) : this()
        {
            EventId = eventId;
            EventTitle = eventTitle;
            ReportTitle = $"Sales Report - {eventTitle}";
        }

        public void AddDailySales(DateTime date, int ticketsSold, decimal revenue)
        {
            DailySales.Add(new DailySalesData
            {
                Date = date,
                TicketsSold = ticketsSold,
                Revenue = revenue
            });
        }

        public void AddTicketTypeBreakdown(string ticketType, int sold, decimal revenue)
        {
            TicketTypeBreakdown.Add(new TicketTypeSales
            {
                TicketTypeName = ticketType,
                TicketsSold = sold,
                Revenue = revenue
            });
        }

        public decimal GetRevenueForDateRange(DateTime startDate, DateTime endDate)
        {
            return DailySales
                .Where(d => d.Date >= startDate && d.Date <= endDate)
                .Sum(d => d.Revenue);
        }

        public int GetTicketsSoldForDateRange(DateTime startDate, DateTime endDate)
        {
            return DailySales
                .Where(d => d.Date >= startDate && d.Date <= endDate)
                .Sum(d => d.TicketsSold);
        }

        public override string GetReportSummary()
        {
            return $@"
                Event Sales Report for '{EventTitle}'
                Period: {ReportGeneratedDate:yyyy-MM-dd}
                Total Revenue: {TotalRevenueFormatted}
                Tickets Sold: {TotalTicketsSold:N0}
                Occupancy Rate: {OccupancyRateFormatted}
                Total Bookings: {TotalBookings:N0}
                Average Ticket Price: {AverageTicketPriceFormatted}
                Generated: {GeneratedDate:yyyy-MM-dd HH:mm}
                ";
        }

        public override bool ValidateData()
        {
            if (EventId <= 0)
                throw new InvalidOperationException("Event ID must be positive");

            if (string.IsNullOrEmpty(EventTitle))
                throw new InvalidOperationException("Event title is required");

            if (TotalRevenue < 0)
                throw new InvalidOperationException("Total revenue cannot be negative");

            if (TotalTicketsSold < 0)
                throw new InvalidOperationException("Total tickets sold cannot be negative");

            if (TotalSeats < 0)
                throw new InvalidOperationException("Total seats cannot be negative");

            if (AvailableSeats < 0 || AvailableSeats > TotalSeats)
                throw new InvalidOperationException("Available seats must be between 0 and total seats");

            return true;
        }

        public PerformanceRating GetPerformanceRating()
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

        public bool IsEventProfitable(decimal breakEvenAmount = 0)
        {
            return TotalRevenue >= breakEvenAmount;
        }

        public decimal GetRevenuePerAvailableSeat()
        {
            return TotalSeats > 0 ? TotalRevenue / TotalSeats : 0;
        }

        public SalesTrend GetSalesTrend()
        {
            if (DailySales.Count < 2)
                return SalesTrend.Stable;

            var recentSales = DailySales
                .OrderByDescending(d => d.Date)
                .Take(7)
                .ToList();

            if (recentSales.Count < 2)
                return SalesTrend.Stable;

            var firstWeekRevenue = recentSales.Take(recentSales.Count / 2).Sum(d => d.Revenue);
            var secondWeekRevenue = recentSales.Skip(recentSales.Count / 2).Sum(d => d.Revenue);

            if (secondWeekRevenue > firstWeekRevenue * 1.1m)
                return SalesTrend.Growing;
            else if (secondWeekRevenue < firstWeekRevenue * 0.9m)
                return SalesTrend.Declining;
            else
                return SalesTrend.Stable;
        }

        public Dictionary<string, object> ToDictionary()
        {
            return new Dictionary<string, object>
            {
                ["EventId"] = EventId,
                ["EventTitle"] = EventTitle,
                ["Category"] = Category,
                ["OrganizerName"] = OrganizerName,
                ["EventDate"] = EventDate,
                ["Venue"] = Venue,
                ["TotalSeats"] = TotalSeats,
                ["AvailableSeats"] = AvailableSeats,
                ["SoldSeats"] = SoldSeats,
                ["OccupancyRate"] = OccupancyRate,
                ["TotalBookings"] = TotalBookings,
                ["TotalTicketsSold"] = TotalTicketsSold,
                ["TotalRevenue"] = TotalRevenue,
                ["TotalDiscountAmount"] = TotalDiscountAmount,
                ["NetRevenue"] = NetRevenue,
                ["AverageTicketPrice"] = AverageTicketPrice,
                ["RevenuePerSeat"] = RevenuePerSeat,
                ["PerformanceRating"] = GetPerformanceRating().ToString(),
                ["SalesTrend"] = GetSalesTrend().ToString(),
                ["ReportGeneratedDate"] = ReportGeneratedDate
            };
        }
    }

    public class DailySalesData
    {
        public DateTime Date { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public int BookingsCount { get; set; }

        public decimal AverageBookingValue => BookingsCount > 0 ? Revenue / BookingsCount : 0;
        public string DayOfWeek => Date.ToString("dddd");
        public decimal PreviousYearRevenue { get; set; }
        public decimal RevenueGrowth => PreviousYearRevenue > 0 ?
            ((Revenue - PreviousYearRevenue) / PreviousYearRevenue) * 100 : 0;
    }

    public class TicketTypeSales
    {
        public string TicketTypeName { get; set; }
        public decimal TicketPrice { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }

        public decimal PercentageOfTotalSales { get; set; }

        public decimal AverageTicketPrice => TicketsSold > 0 ? Revenue / TicketsSold : 0;
    }

    public class BookingChannelData
    {
        public string Channel { get; set; }
        public int BookingsCount { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public decimal PercentageOfTotalBookings { get; set; }

        public decimal AverageBookingValue => BookingsCount > 0 ? Revenue / BookingsCount : 0;
        public decimal AverageTicketsPerBooking => BookingsCount > 0 ? (decimal)TicketsSold / BookingsCount : 0;
    }

    public enum PerformanceRating
    {
        VeryPoor = 0,
        Poor = 1,
        Average = 2,
        Good = 3,
        Excellent = 4
    }

    public enum SalesTrend
    {
        Growing = 0,
        Stable = 1,
        Declining = 2,
        Volatile = 3
    }
}