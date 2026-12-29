using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class CartItem
    {
        [Range(1, 100000, ErrorMessage = "Cantitatea trebuie să fie între 1 și 100.000")]
        public int Quantity { get; set; } = 1;
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
        public string UserId { get; set; } = string.Empty;

        public int ListingId { get; set; }

        // Virtual Getters
        public virtual ApplicationUser? User { get; set; }
        public virtual Listing? Listing { get; set; }


    }
}
