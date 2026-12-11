using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public enum RoleRequestStatus
    {
        [Display(Name = "În așteptare")]
        Pending = 0,

        [Display(Name = "Aprobat")]
        Approved = 1,

        [Display(Name = "Respins")]
        Rejected = 2
    }

    public class RoleRequest
    {
        // DB
        [Key]
        public int Id { get; set; }
        public string? UserId { get; set; } // TODO: Unique attribute?
        public RoleRequestStatus Status { get; set; } = RoleRequestStatus.Pending;

        // Virtual Getters
        public virtual ApplicationUser? User { get; set; }
    }
}
