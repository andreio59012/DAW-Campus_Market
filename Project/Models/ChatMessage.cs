using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class ChatMessage
    {
        // DB
        [Key]
        public int Id { get; set; }
        public DateTime Date { get; set; }

        public bool IsFromUser { get; set; }
        public string? Content { get; set; }

        public string? UserId { get; set; }
        public int ListingId { get; set; }

        // Virtual Getters
        public virtual ApplicationUser? User { get; set; }
        public virtual Listing? Listing { get; set; } = null!;
    }
}
