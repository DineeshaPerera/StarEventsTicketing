using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.ViewModels
{
    public class EventViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200, ErrorMessage = "Event title cannot be longer than 200 characters.")]
        [Display(Name = "Event Title")]
        public string Title { get; set; }

        [Required]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [Required]
        [Display(Name = "Category")]
        public string Category { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "Venue cannot be longer than 100 characters.")]
        [Display(Name = "Venue")]
        public string Venue { get; set; }

        [Required]
        [StringLength(200, ErrorMessage = "Location cannot be longer than 200 characters.")]
        [Display(Name = "Location")]
        public string Location { get; set; }

        [Required]
        [Display(Name = "Event Date and Time")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:yyyy-MM-ddTHH:mm}")]
        public DateTime EventDate { get; set; } = DateTime.Now.AddDays(7);

        [Required]
        [Range(1, 100000, ErrorMessage = "Total seats must be between 1 and 100,000.")]
        [Display(Name = "Total Seats")]
        public int TotalSeats { get; set; } = 100;

        [Required]
        [Range(0, 1000000, ErrorMessage = "Base price must be between 0 and 1,000,000.")]
        [Display(Name = "Base Price (LKR)")]
        public decimal BasePrice { get; set; } = 1000;
        public List<string> AvailableCategories { get; set; } = new List<string>
        {
            "Concert", "Theatre", "Cultural", "Sports", "Conference",
            "Workshop", "Exhibition", "Festival", "Comedy", "Other"
        };
    }

    public class EventListViewModel
    {
        public IEnumerable<Entities.Event> Events { get; set; } = new List<Entities.Event>();
        public EventSearchCriteria SearchCriteria { get; set; } = new EventSearchCriteria();
        public List<string> Categories { get; set; } = new List<string>();
        public List<string> Locations { get; set; } = new List<string>();
    }

    public class EventSearchCriteria
    {
        [Display(Name = "Category")]
        public string Category { get; set; }

        [Display(Name = "Location")]
        public string Location { get; set; }

        [Display(Name = "Date")]
        [DataType(DataType.Date)]
        public DateTime? Date { get; set; }

        [Display(Name = "Search Term")]
        public string SearchTerm { get; set; }

        [Display(Name = "Price Range")]
        public string PriceRange { get; set; }

        public bool HasFilters => !string.IsNullOrEmpty(Category) ||
                                 !string.IsNullOrEmpty(Location) ||
                                 Date.HasValue ||
                                 !string.IsNullOrEmpty(SearchTerm);
    }

    public class EventDetailViewModel
    {
        public Entities.Event Event { get; set; }
        public bool IsOrganizer { get; set; }
        public bool HasUserBooked { get; set; }
        public int AvailableSeats { get; set; }
        public decimal OccupancyRate { get; set; }
        public List<Entities.TicketType> TicketTypes { get; set; } = new List<Entities.TicketType>();
    }

    public class EventStatisticsViewModel
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; }
        public int TotalBookings { get; set; }
        public int TicketsSold { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal OccupancyRate { get; set; }
        public decimal AverageTicketPrice { get; set; }
        public Dictionary<string, int> DailySales { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, decimal> RevenueByTicketType { get; set; } = new Dictionary<string, decimal>();
    }
}