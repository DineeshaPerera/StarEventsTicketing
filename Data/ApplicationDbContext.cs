using Microsoft.EntityFrameworkCore;
using StarEventsTicketing.Models.Entities;

namespace StarEventsTicketing.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<TicketType> TicketTypes { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<BookingPromotion> BookingPromotions { get; set; }
        public DbSet<UserLoyaltyPoints> UserLoyaltyPoints { get; set; }
        public DbSet<SystemLog> SystemLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.Email).IsRequired().HasMaxLength(100);
                entity.Property(u => u.FirstName).IsRequired().HasMaxLength(50);
                entity.Property(u => u.LastName).IsRequired().HasMaxLength(50);
                entity.Property(u => u.PasswordHash).IsRequired();
            });

            modelBuilder.Entity<Event>(entity =>
            {
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Category).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Venue).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Location).IsRequired().HasMaxLength(200);
                entity.Property(e => e.BasePrice);

                entity.HasOne(e => e.Organizer)
                      .WithMany(u => u.OrganizedEvents)
                      .HasForeignKey(e => e.OrganizerId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Booking>(entity =>
            {
                entity.HasIndex(b => b.BookingReference).IsUnique();
                entity.Property(b => b.BookingReference).IsRequired().HasMaxLength(50);
                entity.Property(b => b.TotalAmount);
                entity.Property(b => b.DiscountAmount);
                entity.Property(b => b.FinalAmount);
                entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);

                entity.HasOne(b => b.Customer)
                      .WithMany(u => u.Bookings)
                      .HasForeignKey(b => b.CustomerId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.Event)
                      .WithMany(e => e.Bookings)
                      .HasForeignKey(b => b.EventId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Payment>(entity =>
            {
                entity.HasIndex(p => p.PaymentReference).IsUnique();
                entity.Property(p => p.PaymentReference).IsRequired().HasMaxLength(100);
                entity.Property(p => p.Amount);
                entity.Property(p => p.PaymentMethod).IsRequired().HasMaxLength(50);
                entity.Property(p => p.PaymentStatus).IsRequired().HasMaxLength(20);
            });

            modelBuilder.Entity<Promotion>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();
                entity.Property(p => p.Code).IsRequired().HasMaxLength(50);
                entity.Property(p => p.DiscountPercentage);
            });

            modelBuilder.Entity<BookingPromotion>(entity =>
            {
                entity.HasKey(bp => new { bp.BookingId, bp.PromotionId });

                entity.HasOne(bp => bp.Booking)
                      .WithMany(b => b.BookingPromotions)
                      .HasForeignKey(bp => bp.BookingId);

                entity.HasOne(bp => bp.Promotion)
                      .WithMany(p => p.BookingPromotions)
                      .HasForeignKey(bp => bp.PromotionId);
            });
        }
    }
}