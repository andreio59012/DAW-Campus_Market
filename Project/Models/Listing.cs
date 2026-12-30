using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public enum ProductStatus
    {
        [Display(Name = "Nou")]
        New = 1,
        [Display(Name = "Ca nou")]
        LikeNew = 2,
        [Display(Name = "Folosit")]
        Used = 3
    }
    public enum ListingStatus
    {
        [Display(Name = "În așteptare")]
        Pending = 0,

        [Display(Name = "Aprobat")]
        Approved = 1,

        [Display(Name = "Respins")]
        Rejected = 2
    }

    public enum SortOption
    {
        [Display(Name = "Preț crescător")]
        PriceAsc = 1,

        [Display(Name = "Preț descrescător")]
        PriceDesc = 2,

        [Display(Name = "Rating crescător")]
        RatingAsc = 3,

        [Display(Name = "Rating descrescător")]
        RatingDesc = 4
    }

    public class Listing
    {
        // DB
        [Key]
        public int Id { get; set; }
        public string? UserId { get; set; }

        [Required(ErrorMessage = "Titlul este obligatoriu")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descrierea este obligatorie")]
        public string Description { get; set; } = string.Empty;

        // Decimal is standard option for prices in C# / SQL Server
        [Required(ErrorMessage = "Prețul este obligatoriu")]
        [Range(0.01, 100000000, ErrorMessage = "Prețul trebuie să fie mai mare decât 0 și maximum 100.000.000")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Categoria este obligatorie")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Imaginea cu produsul este obligatorie")]
        public string Image { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? PublishedAt { get; set; }
        [Required(ErrorMessage = "Starea produsului este obligatorie")]
        public ProductStatus ProductStatus { get; set; }
        public ListingStatus ListingStatus { get; set; } = ListingStatus.Pending;
        public DateTime? ListingStatusChangeDate { get; set; } = DateTime.UtcNow;
        public string? ListingAdminFeedback { get; set; }
        [Required(ErrorMessage = "Stocul este obligatoriu")]
        [Range(0,100000, ErrorMessage = "Stocul nu trebuie să fie negativ")]
        public int Stock { get; set; } = 1;

        // Virtual Getters
        public virtual ApplicationUser? User { get; set; }
        public virtual Category? Category { get; set; } = null!;
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
        public virtual ICollection<ReservationItem> ReservationItems { get; set; } = new List<ReservationItem>();
        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public virtual ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();

        // Stuff for the UI
        [NotMapped]
        public IEnumerable<SelectListItem> CategorySelection { get; set; } = Enumerable.Empty<SelectListItem>();

        [NotMapped]
        public double? AverageRating =>
            Reviews is not null && Reviews.Any(r => r.Rating.HasValue)
            ? Math.Round(Reviews.Where(r => r.Rating.HasValue).Average(r => r.Rating!.Value), 2)
            : null;

        [NotMapped]
        public int RatingsCount => Reviews?.Count(r => r.Rating.HasValue) ?? 0;

        [NotMapped]
        public int ReviewsCount => Reviews?.Count ?? 0;
    }
}
