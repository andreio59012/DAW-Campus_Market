namespace CampusMarket.Models
{
    public class Favorite
    {
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
        public string UserId { get; set; } = string.Empty;
        public int ListingId { get; set; }

        // Virtual Getters
        public virtual Listing? Listing { get; set; }
        public virtual ApplicationUser? User { get; set; }


    }
}
