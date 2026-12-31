using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public enum ReservationStatus
    {
        [Display(Name = "Activă")]
        Active = 0,
        [Display(Name = "Finalizată")]
        Completed = 1,
        [Display(Name = "Anulată")]
        Cancelled = 2
    }

    public class Reservation
    {
        // DB
        [Key]
        public int Id { get; set; }

        [Required]
        public string? UserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime CompletedAt { get; set; }
        public ReservationStatus ReservationStatus { get; set; } = ReservationStatus.Active;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        // Virtual Getters
        public virtual ApplicationUser? User { get; set; }

        public ICollection<ReservationItem> Items { get; set; } = new List<ReservationItem>();
    }
}
