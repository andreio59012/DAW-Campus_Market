using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public class ApplicationUser : IdentityUser
    {
        // DB
        public string? FirstName { get; set; }
        public string? LastName { get; set; }

        // Virtual getters
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
        public virtual ICollection<Listing> Listings { get; set; } = new List<Listing>();
        public virtual ICollection<RoleRequest> RoleRequests { get; set; } = new List<RoleRequest>();
        public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
        public virtual ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();
        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public virtual ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();

        // UI Stuff
        [NotMapped]
        public IEnumerable<SelectListItem>? AllRoles { get; set; }
    }
}
