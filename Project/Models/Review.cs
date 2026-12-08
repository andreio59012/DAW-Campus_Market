using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public class Review
    {
        // DB
        [Key]
        public int Id { get; set; }

        public string? Content { get; set; }

        [Range(1, 5, ErrorMessage = "Ratingul trebuie să fie între 1 și 5")]
        public int? Rating { get; set; }

        public DateTime Date { get; set; }

        public int ListingId { get; set; }

        public virtual Listing? Listing { get; set; } = null!;
    }
}
