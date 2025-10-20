using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.Entities
{
    public class User : BaseEntity
    {
        private string _email;
        private string _passwordHash;

        [Required]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(50)]
        public string LastName { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email
        {
            get => _email;
            set => _email = value?.ToLower().Trim();
        }

        [Required]
        public string PasswordHash
        {
            get => _passwordHash;
            set => _passwordHash = BCrypt.Net.BCrypt.HashPassword(value);
        }

        [StringLength(20)]
        public string Phone { get; set; }

        public UserRole Role { get; set; } = UserRole.Customer;
        public int LoyaltyPoints { get; set; } = 0;

        public virtual ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();
        public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
        public virtual ICollection<UserLoyaltyPoints> LoyaltyPointTransactions { get; set; } = new List<UserLoyaltyPoints>();

        public bool VerifyPassword(string password)
        {
            return BCrypt.Net.BCrypt.Verify(password, PasswordHash);
        }

        public string GetFullName()
        {
            return $"{FirstName} {LastName}";
        }
    }

    public enum UserRole
    {
        Customer,
        Organizer,
        Admin
    }
}