using CampusMarket.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Listing> Listings { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<ReservationItem> ReservationItems { get; set; }
        public DbSet<RoleRequest> RoleRequests { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<CartItem>()
                .HasKey(ci => new { ci.UserId, ci.ListingId });

            modelBuilder.Entity<CartItem>()
                .HasOne(ci => ci.Listing)
                .WithMany(ls => ls.CartItems)
                .HasForeignKey(ci => ci.ListingId);

            modelBuilder.Entity<CartItem>()
                .HasOne(ci => ci.User)
                .WithMany(u => u.CartItems)
                .HasForeignKey(ci => ci.UserId);


            modelBuilder.Entity<Favorite>()
                .HasKey(f => new { f.UserId, f.ListingId });

            modelBuilder.Entity<Favorite>()
                .HasOne(f => f.Listing)
                .WithMany(ls => ls.Favorites)
                .HasForeignKey(f => f.ListingId);

            modelBuilder.Entity<Favorite>()
                .HasOne(f => f.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(f => f.UserId);


            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.User)
                .WithMany(u => u.Reservations)
                .HasForeignKey(r => r.UserId);

            modelBuilder.Entity<ReservationItem>()
                .HasOne(ri => ri.Reservation)
                .WithMany(r => r.Items)
                .HasForeignKey(ri => ri.ReservationId);

            modelBuilder.Entity<ReservationItem>()
                .HasOne(ri => ri.Listing)
                .WithMany(ls => ls.ReservationItems)
                .HasForeignKey(ri => ri.ListingId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
