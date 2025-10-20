using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.Entities
{
    public class SystemLog : BaseEntity
    {
        [Required]
        [StringLength(20)]
        public string LogLevel { get; set; }

        [Required]
        public string Message { get; set; }

        public string Exception { get; set; }

        [StringLength(255)]
        public string Source { get; set; }

        public int? UserId { get; set; }
        public virtual User User { get; set; }

        [StringLength(45)]
        public string IpAddress { get; set; }
    }
}