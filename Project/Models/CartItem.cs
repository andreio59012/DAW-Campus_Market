using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class CartItem
    {
        [Range(1, 100000, ErrorMessage = "Cantitatea trebuie să fie între 1 și 100")]
        public int Quantity { get; set; } = 1;
        public DateTime AddedAt { get; set; } = DateTime.Now;
        public string UserId { get; set; } = string.Empty;
        public virtual ApplicationUser? User { get; set; }

        public int ListingId { get; set; }
        public virtual Listing? Listing { get; set; }   
    }
}
