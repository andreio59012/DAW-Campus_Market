using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public class ReservationItem
    {
        // DB
        [Key] 
        public int Id { get; set; }
        public int ReservationId { get; set; } 
        public int? ListingId { get; set; }
        [Required]
        public string ListingTitle { get; set; } = string.Empty;

        [Range(1, 100000)]
        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        // Virtual Getters
        public virtual Listing? Listing { get; set; }
        public virtual Reservation? Reservation { get; set; }

    }
}
