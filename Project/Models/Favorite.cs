namespace CampusMarket.Models
{
    public class Favorite
    {
        public DateTime AddedAt { get; set; } = DateTime.Now;
        public string UserId { get; set; } = string.Empty;
        public virtual ApplicationUser? User { get; set; }

        public int ListingId { get; set; }
        public virtual Listing? Listing { get; set; }
    }
}
