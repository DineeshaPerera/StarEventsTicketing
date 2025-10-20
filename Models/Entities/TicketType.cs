using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.Entities
{
    public class TicketType : BaseEntity
    {
        private decimal _price;

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        [Range(0, 100000)]
        public decimal Price
        {
            get => _price;
            set => _price = value >= 0 ? value : 0;
        }

        [Range(0, 100000)]
        public int Quantity { get; set; }

        public int EventId { get; set; }
        public virtual Event Event { get; set; }

        public bool IsAvailable()
        {
            return Quantity > 0 && Event.IsAvailable();
        }

        public bool HasAvailableQuantity(int requestedQuantity)
        {
            return Quantity >= requestedQuantity;
        }

        public decimal CalculateTotal(int quantity)
        {
            return Price * quantity;
        }
    }
}